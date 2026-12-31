using System;

namespace FlyingClawd
{
    // 只记录本地计数，不保留会话标识、标题或内容。
    sealed class SupportHistory
    {
        public bool Enabled = true, Coffee;
        public int Day, Minutes, Days;
        long lastPrompt;
        bool bothShown;
        const int FirstInterval = 7, RepeatInterval = 21;
        public void Read(string value)
        {
            var v = value.Split(',');
            if (v.Length != 6 && v.Length != 7) return;
            Enabled = v[0] != "0";
            Coffee = v[1] == "1";
            int.TryParse(v[2], out Day);
            int.TryParse(v[3], out Minutes);
            int.TryParse(v[4], out Days);
            long.TryParse(v[5], out lastPrompt);
            // 旧版只记下一次问什么。问过且下次点星，表示已经走完一轮。
            bothShown = v.Length == 7 ? v[6] == "1" : lastPrompt > 0 && !Coffee;
        }
        public override string ToString()
        {
            return string.Join(",", new object[] { Enabled ? 1 : 0, Coffee ? 1 : 0, Day, Minutes, Days, lastPrompt, bothShown ? 1 : 0 });
        }
        public bool Minute(int today)
        {
            if (!Enabled || today < Day) return false;
            if (Day != today) { Day = today; Minutes = 0; }
            if (Minutes >= 30) return false;
            if (++Minutes == 30) Days = Math.Min(RepeatInterval, Days + 1);
            return Minutes % 5 == 0;
        }
        public bool Eligible()
        {
            return Enabled && Minutes >= 30 && Days >= (bothShown ? RepeatInterval : FirstInterval);
        }
        public void Shown()
        {
            if (Coffee) bothShown = true;
            lastPrompt = DateTime.UtcNow.Ticks;
            Days = 0;
            Coffee = !Coffee;
        }
    }

    partial class Pet
    {
        static readonly SupportHistory support = new SupportHistory();
        static bool projectOnline;
        double sampleAt, supportUntil;
        bool coffeeQuestion;

        bool CanPrompt()
        {
            return !trayHidden && Visible && !hiddenFull && !away && !quiet &&
                focusEnd == 0 && breakEnd == 0 && Now >= alarmUntil && !checking &&
                available == null && updateWindow == null && atHome && Now >= muteUntil &&
                !All.Exists(x => x.down || x.menu.Visible || x.hiddenFull || x.Pending() != null ||
                    x.Busy() != null || x.sayUntil > Now || x.job != null);
        }

        bool RecentUse(double now)
        {
            return !trayHidden && !hiddenFull && !away && Visible &&
                All.Exists(x => x.sessions.Exists(s => !s.Closed && now >= s.Seen && now - s.Seen < 300));
        }

        void PollSupport(double now)
        {
            if (debug || !support.Enabled || now < sampleAt + 60) return;
            double elapsed = now - sampleAt;
            sampleAt = now;
            // 睡眠和挂后台的时间不补算，多只桌宠也只累计一次。
            if (elapsed > 75 || !RecentUse(now)) return;
            int today = (int)(DateTime.Today.Ticks / TimeSpan.TicksPerDay);
            if (support.Minute(today)) Save();
            if (now < 600 || !projectOnline || !support.Eligible() || !CanPrompt()) return;
            if (trip != null || peek != 0 || hang != 0 || grip != 0 || InSand || Watching || walking ||
                guest != null || fadeAt >= 0 || now < napUntil || todo.Count > 0 || cur != null) return;
            AskSupport(support.Coffee, now);
            support.Shown();
            Save();
        }

        void AskSupport(bool coffee, double now)
        {
            coffeeQuestion = coffee;
            supportUntil = now + 16;
            nextIdle = supportUntil + 2;
            todo.Enqueue(coffee ? "coffee" : "love");
            Pop(coffee ? "heart" : "star", 2);
        }

        void DismissSupport()
        {
            if (supportUntil == 0) return;
            supportUntil = 0;
            bubble.Put("", "", 0, 0, dpi, System.Drawing.Rectangle.Empty);
        }

        bool DrawSupport(int cx, int bottom, double now)
        {
            if (supportUntil == 0) return false;
            if (now >= supportUntil || !support.Enabled || !CanPrompt()) { DismissSupport(); return false; }
            string line = coffeeQuestion ? Ui.T("我在喝咖啡呢～\n也请作者喝一杯，好吗？", "My coffee is ready!\nOne for my creator, too?") : Ui.T("喜欢我吗？\n去 GitHub 点个 Star 吧！", "Enjoy my company?\nStar me on GitHub?");
            bubble.Put(line, coffeeQuestion ? "heart" : "done", cx, bottom, dpi, HomeScreen().WorkingArea,
                false, Ui.T("点气泡去 GitHub · 右键收起", "Open GitHub · Right-click to hide"), true, feet: (int)Math.Round(Home().Y * F) + 6 * K);
            return true;
        }

        string SupportUrl()
        {
            return coffeeQuestion ? Project.Home + Ui.T("#support", "#support-en") : Project.Home;
        }

        void BubbleClick()
        {
            if (supportUntil > 0)
            {
                bool open = Now < supportUntil && support.Enabled && CanPrompt();
                DismissSupport();
                if (open && !debug) { Pop("heart", 3); Visit(SupportUrl()); }
                return;
            }
            Session u = Pending();
            if (u != null) Open(u);
        }
    }
}
