using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace FlyingClawd
{
    static class DesktopTest
    {
        [STAThread]
        static int Main(string[] args)
        {
            Environment.SetEnvironmentVariable("CLAWD_DEBUG", "1");
            Environment.SetEnvironmentVariable("CLAWD_TEST", "tray" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", Path.Combine(Application.StartupPath, "cfg"));
            if (args.Length == 2 && args[0] == "--test-culture")
                System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(args[1]);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Pet.Setup(); Pet.TestDesktop(); return 0; }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
            finally { if (Directory.Exists(Signal.Dir)) Directory.Delete(Signal.Dir); }
        }
    }

    partial class Pet
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("PASS " + name);
        }

        ToolStripMenuItem FindItem(string text)
        {
            FillMenu();
            foreach (ToolStripItem it in menu.Items)
                if (it.Text == text) return (ToolStripMenuItem)it;
            throw new Exception("Missing menu item " + text);
        }

        public static void TestDesktop()
        {
            Pet p = new Pet(0);
            bool showTray = Array.IndexOf(Environment.GetCommandLineArgs(), "--show-tray") >= 0;
            if (!showTray) p.tray.Visible = false;
            p.Show();
            p.sessions.Add(new Session { Id = "test1", Seen = Now });
            Pet q = Pick();
            q.sessions.Add(new Session { Id = "test2", Seen = Now });
            Check(p.tray.Visible == showTray && p.tray.Icon != null && q.tray == null && p.menu == p.tray.ContextMenuStrip, "one tray icon, shared context menu");
            Check(p.tray.Text.Contains("v" + Project.Version) && p.tray.Text.Length <= 63, "tray tooltip includes the running version");
            p.ConfirmUpdate(new string[0]);
            Check(p.say == "", "ordinary launch does not claim an upgrade");
            string nonce = Guid.NewGuid().ToString("N");
            using (var ack = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.ManualReset, @"Local\FlyingClawd-started-" + nonce)) {
                p.ConfirmUpdate(new[] { "--update-ready", nonce });
                Check(ack.WaitOne(0) && p.say.Contains("v" + Project.Version), "successful update reports running version");
            }
            Console.WriteLine("language=" + (Ui.Chinese ? "zh" : "en"));
            string speech = Talk.Doing("看 ReadMe.md");
            Check(speech.Contains("ReadMe.md") && System.Text.RegularExpressions.Regex.IsMatch(speech, @"[\u4E00-\u9FFF]") == Ui.Chinese, "localized work speech with filename intact");
            p.FillMenu();
            p.Shot(p.menu, "tray.png");
            var installedAbout=p.FindItem(Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet"));
            p.AddConnectionItems(installedAbout);
            Check(installedAbout.DropDownItems[6].Text==Ui.T("接入压缩提醒…","Connect compaction hooks…") &&
                installedAbout.DropDownItems[7].Text==Ui.T("接入子 Agent 提醒…","Connect subagent hooks…"),
                "installed menu offers separate connections");
            p.Shot(installedAbout.DropDown, "about.png");
            p.sessions[0].Title = Ui.T("桌宠换装", "Pet wardrobe");
            p.wear = "beanie";
            p.FillMenu();
            p.Shot(p.menu, "session-menu.png");
            var wardrobe=p.FindItem(Ui.T("服装","Hats"));
            Check(wardrobe.DropDownItems.Count==19 && wardrobe.DropDownItems[16].Text==Art.Names["caishen"].Text &&
                wardrobe.DropDownItems[18].Text==Art.Names["newyear"].Text,"17 hats plus random and no hat");
            p.Shot(wardrobe.DropDown,"wardrobe.png");
            p.Shot(p.FindItem("语言 / Language").DropDown, "system-language.png");
            p.sessions[0].Title = "";
            p.FindItem(Ui.T("隐藏全部桌宠", "Hide all pets")).PerformClick();
            Check(trayHidden && !p.Visible && !q.Visible && p.tray.Visible == showTray, "hide all, retain tray");
            Pet r = Pick();
            r.sessions.Add(new Session { Id = "test3", Seen = Now });
            Check(!r.Visible && r.tray == null, "new session stays hidden");
            p.FindItem(Ui.T("显示全部桌宠", "Show all pets")).PerformClick();
            Check(!trayHidden && All.TrueForAll(x => x.Visible || x.hiddenFull), "restore all");
            TogglePets();
            typeof(NotifyIcon).GetMethod("OnMouseClick", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(p.tray, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0) });
            Check(!trayHidden && !string.IsNullOrWhiteSpace(p.say) && p.say!="back" && p.sayUntil>Now, "left click");
            TogglePets();
            Route("hello", "", "", "", "", "");
            Check(!trayHidden && All.Count == 3, "second launch restores pets");
            p.away = true; p.Hide(); ShowPets();
            Check(!p.away && (p.Visible || p.hiddenFull), "recover after expiration");
            p.TestLanguage(q);
            p.TestBubbleBounds();
            q.Close(); r.Close();
            Check(p.tray.Visible == showTray && All.Count == 1, "secondary close keeps tray");
            p.TestUpdates();
            p.TestSupport();
            using (var license = LicenseDialog())
            {
                string body = license.Controls[0].Text;
                Check(license.Text.Contains("GPL-3.0-only") && body.Contains(Project.Author) &&
                    body.Contains("Version 3, 29 June 2007") && body.Contains("END OF TERMS AND CONDITIONS"),
                    "GPL v3 license available offline");
            }
            p.Close();
            Check(p.tray == null && All.Count == 0, "dispose tray on exit");
        }

        void TestLanguage(Pet other)
        {
            bool initial = Ui.Chinese;
            string target = initial ? Ui.En : Ui.Zh;
            string file = "文件-Claude-README.cs";
            string oldHat = hats[0];
            hats[0] = "crown";
            Save();
            File.AppendAllText(Cfg, "extra=keep\r\n");
            Session s = sessions[0];
            s.Title = file;
            s.Hold("choose", new Ui.Phrase("等你确认", "Please confirm"), Now);
            double at = s.PendAt;
            bool previouslyQuiet = quiet;
            focusEnd = Now + 1500;
            double focus = focusEnd;
            other.FindItem("语言 / Language").DropDownItems[Array.IndexOf(Ui.Languages, target)].PerformClick();
            Check(Ui.Chinese != initial && Ui.Mode == target && Ui.Preference == target, "other pet changes language immediately");
            Check(focusEnd == focus && previouslyQuiet == quiet && hats[0] == "crown" && s.PendAt == at &&
                s.Pend == "choose" && s.Title == file && PendLine(s).Contains(Ui.T("等你确认", "Please confirm")),
                "language switch retains session, active timer, hats and pending alert");
            Check(File.ReadAllText(Cfg).Contains("extra=keep") && File.ReadAllText(Cfg).Contains("language=" + target), "targeted language save");
            Check(tray.Text.Contains(Ui.T("找回", "Click to show")) && All.TrueForAll(x =>
                x.FindItem(Ui.T("服装", "Hats")).DropDownItems[2].Text.Contains(Ui.T("蓝色毛线帽", "Blue beanie"))),
                "tray tooltip and all pet menus localized");
            Check(Art.Names["wave"].Text == Ui.T("挥手", "Wave") && Art.Names["cat"].Text == Ui.T("猫耳朵", "Cat ears"),
                "cached action and hat names switch languages");
            string text = Talk.Doing("看 Hello.cs");
            Check(text.Contains("Hello.cs") && System.Text.RegularExpressions.Regex.IsMatch(text, @"[\u4E00-\u9FFF]") == Ui.Chinese, "speech refreshes without translating file names");
            var actions=FindItem(Ui.T("做个动作", "Actions"));
            var unique=new System.Collections.Generic.HashSet<string>();
            foreach (ToolStripMenuItem group in actions.DropDownItems)
            {
                if(group.DropDownItems.Count<1 || group.DropDownItems.Count>18)throw new Exception("invalid action menu size");
                foreach(ToolStripItem item in group.DropDownItems)
                    if (!unique.Add((string)item.Tag)) throw new Exception("duplicate action");
            }
            Shot(actions.DropDown,"action-groups.png");
            Check(unique.Count > 20 && unique.Contains("wave") && !unique.Contains("blanket") && other.FindItem(Ui.T("检查更新", "Check for updates")).Enabled,
                "actions and update menus on secondary pet");
            var languages = FindItem("语言 / Language");
            int selected = 0;
            foreach (ToolStripMenuItem entry in languages.DropDownItems) if (entry.Checked) selected++;
            Check(selected == 1 && ((ToolStripMenuItem)languages.DropDownItems[Array.IndexOf(Ui.Languages, target)]).Checked, "exactly one selected language");
            Shot(menu, "menu-switched.png"); Shot(languages.DropDown, "languages.png");
            Ui.Select(Ui.Auto); LoadCfg();
            Check(Ui.Preference == target && (Environment.GetCommandLineArgs().Length > 1 &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "--lang") >= 0 ? Ui.Chinese == initial : Ui.Mode == target),
                "saved preference loads and CLI preview is temporary");
            Save();
            Check(File.ReadAllText(Cfg).Contains("language=" + target), "unrelated saves keep selected language");
            ChangeLanguage(Ui.Auto);
            Check(Ui.Chinese == (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh")
                && Ui.Preference == Ui.Auto, "follow Windows display language");
            Ui.Load(new[] { "language=unsupported" });
            Check(Ui.Preference == Ui.Auto, "unknown preference falls back safely");
            s.Free(); s.Title = ""; focusEnd = 0; hats[0] = oldHat; Save();
            Ui.Load(File.ReadAllLines(Cfg));
            Check(Ui.Chinese == initial && Ui.Preference == Ui.Auto, "original system or command-line locale restored");
        }

        void TestBubbleBounds()
        {
            string old = bubble.DebugFile;
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
            {
                string sample = Ui.T("首页 · 等你确认\n可以执行测试吗？", "Homepage · Your decision\nCan I run the tests?");
                string hint = Ui.T("缓存还剩 38 分钟 · 点一下打开", "Cache left: 38 min · Click to open");
                var area = new Rectangle(30, 60, 1024, 680);
                int foot = area.Top + 120;
                int pct = (int)(scale * 100);
                bubble.DebugFile = Path.Combine(Application.StartupPath, "below-" + pct + ".png");
                bubble.Put(sample, "call", 480, area.Top + 6, scale, area, false, hint, true, .85, foot);
                Check(area.Contains(bubble.Place) && bubble.Place.Top == foot, "top edge flips full bubble at " + pct);
                bubble.Put(sample, "call", 481, area.Top + 7, scale, area, false, hint, true, .85, foot + 1);
                Check(bubble.Place.Top == foot + 1, "moving flipped bubble stays below at " + pct);
                bubble.DebugFile = Path.Combine(Application.StartupPath, "above-" + pct + ".png");
                bubble.Put(sample, "call", 481, 520, scale, area, false, hint, true, .85, 630);
                Check(area.Contains(bubble.Place) && bubble.Place.Bottom == 520, "moving back restores upward placement at " + pct);
                bubble.DebugFile = null;
                foreach (int x in new[] { area.Left, area.Right - 1 })
                {
                    bubble.Put(sample, "call", x, area.Top - 15, scale, area, false, hint, true, .85, foot);
                    Check(area.Contains(bubble.Place), "full bubble fits in upper corner at " + pct);
                    bubble.Put(".", "call", x, area.Top - 15, scale, area, true, "", true, -1, foot);
                    Check(area.Contains(bubble.Place) && bubble.Place.Top == foot, "badge fits in upper corner at " + pct);
                }
                Rectangle left = new Rectangle(-1600, -850, 1440, 810);
                bubble.Put(sample, "call", -270, -832, scale, left, false, hint, true, .95, -740);
                Check(left.Contains(bubble.Place) && bubble.Place.Top == -740, "negative monitor coordinates at " + pct);
            }
            bubble.DebugFile = old;
            Hush();
        }

        void TestUpdates()
        {
            string sample = "{\"tag_name\":\"v1.10.0\",\"draft\":false,\"prerelease\":false,\"body\":\"## 新功能\\n- 左键点托盘图标，找回所有小螃蟹。\\n- 支持从右键菜单检查更新、跳过指定版本。\\n## 使用体验\\n- 隐藏桌宠后，新会话也会保持隐藏。\",\"html_url\":\"https://invalid.example/\"}";
            if (!Ui.Chinese) sample = sample.Replace("## 新功能\\n- 左键点托盘图标，找回所有小螃蟹。\\n- 支持从右键菜单检查更新、跳过指定版本。\\n## 使用体验\\n- 隐藏桌宠后，新会话也会保持隐藏。", "## New features\\n- Click the tray icon to bring all your crabs back.\\n- Check for updates or skip a release from the menu.\\n## Improvements\\n- New crabs stay hidden when you hide all pets.");
            Check(Release.LocalNotes("## 中文\n中文说明\n## English\nEnglish notes") == Ui.T("中文说明", "English notes"), "localized release notes");
            Release release = Release.Parse(sample);
            Check(!release.SignedPackage, "older release keeps browser fallback");
            string asset = OneClick.Asset(release);
            string signed = sample.TrimEnd('}') + ",\"assets\":[{\"name\":\"" + asset + "\"},{\"name\":\"" + asset + ".sig\"}]}";
            release = Release.Parse(signed);
            Check(release.SignedPackage, "detect installer and detached signature");
            Check(release.Newer && release.Url == Project.Home + "/releases/tag/v1.10.0", "only open project release URLs");
            Check(!Release.Parse(sample.Replace("1.10.0", Project.Version)).Newer && !Release.Parse(sample.Replace("v1.10.0", "0.9.0")).Newer, "no downgrade or repeated update");
            foreach (string bad in new[] { sample.Replace("false", "true"), sample.Replace("v1.10.0", "v2.0.0-rc1"), sample.Replace("v1.10.0", "../"), "{}" })
            {
                bool rejected = false;
                try { Release.Parse(bad); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "reject non-stable or invalid metadata");
            }
            lastCheck = DateTime.UtcNow.Ticks;
            Check(!Due(lastCheck + TimeSpan.TicksPerDay - 1) && Due(lastCheck + TimeSpan.TicksPerDay), "24 hour boundary");
            FindItem(Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet")).DropDownItems[1].PerformClick();
            autoUpdate = true; LoadCfg();
            Check(!autoUpdate && !Due(lastCheck + TimeSpan.TicksPerDay), "opt out persists");
            autoUpdate = true;
            checking = true;
            FinishUpdate(null, false, "offline");
            Check(!checking && updateWindow == null, "automatic failure stays silent");
            FinishUpdate(release, true, "");
            Form dialog = updateWindow;
            ShowUpdate();
            Check(dialog == updateWindow && dialog.Visible, "one update window");
            string oldMode = Ui.Mode;
            var position = dialog.Location;
            ChangeLanguage(Ui.Chinese ? Ui.En : Ui.Zh);
            Check(updateWindow != dialog && updateWindow.Visible && updateWindow.Location == position &&
                updateWindow.Text.Contains(Ui.T("新版本", "Version")), "open update window relocalized in place");
            ChangeLanguage(oldMode); dialog = updateWindow;
            using (var image = new Bitmap(dialog.Width, dialog.Height))
            {
                dialog.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(Application.StartupPath, "update.png"));
            }
            dialog.CancelButton.PerformClick();
            Check(updateWindow == null && skipped == "", "later does not skip");
            ShowUpdate();
            foreach (Control c in updateWindow.Controls)
                if (c.Text == Ui.T("跳过此版本", "Skip version")) { ((Button)c).PerformClick(); break; }
            skipped = ""; LoadCfg();
            Check(skipped == "1.10.0" && updateWindow == null, "skipped version persists");
            FinishUpdate(release, false, "");
            Check(updateWindow == null, "skip automatic prompt");
            FinishUpdate(release, true, "");
            Check(updateWindow != null, "manual check overrides skip");
            updateWindow.Close();
            FinishUpdate(null, true, Ui.T("未找到公开的正式版本，请稍后再试。", "No public release found yet. Please try again later."));
            Snapshot(updateWindow, "offline");
            updateWindow.Close();
            FinishUpdate(Release.Parse(sample.Replace("1.10.0", Project.Version)), true, "");
            Snapshot(updateWindow, "current");
            updateWindow.Close();
        }

        static void Snapshot(Form dialog, string name)
        {
            using (var image = new Bitmap(dialog.Width, dialog.Height))
            {
                dialog.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(Application.StartupPath, name + ".png"));
            }
        }

        void TestSupport()
        {
            var usage = new SupportHistory();
            int[] due = { 7, 14, 35, 56, 77 };
            int count = 0;
            for (int day = 1; day <= 77; day++)
            {
                for (int minute = 0; minute < 29; minute++) usage.Minute(day);
                if (usage.Eligible()) throw new Exception("early reminder before 30 minutes");
                string saved = usage.ToString();
                usage = new SupportHistory();
                usage.Read(saved);
                for (int minute = 29; minute < 120; minute++) usage.Minute(day);
                if (day != due[count])
                {
                    if (usage.Eligible()) throw new Exception("early reminder on day " + day);
                    continue;
                }
                Check(usage.Eligible() && usage.Coffee == (count % 2 == 1), "correct reminder on active day " + day);
                usage.Shown();
                usage.Minute(day);
                Check(!usage.Eligible() && usage.Days == 0, "no second credit on day " + day);
                count++;
            }
            var old = new SupportHistory();
            old.Read("1,0,11,30,7,0");
            Check(old.Eligible() && !old.Coffee, "upgrade retains active days before first star");
            old.Read("1,1,19,30,7,638000000000000000");
            Check(old.Eligible() && old.Coffee, "upgrade after first star keeps coffee next");
            old.Read("1,0,40,30,20,638000000000000000");
            Check(!old.Eligible(), "upgrade after first pair waits 21 active days");
            for (int i = 0; i < 30; i++) old.Minute(80);
            Check(old.Eligible() && !old.Coffee, "gaps in usage do not reset the count");
            old.Read("0,1,44,30,21,638000000000000000");
            Check(!old.Eligible() && !old.Minute(45) && old.Day == 44, "old opt-out prevents prompts and counting");
            atHome = true; sayUntil = 0; quiet = false;
            hiddenFull = true;
            Check(!RecentUse(Now), "full-screen time does not count");
            hiddenFull = false; Show();
            Check(RecentUse(Now) && !RecentUse(Now + 301), "idle sessions do not count");
            foreach (bool coffee in new[] { false, true })
            {
                string name = coffee ? "coffee" : "star";
                AskSupport(coffee, Now);
                string expected = coffee ? Project.Home + (Ui.Chinese ? "#support" : "#support-en") : Project.Home;
                Check(SupportUrl() == expected, name + " link in the selected language");
                Check(todo.Dequeue() == (coffee ? "coffee" : "love"), name + " action");
                bubble.DebugFile = Path.Combine(Application.StartupPath, name + ".png");
                Check(DrawSupport(320, 320, Now) && bubble.Visible, name + " uses existing bubble");
                if (coffee) bubble.Dismissed(); else bubble.Clicked();
                Check(supportUntil == 0 && !bubble.Visible, name + " dismissed");
            }
            AskSupport(true, Now);
            Check(!DrawSupport(320, 320, Now + 17), "prompt expires without a click");
            AskSupport(false, Now);
            sessions[0].Working = true;
            Check(!DrawSupport(320, 320, Now), "work preempts prompt");
            sessions[0].Working = false;
            FindItem(Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet")).DropDownItems[2].PerformClick();
            support.Enabled = true; LoadCfg();
            Check(!support.Enabled, "opt out saved to settings");
            var about = FindItem(Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet"));
            var star = Ui.T("去 GitHub 点个 Star", "Star on GitHub");
            bool found = false;
            foreach (ToolStripItem item in about.DropDownItems)
                if (item.Text == star && item.Enabled && item.Available && item.Image != null) found = true;
            Check(found, "GitHub star link remains available with reminders off");
        }
    }
}
