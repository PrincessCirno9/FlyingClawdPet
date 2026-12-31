using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace FlyingClawd
{
    partial class Session
    {
        // The hooks delimit the wait. Only the transcript supplies the token counts.
        public bool CompactPending, Precomputed;
        public double CompactStart, ResultUntil;
        public long BeforeCompact, AfterCompact;
        public bool LargeWindow;
        bool history, awaitUsage, approximate, deferredResult;
        string lastBoundary = "";
        DateTime boundaryTime;
        long startTicks;
        public bool Sleeping(double now)
        {
            return CompactPending && !Closed && now - CompactStart >= .65 && now - CompactStart < 300;
        }

        public void BeginCompact(string trigger, double now, long ticks = 0)
        {
            if (Closed || CompactPending || (trigger != "manual" && (trigger != "auto" || !Working))) return;
            // The transcript can be polled between listing .sig files and consuming a
            // fast Pre/Post pair. Keep the authoritative boundary already on screen.
            if (ticks > 0 && boundaryTime.Ticks >= ticks - TimeSpan.TicksPerMillisecond) return;
            startTicks = ticks;
            CompactPending = true; CompactStart = now;
            BeforeCompact = Tokens; AfterCompact = 0;
            Precomputed = awaitUsage = approximate = deferredResult = false; ResultUntil = 0;
            Cue = null;
        }

        public void EndCompact(double now, long ticks = 0)
        {
            if (!CompactPending || (ticks > 0 && ticks < startTicks)) return;
            CompactPending = false;
            awaitUsage = approximate = true;
            Tokens = 0; Warned = 0; ResultUntil = now + 8;
        }

        public void CancelCompact()
        {
            CompactPending = awaitUsage = false; ResultUntil = 0;
        }

        public void ResumeCompactionNotice(double now, bool firstLog)
        {
            // A precomputed boundary may have been written just before the prompt hook.
            bool justApplied = firstLog && Precomputed && boundaryTime != DateTime.MinValue &&
                Math.Abs((DateTime.UtcNow - boundaryTime).TotalSeconds) <= 8;
            if (!deferredResult && !justApplied) return;
            deferredResult = false;
            ResultUntil = now + 8;
        }

        static long CountOf(Dictionary<string,object> metadata, string key)
        {
            object v = Get(metadata, key);
            if (!(v is int || v is long)) return 0;
            return Math.Max(0L, Convert.ToInt64(v));
        }

        bool Boundary(Dictionary<string,object> j)
        {
            var meta = Get(j, "compactMetadata") as Dictionary<string,object>;
            if (meta == null || (Str(j, "sessionId").Length > 0 && Str(j, "sessionId") != Id)) return false;
            string key = Str(j, "uuid");
            if (key.Length == 0) key = Str(j, "timestamp");
            if (key.Length != 0 && lastBoundary == key) return false;
            DateTime when;
            if (DateTime.TryParse(Str(j, "timestamp"), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out when))
            {
                if (when < boundaryTime) return false;
                boundaryTime = when;
            }
            lastBoundary = key;
            Precomputed = true.Equals(Get(meta, "precomputed"));
            long pre = CountOf(meta, "preTokens");
            approximate = pre <= 0;
            BeforeCompact = pre > 0 ? pre : (awaitUsage || CompactPending ? BeforeCompact : Tokens);
            AfterCompact = CountOf(meta, "postTokens");
            LargeWindow |= BeforeCompact > 200000 || AfterCompact > 200000;
            Tokens = AfterCompact; Warned = 0;
            CompactPending = false; Cue = null;
            awaitUsage = AfterCompact == 0;
            deferredResult = !history && Precomputed && (!Working || Closed);
            ResultUntil = !history && !Closed && !deferredResult ? Pet.Now + 8 : 0;
            return true;
        }

        void Usage(long used, string model)
        {
            if (model != "" && Model != "" && model != Model) LargeWindow = false;
            if (model != "") Model = model;
            if (used < Tokens * .6) Warned = 0;
            Tokens = used; LargeWindow |= used > 200000;
            if (awaitUsage)
            {
                AfterCompact = used; approximate = true; awaitUsage = false;
                if (!history && !Closed && ResultUntil > 0) ResultUntil = Pet.Now + 8;
            }
        }

        static string FormatTokens(long n) { return n.ToString("N0", CultureInfo.InvariantCulture); }
        public string CompactResult()
        {
            string header = Precomputed ? Ui.T("已应用闲置压缩", "Idle compaction applied") : Ui.T("压缩完成", "Compacted");
            if (AfterCompact <= 0) return header + Ui.T("，等待用量更新", " · waiting for usage");
            if (BeforeCompact <= 0) return header + Ui.T("，现用 ", " · now ") + FormatTokens(AfterCompact) + " tokens";
            string range = FormatTokens(BeforeCompact) + " → " + FormatTokens(AfterCompact);
            long saved = BeforeCompact - AfterCompact;
            if (saved <= 0) return header + "\n" + range;
            return range + "\n" + (approximate ? Ui.T("约减少 ", "About ") : Ui.T("减少 ", "Saved ")) +
                FormatTokens(saved) + " tokens (" + (100.0 * saved / BeforeCompact).ToString("0.#", CultureInfo.InvariantCulture) + "%)";
        }

        // Only keep enough transient state to tell these activities apart. Never save commands.
        public string Cue;
        double firstRead, lastScroll = -999, editAt, lastDuck = -999, commandAt;
        int reads;
        bool toolStarted, commandShown, build, readBack, hourglassShown;
        string edited = "", commandId = "";
        readonly HashSet<string> completed = new HashSet<string>();
        static readonly Regex BranchCommand = new Regex(
            @"(?:^|&&|\|\||;|\|)\s*git(?:\.exe)?\s+(?:merge|rebase|cherry-pick)(?:\s|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // Observe existing command names only. These cues never execute a command.
        static readonly Regex FileCommand = new Regex(
            @"(?:^|&&|\|\||;|\|)\s*(?:(?<push>git(?:\.exe)?\s+push)|(?<copy>cp|copy|copy-item|xcopy)|(?<move>mv|move|move-item)|(?<ping>ping|test-connection))(?:\.exe)?(?:\s|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex MissingPage = new Regex(
            @"\b(?:HTTP(?:/\d(?:\.\d)?)?\s*:?\s*404|404\s+Not Found|(?:status(?: code)?|error)\s*[:=]?\s*404)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        int writes, chartStep = -1;
        double firstWrite, lastIndent = -999;
        static readonly Regex BuildCommand = new Regex(
            @"(?:^|[\s;&|])(?:dotnet\s+(?:build|publish)|(?:npm|pnpm|yarn|bun)\s+(?:run\s+)?build|cargo\s+build|go\s+build|cmake\s+--build|(?:n?make|msbuild|ninja)(?:\.exe)?|gradlew?(?:\.bat)?\s+build)(?:\s|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        void ResetActivity()
        {
            Cue = null; reads = 0; edited = commandId = ""; completed.Clear();
            ForegroundAgents.Clear();
            writes = 0; chartStep = -1;
            readBack = toolStarted = commandShown = hourglassShown = false;
        }

        void ObserveTool(string name, string id, Dictionary<string,object> input)
        {
            if (history || !Working) return;
            double now = Pet.Now;
            if(!HasAgentHooks && (name=="Agent" || name=="Task") && id.Length>0 &&
                !true.Equals(Get(input,"run_in_background")))
                ForegroundAgents[id]=new AgentCall { Earliest=now+.65,Identity=Signal.Clip(Str(input,"resume"),120) };
            if (!toolStarted && now - Start >= 12) Cue = "idea";
            toolStarted = true;
            string path = Str(input,"file_path");
            if (name == "Read")
            {
                if (now - firstRead > 15 || reads == 0) { firstRead = now; reads = 0; }
                if (++reads >= 3 && now - lastScroll >= 60) { Cue = "scrollDocs"; lastScroll = now; reads = 0; }
                if (path.Length > 0 && path == edited) readBack = true;
            }
            else if (name == "Edit" || name == "Write" || name == "MultiEdit")
            {
                if (writes == 0 || now - firstWrite > 20) { writes = 0; firstWrite = now; }
                if (++writes >= 3 && now - lastIndent >= 60)
                { Cue = "indent"; lastIndent = now; writes = 0; }
                if (path.Length > 0 && path == edited && readBack && now - editAt <= 90 && now - lastDuck >= 180)
                { Cue = "duck"; lastDuck = now; }
                edited = path; editAt = now; readBack = false;
            }
            else if (name == "Bash" || name == "PowerShell" || name == "Monitor")
            {
                commandId = id; commandShown = false; commandAt = now;
                string command = Str(input,"command");
                build = BuildCommand.IsMatch(command);
                if (BranchCommand.IsMatch(command)) Cue = "mergePaths";
                else
                {
                    Match m = FileCommand.Match(command);
                    if (m.Success) Cue = m.Groups["push"].Success ? "cloudPush" : m.Groups["copy"].Success ?
                        "copyPages" : m.Groups["move"].Success ? "fileAway" : "ping";
                }
            }
            else if (name == "TaskUpdate" && Str(input,"status") == "completed")
            {
                string task = Str(input,"taskId");
                if (task != "" && completed.Add(task)) Cue = "checklist";
            }
        }

        void ObserveToolError(Dictionary<string,object> result,string id)
        {
            string[] active;
            if (history || !Working || !true.Equals(Get(result,"is_error")) ||
                !open.TryGetValue(id,out active) || active[0]!="web") return;
            object value = Get(result,"content");
            if (value is string && MissingPage.IsMatch((string)value)) Cue = "notFound";
            object[] parts = value as object[];
            if (parts!=null) foreach(object part in parts)
                if (MissingPage.IsMatch(Str(part as Dictionary<string,object>,"text"))) Cue = "notFound";
        }

        void ObserveStep()
        {
            if (history || !Working || steps.Count < 3 || step < 1 || step >= steps.Count || step == chartStep) return;
            chartStep = step; Cue = "reportChart";
        }

        public string TakeCue(double now)
        {
            if (!Working || Closed || CompactPending || Pend.Length > 0) { Cue = null; return null; }
            if (Cue != null) { string n = Cue; Cue = null; return n; }
            if (!commandShown && commandId.Length > 0 && open.ContainsKey(commandId) && now - commandAt >= (build ? 5 : 8))
            { commandShown = true; return build ? "buildWait" : "logs"; }
            if (!hourglassShown && now - EventAt >= 30) { hourglassShown = true; return "hourglass"; }
            return null;
        }
    }

    static class CompanionCatalog
    {
        internal static readonly Dictionary<string,Ui.Phrase> CompanionNames = new Dictionary<string,Ui.Phrase> {
            {"logs",new Ui.Phrase("盯着日志","Watch logs")}, {"buildWait",new Ui.Phrase("等编译","Wait for a build")},
            {"scrollDocs",new Ui.Phrase("翻长文档","Scroll through docs")}, {"duck",new Ui.Phrase("小黄鸭调试","Rubber duck debugging")},
            {"checklist",new Ui.Phrase("待办打勾","Check off a task")}, {"idea",new Ui.Phrase("灵光一闪","Light bulb moment")},
            {"hourglass",new Ui.Phrase("翻沙漏","Turn the hourglass")}, {"question",new Ui.Phrase("一脸问号","A question")},
            {"thumb",new Ui.Phrase("给你点赞","Thumbs up")}, {"blanket",new Ui.Phrase("盖被子睡觉","Sleep under a blanket")},
            {"boba",new Ui.Phrase("吸一口奶茶","Sip bubble tea")}, {"jelly",new Ui.Phrase("戳果冻","Poke jelly")},
            {"fishbowl",new Ui.Phrase("看金鱼","Watch a goldfish")}, {"juggle",new Ui.Phrase("抛球杂耍","Juggle")},
            {"pancake",new Ui.Phrase("翻松饼","Flip a pancake")}, {"purr",new Ui.Phrase("猫耳呼噜","Purr")},
            {"cards",new Ui.Phrase("礼帽飞牌","Card trick")}, {"popper",new Ui.Phrase("拉礼花筒","Party popper")},
            {"snowglobe",new Ui.Phrase("摇雪景球","Shake a snow globe")}, {"dozeBook",new Ui.Phrase("读书打盹","Doze over a book")},
            {"mergePaths",new Ui.Phrase("合并分支","Merge branches")}, {"indent",new Ui.Phrase("整理缩进","Tidy indentation")},
            {"notFound",new Ui.Phrase("找不到网页","Page not found")}, {"reportChart",new Ui.Phrase("举起进度图","Show a chart")},
            {"wink",new Ui.Phrase("眨眨眼","Wink")}, {"startle",new Ui.Phrase("吓一跳","Startle")},
            {"yawn",new Ui.Phrase("打哈欠","Yawn")}, {"giggle",new Ui.Phrase("捂嘴偷笑","Giggle")},
            {"pizza",new Ui.Phrase("吃披萨","Eat pizza")}, {"noodles",new Ui.Phrase("吸溜面条","Slurp noodles")},
            {"popcorn",new Ui.Phrase("接爆米花","Catch popcorn")}, {"piano",new Ui.Phrase("弹钢琴","Play piano")},
            {"yoyo",new Ui.Phrase("玩溜溜球","Play yo-yo")}, {"feedBird",new Ui.Phrase("窗沿喂小鸟","Feed a bird")},
            {"stargaze",new Ui.Phrase("望远镜观星","Stargaze")}, {"cocoa",new Ui.Phrase("窗边热可可","Window cocoa")},
            {"royal",new Ui.Phrase("国王挥手","Royal wave")}, {"dj",new Ui.Phrase("打碟","Spin records")},
            {"bee",new Ui.Phrase("逗小蜜蜂","Meet a bee")}, {"picnic",new Ui.Phrase("野餐篮","Go on a picnic")},
            {"cloudPush",new Ui.Phrase("推送到云端","Push to the cloud")}, {"copyPages",new Ui.Phrase("复制文件","Copy files")},
            {"ping",new Ui.Phrase("探探信号","Check the signal")}, {"fileAway",new Ui.Phrase("移动文件","Move files")},
            {"meditate",new Ui.Phrase("深呼吸","Deep breath")}, {"recharge",new Ui.Phrase("给自己充电","Recharge")},
            {"blush",new Ui.Phrase("害羞冒烟","Blush")}, {"wish",new Ui.Phrase("对流星许愿","Make a wish")},
            {"kite",new Ui.Phrase("放风筝","Fly a kite")}, {"fireflies",new Ui.Phrase("看萤火虫","Fireflies")},
            {"dandelion",new Ui.Phrase("吹蒲公英","Dandelion")}, {"skipRope",new Ui.Phrase("跳绳","Skip rope")},
            {"burger",new Ui.Phrase("叠汉堡","Stack a burger")}, {"violin",new Ui.Phrase("拉小提琴","Play violin")},
            {"umbrella",new Ui.Phrase("给小苗撑伞","Shelter a seedling")}, {"channels",new Ui.Phrase("电视换台","Switch channels")},
            {"steamer",new Ui.Phrase("揭蒸笼","Open a steamer")}, {"balloon",new Ui.Phrase("牵爱心气球","Heart balloon")},
            {"lantern",new Ui.Phrase("放孔明灯","Sky lantern")}, {"tumbleweed",new Ui.Phrase("风滚草路过","Tumbleweed")},
            {"ingot",new Ui.Phrase("捧金元宝","Offer a gold ingot")}, {"gift",new Ui.Phrase("拆圣诞礼物","Open a present")},
            {"fireworks",new Ui.Phrase("放跨年烟花","New Year fireworks")},
            {"springScroll",new Ui.Phrase("新年好竖幅","New Year scroll")}, {"redPacket",new Ui.Phrase("发红包","Give a red envelope")}
        };
        internal static void RegisterCompanions(Dictionary<string,Ui.Phrase> names)
        {
            foreach (var pair in CompanionNames) names.Add(pair.Key,pair.Value);
        }

    }

    partial class Pet
    {
        Session SleepingSession()
        {
            foreach (Session s in sessions) if (s.Sleeping(Now)) return s;
            return null;
        }
        Session ResultSession()
        {
            Session result = null;
            foreach (Session s in sessions)
                if (!s.Closed && s.ResultUntil > Now && (result == null || s.ResultUntil > result.ResultUntil)) result = s;
            return result;
        }
        string special;
        Session specialSession;
        double specialUntil;
        readonly Dictionary<string,double> lastSpecial = new Dictionary<string,double>();
        bool Ready(string name, double now, double delay)
        {
            double lastTime;
            return OutfitAllows(name) && (!lastSpecial.TryGetValue(name,out lastTime) || now - lastTime >= delay);
        }
        void CheckActivity(Session s,double now)
        {
            if (s.CompactPending && now - s.CompactStart >= 300) s.CancelCompact();
            if (s.Closed || quiet || !atHome || down || trip != null || peek != 0 || job != null ||
                guest != null || Pending() != null || s.CompactPending || special != null || s != Busy()) return;
            string name = s.TakeCue(now);
            if (name == null || !OutfitAllows(name) || !CanShowProp(name)) return;
            special = name; specialSession = s; specialUntil = now + 5;
            fish = null; nextFish = 0;
        }
        string CurrentSpecial(Session busy)
        {
            if (special == null) return null;
            if (busy == specialSession && busy != null && !busy.CompactPending && Now < specialUntil &&
                !quiet && !down && job == null && Pending() == null) return special;
            special = null; specialSession = null; return null;
        }
        bool CanShowProp(string name)
        {
            if (!CompanionCatalog.CompanionNames.ContainsKey(name)) return true;
            if(name=="redPacket")return FreeForGift() && GiftTarget()!=null;
            if(name=="springScroll")return ScrollRoom(false)||ScrollRoom(true);
            if (LedgeOnly(name) && (perch == IntPtr.Zero || grip > 0)) return false;
            if (GroundOnly(name) && perch != IntPtr.Zero) return false;
            Anim action=Art.Anims[name];
            if(action.Scene!=null)
            {
                Prop item; bool right;
                return ChooseStation(action,out item,out right);
            }
            Rectangle area = HomeScreen().WorkingArea;
            double x = HomePx(), y = Home().Y * F;
            int margin = name == "juggle" ? 22 : NeedsRoomOnLeft(name) ? 27 : 14;
            if (x - margin * K < area.Left || x + 28 * K >= area.Right || y - 37 * K < area.Top) return false;
            return !Blocked(name);
        }
        static bool LedgeOnly(string name)
        {
            return name == "sit" || name == "fishing" || name == "fishbowl" || name == "feedBird" || name == "cocoa" ||
                name == "kite" || name == "fireflies" || name == "dandelion";
        }
        static string ActionGroup(Anim a)
        {
            if (a.OnlyHat!=null) return Ui.T("当前服装专属","Outfit specials");
            if (LedgeOnly(a.Name)) return Ui.T("窗沿","Window ledge");
            switch (a.Name)
            {
                case "laptop": case "cmd": case "search": case "web": case "logs": case "buildWait":
                case "duck": case "indent": case "notFound": case "mergePaths": case "cloudPush":
                case "copyPages": case "fileAway": case "ping":
                    return Ui.T("代码与工具","Code and tools");
                case "read": case "write": case "helper": case "hammer": case "scrollDocs": case "checklist":
                case "idea": case "hourglass": case "reportChart": case "think": case "call": case "question":
                    return Ui.T("工作与等待","Work and waiting");
                case "send": case "mail": case "whisper": case "listen": case "phone": case "wave":
                case "wink": case "thumb": case "love": case "happy": case "giggle": case "blush": case "startle":
                    return Ui.T("互动与表情","Reactions");
                case "coffee": case "snack": case "pizza": case "boba": case "jelly": case "noodles":
                case "popcorn": case "burger":
                    return Ui.T("吃吃喝喝","Snacks and drinks");
                case "snooze": case "look": case "yawn": case "meditate": case "sand": case "recharge":
                case "stretch": case "stargaze": case "wish": case "sneeze": case "dizzy":
                    return Ui.T("休息与发呆","Rest and relax");
                default:
                    return Ui.T("玩耍与运动","Play and exercise");
            }
        }
        static bool GroundOnly(string name) { return name=="juggle" || name=="skipRope" || name=="tumbleweed"; }
        static bool NeedsRoomOnLeft(string name)
        {
            return name=="wish" || name=="tumbleweed" || name=="skipRope" || name=="meditate" ||
                name=="blush" || name=="fireflies" || name=="fireworks";
        }
        void BeginFocus(int minutes)
        {
            bool breathe = !quiet && atHome && !down && trip==null && peek==0 && !leaving &&
                Pending()==null && Want0()==null && !Burying() && CanShowProp("meditate");
            focusEnd = Now + minutes * 60; breakEnd = 0;
            if (!breathe) return;
            walking=false; napUntil=0; Cut(Now); Play("meditate",Now);
        }
        double previousPat = -99;
        string PatReaction(double now)
        {
            bool again=now-previousPat<=15;
            previousPat=now;
            if(Ready("purr",now,30))return "purr";
            return again && Ready("blush",now,30) && CanShowProp("blush") ? "blush" : "love";
        }
        List<string> IdleTreats(double now,int hour)
        {
            var treats = new List<string> { "pizza","noodles","popcorn","piano","yoyo","royal","dj","bee","picnic",
                "skipRope","burger","violin","umbrella","channels","steamer","balloon","lantern","tumbleweed" };
            bool dark=hour>=19 || hour<6;
            if (perch != IntPtr.Zero && now - movedAt >= 20)
            {
                treats.AddRange(new[]{"feedBird","cocoa","kite","dandelion"});
                if (dark) treats.Add("fireflies");
            }
            if (dark) { treats.Add("stargaze"); treats.Add("wish"); }
            treats.RemoveAll(n => !Ready(n,now,300) || !CanShowProp(n));
            return treats;
        }
        void AddBreaks(List<string> pool, double now, int month)
        {
            double idle = now - lastActive;
            // A nearby idle pet gets a chance to use an existing item before it fades.
            if(idle>=6)foreach(Prop item in Prop.All)
            {
                if(item.Motion==null || !item.Free || !SameSurface(item) || !Ready(item.Motion.Name,now,300))continue;
                Prop nearest; bool right;
                if(ChooseStation(item.Motion,out nearest,out right) && nearest==item)
                    pool.AddRange(new[]{item.Motion.Name,item.Motion.Name});
            }
            if (idle >= 20 && perch != IntPtr.Zero && now - movedAt >= 20 && Ready("fishbowl",now,300)) pool.Add("fishbowl");
            // Each festive outfit can show off its own trick year-round.
            if (idle >= 20)
                foreach(string move in new[]{"ingot","gift","fireworks","springScroll","redPacket"})
                    if(Ready(move,now,180) && CanShowProp(move))pool.Add(move);
            if (idle >= 45 && Ready("jelly",now,300)) pool.Add("jelly");
            if (idle >= 45 && Ready("pancake",now,300)) pool.Add("pancake");
            if (idle >= 60 && Ready("juggle",now,300)) pool.Add("juggle");
            if (idle >= 60 && Ready("cards",now,300)) pool.Add("cards");
            if (idle >= 60 && (month == 12 || month <= 2) && Ready("snowglobe",now,300)) pool.Add("snowglobe");
            if (idle >= 60)
            {
                // One extra slot in the random pool keeps the older moves in rotation.
                var treats = IdleTreats(now,DateTime.Now.Hour);
                if (treats.Count > 0) pool.Add(treats[rnd.Next(treats.Count)]);
            }
        }
    }
}
