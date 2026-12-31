// 桌宠本体：动画、服装、气泡，一个 Claude 会话一只。
// 会话信号的做法（hook 写小文件、桌宠轮询）来自 JasperYubo/ClawdPet（MIT）。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace FlyingClawd
{
    // ------------------------------------------------------------------ 像素画（art.txt，编译时嵌进 exe）
    class Frame
    {
        public int Ms, HeadX2, HeadY; public bool Left; public int[] Px; Rectangle? props;   // HeadX2 = 头的中线（两倍），0 = 这一帧不戴帽子
        public void Head(string t) { string[] h = t.Split(','); HeadX2 = int.Parse(h[0]); HeadY = int.Parse(h[1]); Left = h.Length > 2 && h[2] == "1"; }
        // 手里、身边的东西占的地方：收起来时在这儿冒一小团烟
        public Rectangle Props { get { if (props == null) { int x0 = 99, y0 = 99, x1 = -1, y1 = -1; for (int i = 0; i < Px.Length; i++) { int c = Px[i], x = i % Art.W, y = i / Art.W; if (c == 0 || c == unchecked((int)0xFFD97757) || c == unchecked((int)0xFFBF694D) || c == unchecked((int)0xFF000000)) continue; x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); } props = x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); } return props.Value; } }
        public int Differs(int[] o) { int n = 0; for (int i = 0; i < Px.Length; i++) if (Px[i] != o[i]) n++; return n; }
    }
    class Anim
    {
        public string Name, OnlyHat; public bool Own; public int A, B;
        public SceneSpec Scene;
        public int Vanish = -1;
        public readonly List<Frame> F = new List<Frame>();
        public static Anim ParseHeader(string[] p)
        {
            var a = new Anim { Name = p[1], Own = p[2] == "1", A = int.Parse(p[3]), B = int.Parse(p[4]) };
            if (p.Length > 5)
            {
                if (p.Length != 6 || !p[5].StartsWith("hat=", StringComparison.Ordinal) || p[5].Length == 4)
                    throw new InvalidDataException("Invalid outfit rule for " + a.Name);
                a.OnlyHat = p[5].Substring(4);
            }
            return a;
        }
        public bool Fits(string worn) { return OnlyHat == null || OnlyHat == worn; }
        Rectangle? need;
        public Rectangle Need { get { if (need == null) { Rectangle u = Rectangle.Empty; foreach (Frame f in F) if (!f.Props.IsEmpty) u = u.IsEmpty ? f.Props : Rectangle.Union(u, f.Props); need = u; } return need.Value; } }
    }
    class Hat { public string Name; public bool Own; public int Over, W, Rows; public int[] Px; }
    static class Art
    {
        public const int W = 56, H = 37, Mid = 27;
        public static readonly Dictionary<string, Anim> Anims = new Dictionary<string, Anim>();
        public static readonly List<Hat> Hats = new List<Hat>();
        public static readonly Dictionary<string, Ui.Phrase> Names = new Dictionary<string, Ui.Phrase> {
            { "wave", new Ui.Phrase("挥手", "Wave") }, { "jump", new Ui.Phrase("跳一下", "Jump") }, { "happy", new Ui.Phrase("开心跳", "Happy jump") }, { "dance", new Ui.Phrase("跳舞", "Dance") }, { "race", new Ui.Phrase("开赛车", "Go racing") }, { "laptop", new Ui.Phrase("用笔记本", "Use laptop") }, { "snooze", new Ui.Phrase("打瞌睡", "Take a nap") }, { "stretch", new Ui.Phrase("拉伸", "Stretch") },
            { "snowman", new Ui.Phrase("堆雪人", "Build a snowman") }, { "skate", new Ui.Phrase("滑冰", "Ice skate") }, { "think", new Ui.Phrase("思考", "Think") }, { "call", new Ui.Phrase("招呼你", "Call out") }, { "coffee", new Ui.Phrase("喝咖啡", "Have coffee") },
            { "look", new Ui.Phrase("东张西望", "Look around") }, { "walk", new Ui.Phrase("散步", "Take a walk") }, { "read", new Ui.Phrase("看书", "Read") }, { "music", new Ui.Phrase("听歌", "Listen to music") }, { "ball", new Ui.Phrase("拍球", "Bounce a ball") }, { "sneeze", new Ui.Phrase("打喷嚏", "Sneeze") }, { "flower", new Ui.Phrase("种花", "Grow a flower") }, { "bubbles", new Ui.Phrase("吹泡泡", "Blow bubbles") }, { "snack", new Ui.Phrase("吃饼干", "Eat a cookie") }, { "love", new Ui.Phrase("冒爱心", "Send hearts") }, { "write", new Ui.Phrase("写信", "Write a letter") }, { "web", new Ui.Phrase("看网页", "Browse the web") }, { "helper", new Ui.Phrase("喊帮手", "Call a helper") }, { "hammer", new Ui.Phrase("抡锤子", "Use a hammer") }, { "dizzy", new Ui.Phrase("晕头转向", "Get dizzy") }, { "sit", new Ui.Phrase("坐着晃腿", "Swing legs") }, { "fishing", new Ui.Phrase("钓鱼", "Go fishing") }, { "guitar", new Ui.Phrase("弹吉他", "Play guitar") }, { "phone", new Ui.Phrase("刷手机", "Check phone") }, { "sweep", new Ui.Phrase("扫地", "Sweep") }, { "sand", new Ui.Phrase("卧沙", "Burrow in sand") }, { "sparkler", new Ui.Phrase("仙女棒", "Light a sparkler") }, { "lurk", new Ui.Phrase("从边上偷看", "Peek from the edge") }, { "send", new Ui.Phrase("手机发消息", "Send a message") }, { "mail", new Ui.Phrase("收信", "Get mail") }, { "whisper", new Ui.Phrase("说悄悄话", "Whisper") }, { "listen", new Ui.Phrase("凑近听", "Listen closely") }, { "cmd", new Ui.Phrase("跑命令", "Run a command") }, { "search", new Ui.Phrase("拿放大镜找", "Use magnifier") },
            { "beanie", new Ui.Phrase("蓝色毛线帽", "Blue beanie") }, { "crown", new Ui.Phrase("皇冠", "Crown") }, { "party", new Ui.Phrase("派对帽", "Party hat") }, { "santa", new Ui.Phrase("圣诞帽", "Santa hat") }, { "chef", new Ui.Phrase("厨师帽", "Chef hat") }, { "cowboy", new Ui.Phrase("牛仔帽", "Cowboy hat") }, { "tophat", new Ui.Phrase("礼帽", "Top hat") }, { "straw", new Ui.Phrase("草帽", "Straw hat") }, { "cap", new Ui.Phrase("棒球帽", "Baseball cap") }, { "grad", new Ui.Phrase("学士帽", "Graduation cap") }, { "bow", new Ui.Phrase("蝴蝶结", "Bow") }, { "cat", new Ui.Phrase("猫耳朵", "Cat ears") }, { "halo", new Ui.Phrase("光环", "Halo") }, { "daisy", new Ui.Phrase("小花", "Daisy") },
            { "caishen",new Ui.Phrase("财神爷","God of Wealth") },
            { "reindeer",new Ui.Phrase("圣诞驯鹿","Christmas reindeer") },
            { "newyear",new Ui.Phrase("跨年礼花帽","New Year fireworks hat") } };
        static Art()
        {
            CompanionCatalog.RegisterCompanions(Names);
            int[] pal = new int[1]; Anim a = null;
            using (StreamReader r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("art.txt")))
                for (string l; (l = r.ReadLine()) != null;)
                {
                    string[] p = l.Split(' ');
                    if (p[0] == "P") { pal = new int[p.Length]; for (int i = 1; i < p.Length; i++) pal[i] = unchecked((int)0xFF000000) | int.Parse(p[i], NumberStyles.HexNumber); }
                    else if (p[0] == "A") { a = Anim.ParseHeader(p); Anims[a.Name] = a; }
                    else if (p[0] == "S") a.Scene = new SceneSpec(p);
                    else if (p[0] == "V") a.Vanish = int.Parse(p[1]);
                    else if (p[0] == "F")
                    {
                        Frame fr = new Frame { Ms = int.Parse(p[1]) }; a.F.Add(fr); if (p.Length > 3) fr.Head(p[3]); if (p[2][0] == '=') { fr.Px = a.F[int.Parse(p[2].Substring(1))].Px; continue; }
                        int[] px = new int[W * H]; int n = 0, o = 0;
                        foreach (char c in p[2]) if (c >= '0' && c <= '9') n = n * 10 + c - '0'; else { for (int k = Math.Max(1, n); k > 0; k--) px[o++] = c == '.' ? 0 : pal[c - 64]; n = 0; }
                        fr.Px = px;
                    }
                    else if (p[0] == "H")
                    {
                        string[] rows = p[4].Split('/'); Hat h = new Hat { Name = p[1], Own = p[2] == "1", Over = int.Parse(p[3]), Rows = rows.Length, W = rows[0].Length }; h.Px = new int[h.W * h.Rows];
                        for (int y = 0; y < h.Rows; y++) for (int x = 0; x < h.W; x++) h.Px[y * h.W + x] = rows[y][x] == '.' ? 0 : pal[rows[y][x] - 64];
                        Hats.Add(h);
                    }
                }
        }
        public static Hat Hat(string n) { foreach (Hat h in Hats) if (h.Name == n) return h; return null; }
    }

    // ------------------------------------------------------------------ Claude Code 信号：FlyingClawd.exe --signal thinking|done|attention|end
    static class Signal
    {
        public static string Dir { get { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".flyingclawd", Environment.GetEnvironmentVariable("CLAWD_DEBUG") == "1" ? "test" + Environment.GetEnvironmentVariable("CLAWD_TEST") : "signals"); Directory.CreateDirectory(d); return d; } }
        public static void Send(string cmd)
        {
            string json = "";
            if (Console.IsInputRedirected)
            {
                Thread t = new Thread(() => { try { using (StreamReader r = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8)) json = r.ReadToEnd(); } catch (IOException) { } }) { IsBackground = true };
                t.Start(); t.Join(800);
            }
            string cwd = Field(json, "cwd").TrimEnd('\\', '/'), name = cwd.Substring(cwd.LastIndexOfAny(new char[] { '\\', '/' }) + 1), task = Flat(Field(json, "prompt"));
            if (task.StartsWith("<")) task = "";   // 系统自动插进来的消息，不是你写的
            string f = Path.Combine(Dir, DateTime.UtcNow.Ticks.ToString("D20") + "-" + Process.GetCurrentProcess().Id);
            bool compact = cmd == "precompact" || cmd == "postcompact";
            string message = compact ? Field(json, "trigger") : cmd == "end" ? Field(json, "reason") : Field(json, "message");
            if (compact) task = "";  // 不把压缩指令、摘要或会话原文写入信号
            if (cmd == "agent-start" || cmd == "agent-stop")
            {
                task = ""; message = Field(json,"agent_id");
                if (message.Length == 0 || message.Length > 120) return;
            }
            string entry = Field(json, "entrypoint");
            if (entry.Length == 0) entry = Environment.GetEnvironmentVariable("CLAUDE_CODE_ENTRYPOINT") ?? "";
            File.WriteAllText(f + ".tmp", string.Join("\n", new string[] { cmd, Field(json, "session_id"), name, Clip(task, 40), Clip(Flat(message), 120), Field(json, "transcript_path"), cwd, entry }), Encoding.UTF8);
            File.Move(f + ".tmp", f + ".sig");
        }
        static string Flat(string s) { return Regex.Replace(s.Length > 400 ? s.Substring(0, 400) : s, "\\s+", " ").Trim(); }
        public static string Clip(string s, int n) { if (s.Length <= n) return s; if (char.IsHighSurrogate(s[n - 1])) n--; return s.Substring(0, n) + "…"; }
        static string Field(string json, string key)
        {
            Match m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\""); if (!m.Success) return "";
            return Regex.Replace(m.Groups[1].Value, "\\\\(u([0-9a-fA-F]{4})|.)", x => x.Groups[2].Success ? ((char)Convert.ToInt32(x.Groups[2].Value, 16)).ToString() : x.Groups[1].Value == "n" || x.Groups[1].Value == "r" || x.Groups[1].Value == "t" ? " " : x.Groups[1].Value);
        }
    }

    partial class Session
    {
        public string Id, Project = "", Task = ""; public double Start, Seen; public bool Working;
        public DateTime LastCall; public double EventAt;   // 最后一次真正调用 Claude 的时间（缓存从这时起算一小时）；最后有动静的时间
        public string Pend = ""; public Ui.Phrase PendText; public double PendAt; public bool PendSmall;   // 在等你：choose 选择 / 批准，ask 回复，done 去看一眼
        public void Hold(string kind, Ui.Phrase text, double now) { if (Pend == kind && PendText.Text == text.Text) return; GenericWait=false; Pend = kind; PendText = text; PendAt = now; PendSmall = false; }
        public bool GenericWait;
        public void Free() { Pend = ""; PendText = ""; PendSmall = GenericWait = false; }
        public Ui.Phrase Choice; public string LastFull = ""; string choiceId = "";   // 弹出来让你选的问题；最后一段回复的全文
        public readonly List<string[]> Out = new List<string[]>(); public readonly List<string> In = new List<string>();   // 发给别的会话的消息；收到了谁的消息
        // 回复的最后一两行是问句：就是在等你回话
        public static string Question(string t)
        {
            string[] l = t.Split('\n'); for (int i = l.Length - 1, seen = 0; i >= 0 && seen < 2; i--) { string x = Plain(l[i]); if (x.Length < 2) continue; seen++; Match m = Regex.Match(x, "[^。！？!?]*[？?][”」』）)\"']*$"); if (m.Success && m.Value.Trim().Length > 2) return Signal.Clip(m.Value.Trim(), 48); }
            return "";
        }
        static string Plain(string l) { return Regex.Replace(Regex.Replace(l, "\\[([^\\]]*)\\]\\([^)]*\\)", "$1"), "[*_`#>|]+", "").Trim(" -\t\r".ToCharArray()); }
        public long Asked;   // 你上次发消息的时间
        public long Tokens; public string Model = ""; public int CacheMin = 60, Warned;   // 上下文里有多少 token；缓存能留几分钟；已经提醒过占用多少
        public string Host = "";   // Claude Desktop 自己的会话编号，用来跳过去
        public int Pid; public bool Cli; public IntPtr Win; public double WinAt = -99;   // 终端里跑的（claude 命令行）：进程号、它在哪个终端窗口里
        public int EndedPid; public double EndedAt;
        public bool Closed; public string Cwd = ""; public double OpenedAt = -99;        // 终端窗口关了：还留着，双击在原来的文件夹里接着聊
        public string EntryPoint = "";
        public DateTime LastActivity;
        public void Identify(string entry, string cwd)
        {
            if (cwd.Length > 0)
            {
                Cwd = cwd.TrimEnd('\\', '/');
                if (Project.Length == 0) Project = Cwd.Substring(Math.Max(Cwd.LastIndexOf('\\'), Cwd.LastIndexOf('/')) + 1);
            }
            if (entry.Length == 0) return;
            EntryPoint = entry;
            Cli = entry == "cli" || entry == "cli-3p";
        }
        public double ActivityAt(double now)
        {
            if (LastActivity == DateTime.MinValue) return double.NegativeInfinity;
            return now - Math.Max(0, (DateTime.UtcNow - LastActivity).TotalSeconds);
        }
        public void Shut(double endedAt = -1)
        {
            // A missing registry file can be transient. Only SessionEnd should block
            // an old process from reattaching when the next poll still sees its file.
            if (Closed) return;
            CancelCompact();
            if (endedAt >= 0) { EndedPid = Pid; EndedAt = endedAt; }
            Closed = true; Working = false; IdleAt = 0; Free(); open.Clear(); Choice = "";
            Win = IntPtr.Zero; WinAt = -99; Pid = 0;
        }
        // 没起名字的会话：用 Claude Code 自动取的标题。标题那一行可能在很前面，所以头尾各看一段
        public string Named = ""; string auto = ""; double namedAt = -99;
        public void FindName(double now)
        {
            if (path.Length == 0 || Named.Length > 0 || now - namedAt < 30) return; namedAt = now;
            try { using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) for (int part = 0; part < 2; part++) { const int N = 1 << 20; if (part == 1) { if (fs.Length <= N) break; fs.Position = Math.Max(N, fs.Length - N); } byte[] b = new byte[N]; int n = 0, k; while (n < N && (k = fs.Read(b, n, N - n)) > 0) n += k; foreach (string l in Encoding.UTF8.GetString(b, 0, n).Split('\n')) Name1(l); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        void Name1(string l)
        {
            bool own = l.StartsWith("{\"type\":\"custom-title\""); if (!own && !l.StartsWith("{\"type\":\"ai-title\"")) return;
            try { Dictionary<string, object> j = new JavaScriptSerializer().DeserializeObject(l) as Dictionary<string, object>; string t = Str(j, own ? "customTitle" : "aiTitle").Trim(); if (t.Length == 0) return; if (own) Named = t; else { if (Named == auto) Named = t; auto = t; } } catch (ArgumentException) { } catch (InvalidOperationException) { }
        }
        public string Title = ""; public long Stamp; public double IdleAt; public bool Listed;   // Claude Code 名单里的：会话名称、状态变动时间
        public string Act = "think", Doing = "在想"; public bool Stopped;   // 此刻在做什么：动作、文字；Stopped = 你打断了它
        string path = ""; long pos; byte[] rest = new byte[0]; readonly Dictionary<string, string[]> open = new Dictionary<string, string[]>();

        // Claude Code 把会话实时记在本机的 .jsonl 文件里：只从现在往后读，看它在用什么工具
        public void Follow(string p)
        {
            if (p.Length == 0 || p == path || !p.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase)) return;
            path = p; rest = new byte[0]; open.Clear(); try { pos = File.Exists(p) ? new FileInfo(p).Length : 0; } catch (IOException) { pos = 0; }
        }
        // 半路才认出来的会话：往回看一小段，好知道它现在正在做什么
        public void CatchUp()
        {
            pos = Math.Max(0, pos - (256 << 10)); history = true;
            try { Read(); }
            finally { history = false; Stopped = false; News = false; Out.Clear(); In.Clear(); }
        }
        public bool Following { get { return path.Length > 0; } }
        public void Reset() { ResetActivity(); open.Clear(); steps.Clear(); step = -1; LastText = LastFull = ""; Choice = ""; ReportAt = -99; Set("think", "在想"); Stopped = false; }
        void Set(string act, string doing) { Act = act; Doing = doing; }
        // 没在跑工具、又好一会儿没动静：多半在写一大段，动作换着来，别一直一个样
        static readonly string[] Muse = { "laptop", "think", "write", "look", "laptop", "coffee", "write", "think", "laptop", "read" };
        public string ActAt(double now) { double q = now - EventAt - 9; return open.Count > 0 || q < 0 ? Act : Muse[(int)(q / 8) % Muse.Length]; }
        public string DoingAt(double now) { double q = now - EventAt; return open.Count > 0 || q < 14 ? Doing : q < 60 ? "埋头写着呢" : "还在埋头写，别急"; }

        // 有进展：Claude 刚说的一句话，或者计划做到第几步
        public Ui.Phrase Report; public string LastText = ""; public bool News; public double ReportAt = -99; readonly List<string> steps = new List<string>(); int step = -1;
        public string StepNo { get { return steps.Count > 1 && step >= 0 ? Math.Min(step + 1, steps.Count) + "/" + steps.Count : ""; } }
        Ui.Phrase StepReport(int number)
        {
            string progress = number + "/" + steps.Count, text = Signal.Clip(steps[step], 26);
            return new Ui.Phrase("第 " + progress + " 步：" + text, "Step " + progress + " · " + text);
        }
        static string First(string t)
        {
            foreach (string l in t.Split('\n')) { string x = Plain(l); if (x.Length < 2) continue; Match m = Regex.Match(x, "^.{4,}?[。！？!?；;]|^.{4,}?[.:：](?=\\s|$)"); return Signal.Clip(m.Success ? m.Value.TrimEnd('：', ':') : x, 44); }
            return "";
        }
        void Task1(string n, Dictionary<string, object> i)
        {
            if (n == "TaskCreate") { steps.Add(Str(i, "subject")); return; } int id; string st = Str(i, "status"); if (!int.TryParse(Str(i, "taskId"), out id) || id < 1 || id > steps.Count) return;
            if (st == "in_progress") { if (step == id - 1) return; step = id - 1; Report = StepReport(id); ObserveStep(); News = true; } else if (st == "completed" && step == id - 1) step = id;
        }
        void Plan(Dictionary<string, object> i)
        {
            object[] a = (Get(i, "items") ?? Get(i, "todos")) as object[]; int was = step;
            if (a != null) { steps.Clear(); step = -1; int done = 0; foreach (object o in a) { Dictionary<string, object> d = o as Dictionary<string, object>; if (Str(d, "status") == "in_progress" && step < 0) step = steps.Count; if (Str(d, "status") == "completed") done++; steps.Add(Str(d, "content")); } if (step < 0) step = done; was = -1; }
            else if (true.Equals(Get(i, "advance"))) step++; else if (Get(i, "start") != null) step = Convert.ToInt32(Get(i, "start")) - 1; else return;
            if (step != was && step >= 0 && step < steps.Count) { Report = StepReport(step + 1); ObserveStep(); News = true; }
        }

        public bool Read()
        {
            if (path.Length == 0 || !File.Exists(path)) return false; byte[] b;
            try
            {
                using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (f.Length < pos) pos = f.Length; if (f.Length == pos) return false;
                    if (f.Length - pos > 16 << 20) { pos = f.Length; rest = new byte[0]; return true; }   // 一下子多出太多：跳过
                    f.Position = pos; b = new byte[rest.Length + (int)(f.Length - pos)]; rest.CopyTo(b, 0); int n = rest.Length, k; while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k; pos = f.Position;
                }
            }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
            int from = 0; bool any = false;
            for (int i = 0; i < b.Length; i++) if (b[i] == 10) { any |= Line(Encoding.UTF8.GetString(b, from, i - from)); from = i + 1; }
            rest = new byte[b.Length - from]; Array.Copy(b, from, rest, 0, rest.Length); return any;
        }

        static readonly Regex Rid = new Regex("\"tool_use_id\":\"([A-Za-z0-9_-]+)\"");   // 很长的工具结果（截图、大文件）不用整行解析，知道是哪个工具用完了就行
        bool Line(string l)
        {
            if (l.StartsWith("{\"type\":\"custom-title\"") || l.StartsWith("{\"type\":\"ai-title\"")) { Name1(l); return false; }
            if (l.Contains("\"compact_boundary\"") && l.Length < (4 << 20))
            {
                try
                {
                    var record = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(l) as Dictionary<string,object>;
                    if (Str(record,"type") == "system" && Str(record,"subtype") == "compact_boundary")
                        return !true.Equals(Get(record,"isSidechain")) && Boundary(record);
                }
                catch (ArgumentException) { return false; } catch (InvalidOperationException) { return false; }
            }
            bool mine = l.Contains("\"type\":\"assistant\""), user = !mine && l.Contains("\"type\":\"user\"");
            if ((!mine && !user && (!l.Contains("\"type\"") || !Regex.IsMatch(l, "\"type\"\\s*:\\s*\"(user|assistant)\""))) || l.Contains("\"isSidechain\":true")) return false;
            if (user && l.Length > 30000)
            {
                int n = 0; foreach (Match m in Rid.Matches(l)) { n++; open.Remove(m.Groups[1].Value); if (m.Groups[1].Value == choiceId) Choice = ""; }
                if (n > 0) { if (open.Count == 0) Set("think", "看结果，想下一步"); else { string[] d = null; foreach (string[] v in open.Values) d = v; Set(d[0], d[1]); } return true; }
            }
            if (l.Length > 4 << 20) { if (user) { open.Clear(); Set("think", "在想"); } return true; }
            Dictionary<string, object> j; try { j = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(l) as Dictionary<string, object>; } catch (ArgumentException) { return false; } catch (InvalidOperationException) { return false; }
            string type = Str(j, "type"); if ((type != "assistant" && type != "user") || true.Equals(Get(j, "isSidechain"))) return false;
            DateTime at;
            if (DateTime.TryParse(Str(j, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at))
            {
                if (at < boundaryTime) return false;  // 压缩后重放的历史记录不能覆盖新用量
                if (at > LastActivity) LastActivity = at;
                if (type == "assistant" && at > LastCall) LastCall = at;
            }
            Identify(Str(j, "entrypoint"), Str(j, "cwd"));
            if (true.Equals(Get(j,"isCompactSummary"))) return false;
            Dictionary<string, object> msg = Get(j, "message") as Dictionary<string, object>; if (msg == null) return false; object[] blocks = Get(msg, "content") as object[];
            if (type == "user") { string all = Get(msg, "content") as string ?? ""; if (blocks != null) foreach (object o in blocks) all += "\n" + Str(o as Dictionary<string, object>, "text"); foreach (Match m in Regex.Matches(all, "<cross-session-message\\b[^>]*?from-name=\"([^\"]*)\"")) In.Add(m.Groups[1].Value); }
            if (blocks == null) return type == "user";
            if (type == "assistant")
            {
                Dictionary<string, object> u = Get(msg, "usage") as Dictionary<string, object>; long used = Int(u, "input_tokens") + Int(u, "cache_creation_input_tokens") + Int(u, "cache_read_input_tokens"); if (used > 0) Usage(used,Str(msg,"model"));
                Dictionary<string, object> cc = Get(u, "cache_creation") as Dictionary<string, object>; long h1 = Int(cc, "ephemeral_1h_input_tokens"), m5 = Int(cc, "ephemeral_5m_input_tokens"); if (h1 > 0) CacheMin = 60; else if (m5 > 0) CacheMin = 5;
            }
            foreach (object o in blocks)
            {
                Dictionary<string, object> c = o as Dictionary<string, object>; string t = Str(c, "type");
                if (type == "user")
                {
                    if (t == "tool_result") { string rid = Str(c, "tool_use_id"); ObserveToolError(c,rid); AgentResult(rid,j); open.Remove(rid); if (rid == choiceId) Choice = ""; }
                    else if (t == "text" && Str(c, "text").StartsWith("[Request interrupted by user")) { Stopped = true; open.Clear(); Choice = ""; }
                }
                else if (t == "thinking") { if (open.Count == 0) Set("laptop", "想好了，动手写"); }
                else if (t == "text") { if (open.Count == 0) Set("write", "写回复"); LastFull = Str(c, "text"); string x = First(LastFull); if (x.Length > 0) { Report = LastText = x; News = true; } }
                else if (t == "tool_use")
                {
                    string tn = Str(c, "name"); Dictionary<string, object> ti = Get(c, "input") as Dictionary<string, object>;
                    ObserveTool(tn,Str(c,"id"),ti);
                    if (tn == "AskUserQuestion" || tn == "ExitPlanMode")
                    {
                        choiceId = Str(c, "id"); object[] qs = Get(ti, "questions") as object[];
                        if (tn == "ExitPlanMode") Choice = new Ui.Phrase("计划写好了，要照着做吗？", "The plan is ready. Proceed?");
                        else if (qs == null || qs.Length == 0) Choice = new Ui.Phrase("有个问题要你选", "I need your input");
                        else {
                            string q = Signal.Clip(Str(qs[0] as Dictionary<string, object>, "question"), 48);
                            Choice = qs.Length == 1 ? new Ui.Phrase(q, q) : new Ui.Phrase(q + "（共 " + qs.Length + " 个问题）", q + " (" + qs.Length + " questions)");
                        }
                    }
                    if (tn == "SendMessage" || tn.EndsWith("send_message")) { string what = Str(ti, "summary"); if (what.Length == 0) what = First(Str(ti, "message") + Str(ti, "prompt")); Out.Add(new string[] { Str(ti, "to").Length > 0 ? Str(ti, "to") : Str(ti, "session_id"), Signal.Clip(what, 40) }); } if (tn == "TaskCreate" || tn == "TaskUpdate") Task1(tn, ti); if (tn == "TodoWrite" || tn.EndsWith("update_plan")) Plan(Get(c, "input") as Dictionary<string, object>); string[] d = Tool(Str(c, "name"), Get(c, "input") as Dictionary<string, object>); if (d != null) open[Str(c, "id")] = d; }
            }
            if (open.Count > 0) { string[] d = null; foreach (string[] v in open.Values) d = v; Set(d[0], d[1]); }
            else if (type == "user" && blocks.Length > 0) Set("think", "看结果，想下一步");
            return true;
        }
        static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        static long Int(Dictionary<string, object> d, string k) { object v = Get(d, k); return v == null || v is string ? 0 : Convert.ToInt64(v); }
        static string Str(Dictionary<string, object> d, string k) { return Get(d, k) as string ?? ""; }
        static string Name(string p) { p = p.TrimEnd('\\', '/'); return p.Substring(p.LastIndexOfAny(new char[] { '\\', '/' }) + 1); }
        static string With(string a, string b) { b = Regex.Replace(b, "\\s+", " ").Trim(); return b.Length == 0 ? a : a + " " + Signal.Clip(b, 18); }

        // 工具 → 动作和一句话；返回 null 的不显示
        static string[] Tool(string n, Dictionary<string, object> i)
        {
            string l = n.ToLowerInvariant(), file = Name(Str(i, "file_path") + Str(i, "notebook_path"));
            if (n == "Read") return new string[] { "read", With("看", file) };
            if (n == "Edit" || n == "Write" || n == "MultiEdit" || n == "NotebookEdit") return new string[] { "laptop", With("改", file) };
            if (n == "Bash" || n == "PowerShell" || n == "Monitor") return new string[] { "cmd", With("跑命令", Str(i, "description")) };
            if (n == "Grep" || n == "Glob") return new string[] { "search", With("找", Str(i, "pattern")) };
            if (n == "WebSearch") return new string[] { "search", With("上网搜", Str(i, "query")) };
            if (n == "WebFetch" || l.Contains("browser") || l.Contains("chrome")) return new string[] { "web", "看网页" };
            if (n == "Agent" || n == "Task" || n == "Workflow") return new string[] { "helper", With("派帮手", Str(i, "description")) };
            if (n == "Skill") return new string[] { "read", With("看技能", Str(i, "skill")) };
            if (n == "AskUserQuestion" || n == "ExitPlanMode") return new string[] { "call", "有问题想问你" };
            if (n == "SendMessage" || n.EndsWith("send_message")) return new string[] { "phone", With("传话", Str(i, "summary")) };   // 会话之间的消息由那两只自己来演，见 Deliver
            if (l.Contains("plan") || l.StartsWith("todo") || l.StartsWith("task") || n == "ToolSearch") return null;
            return new string[] { "hammer", With("用工具", n.Substring(n.LastIndexOf("__") < 0 ? 0 : n.LastIndexOf("__") + 2)) };
        }
    }

    // ------------------------------------------------------------------ 配色、像素小图标、缩略图
    static class Look
    {
        public static readonly Color Paper = Color.FromArgb(0xFA, 0xF9, 0xF5), Warm = Color.FromArgb(0xF0, 0xE6, 0xD6), Edge = Color.FromArgb(0x4D, 0x40, 0x3A), Ink = Color.FromArgb(0x30, 0x2C, 0x2A), Soft = Color.FromArgb(0x8F, 0x84, 0x7A), Orange = Color.FromArgb(0xD9, 0x77, 0x57);
        static readonly Dictionary<char, Color> C = new Dictionary<char, Color> { { 'O', Orange }, { 'K', Edge }, { 'W', Color.White }, { 'B', Color.FromArgb(0x6A, 0x9B, 0xCC) }, { 'G', Color.FromArgb(0x7A, 0x9A, 0x5B) }, { 'Y', Color.FromArgb(0xF2, 0xB8, 0x4B) }, { 'R', Color.FromArgb(0xC6, 0x41, 0x3F) }, { 'S', Color.FromArgb(0xC9, 0xC0, 0xB4) } };
        static readonly Dictionary<string, string> I = new Dictionary<string, string> {
            { "think", "..SSSSS../.SWWWWWS./SWWWWWWWS/SWOWOWOWS/SWWWWWWWS/.SWWWWWS./..SSSSS../.SS....../S........" }, { "read", "........./BBBB.BBBB/BWWWBWWWB/BWSWBWSWB/BWWWBWWWB/BWSWBWSWB/BWWWBWWWB/BBBBBBBBB/........." },
            { "laptop", "........./.KKKKKKK./.KBBBBBK./.KBWBBBK./.KBBWBBK./.KKKKKKK./KSSSSSSSK/KKKKKKKKK/........." }, { "cmd", "KKKKKKKKK/KRYGKKKKK/KKKKKKKKK/KGKKKKKKK/KKGKKKKKK/KGKWWWKKK/KKKKKKKKK/KKKKKKKKK/........." },
            { "search", "..KKKK.../.KBBBBK../KBWWBBBK./KBWBBBBK./KBBBBBBK./.KBBBBK../..KKKKO../......OO./.......OO" }, { "ball", "..OOO..../.OOOOO.../.OKOKO.B./.OOOOOBBB/OOOOO.BKB/.O.O..BBB/......B.B/........./........." },
            { "call", "...YYY.../...YYY.../...YYY.../...YYY.../...YYY.../...YYY.../........./...YYY.../...YYY..." }, { "done", "....Y..../...YYY.../YYYYYYYYY/.YYYYYYY./..YYYYY../..YYYYY../.YYY.YYY./.YY...YY./........." },
            { "fish", "........./...BBB..B/..BBBBBBB/.BKBBBBB./.BBBBBBBB/..BBBBBBB/...BBB..B/........./........." }, { "clock", "..KKKKK../.KWWWWWK./KWWWKWWWK/KWWWKWWWK/KWWWKKKWK/KWWWWWWWK/KWWWWWWWK/.KWWWWWK./..KKKKK.." },
{ "anger", ".RR...RR./.RR...RR./RRR...RRR/........./........./RRR...RRR/.RR...RR./.RR...RR./........." }, { "gauge", "KKKKKKK../KRRRRRK../KRRRRRKKK/KYYYYYKYK/KYYYYYKYK/KGGGGGKKK/KGGGGGK../KKKKKKK../........." }, { "ok", "........G/.......GG/......GG./G....GG../GG..GG.../.GGGG..../..GG...../........./........." }, { "ask", "..OOOO.../.OO..OO../.....OO../....OO.../...OO..../...OO..../........./...OO..../...OO...." }, { "talk", ".KKKKKKK./KWWWWWWWK/KWKWKWKWK/KWWWWWWWK/.KKKKKKK./..KK...../..K....../........./........." }, { "mail", "........./KKKKKKKKK/KKWWWWWKK/KWKWWWKWK/KWWKRKWWK/KWWWRWWWK/KWWWWWWWK/KKKKKKKKK/........." },
            { "report", "......OO./....OOOO./KKOOWWOO./KKOWWWOOY/KKOWWWOO./KKOWWWOOY/KKOOWWOO./.KK.OOOO./.KK...OO." }, { "write", ".......OO/......OOO/.....OOO./....OOO../...OOO.../..OOO..../.KOO...../.KK....../KKKKKKKKK" }, { "web", "KKKKKKKKK/KRYGKKKKK/KWWWWWWWK/KWBBBWSSK/KWBBBWWWK/KWWWWWSSK/KWSSSSWWK/KWWWWWWWK/KKKKKKKKK" }, { "helper", "........./.OOO.OOO./.KOK.KOK./OOOOOOOOO/.OOO.OOO./.O.O.O.O./........./........./........." }, { "hammer", ".KKKK..../.KSSKK.../.KKKKK.../....OO.../....OO.../.....OO../.....OO../......OO./......OO." }, { "dizzy", "...Y...../..YYY..../...Y...Y./......YYY/.Y.....Y./YYY....../.Y...Y.../....YYY../.....Y..." },
            { "zzz", "........./.....BBBB/.......B./......B../BBB..BBBB/..B....../.B......./BBB....../........." }, { "heart", "........./.RR...RR./RRRR.RRRR/RWRRRRRRR/RRRRRRRRR/.RRRRRRR./..RRRRR../...RRR.../....R...." } };
        public static void Icon(Graphics g, string n, int x, int y, int u)
        {
            string art; if (!I.TryGetValue(n, out art)) return; string[] rows = art.Split('/');
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++) if (rows[j][i] != '.') using (SolidBrush b = new SolidBrush(C[rows[j][i]])) g.FillRectangle(b, x + i * u, y + j * u, u, u);
        }
        public static Bitmap IconBmp(string n, int size) { int u = Math.Max(1, size / 9); Bitmap b = new Bitmap(size, size); using (Graphics g = Graphics.FromImage(b)) Icon(g, n, (size - 9 * u) / 2, (size - 9 * u) / 2, u); return b; }
        // 一帧画面裁掉空白，按整数倍放进 w×h 的小图
        public static Bitmap Thumb(int[] px, int pw, int ph, int w, int h)
        {
            int x0 = pw, x1 = -1, y0 = ph, y1 = -1; for (int i = 0; i < px.Length; i++) if ((px[i] >> 24 & 255) > 8) { int x = i % pw, y = i / pw; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            Bitmap b = new Bitmap(w, h); if (x1 < 0) return b; int cw = x1 - x0 + 1, ch = y1 - y0 + 1; double z = Math.Min(w / (double)cw, h / (double)ch); if (z >= 1) z = Math.Floor(z);
            using (Bitmap raw = new Bitmap(cw, ch)) using (Graphics g = Graphics.FromImage(b))
            {
                for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int c = px[(y + y0) * pw + x + x0]; if ((c >> 24 & 255) > 8) raw.SetPixel(x, y, Color.FromArgb(c)); }
                g.InterpolationMode = z < 1 ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; int dw = (int)(cw * z), dh = (int)(ch * z); g.DrawImage(raw, new Rectangle((w - dw) / 2, h - dh, dw, dh));
            }
            return b;
        }
        // 像素圆角框
        public static void Box(Graphics g, Brush b, Rectangle r, int q) { g.FillRectangle(b, r.X + 2 * q, r.Y, r.Width - 4 * q, r.Height); g.FillRectangle(b, r.X, r.Y + 2 * q, r.Width, r.Height - 4 * q); g.FillRectangle(b, r.X + q, r.Y + q, r.Width - 2 * q, r.Height - 2 * q); }
    }

    // 右键菜单的样子：暖白底、像素边、橙色高亮
    class Skin : ToolStripProfessionalRenderer
    {
        readonly int u; public Skin(float dpi) { u = Math.Max(1, (int)Math.Round(dpi)); }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (SolidBrush b = new SolidBrush(Look.Paper)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { using (SolidBrush b = new SolidBrush(Look.Warm)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (Pen p = new Pen(Look.Edge, u)) { p.Alignment = PenAlignment.Inset; e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - (u > 1 ? 0 : 1), e.ToolStrip.Height - (u > 1 ? 0 : 1)); } }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { if (!e.Item.Selected || !e.Item.Enabled) return; using (SolidBrush b = new SolidBrush(Look.Orange)) Look.Box(e.Graphics, b, new Rectangle(3 * u, u, e.Item.Width - 6 * u, e.Item.Height - 2 * u), u); }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = "head".Equals(e.Item.Tag) && !e.Item.Selected ? Color.FromArgb(0xC2, 0x5E, 0x3E) : e.Item.Selected ? Color.White : Look.Ink; base.OnRenderItemText(e); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = e.Item.Selected ? Color.White : Look.Soft; base.OnRenderArrow(e); }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { using (SolidBrush b = new SolidBrush(Color.FromArgb(0xD8, 0xCD, 0xBF))) for (int x = 8 * u; x < e.Item.Width - 8 * u; x += 5 * u) e.Graphics.FillRectangle(b, x, e.Item.Height / 2, 2 * u, u); }
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            ToolStripMenuItem m = e.Item as ToolStripMenuItem; if (e.Image == null) return; Rectangle b = e.ImageRectangle; b.Inflate(2 * u, 2 * u);
            if (m != null && m.Checked) using (SolidBrush y = new SolidBrush(Color.FromArgb(0xF2, 0xB8, 0x4B))) Look.Box(e.Graphics, y, b, u); e.Graphics.DrawImage(e.Image, e.ImageRectangle);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle; r.Inflate(2 * u, 2 * u);
            if (e.Item.Image != null) return;   // 有小图的在画小图时一起画底色
            Look.Icon(e.Graphics, "done", r.X + (r.Width - 9 * u) / 2, r.Y + (r.Height - 9 * u) / 2, u);
        }
    }

    // ------------------------------------------------------------------ 头上的气泡：小图标 + 会话名 + 一句话（鼠标点得穿）
    class Bubble : Form
    {
        string shown = ""; public Size Box { get; private set; } public string DebugFile;
        public Bubble() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        string look = ""; int lookW, lookTail; bool lookSmall; float lookDpi;   // 上次画的是什么：内容没变、只是挪了地方，就不用重画
        bool below;
        Rectangle lastArea;
        int Tail(int cx, Rectangle area, out int x0)
        {
            int u = Math.Max(1, (int)Math.Round(lookDpi)), m = (lookSmall ? 6 : 8) * u, gap = lookSmall ? 2 : 4;
            x0 = Math.Max(area.Left + gap, Math.Min(cx - lookW / 2, area.Right - lookW - 2 * u - gap));
            return Math.Min(Math.Max(cx - x0, m), lookW - m);
        }
        // bottom is just above the hat. If there isn't enough room there, put the
        // tail underneath the pet's feet instead. Use screen coordinates on every monitor.
        static int TopFor(int bottom, int belowTop, int height, Rectangle area, out bool flip)
        {
            int min = area.Top + 3, max = area.Bottom - height - 3;
            flip = bottom - height < min;
            return Math.Max(min, Math.Min(max, flip ? belowTop : bottom - height));
        }
        int PositionFrame(Graphics g, int height, int bottom, int belowTop, Rectangle area)
        {
            int y = TopFor(bottom, belowTop, height, area, out below);
            if (below) { g.TranslateTransform(0, height); g.ScaleTransform(1, -1); }
            return y;
        }
        void PositionText(Graphics g, int offset)
        {
            if (below) { g.ResetTransform(); g.TranslateTransform(0, offset); }
        }
        public Action Clicked, Dismissed; bool solid; public Rectangle Place { get; private set; }   // 现在在屏幕上的位置
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Clicked != null) Clicked(); else if (e.Button == MouseButtons.Right && Dismissed != null) Dismissed(); }
        // small = 缩成只有图标的小标识；hint = 最下面一行小字；click = 点得到（平时鼠标直接穿过去）
        public void Put(string text, string icon, int cx, int bottom, float dpi, Rectangle area, bool small = false, string hint = "", bool click = false, double gauge = -1, int? feet = null)
        {
            if (string.IsNullOrEmpty(text)) { if (Visible) Hide(); shown = ""; Place = Rectangle.Empty; return; }
            if (click != solid) { solid = click; int ex = Native.GetWindowLong(Handle, -20); Native.SetWindowLong(Handle, -20, click ? ex & ~0x20 : ex | 0x20); Cursor = Cursors.Hand; }
            int belowTop = feet ?? bottom + (int)Math.Ceiling(72 * dpi);
            string now = text + "|" + icon + "|" + small + "|" + hint + "|" + (int)(gauge * 100) + "|" + dpi + "|" + Ui.Chinese;
            string key = now + "|" + cx + "|" + bottom + "|" + belowTop;
            if (key == shown && area == lastArea && Visible) return;
            shown = key; lastArea = area;
            int nx;
            if (now == look && Visible && Tail(cx, area, out nx) == lookTail)
            {
                bool flip;
                int y = TopFor(bottom, belowTop, Place.Height, area, out flip);
                if (flip == below) {
                    Place = new Rectangle(nx, y, Place.Width, Place.Height);
                    Native.MoveTo(Handle, Place.X, Place.Y); return;
                }
            }
            look = now; lookSmall = small; lookDpi = dpi;
            if (small) { Badge(icon, cx, bottom, belowTop, dpi, area); return; }
            int u = Math.Max(1, (int)Math.Round(dpi)), iu = Math.Max(2, (int)Math.Round(dpi * 1.7)), nl = text.IndexOf('\n'), max = (int)(165 * dpi), padX = 8 * u, padY = 6 * u, iw = icon.Length > 0 ? 9 * iu + 6 * u : 0;
            string head = nl > 0 ? text.Substring(0, nl) : "", body = text.Substring(nl + 1);
            using (Font hf = new Font("Microsoft YaHei UI", 9.5f * dpi, GraphicsUnit.Pixel)) using (Font bf = new Font("Microsoft YaHei UI", 12f * dpi, FontStyle.Bold, GraphicsUnit.Pixel)) using (Bitmap probe = new Bitmap(1, 1)) using (Graphics pg = Graphics.FromImage(probe))
            {
                pg.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; SizeF hs = head.Length > 0 ? pg.MeasureString(head, hf, max) : SizeF.Empty, ts = pg.MeasureString(body, bf, max), ns = hint.Length > 0 ? pg.MeasureString(hint, hf, max) : SizeF.Empty; SizeF ls = gauge >= 0 ? pg.MeasureString(Ui.T("上下文 ", "Context "), hf, max) : SizeF.Empty, ps = gauge >= 0 ? pg.MeasureString(" 100%", hf, max) : SizeF.Empty; int cells = 20, cw = 3 * u, gw = cells * cw + 2 * u, gh = gauge >= 0 ? (int)Math.Ceiling(ls.Height) + u : 0;
                int th = (int)Math.Ceiling(hs.Height + ts.Height + ns.Height) + gh;
                int w = (int)Math.Ceiling(Math.Max(Math.Max(ns.Width, gauge >= 0 ? ls.Width + gw + ps.Width : 0), Math.Max(hs.Width, ts.Width))) + iw + 2 * padX, h = Math.Max(th, iw > 0 ? 9 * iu : 0) + 2 * padY, tail = 4 * u; Box = new Size(w, h); lookW = w; lookTail = Tail(cx, area, out nx);
                using (Bitmap b = new Bitmap(w + 2 * u, h + tail + u)) using (Graphics g = Graphics.FromImage(b)) using (SolidBrush edge = new SolidBrush(Look.Edge), fill = new SolidBrush(Look.Paper), warm = new SolidBrush(Look.Warm), ink = new SolidBrush(Look.Ink), org = new SolidBrush(Color.FromArgb(0xC2, 0x5E, 0x3E)), sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                {
                    int y = PositionFrame(g, b.Height, bottom, belowTop, area);
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; int x0 = nx, t = lookTail, q = 2 * u;
                    g.CompositingMode = CompositingMode.SourceCopy; Look.Box(g, sh, new Rectangle(2 * u, 2 * u, w, h), q);   // 影子
                    Look.Box(g, edge, new Rectangle(0, 0, w, h), q); Look.Box(g, warm, new Rectangle(u, u, w - 2 * u, h - 2 * u), q); Look.Box(g, fill, new Rectangle(u, u, w - 2 * u, h - 4 * u), q);
                    for (int i = 0; i < 4; i++) g.FillRectangle(edge, t - (4 - i) * u, h - u + i * u, (8 - 2 * i) * u, 2 * u); for (int i = 0; i < 3; i++) g.FillRectangle(warm, t - (3 - i) * u, h - u + i * u, (6 - 2 * i) * u, u);   // 小尾巴
                    PositionText(g, tail + u);
                    g.CompositingMode = CompositingMode.SourceOver; if (iw > 0) Look.Icon(g, icon, padX, (h - u - 9 * iu) / 2, iu); int ty = (h - u - th) / 2;
                    if (head.Length > 0) g.DrawString(head, hf, org, new RectangleF(padX + iw, ty, max + 2, hs.Height + 2)); g.DrawString(body, bf, ink, new RectangleF(padX + iw, ty + hs.Height, max + 2, ts.Height + 2));
                    if (hint.Length > 0) using (SolidBrush soft = new SolidBrush(Look.Soft)) g.DrawString(hint, hf, soft, new RectangleF(padX + iw, ty + hs.Height + ts.Height + gh, max + 2, ns.Height + 2));
                    if (gauge >= 0) using (SolidBrush soft = new SolidBrush(Look.Soft), off = new SolidBrush(Color.FromArgb(0xE4, 0xDA, 0xCB)), on = new SolidBrush(gauge < 0.6 ? Color.FromArgb(0x7A, 0x9A, 0x5B) : gauge < 0.85 ? Color.FromArgb(0xE0, 0xA0, 0x30) : Color.FromArgb(0xC6, 0x41, 0x3F)))
                    {
                        float gy = ty + hs.Height + ts.Height; int gx = padX + iw + (int)ls.Width, bh = 5 * u, by = (int)(gy + (ls.Height - bh - 2 * u) / 2); g.DrawString(Ui.T("上下文", "Context"), hf, soft, padX + iw, gy); g.FillRectangle(edge, gx, by, gw, bh + 2 * u); g.FillRectangle(off, gx + u, by + u, gw - 2 * u, bh);
                        int full = Math.Max(1, (int)Math.Round(gauge * cells)); for (int i = 0; i < full; i++) g.FillRectangle(on, gx + u + i * cw, by + u, cw - (i < full - 1 ? Math.Max(1, u / 2) : 0), bh); g.DrawString((int)(gauge * 100) + "%", hf, gauge < 0.85 ? soft : on, gx + gw + 2 * u, gy);
                    }
                    Send(b, x0, y);
                }
            }
        }
        // 小标识：一个只装得下图标的小气泡
        void Badge(string icon, int cx, int bottom, int belowTop, float dpi, Rectangle area)
        {
            int u = Math.Max(1, (int)Math.Round(dpi)), iu = Math.Max(1, (int)Math.Round(dpi * 1.4)), w = 9 * iu + 10 * u, h = 9 * iu + 9 * u, tail = 3 * u, x0;
            Box = new Size(w, h); lookW = w; int t = lookTail = Tail(cx, area, out x0);
            using (Bitmap b = new Bitmap(w + 2 * u, h + tail + u)) using (Graphics g = Graphics.FromImage(b)) using (SolidBrush edge = new SolidBrush(Look.Edge), fill = new SolidBrush(Look.Paper), warm = new SolidBrush(Look.Warm), sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                int y = PositionFrame(g, b.Height, bottom, belowTop, area);
                g.CompositingMode = CompositingMode.SourceCopy; int q = 2 * u; Look.Box(g, sh, new Rectangle(2 * u, 2 * u, w, h), q); Look.Box(g, edge, new Rectangle(0, 0, w, h), q); Look.Box(g, warm, new Rectangle(u, u, w - 2 * u, h - 2 * u), q); Look.Box(g, fill, new Rectangle(u, u, w - 2 * u, h - 3 * u), q);
                for (int i = 0; i < 3; i++) g.FillRectangle(edge, t - (3 - i) * u, h - u + i * u, (6 - 2 * i) * u, 2 * u); for (int i = 0; i < 2; i++) g.FillRectangle(warm, t - (2 - i) * u, h - u + i * u, (4 - 2 * i) * u, u);
                PositionText(g, tail + u);
                g.CompositingMode = CompositingMode.SourceOver; Look.Icon(g, icon, (w - 9 * iu) / 2, (h - 9 * iu) / 2, iu); Send(b, x0, y);
            }
        }
        void Send(Bitmap b, int x, int y)
        {
            IntPtr dc = Native.CreateCompatibleDC(IntPtr.Zero), bmp = b.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(dc, bmp);
            Native.PT dst = new Native.PT { x = x, y = y }, src = new Native.PT(), sz = new Native.PT { x = b.Width, y = b.Height }; int blend = 0x01FF0000; Place = new Rectangle(x, y, b.Width, b.Height);
            if (DebugFile != null) b.Save(DebugFile); if (!Visible) Show(); Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref blend, 2);
            Native.SelectObject(dc, old); Native.DeleteObject(bmp); Native.DeleteDC(dc);
        }
    }

    // ------------------------------------------------------------------ 它说的话（{0} = 文件名、命令说明之类）
    static partial class Talk
    {
        static readonly Random rnd = new Random();
        static readonly Dictionary<string, Ui.Phrase[]> L = new Dictionary<string, Ui.Phrase[]> {
            { "看", new[] { new Ui.Phrase("翻翻 {0}", "Reading {0}"), new Ui.Phrase("让我瞅瞅 {0}", "Let me check {0}"), new Ui.Phrase("{0} 写了啥来着", "What's in {0}?"), new Ui.Phrase("读 {0} 读得入迷", "Deep into {0}") } }, { "改", new[] { new Ui.Phrase("敲敲打打 {0}", "Editing {0}"), new Ui.Phrase("给 {0} 动个小手术", "A tiny fix for {0}"), new Ui.Phrase("{0} 交给我！", "Leave {0} to me!"), new Ui.Phrase("改 {0} 改得飞起", "Polishing {0}") } },
            { "跑命令", new[] { new Ui.Phrase("跑一下：{0}", "Running: {0}"), new Ui.Phrase("走你！{0}", "Here goes! {0}"), new Ui.Phrase("盯着它跑：{0}", "Watching: {0}"), new Ui.Phrase("保佑别报错：{0}", "Fingers crossed: {0}") } }, { "找", new[] { new Ui.Phrase("拿放大镜找 {0}", "Looking for {0}"), new Ui.Phrase("{0} 藏哪儿了？", "Where's {0}?"), new Ui.Phrase("翻箱倒柜找 {0}", "Hunting for {0}") } },
            { "上网搜", new[] { new Ui.Phrase("上网冲浪：{0}", "Searching: {0}"), new Ui.Phrase("问问网友：{0}", "Asking the web: {0}") } }, { "看网页", new[] { new Ui.Phrase("网上逛逛", "Browsing the web"), new Ui.Phrase("就看一个网页…", "Just one more page…") } }, { "派帮手", new[] { new Ui.Phrase("摇人！{0}", "Calling for help! {0}"), new Ui.Phrase("喊小伙伴帮忙：{0}", "Asking a friend: {0}") } },
            { "看技能", new[] { new Ui.Phrase("现学现卖：{0}", "Learning: {0}"), new Ui.Phrase("临时抱佛脚 {0}", "Studying {0}") } }, { "用工具", new[] { new Ui.Phrase("掏出 {0}", "Grabbing {0}"), new Ui.Phrase("试试 {0}", "Trying {0}") } }, { "有问题想问你", new[] { new Ui.Phrase("有个事儿问你！", "Quick question!"), new Ui.Phrase("这个你来定~", "Your call!") } },
            { "在想", new[] { new Ui.Phrase("让我想想…", "Let me think…"), new Ui.Phrase("脑袋转转转", "Gears turning…"), new Ui.Phrase("嗯……有点意思", "Hmm, interesting"), new Ui.Phrase("掐指一算", "Doing the math"), new Ui.Phrase("容我三思", "One more thought") } }, { "想好了，动手写", new[] { new Ui.Phrase("有了！", "Got it!"), new Ui.Phrase("灵感来了，开写", "Time to write!"), new Ui.Phrase("噼里啪啦写起来", "Tap tap tap…") } },
            { "写回复", new[] { new Ui.Phrase("给你写回信", "Writing back"), new Ui.Phrase("组织一下语言…", "Finding the words…") } }, { "看结果，想下一步", new[] { new Ui.Phrase("瞧瞧结果…", "Checking the results…"), new Ui.Phrase("嗯，下一步…", "What's next?"), new Ui.Phrase("哦~原来如此", "Oh, I see!"), new Ui.Phrase("有进展！", "Making progress!") } },
            { "埋头写着呢", new[] { new Ui.Phrase("埋头苦写中", "Writing away"), new Ui.Phrase("键盘要冒烟了", "My keys are smoking!"), new Ui.Phrase("写得停不下来", "On a roll!") } }, { "还在埋头写，别急", new[] { new Ui.Phrase("大工程，别催嘛", "Big job, tiny claws"), new Ui.Phrase("还在敲，哒哒哒", "Still typing away"), new Ui.Phrase("还在写，你先喝口水？", "Still writing. Water break?") } },
            { "done", new[] { new Ui.Phrase("搞定！", "Done!"), new Ui.Phrase("收工，求夸~", "All done. How'd I do?"), new Ui.Phrase("交作业啦！", "Ready for review!"), new Ui.Phrase("回信到啦！", "Reply's in!"), new Ui.Phrase("写到这里啦", "That's my reply") } }, { "传话", new[] { new Ui.Phrase("递个话：{0}", "Passing a note: {0}"), new Ui.Phrase("喊一声：{0}", "Calling out: {0}") } }, { "wait1", new[] { new Ui.Phrase("不急，我等你~", "Take your time!"), new Ui.Phrase("还在吗？", "Still there?"), new Ui.Phrase("看看我嘛", "Psst, over here!"), new Ui.Phrase("到你啦~", "Your turn!") } }, { "wait2", new[] { new Ui.Phrase("先摸会儿鱼，等你回来", "I'll wait right here"), new Ui.Phrase("你去哪儿啦", "Where did you go?"), new Ui.Phrase("我先玩会儿，好了叫我", "Call me when you're ready"), new Ui.Phrase("我把位置给你留着", "I'm saving your spot") } }, { "wait3", new[] { new Ui.Phrase("等到睡着了…", "Getting sleepy…"), new Ui.Phrase("我是不是被忘了", "Did you forget me?"), new Ui.Phrase("要不…明天再说？", "Tomorrow, maybe?") } }, { "atlast", new[] { new Ui.Phrase("你可算来啦！", "There you are!"), new Ui.Phrase("等你好久了！", "I've been waiting!"), new Ui.Phrase("我没睡！真的！", "I wasn't asleep!") } },
            { "wait:flower", new[] { new Ui.Phrase("等得花都开了", "Even the flowers bloomed"), new Ui.Phrase("种盆花等你", "Growing a flower for you") } }, { "wait:snack", new[] { new Ui.Phrase("等饿了，先吃点", "Time for a snack"), new Ui.Phrase("给你留了一口", "Saved you a bite") } }, { "wait:phone", new[] { new Ui.Phrase("边刷手机边等你", "Scrolling while I wait"), new Ui.Phrase("再刷一条，就一条", "One more post…") } }, { "wait:snooze", new[] { new Ui.Phrase("眯一会儿，好了叫我", "Wake me when you're back"), new Ui.Phrase("zzz…回来叫我", "Zzz… come get me") } }, { "wait:coffee", new[] { new Ui.Phrase("续杯，继续等", "Another cup while I wait"), new Ui.Phrase("等你的第三杯了", "That's my third coffee") } }, { "wait:guitar", new[] { new Ui.Phrase("弹一首催催你", "A little waiting song"), new Ui.Phrase("~♪ 等你等到我心痛", "♪ Still waiting for you") } }, { "wait:look", new[] { new Ui.Phrase("人呢？", "Anyone there?"), new Ui.Phrase("是不是来了？…不是", "Was that you? Oh…") } }, { "wait:fishing", new[] { new Ui.Phrase("愿者上钩", "Here, fishy…"), new Ui.Phrase("钓个你回来", "Fishing for a reply") } }, { "wait:sit", new[] { new Ui.Phrase("坐着等", "I'll sit here"), new Ui.Phrase("腿都等麻了", "My legs fell asleep") } }, { "wait:stretch", new[] { new Ui.Phrase("站累了，活动一下", "Stretch break!") } }, { "wait:race", new[] { new Ui.Phrase("我去路口看看你来没来", "I'll check the window") } }, { "wait:sweep", new[] { new Ui.Phrase("先把地扫了", "Let me tidy up") } },
            { "got", new[] { new Ui.Phrase("收到！", "Got it!"), new Ui.Phrase("嗯嗯，明白", "Understood!"), new Ui.Phrase("好嘞~", "Sure thing!"), new Ui.Phrase("懂了懂了", "I see!") } }, { "nudge", new[] { new Ui.Phrase("做完啦，来看看~", "Done! Take a peek"), new Ui.Phrase("等你来验收！", "Ready for review!"), new Ui.Phrase("作业写好了，快来批改", "My homework is ready!"), new Ui.Phrase("双击我，带你去看", "Double-click to see"), new Ui.Phrase("这边好了哦~", "All set here!"), new Ui.Phrase("快来夸我！", "How did I do?") } }, { "seen", new[] { new Ui.Phrase("你来啦~", "Welcome back!"), new Ui.Phrase("请过目！", "Have a look!"), new Ui.Phrase("怎么样怎么样？", "What do you think?") } }, { "lost", new[] { new Ui.Phrase("只能带你到 Claude 门口了，会话得你自己点一下", "Choose the session in Claude") } }, { "sand", new[] { new Ui.Phrase("让我钻会儿沙子", "Time for a sand bath"), new Ui.Phrase("再不来我就沉下去了", "I'm sinking…"), new Ui.Phrase("沙子里暖和~", "Cozy down here") } }, { "resume", new[] { new Ui.Phrase("接着聊~", "Let's keep going!"), new Ui.Phrase("我们继续！", "Back to it!"), new Ui.Phrase("上回说到…", "Where were we?") } }, { "noterm", new[] { new Ui.Phrase("没找到它的终端窗口", "Terminal not found") } }, { "stop", new[] { new Ui.Phrase("好嘞，不动了", "Okay, I'll stop"), new Ui.Phrase("收到，先停下", "Paused!") } }, { "caught", new[] { new Ui.Phrase("咳，继续继续", "Back to work!"), new Ui.Phrase("没摸鱼，真的！", "I was working, honest!"), new Ui.Phrase("刚才是战术休息", "A strategic break") } },
            { "fish:ball", new[] { new Ui.Phrase("摸会儿鱼，就一会儿", "Just a tiny break"), new Ui.Phrase("劳逸结合嘛", "Work hard, play hard") } }, { "fish:snack", new[] { new Ui.Phrase("饿了，吃一口再干", "One bite, then back to it"), new Ui.Phrase("工作餐！", "Working lunch!") } }, { "fish:music", new[] { new Ui.Phrase("边听歌边干活", "Coding to the beat"), new Ui.Phrase("单曲循环中~", "On repeat!") } }, { "fish:bubbles", new[] { new Ui.Phrase("老板没在看吧？", "Nobody's watching, right?"), new Ui.Phrase("偷偷吹个泡泡", "One little bubble") } },
            { "fish:dance", new[] { new Ui.Phrase("坐久了，扭一扭", "Time to wiggle"), new Ui.Phrase("BUG 解决前先跳一段", "Dancing this bug away") } }, { "fish:sneeze", new[] { new Ui.Phrase("阿嚏！谁在念叨我", "Achoo! Who said my name?"), new Ui.Phrase("阿嚏！", "Achoo!") } }, { "fish:flower", new[] { new Ui.Phrase("等一下，花渴了", "My flower is thirsty"), new Ui.Phrase("先给花浇个水", "Watering time") } }, { "fish:coffee", new[] { new Ui.Phrase("续杯咖啡", "Coffee refill!"), new Ui.Phrase("没有咖啡写不动", "No coffee, no code") } },
            { "fish:look", new[] { new Ui.Phrase("风头有点紧…", "Better lie low…"), new Ui.Phrase("有人在看我吗", "Is someone watching?") } }, { "fish:stretch", new[] { new Ui.Phrase("哎哟我的腰", "My poor back"), new Ui.Phrase("起来活动活动", "Stretch time") } }, { "fish:phone", new[] { new Ui.Phrase("刷两条就放下", "Just two more posts"), new Ui.Phrase("哈哈哈哈哈", "Hahaha!"), new Ui.Phrase("就看五分钟…", "Five minutes, promise!") } }, { "fish:guitar", new[] { new Ui.Phrase("灵感需要音乐", "Music helps me think"), new Ui.Phrase("来一段 solo", "Solo time!") } }, { "fish:sweep", new[] { new Ui.Phrase("先打扫一下再写", "Cleaning before coding"), new Ui.Phrase("桌面有点乱", "Messy desk!") } },
            { "free:phone", new[] { new Ui.Phrase("哈哈哈哈哈", "Hahaha!"), new Ui.Phrase("这个好笑", "That's funny!") } }, { "free:guitar", new[] { new Ui.Phrase("点歌吗？", "Any requests?"), "~♪" } }, { "free:sweep", new[] { new Ui.Phrase("扫扫更健康", "A clean sweep!") } }, { "free:fishing", new[] { new Ui.Phrase("嘘，别吓跑鱼", "Shh, don't scare the fish"), new Ui.Phrase("今晚加餐", "Dinner's on me") } }, { "free:sit", new[] { new Ui.Phrase("这儿风景不错", "Nice view up here"), new Ui.Phrase("晃啊晃~", "Swing, swing…") } }, { "free:sparkler", new[] { new Ui.Phrase("新年快乐！", "Happy New Year!") } }, { "free:lurk", new[] { new Ui.Phrase("偷偷看你一眼", "Just peeking") } }, { "poke1", new[] { new Ui.Phrase("嗯？", "Hmm?"), new Ui.Phrase("嘿嘿", "Hehe!"), new Ui.Phrase("戳我干嘛~", "Why the poke?"), new Ui.Phrase("在呢在呢", "Right here!"), "hi~", new Ui.Phrase("要抱抱吗", "Hug?") } }, { "poke2", new[] { new Ui.Phrase("还戳！", "Again?"), new Ui.Phrase("痒痒痒", "That tickles!"), new Ui.Phrase("我的壳都笑抖了", "My shell's shaking!"), new Ui.Phrase("哎哟", "Ow!") } }, { "poke3", new[] { new Ui.Phrase("别戳啦！", "No more pokes!"), new Ui.Phrase("哼！", "Hmph!"), new Ui.Phrase("我要生气了哦", "I'm getting crabby!") } }, { "poke6", new[] { new Ui.Phrase("戳晕了…", "So dizzy…"), new Ui.Phrase("天旋地转…", "Everything's spinning!") } },
            { "pokeBusy", new[] { new Ui.Phrase("忙着呢，等会儿陪你", "Busy now. Play later?"), new Ui.Phrase("嘘，正写到关键处", "Shh, tricky bit"), new Ui.Phrase("两只钳子都占着呢", "Both claws are busy!"), new Ui.Phrase("别催别催", "Patience, please") } }, { "pokeWake", new[] { new Ui.Phrase("嗯？！天亮了？", "Morning already?!"), new Ui.Phrase("没睡，我在思考", "I was thinking!"), new Ui.Phrase("再睡五分钟…", "Five more minutes…") } }, { "pokeTrip", new[] { new Ui.Phrase("让一让——！", "Coming through!"), new Ui.Phrase("嘀嘀！", "Beep beep!"), new Ui.Phrase("刹不住啦！", "Can't brake!") } }, { "pokePeek", new[] { new Ui.Phrase("被发现了！", "You found me!"), new Ui.Phrase("你没看见我…", "You saw nothing…") } }, { "pokeOk", new[] { new Ui.Phrase("来啦~", "Coming!"), new Ui.Phrase("带你过去", "This way!") } }, { "pat", new[] { new Ui.Phrase("嘿嘿，舒服~", "That feels nice"), new Ui.Phrase("再摸摸", "More pets, please"), new Ui.Phrase("呼噜呼噜", "Purr…") } },
            { "dizzy", new[] { new Ui.Phrase("晕……", "Dizzy…"), new Ui.Phrase("好多星星", "So many stars!"), new Ui.Phrase("别晃了别晃了", "Stop shaking!") } }, { "grab", new[] { new Ui.Phrase("哇！抓稳了！", "Whoa! Hold tight!"), new Ui.Phrase("慢点慢点！", "Slow down!"), new Ui.Phrase("怎么开起来了！", "We're moving?!"), new Ui.Phrase("别晃啦~", "Easy there!") } }, { "phew", new[] { new Ui.Phrase("呼……好险", "Whew, close one"), new Ui.Phrase("下次先说一声嘛", "A little warning next time!"), new Ui.Phrase("差点就掉下去了", "Almost fell off!") } }, { "fell", new[] { new Ui.Phrase("哎哟，屁股…", "Ouch, my shell…"), new Ui.Phrase("手滑了…", "Lost my grip…"), new Ui.Phrase("谁开的车！", "Who's driving?!"), new Ui.Phrase("我没事~", "I'm okay!") } }, { "gone", new[] { new Ui.Phrase("咦，脚下呢？", "Where's the ledge?"), new Ui.Phrase("我的地板呢！", "Where'd the floor go?!") } },
            { "fish:boba", new[] { new Ui.Phrase("吸一口就回来", "Just one sip!") } },
            { "fish:recharge", new[] { new Ui.Phrase("给自己充格电", "Just topping up!") } },
            { "fish:giggle", new[] { new Ui.Phrase("就笑一下，马上继续", "Just one giggle…") } },
            { "fish:race", new[] { new Ui.Phrase("溜出去兜一圈", "Going for a spin"), new Ui.Phrase("五分钟就回来！", "Back in five!") } },
            { "free:snack", new[] { new Ui.Phrase("真香", "Yum!"), new Ui.Phrase("饼干自由", "All the cookies!") } }, { "free:flower", new[] { new Ui.Phrase("快快长大~", "Grow, little one"), new Ui.Phrase("今天也开花了", "Another bloom!") } }, { "free:music", new[] { new Ui.Phrase("啦啦啦~", "La la la…") } }, { "free:ball", new[] { new Ui.Phrase("看我的！", "Watch this!"), new Ui.Phrase("新纪录！", "New record!") } }, { "free:bubbles", new[] { new Ui.Phrase("呼——", "Whoosh!") } },
            { "free:race", new[] { new Ui.Phrase("呜——！", "Vroom!"), new Ui.Phrase("弯道超车！", "Taking the inside line!") } }, { "free:read", new[] { new Ui.Phrase("这本好看", "Good book!"), new Ui.Phrase("知识就是力量", "Knowledge is power") } }, { "free:coffee", new[] { new Ui.Phrase("下午茶时间", "Coffee break!") } }, { "free:sneeze", new[] { new Ui.Phrase("阿嚏！", "Achoo!") } }, { "free:dance", new[] { new Ui.Phrase("没活儿，蹦迪！", "Dance time!") } }, { "free:stretch", new[] { new Ui.Phrase("舒——服——", "Ahhh, that's better") } }, { "free:snowman", new[] { new Ui.Phrase("给你堆个雪人", "A snowman for you") } }, { "free:skate", new[] { new Ui.Phrase("看我转圈！", "Watch me spin!") } } };
        public static string Say(string key, string info)
        {
            if (info.Length==0) key=PlainKey(key);
            Ui.Phrase[] a; if (!L.TryGetValue(key, out a)) return (key + " " + info).Trim();
            string t = NextLine(key,a).Text; return info.Length > 0 ? t.Replace("{0}", info) : t.Replace("：{0}", "").Replace(": {0}", "").Replace("{0}", "").Replace("  ", " ").Trim();
        }
        public static string Doing(string d) { int i = d.IndexOf(' '); return i > 0 && L.ContainsKey(d.Substring(0, i)) ? Say(d.Substring(0, i), d.Substring(i + 1)) : Say(d, ""); }
    }

    // ------------------------------------------------------------------ 桌面上的窗口（从上到下），用来站在标题栏上
    class Win
    {
        public IntPtr H; public Rectangle R; public bool Stand;
        static List<Win> list = new List<Win>(); static double at = -1; static readonly int me = Process.GetCurrentProcess().Id;
        public static List<Win> Seen(double now, double old = 0.15)
        {
            if (now - at < old) return list; at = now; List<Win> l = new List<Win>();
            Native.EnumWindows((h, p) =>
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true; int pid, cloak, ex = Native.GetWindowLong(h, -20); Native.GetWindowThreadProcessId(h, out pid);
                if (pid == me || (ex & 0xA0) != 0 || (Native.DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0)) return true;   // 自己、工具窗口、点得穿的浮层、别的虚拟桌面
                StringBuilder c = new StringBuilder(64); Native.GetClassName(h, c, 64); string n = c.ToString(); if (n == "Progman" || n == "WorkerW" || n.StartsWith("Shell_")) return true;
                Native.RECT r; if (Native.DwmGetWindowAttribute(h, 9, out r, 16) != 0 && !Native.GetWindowRect(h, out r)) return true;
                Rectangle b = Rectangle.FromLTRB(r.l, r.t, r.r, r.b); if (b.Width < 40 || b.Height < 40) return true;
                l.Add(new Win { H = h, R = b, Stand = Native.GetWindowTextLength(h) > 0 }); return true;
            }, IntPtr.Zero);
            return list = l;
        }
        // 这个窗口的顶边在 x 这里站得住吗：没被别的窗口挡住，头顶也有地方
        public static bool Ok(List<Win> l, int i, double x, int k)
        {
            Win w = l[i]; if (!w.Stand || x < w.R.Left + 10 * k || x > w.R.Right - 10 * k) return false; Point p = new Point((int)x, w.R.Top + 3);
            Rectangle s = Screen.FromPoint(p).WorkingArea; if (!s.Contains(p) || w.R.Top - s.Top < 24 * k) return false;
            for (int j = 0; j < i; j++) if (l[j].R.Contains(p)) return false; return true;
        }
        // 只问这一个窗口此刻在哪；看不见了（关了、最小化、去了别的桌面）就是 false
        public static bool Where(IntPtr h, out Rectangle r)
        {
            r = Rectangle.Empty; int cloak; Native.RECT q; if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || (Native.DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0)) return false;
            if (Native.DwmGetWindowAttribute(h, 9, out q, 16) != 0 && !Native.GetWindowRect(h, out q)) return false; r = Rectangle.FromLTRB(q.l, q.t, q.r, q.b); return r.Width >= 40 && r.Height >= 40;
        }
        public static int Find(List<Win> l, IntPtr h) { for (int i = 0; i < l.Count; i++) if (l[i].H == h) return i; return -1; }
    }

    // ------------------------------------------------------------------ 留在原地的东西：种好的花、堆好的雪人，待一会儿再慢慢消失
    partial class Prop : Form
    {
        public static readonly List<Prop> All = new List<Prop>();   // 现在屏幕上留着的雪人、花
        // 占着哪一段（像素）；同一层上有没有挡着
        public bool Hits(double a, double b, double ground) { return !IsDisposed && Math.Abs(y + pic.Height - ground) < 12 && a < x + itemRight * pixelSize && b > x + itemLeft * pixelSize; }
        public void Fade()
        {
            if(Visitor!=null)return;
            born = Math.Min(born, clock() - Life + (Motion==null ? .45 : Canvas.PoofSeconds));
        }
        const double Life = 80; readonly Bitmap pic; double born; readonly IntPtr on; readonly double off; readonly Func<double> clock; readonly Func<bool> hidden; int x, y; double movedAt = -9; string shown = ""; readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        public Prop(int[] px, int body, int belly, double cx, double bottom, int k, IntPtr on, double left, Func<double> clock, Func<bool> hidden, Anim motion = null, string screen = null)
        {
            Motion=motion; SurfaceScreen=screen; pixelSize=k;
            itemLeft=motion==null?36:motion.Scene.Left; itemRight=motion==null?Art.W:motion.Scene.Right;
            All.Add(this); FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; this.on = on; this.clock = clock; this.hidden = hidden; born = clock();
            pic = new Bitmap(Art.W * k, Art.H * k); using (Graphics g = Graphics.FromImage(pic)) for (int j = motion==null?0:motion.Scene.Top; j < Art.H; j++) for (int i = itemLeft; i < itemRight; i++) { int c = px[j * Art.W + i]; if (c != 0 && c != body && c != belly) using (SolidBrush b = new SolidBrush(Color.FromArgb(c))) g.FillRectangle(b, i * k, j * k, k, k); }
            x = (int)Math.Round(cx) - Art.Mid * k; y = (int)Math.Round(bottom) - Art.H * k; off = x - left; timer.Interval = 60; timer.Tick += (s, e) => Tick(); timer.Start();
        }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        void Tick()
        {
            double age = clock() - born;
            if (age >= Life && Visitor == null) { Close(); return; }
            if (inUse || hidden()) { if (Visible) Hide(); shown = ""; return; }
            if (Visitor != null) age = 0;
            if (on != IntPtr.Zero) { Rectangle r; if (!Win.Where(on, out r) || (Motion!=null && (off+itemLeft*pixelSize<0 || off+itemRight*pixelSize>r.Width))) { Close(); return; } int nx = r.Left + (int)off, ny = r.Top - pic.Height; if (nx != x || ny != y) movedAt = clock(); int beat = clock() - movedAt < 1 ? 15 : 60; if (timer.Interval != beat) timer.Interval = beat; x = nx; y = ny; }   // 种在窗口上的：跟着窗口走，窗口没了就没了
            int a = Motion==null ? (int)(255 * Math.Min(1, (Life - age) / 1.5)) : 255;
            int smoke=Motion!=null && age>=Life-Canvas.PoofSeconds ? (int)(20*(age-Life+Canvas.PoofSeconds)/Canvas.PoofSeconds) : -1;
            string key=x+","+y+","+a+","+smoke;
            if(key==shown)return;
            shown=key;
            if(smoke>=0) { timer.Interval=16; DrawCleanup(smoke/20.0); }
            if(!Visible)Show();
            IntPtr dc = Native.CreateCompatibleDC(IntPtr.Zero), bmp = pic.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(dc, bmp); Native.PT dst = new Native.PT { x = x, y = y }, src = new Native.PT(), sz = new Native.PT { x = pic.Width, y = pic.Height }; int blend = 0x01000000 | a << 16;
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref blend, 2); Native.SelectObject(dc, old); Native.DeleteObject(bmp); Native.DeleteDC(dc);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && All.Remove(this)) { Visitor=null; timer.Dispose(); if(pic!=null)pic.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // ------------------------------------------------------------------ 飞在半空的信：从手机里发射出来，落到对方头上
    class Mail : Form
    {
        const int N = 46; static readonly string[] Env = { "GGGGGGGGGGGG", "GGWWWWWWWWGG", "GWGWWWWWWGWG", "GWWGWRRWGWWG", "GWWWGRRGWWWG", "GWWWWWWWWWWG", "GWWWWWWWWWWG", "GGGGGGGGGGGG" };
        readonly int k; readonly PointF from; readonly Func<PointF> to; readonly bool away; readonly Func<double> clock; readonly Action done; readonly double born, dur; double lastTrail; readonly List<PointF> trail = new List<PointF>(); readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        public Mail(int k, PointF from, Func<PointF> to, bool away, Func<double> clock, Action done)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; this.k = k; this.from = from; this.to = to; this.away = away; this.clock = clock; this.done = done; born = clock();
            PointF e = to(); double d = Math.Sqrt((e.X - from.X) * (e.X - from.X) + (e.Y - from.Y) * (e.Y - from.Y)); dur = away ? 1.3 : Math.Min(2.2, Math.Max(0.9, d / 1500)); timer.Interval = 15; timer.Tick += (s, a) => Tick(); timer.Start();
        }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        void Tick()
        {
            double now = clock(), t = (now - born) / dur; if (t >= 1) { timer.Stop(); done(); Close(); return; } PointF b = to(); double e = away ? t * t : t * t * (3 - 2 * t), far = Math.Abs(b.X - from.X) + Math.Abs(b.Y - from.Y), arc = away ? 0 : Math.Min(150 * k, 50 * k + far * 0.16);
            double x = from.X + (b.X - from.X) * e, y = from.Y + (b.Y - from.Y) * e - arc * 4 * e * (1 - e); if (now - lastTrail > 0.03) { lastTrail = now; trail.Insert(0, new PointF((float)x, (float)y)); if (trail.Count > 9) trail.RemoveAt(9); }
            int ox = (int)Math.Round(x) - N * k / 2, oy = (int)Math.Round(y) - N * k / 2; bool flap = (int)((now - born) * 11) % 2 == 0;
            using (Bitmap m = new Bitmap(N * k, N * k)) using (Graphics g = Graphics.FromImage(m)) using (SolidBrush w = new SolidBrush(Color.FromArgb(0xFA, 0xF9, 0xF5)), grey = new SolidBrush(Color.FromArgb(0x8B, 0x8B, 0x8B)), red = new SolidBrush(Color.FromArgb(0xC6, 0x41, 0x3F)), gold = new SolidBrush(Color.FromArgb(0xF2, 0xB8, 0x4B)), wing = new SolidBrush(Color.FromArgb(0x9E, 0xC5, 0xF4)))
            {
                for (int i = 2; i < trail.Count; i++) { int c = i < 5 ? 2 : 1, tx = (int)(trail[i].X - ox) / k * k, ty = (int)(trail[i].Y - oy) / k * k; g.FillRectangle(i % 2 == 0 ? gold : w, tx, ty, c * k, c * k); }
                int x0 = (N - 12) / 2, y0 = (N - 8) / 2, wy = flap ? -2 : 3; foreach (int side in new int[] { -1, 1 }) { int wx = side < 0 ? x0 - 4 : x0 + 12; g.FillRectangle(wing, wx * k, (y0 + wy) * k, 4 * k, 2 * k); g.FillRectangle(wing, (side < 0 ? wx - 1 : wx + 2) * k, (y0 + wy + (flap ? -1 : 1)) * k, 3 * k, k); }
                for (int j = 0; j < Env.Length; j++) for (int i = 0; i < 12; i++) g.FillRectangle(Env[j][i] == 'G' ? grey : Env[j][i] == 'R' ? red : w, (x0 + i) * k, (y0 + j) * k, k, k);
                IntPtr dc = Native.CreateCompatibleDC(IntPtr.Zero), bmp = m.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(dc, bmp); Native.PT dst = new Native.PT { x = ox, y = oy }, src = new Native.PT(), sz = new Native.PT { x = m.Width, y = m.Height }; int blend = 0x01FF0000;
                Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref blend, 2); Native.SelectObject(dc, old); Native.DeleteObject(bmp); Native.DeleteDC(dc);
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); base.OnFormClosed(e); }
    }

    // ------------------------------------------------------------------ 一只 Clawd
    partial class Pet : Form
    {
        const int MAX = 8; const double GONE = 60 * 60;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "FlyingClawd";
        static readonly List<Pet> All = new List<Pet>(); static readonly Stopwatch clock = Stopwatch.StartNew(); static readonly Random rnd = new Random();
        static readonly bool debug = Environment.GetEnvironmentVariable("CLAWD_DEBUG") == "1";
        static readonly double idleGone = debug && Environment.GetEnvironmentVariable("CLAWD_IDLE") != null ? double.Parse(Environment.GetEnvironmentVariable("CLAWD_IDLE"), CultureInfo.InvariantCulture) : GONE;
        static int K = 3; static float dpi = 1; static double mainFrac = 0.9; static string mainScreen = ""; static readonly string[] hats = new string[MAX];   // 菜单里选的：没有 = 随机，none = 不戴
        internal static double Now { get { return clock.Elapsed.TotalSeconds; } }

        double homeFrac; string homeScreen = "";   // 自己待着的位置：哪块屏幕、横着在哪；拖到哪儿就待在哪儿
        readonly int slot; bool Main { get { return slot == 0; } }
        readonly Flight fly = new Flight(); readonly Canvas art = new Canvas(); readonly Bubble bubble = new Bubble();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly List<Session> sessions = new List<Session>();
        string workAct = "think"; double workSince = -9;
        double anchor, walkTo, napUntil; bool walking, walkLeft; IntPtr walkRel;   // 散步：只在你放它的地方附近走
        bool hiddenFull, atHome, leaving, force = true; double last, nextFull, nextPoll, nextIdle, lastActive, sayUntil, hoverUntil; string say = "";
        bool down, dragging; Point downAt; V grab; readonly List<double[]> trail = new List<double[]>();
        IntPtr dc, dib, old, bits; int dibK; int[] row;
        Anim cur; int idx; double frameEnd; readonly Queue<string> todo = new Queue<string>();

        static double F { get { return K / Flight.Cell; } }
        static string Cfg { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "settings.ini"); } }
        static readonly Dictionary<string, Screen> screens = new Dictionary<string, Screen>(); static double screensAt = -9;
        static Screen Find(string n) { if (Now - screensAt > 0.5) { screensAt = Now; screens.Clear(); } Screen f; if (screens.TryGetValue(n, out f)) return f; foreach (Screen s in Screen.AllScreens) if (s.DeviceName == n) return screens[n] = s; return screens[n] = Screen.PrimaryScreen; }
        Screen HomeScreen() { return Find(homeScreen); }
        double HomePx() { if (perch != IntPtr.Zero) return perchR.Left + perchOff; Rectangle w = HomeScreen().WorkingArea; if (peek > 0) return w.Left + w.Width * homeFrac; return Math.Min(Math.Max(w.Left + w.Width * homeFrac, w.Left + 14 * K), w.Right - 14 * K); }
        void Stay(Screen s, double x) { homeScreen = s.DeviceName; homeFrac = Math.Min(1, Math.Max(0, (x - s.WorkingArea.Left) / s.WorkingArea.Width)); anchor = x; if (Main) { mainScreen = homeScreen; mainFrac = homeFrac; } }

        // 新来的站哪儿：在第一只左边一字排开，左边放不下就放右边
        static double Gap { get { return Math.Max(60 * K, 200 * dpi); } }
        static double SpotX(int slot)
        {
            Rectangle w = Find(mainScreen).WorkingArea; double m = 14 * K, x0 = Math.Min(Math.Max(w.Left + w.Width * mainFrac, w.Left + m), w.Right - m), gap = Gap;
            int left = (int)((x0 - w.Left - gap / 2) / gap), right = (int)((w.Right - gap / 2 - x0) / gap); left = Math.Max(0, left); right = Math.Max(0, right);
            if (slot <= left) return x0 - slot * gap;
            if (slot <= left + right) return x0 + (slot - left) * gap;
            return w.Left + gap / 2 + (slot * 0.37 % 1) * (w.Width - gap);
        }
        V Home() { if (leaving) { Rectangle v = SystemInformation.VirtualScreen; return new V(fly.At.X, v.Top / F - 90); } return new V(HomePx() / F, (perch != IntPtr.Zero ? perchR.Top : HomeScreen().WorkingArea.Bottom) / F); }
        // ---------------- 番茄钟、提醒（第一只管）
        static double focusEnd, breakEnd, alarmUntil; static Ui.Phrase alarm; static readonly List<double[]> remind = new List<double[]>(); static bool quiet;
        static void Alarm(Ui.Phrase t) { alarm = t; alarmUntil = Now + 25; }
        static void Clocks()
        {
            if (focusEnd > 0 && Now >= focusEnd) { focusEnd = 0; breakEnd = Now + 300; Alarm(new Ui.Phrase("专注完成！\n休息 5 分钟吧", "Focus complete!\nTake a 5-minute break")); }
            if (breakEnd > 0 && Now >= breakEnd) { breakEnd = 0; Alarm(new Ui.Phrase("休息结束，继续加油", "Break over. Back to work!")); }
            for (int i = remind.Count - 1; i >= 0; i--) if (Now >= remind[i][0]) { int mins = (int)remind[i][1]; Alarm(new Ui.Phrase(mins + " 分钟到啦", mins + " minutes are up!")); remind.RemoveAt(i); }
        }
        static string TimeLeft(double end) { int n = (int)Math.Ceiling(end - Now); return n / 60 + ":" + (n % 60).ToString("00"); }

        // ---------------- 你正在看哪个会话：Claude 的窗口标题是「会话名 — Claude」
        static string front = "", fakeFront; static int frontPid; static bool frontIs; static IntPtr frontWin;
        static void Front()
        {
            if (fakeFront != null) { front = fakeFront; return; } IntPtr w = frontWin = Native.GetForegroundWindow(); int pid; Native.GetWindowThreadProcessId(w, out pid);
            if (pid != frontPid) { frontPid = pid; frontIs = false; try { using (Process p = Process.GetProcessById(pid)) frontIs = p.ProcessName.Equals("claude", StringComparison.OrdinalIgnoreCase); } catch (ArgumentException) { } catch (InvalidOperationException) { } }
            if (!frontIs) { front = ""; return; } StringBuilder t = new StringBuilder(300); Native.GetWindowText(w, t, 300); front = t.ToString();
        }
        static bool Viewing(Session s)
        {
            if (s.Cli)
            {
                if (frontWin == IntPtr.Zero || Terminal(s) != frontWin) return false; int same = 0; foreach (Pet p in All) foreach (Session x in p.sessions) if (x.Cli && Terminal(x) == frontWin) same++; return same < 2 || (s.Title.Length > 0 && TitleOf(frontWin).Contains(s.Title));
            }
            if (front.Length == 0) return false; if (s.Title.Length > 0) return front.StartsWith(s.Title, StringComparison.Ordinal);
            foreach (Pet p in All) foreach (Session x in p.sessions) if (!x.Cli && x.Asked > s.Asked) return false; return true;   // 没名字的会话：Claude 在前面、又是你最近发过消息的那个，就当在看
        }
        // ---------------- 在等你的会话：先是完整的气泡，久了没理就缩成小标识；鼠标靠近又展开，点一下打开那个会话
        static int Rank(Session s) { return s.Pend == "choose" ? 3 : s.Pend == "ask" ? 2 : 1; }
        Session Pending() { Session b = null; foreach (Session s in sessions) if (s.Pend.Length > 0 && (b == null || Rank(s) > Rank(b) || (Rank(s) == Rank(b) && s.PendAt > b.PendAt))) b = s; return b; }
        static readonly double shrink = debug && Environment.GetEnvironmentVariable("CLAWD_SHRINK") != null ? double.Parse(Environment.GetEnvironmentVariable("CLAWD_SHRINK"), CultureInfo.InvariantCulture) : 1;
        bool Full(Session s) { return Now < nearUntil || (!s.PendSmall && Now - s.PendAt < shrink * (s.Pend == "choose" ? 90 : s.Pend == "ask" ? 60 : 40)); }
        double nearUntil, nextNudge, nudgeAt; string nudge = "";
        void Near(V h)
        {
            Point m = Mouse; double dx = m.X - h.X * F - Shift(), up = h.Y * F - m.Y; Rectangle b = bubble.Place; b.Inflate((int)(10 * dpi), (int)(10 * dpi));
            if ((Math.Abs(dx) < 34 * K && up > -6 * K && up < 60 * K) || (bubble.Visible && b.Contains(m)))
            {
                Session u = Pending(); if (Now - nearUntil > 30 && u != null && Now - u.PendAt > 120 && job == null && guest == null && !InSand && Want0() == null) { bool slept = cur != null && cur.Name == "snooze"; napUntil = 0; walking = false; trip = null; if (peek == 0) { todo.Clear(); cur = null; force = true; todo.Enqueue(slept ? "stretch" : "happy"); Pop("star", 3); } }   // 等了好久你终于来了
                nearUntil = Now + 0.9;
            }
        }
        string PendLine(Session s)
        {
            int m = (int)((Now - s.PendAt) / 60); if (s.Pend != "done") return Label(s, (s.Pend == "ask" ? Ui.T(" · 等你回复", " · Waiting for you") : Ui.T(" · 等你决定", " · Your decision")) + (m > 0 ? " " + m + Ui.T(" 分钟了", " min") : "") + "\n") + WaitingLine(s);
            if (nudge.Length == 0 || Now - nudgeAt > 18) { nudge = Talk.Say("nudge", ""); nudgeAt = Now; } return Label(s, m > 0 ? " · " + m + Ui.T(" 分钟前做完\n", " min ago · Done\n") : Ui.T(" · 做完啦\n", " · Done\n")) + nudge;
        }
        static string PendIcon(Session s) { return s.Pend == "choose" ? "call" : s.Pend == "ask" ? "ask" : "ok"; }
        // 做完了：最后是问句就等你回复；不是就说一句总结、庆祝一下，你没在看的话留个标识，直到你去看
        void Finish(Session s)
        {
            double now = Now; s.Read(); if (s.CompactPending) s.CancelCompact(); s.News = false; string what = s.LastText.Length > 0 ? "\n" + s.LastText : "", q = Session.Question(s.LastFull); bool long1 = s.Working && now - s.Start >= 10, again = s.Pend.Length > 0; double used = now - s.Start;
            s.Working = false; s.IdleAt = 0; if (!again) { todo.Clear(); walking = false; } nextNudge = now + 14;
            if (q.Length > 0) { s.Hold("ask", q, now); s.PendSmall = Viewing(s); sayUntil = 0; if (!again) { todo.Enqueue("question"); Pop("huh", 2); } return; }
            Say(Label(s, "\n") + Talk.Say("done", "") + (long1 ? Ui.T("（用时 ", " (took ") + Dur(used) + Ui.T("）", ")") : "") + what, what.Length > 0 ? 11 : 7, "done");
            if (!again)
            {
                string celebrate = used >= 60 && !quiet && Ready("popper",now,300) && CanShowProp("popper") ? "popper" :
                    new string[] { "happy", "happy", "dance", "jump" }[rnd.Next(4)];
                todo.Enqueue(OutfitAllows(celebrate) ? celebrate : "happy");
                Pop("star", 4);
            }
            if (Viewing(s)) s.Free(); else { s.Free(); s.Hold("done", "", now); }
        }
        static void CheckSeen()
        {
            Front(); foreach (Pet p in All) foreach (Session s in p.sessions) if (s.Pend.Length > 0 && Viewing(s)) { if (s.Pend != "done") { s.PendSmall = true; continue; } bool ages = Now - s.PendAt > 120; s.Free(); if (Now >= p.sayUntil || p.sayIcon != "done") { p.Say(Talk.Say(ages ? "atlast" : "seen", ""), 2.4, "heart"); p.Pop("heart", 2); p.napUntil = 0; if (ages && p.Want0() == null) { p.todo.Clear(); p.todo.Enqueue("happy"); } } }
            if (jumpTo != null && Now > jumped + 3) { Session s = jumpTo; jumpTo = null; if (s.Title.Length > 0 && !Viewing(s)) foreach (Pet p in All) if (p.sessions.Contains(s)) p.Say(Talk.Say("lost", ""), 5, "huh"); }   // 链接没起作用：老实说一声
        }
        // ---------------- 上下文占用：窗口多大看 Claude 的设置（autoCompactWindow），设置里没有就只报用了多少
        static readonly Dictionary<string, long> limits = new Dictionary<string, long>(); static double nextLimits;
        static long LimitOf(Session s)
        {
            if (Now >= nextLimits)
            {
                nextLimits = Now + 60; limits.Clear();
                try
                {
                    Dictionary<string, object> j = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Path.Combine(Claude, "settings.json"), Encoding.UTF8)) as Dictionary<string, object>; object o;
                    if (j != null) { limits["claude"] = Num(j, "autoCompactWindow"); if (j.TryGetValue("modelSettings", out o)) { Dictionary<string, object> ms = o as Dictionary<string, object>; if (ms != null) foreach (KeyValuePair<string, object> kv in ms) { Dictionary<string, object> m = kv.Value as Dictionary<string, object>; if (m != null) limits[kv.Key] = Num(m, "autoCompactWindow"); } } }
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { } catch (InvalidOperationException) { }
            }
            long best = 0; int len = -1; foreach (KeyValuePair<string, long> kv in limits) if (kv.Value > 0 && kv.Key.Length > len && s.Model.StartsWith(kv.Key, StringComparison.Ordinal)) { best = kv.Value; len = kv.Key.Length; } return best > 0 ? best : s.LargeWindow || s.Tokens > 200000 ? 1000000 : 0;
        }
        static double Used(Session s) { long l = s == null || s.Tokens == 0 ? 0 : LimitOf(s); return l > 0 ? Math.Min(1, s.Tokens / (double)l) : -1; }
        static string Wan(long n) { if (!Ui.Chinese) return n.ToString("N0", CultureInfo.InvariantCulture); return n >= 10000 ? (n / 10000.0).ToString(n < 100000 ? "0.0" : "0", CultureInfo.InvariantCulture) + Ui.T(" 万", " × 10k") : n.ToString(); }
        static string CacheLeft(Session s) { if (s.LastCall == DateTime.MinValue) return ""; int m = (int)Math.Ceiling(s.CacheMin - (DateTime.UtcNow - s.LastCall).TotalMinutes); return m <= 0 ? Ui.T("缓存已过期", "Cache expired") : Ui.T("缓存还剩 ", "Cache left: ") + m + Ui.T(" 分钟", " min"); }
        // 快装满的时候说一声，每个档位只说一次
        void WarnFull(Session s) { double u = Used(s); int p = (int)(u * 100), at = p >= 95 ? 95 : p >= 85 ? 85 : 0; if (at <= s.Warned) return; s.Warned = at; Say(Label(s, "\n") + (at == 95 ? Ui.T("上下文用到 ", "Context: ") + p + Ui.T("% 了，马上要压缩啦", "% full. Compacting soon!") : Ui.T("上下文用到 ", "Context: ") + p + Ui.T("% 了，脑袋快装满了", "% full. Nearly there!")), 7, "gauge"); Pop("sweat", 2); }

        void Open(Session s) { bool thanks = s != null && s.Pend == "done"; Pop("star", 3); Jump(s); if (thanks && atHome && !quiet && Want0() == null) { todo.Clear(); Cut(Now); Play("thumb", Now); } Say(Talk.Say("pokeOk", ""), 1.6, "heart"); }

        // 终端里的会话：顺着「谁启动了它」往上找，第一个有窗口的就是它的终端（Windows Terminal、命令行窗口、VS Code…）
        static bool IsTerm(string c) { return c == "CASCADIA_HOSTING_WINDOW_CLASS" || c == "ConsoleWindowClass"; }
        static IntPtr Terminal(Session s)
        {
            if (s.Closed) return IntPtr.Zero; if (Now - s.WinAt < 5 && (s.Win == IntPtr.Zero || Native.IsWindow(s.Win))) return s.Win; s.WinAt = Now; s.Win = IntPtr.Zero;
            Dictionary<int, List<IntPtr>> own = new Dictionary<int, List<IntPtr>>(); List<IntPtr> terms = new List<IntPtr>();
            Native.EnumWindows((h, p) => { if (!Native.IsWindowVisible(h) || Native.GetWindowTextLength(h) == 0) return true; int pid; Native.GetWindowThreadProcessId(h, out pid); List<IntPtr> l; if (!own.TryGetValue(pid, out l)) own[pid] = l = new List<IntPtr>(); l.Add(h); StringBuilder c = new StringBuilder(64); Native.GetClassName(h, c, 64); if (IsTerm(c.ToString())) terms.Add(h); return true; }, IntPtr.Zero);
            Dictionary<int, KeyValuePair<int, string>> up = Native.Parents(); int at = s.Pid; KeyValuePair<int, string> e;
            for (int i = 0; i < 14 && at > 4 && up.TryGetValue(at, out e) && e.Value != "explorer.exe"; i++) { List<IntPtr> l; if (own.TryGetValue(at, out l)) return s.Win = ByTitle(l, s) != IntPtr.Zero ? ByTitle(l, s) : l[0]; at = e.Key; }
            return s.Win = ByTitle(terms, s) != IntPtr.Zero ? ByTitle(terms, s) : terms.Count == 1 ? terms[0] : IntPtr.Zero;   // 接不上的：按标题认；只开了一个终端就是它
        }
        // 终端窗口关了：开一个新的，在原来的文件夹里接着这个会话聊（claude --resume）。先用 Windows Terminal，没有才用 PowerShell，再没有才用 CMD
        static string Which(params string[] names) { foreach (string n in names) foreach (string d in (Environment.GetEnvironmentVariable("PATH") + ";" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps") + ";" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local\\bin")).Split(';')) try { if (d.Trim().Length > 0 && File.Exists(Path.Combine(d.Trim(), n))) return Path.Combine(d.Trim(), n); } catch (ArgumentException) { } return null; }
        static readonly string testExe = debug ? Environment.GetEnvironmentVariable("CLAWD_CLAUDE") : null, testTerm = debug ? Environment.GetEnvironmentVariable("CLAWD_TERM") ?? "" : "";   // 测试时用替身代替 claude，绝不真的启动它
        static bool Resume(Session s)
        {
            if (Now - s.OpenedAt < 10) return true; string exe = debug ? testExe : Which("claude.exe", "claude.cmd"); if (exe == null || !Regex.IsMatch(s.Id, "^[0-9A-Za-z-]{8,64}$")) { if (debug) Log("   resume: no claude"); return false; }
            string cwd = s.Cwd.EndsWith(":") ? s.Cwd + "\\." : s.Cwd; if (cwd.Length == 0 || !Directory.Exists(cwd)) cwd = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string wt = testTerm == "ps" || testTerm == "cmd" ? null : Which("wt.exe"), ps = testTerm == "cmd" ? null : Which("pwsh.exe", "powershell.exe"), run = "\"" + exe + "\" --resume " + s.Id;
            ProcessStartInfo i = wt != null ? new ProcessStartInfo(wt, "-d \"" + cwd.Replace(";", "\\;") + "\" " + run.Replace(";", "\\;")) : ps != null ? new ProcessStartInfo(ps, (debug ? "-NoLogo -NoProfile -Command " : "-NoLogo -NoExit -Command ") + "\"& '" + exe.Replace("'", "''") + "' --resume " + s.Id + "\"") : new ProcessStartInfo("cmd.exe", (debug ? "/d /c " : "/k ") + "\"" + run + "\"");
            i.WorkingDirectory = cwd; i.UseShellExecute = true; if (debug) { i.WindowStyle = ProcessWindowStyle.Minimized; Log("   resume with " + Path.GetFileName(i.FileName) + " in " + cwd); }
            try { using (Process.Start(i)) { } s.OpenedAt = Now; return true; } catch (System.ComponentModel.Win32Exception) { return false; }
        }
        static string TitleOf(IntPtr h) { StringBuilder t = new StringBuilder(300); Native.GetWindowText(h, t, 300); return t.ToString(); }
        static IntPtr ByTitle(List<IntPtr> l, Session s) { if (s.Title.Length > 0) foreach (IntPtr h in l) if (TitleOf(h).Contains(s.Title)) return h; return IntPtr.Zero; }
        // 跳到这个会话：先把 Claude 叫到前面，再用它自己的链接打开对应的会话；不是 Claude Desktop 里的会话就只叫窗口
        static double jumped = -9; static Session jumpTo, lastJump;
        static bool Jump(Session s)
        {
            if (Now - jumped < 1 && s==lastJump) return true; jumped = Now; lastJump=s; if (s != null) { if (s.Pend == "done") s.Free(); else s.PendSmall = true; } bool known = s != null && Regex.IsMatch(s.Host, "^local_[0-9A-Za-z-]{8,64}$");
            // The terminal can exit between the last poll and the double-click.
            if (s != null && s.Cli && !s.Closed && s.Pid > 0 && !Running(s.Pid)) s.Shut();
            if (s != null && s.Cli && s.Closed) return Resume(s);
            if (s != null && s.Cli)
            {
                IntPtr t = Terminal(s); if (debug) { Log("   jump to terminal window: " + (t == IntPtr.Zero ? "not found" : TitleOf(t))); return true; } if (t == IntPtr.Zero) return false;
                Native.AllowSetForegroundWindow(-1); if (Native.IsIconic(t)) Native.ShowWindow(t, 9); Native.SetForegroundWindow(t); return true;
            }
            if (known) jumpTo = s; if (debug) { Log("   jump " + (known ? "claude://code/continue?session=" + s.Host : "window only")); return true; }
            Native.AllowSetForegroundWindow(-1); bool front = ShowClaude(); if (!known) return front;
            try { using (Process.Start(new ProcessStartInfo("claude://code/continue?session=" + s.Host) { UseShellExecute = true })) return true; } catch (System.ComponentModel.Win32Exception) { return front; }
        }
        static void Log(string t) { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), t + "\r\n"); }
        Session Mine() { return Pending() ?? SleepingSession() ?? ResultSession() ?? Busy() ?? Latest(); }
        Session Latest() { Session b = null; foreach (Session s in sessions) if (b == null || s.Seen > b.Seen) b = s; return b; }
        // 把 Claude 的窗口叫到前面
        static bool ShowClaude()
        {
            foreach (Process p in Process.GetProcessesByName("claude"))
            {
                IntPtr h = p.MainWindowHandle; if (h == IntPtr.Zero || Native.GetWindowTextLength(h) == 0) continue;
                if (Native.IsIconic(h)) Native.ShowWindow(h, 9); Native.SetForegroundWindow(h); return true;
            }
            return false;
        }

        // ---------------- 点它以后盯着鼠标看；空闲时有一定机会（chase）追过去，跳起来抓住挂在下面
        const double HangLen = 9; static Point? fakeMouse; static Point Mouse { get { return fakeMouse ?? Cursor.Position; } }
        double watchUntil, hangT, clickAt; int hang, shakeDir; bool chase; V hangFrom; Point hangLast; readonly List<double> shakes = new List<double>();   // hang：0 没有，1 正跳过去，2 挂着
        bool Watching { get { return Now < watchUntil && Want0() == null; } }

        void Watch(double now)
        {
            if (!chase || cur != null && cur.Name != "walk" || now - clickAt < 0.8) return;
            Point m = Mouse; V h = Home(); double dx = m.X - h.X * F, up = h.Y * F - m.Y;   // 鼠标在它右边多少、脚底上面多少
            if (Math.Abs(dx) < 16 * K && up < 22 * K && up > -4 * K) return;                      // 还停在它身上：等你移开
            if (Math.Abs(dx) < 34 * K && up > 6 * K && up < 95 * K) { walking = false; cur = null; watchUntil = 0; hang = 1; hangT = now; hangFrom = fly.At; shakes.Clear(); ClickThrough(true); return; }
            if (Math.Abs(dx) > 30 * K && Math.Abs(dx) < 320 * K)
            {
                Rectangle w = perch != IntPtr.Zero ? perchR : HomeScreen().WorkingArea; double x = Math.Min(Math.Max(m.X, w.Left + 14 * K), w.Right - 14 * K);
                if (Math.Abs(x - h.X * F) > 6 * K) { walkTo = x - w.Left; walkRel = perch; walking = true; }
            }
        }
        void ClickThrough(bool on) { int ex = Native.GetWindowLong(Handle, -20); Native.SetWindowLong(Handle, -20, on ? ex | 0x20 : ex & ~0x20); }
        void HangTick(double now, double dt)
        {
            Point m = Mouse; V to = new V(m.X / F, m.Y / F + 19 * Flight.Cell); if (timer.Interval != 15) timer.Interval = 15;
            if (atHome) { EndGift(); CancelVisit(); atHome = false; cur = null; bubble.Put("", "", 0, 0, dpi, Rectangle.Empty); }
            fly.Hang = true;
            if (hang == 1)
            {
                double t = Math.Min(1, (now - hangT) / 0.32), e = t * t * (3 - 2 * t); fly.Carry(new V(hangFrom.X + (to.X - hangFrom.X) * e, hangFrom.Y + (to.Y - hangFrom.Y) * e - 14 * Math.Sin(t * Math.PI)), new V(0, 0));
                if (t >= 1) { hang = 2; hangT = now; hangLast = m; }
            }
            else
            {
                double vx = (m.X - hangLast.X) / Math.Max(dt, 0.008); int d = Math.Abs(vx) > 350 * K ? Math.Sign(vx) : 0;
                if (d != 0 && d != shakeDir) { shakeDir = d; shakes.Add(now); } shakes.RemoveAll(s => now - s > 1.1);
                V v = new V(fly.Vel.X * 0.8 + vx / F * 0.2, fly.Vel.Y * 0.8 + (m.Y - hangLast.Y) / Math.Max(dt, 0.008) / F * 0.2); hangLast = m; fly.Carry(to, v); lastActive = now;
                bool click = fakeMouse == null && now - hangT > 0.3 && ((Native.GetAsyncKeyState(1) | Native.GetAsyncKeyState(2)) & 0x8000) != 0;
                if (shakes.Count >= 5 || click || now - hangT > HangLen || Want0() != null) { bool thrown = shakes.Count >= 5; EndHang(); LetGo(thrown ? new V(Math.Sign(v.X) * 900, -200) : new V(0, 0)); if (thrown) { todo.Clear(); todo.Enqueue("dizzy"); } return; }
            }
            fly.Step(Math.Max(dt, 0.001)); art.Draw(fly, false); art.Wear(Art.Hat(wear)); Present();
        }
        void EndHang() { if (hang == 0) return; hang = 0; fly.Hang = false; ClickThrough(false); }

        IntPtr perch; Rectangle perchR; double perchOff, nextLook;   // 站在哪个窗口顶上
        void SetX(double x) { if (perch != IntPtr.Zero) perchOff = x - perchR.Left; else { Rectangle w = HomeScreen().WorkingArea; homeFrac = (x - w.Left) / w.Width; } }
        void Perch(Win w, double x) { Stay(Screen.FromPoint(new Point((int)x, w.R.Top + 3)), x); perch = w.H; perchR = w.R; perchOff = x - w.R.Left; velX = velY = accX = accY = accT = ridden = 0; }
        bool Taken(double x, IntPtr on, double gap) { foreach (Pet p in All) if (p != this && !p.leaving && p.perch == on && (on != IntPtr.Zero || p.HomeScreen().DeviceName == HomeScreen().DeviceName) && Math.Abs(p.HomePx() - x) < gap) return true; return false; }

        // ---------------- 窗口被拖动：两手扒住窗口边晃，停稳了爬回去；拖得太快、太久就脱手，顺着惯性飞出去；窗口一下子没了，就在半空愣一下再掉
        int grip, oneHand, dropped; double gripT, hold, depth, climb0, sway, swayV, lift, liftV; V airAt; bool panic;   // grip：0 没有，1 往下滑、去抓边，2 挂着，3 往回爬，4 脚下空了
        double lookedAt, movedAt = -9, velX, velY, accX, accY, accT, ridden, strength = 1;   // 窗口的速度（像素每秒）、这一次一共被带着走了多远、这只手劲多大
        IntPtr hook, hooked; static readonly Native.WinEventProc onMove = Moved;
        // 窗口一动系统马上告诉我们，不用等下一次检查，所以手一直贴着窗口边
        static void Moved(IntPtr k, uint ev, IntPtr h, int obj, int child, uint thread, uint time) { if (obj != 0 || h == IntPtr.Zero) return; foreach (Pet p in All.ToArray()) if (p.hook == k && p.perch == h && !p.busyTick && Now - p.last > 0.005 && (p.atHome || p.grip > 0)) { p.Tick(); return; } }
        void Track()
        {
            IntPtr want = perch != IntPtr.Zero && (grip > 0 || Now - movedAt < 1.2) ? perch : IntPtr.Zero;   // 停着的时候不听：忙的窗口会发来没完没了的消息
            if (hooked == want) return; if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook); hook = IntPtr.Zero; hooked = want; if (want == IntPtr.Zero) return;
            int pid, tid = Native.GetWindowThreadProcessId(perch, out pid); if (tid != 0) hook = Native.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, onMove, pid, tid, 0);
        }
        void CheckPerch(double now, double dt)
        {
            Track(); if (perch == IntPtr.Zero) return; bool on = !dragging && !leaving && hang == 0 && (grip > 0 && grip < 4 || grip == 0 && atHome); Rectangle r;   // on：此刻就在窗口上，不是在飞过去的路上
            if (!Win.Where(perch, out r)) { if (on) Vanish(now); else { double x0 = HomePx(); perch = IntPtr.Zero; Stay(HomeScreen(), x0); } return; }
            int dx = r.Left - perchR.Left, dy = r.Top - perchR.Top; if (dx != 0 && r.Right == perchR.Right) { perchOff -= dx; dx = 0; }   // 拖的是左边框：它站的地方没动
            double far = Math.Sqrt((double)dx * dx + (double)dy * dy), gap = Math.Max(0.008, now - lookedAt); lookedAt = now; if (on && far > 110 * K && far / gap > 3000 * K) { Vanish(now); return; }   // 一下子跳走了（最大化、贴边）：不跟着瞬移
            perchR = r; perchOff = Math.Min(Math.Max(perchOff, 11 * K), r.Width - 11 * K);
            if (now - movedAt > 0.35) ridden = 0; if (far > 0) { movedAt = now; ridden += far; accX += dx; accY += dy; }
            accT += gap; if (accT >= 0.03) { velX += (accX / accT - velX) * 0.6; velY += (accY / accT - velY) * 0.6; accX = accY = accT = 0; }
            if (on && grip == 0) { if (ridden > 5 * K && Math.Abs(velX) + Math.Abs(velY) > 45 * K) { Grab(now); return; } if (now - movedAt < 1 && timer.Interval != 15) timer.Interval = 15; }
            if (grip > 0 || now - movedAt < 0.3 || now < nextLook) return; nextLook = now + (atHome ? 0.5 : 0.15); List<Win> l = Win.Seen(now, atHome ? 0.8 : 0.15); int i = Win.Find(l, perch); if (i < 0 || Win.Ok(l, i, HomePx(), K)) return;
            if (atHome && !dragging) Down(HomePx());   // 被别的窗口挡住了：跳伞下来
        }
        void Busted() { EndGift(); CancelVisit(); cur = null; walking = false; trip = null; watchUntil = napUntil = 0; pokeHeld = false; pops.Clear(); dipUntil = -9; if (job != null) { Letter l = job; bool undone = l.Stage == 0; EndJob(); if (undone) letters.Enqueue(new Letter { To = l.To, Name = l.Name, From = l.From, Text = l.Text }); } if (atHome) { atHome = false; bubble.Put("", "", 0, 0, dpi, Rectangle.Empty); } if (timer.Interval != 15) timer.Interval = 15; }
        void Grab(double now) { Busted(); grip = 1; gripT = now; depth = sway = swayV = lift = liftV = 0; oneHand = 0; panic = false; hold = 1; strength = 0.75 + rnd.NextDouble() * 0.6; if (rnd.Next(100) < 45) Say(Talk.Say("grab", ""), 1.7, "report"); else sayUntil = 0; if (debug) Log("   #" + slot + " grabs the window"); }
        void Vanish(double now)
        {
            if (debug) Log("   #" + slot + " lost the window under it"); V a = new V(HomePx() / F, perchR.Top / F + (grip > 0 ? depth : 0) * Flight.Cell); Busted(); perch = IntPtr.Zero; Track(); Stay(Screen.FromPoint(new Point((int)(a.X * F), (int)(a.Y * F) - 2)), a.X * F);
            grip = 4; gripT = now; airAt = a; sayUntil = 0; Pop("huh", 1);
        }
        // 脱手：带着窗口的速度飞出去
        void Slip(V v) { if (debug) Log(string.Format(CultureInfo.InvariantCulture, "   #{0} lets go at {1:F0} px/s, held {2:F1} s", slot, Math.Sqrt(velX * velX + velY * velY), Now - gripT)); V a = new V(HomePx() / F + art.GripX * Flight.Cell, perchR.Top / F + depth * Flight.Cell); IntPtr was = perch; grip = 0; Hush(); fly.Carry(a, v); LetGo(v, was); dropped = 1; }
        void Hush() { sayUntil = 0; bubble.Put("", "", 0, 0, dpi, Rectangle.Empty); }
        void GripTick(double now, double dt)
        {
            double t = now - gripT, speed = Math.Sqrt(velX * velX + velY * velY); if (now - movedAt > 0.08) { velX *= Math.Exp(-14 * dt); velY *= Math.Exp(-14 * dt); } int beat = (int)(now * 12); string eyes = "wide"; bool reach = false; if (timer.Interval != 15) timer.Interval = 15;
            if (grip == 4)
            {
                fly.Carry(airAt, new V(0, 200)); fly.Step(0.001); art.Draw(fly, false); art.Wear(Art.Hat(wear)); DrawBits(now, 0, 0); Present(); if (t > 0.42) { grip = 0; fly.Carry(airAt, new V(0, 0)); LetGo(new V(0, 0), IntPtr.Zero); dropped = 2; } return;
            }
            // 身子像钟摆：窗口往右走，身子往左甩；停下来还要晃几下。窗口往下拽，身子被颠起来
            double to = Math.Max(-9, Math.Min(9, -velX / K * 0.019 + Math.Sin(now * 5.6 + slot) * 1.3 * Math.Min(1, speed / (90 * K)))), up = Math.Max(-2, Math.Min(6, velY / K * 0.012)); int n = Math.Max(1, (int)Math.Ceiling(dt * 120)); double h = dt / n;
            for (int i = 0; i < n; i++) { swayV += ((to - sway) * 115 - swayV * 5.5) * h; sway += swayV * h; liftV += ((up - lift) * 170 - liftV * 9) * h; lift += liftV * h; }
            if (grip == 1) { double k = Math.Min(1, t / 0.19); depth = 20 * k * k; reach = true; if (k >= 1) { grip = 2; gripT = now; liftV = -34; } }
            else if (grip == 2)
            {
                depth += (19 - depth) * (1 - Math.Exp(-14 * dt)); double pull = speed / (560.0 * K); hold += (now - movedAt > 0.3 ? 0.35 : -(0.1 + pull * pull) / strength) * dt; hold = Math.Min(1, hold);
                if (oneHand == 0 && hold < 0.42) { oneHand = velX > 0 ? 1 : -1; Pop("sweat", 2); } else if (oneHand != 0 && hold > 0.6) oneHand = 0; panic = speed > 220 * K || oneHand != 0;
                if (hold <= 0 || (t > 0.15 && speed > 1150 * K)) { Slip(new V(velX * 0.75 / F, Math.Min(0, velY * 0.5 / F) - 190)); return; }
                bool held = ((Native.GetAsyncKeyState(1) | Native.GetAsyncKeyState(2)) & 0x8000) != 0; double still = now - movedAt;
                if (still > (held ? 1.5 : 0.45) && Math.Abs(sway) < 2.5) { List<Win> l = Win.Seen(now); int i = Win.Find(l, perch); if (i >= 0 && !Win.Ok(l, i, HomePx(), K)) { Slip(new V(0, 0)); return; } grip = 3; gripT = now; climb0 = depth; }   // 停稳了：爬回去；上面没地方站就松手下来
                eyes = panic ? "wide" : still > 0.25 ? "happy" : "open";
            }
            else
            {
                if (speed > 60 * K) { grip = 2; gripT = now; } oneHand = 0; panic = true;
                double[,] key = { { 0, climb0 }, { 0.12, 20 }, { 0.32, 11 }, { 0.46, 12.4 }, { 0.68, 3.5 }, { 0.8, 0 } }; int i = 1; while (i < 5 && t > key[i, 0]) i++; double k = Math.Min(1, (t - key[i - 1, 0]) / (key[i, 0] - key[i - 1, 0])); k = 1 - (1 - k) * (1 - k); depth = key[i - 1, 1] + (key[i, 1] - key[i - 1, 1]) * k; eyes = i == 3 ? "wide" : "shut";
                if (t >= 0.8) { grip = 0; dropped = 3; Hush(); fly.Settle(Home()); fly.Bounce(); if (debug) Log("   #" + slot + " climbed back up"); return; }
            }
            fly.At = Home(); art.DrawGrip(depth, sway, lift, beat, panic, eyes, speed > 150 * K ? Math.Sign(velX) : 0, oneHand, reach); art.Wear(Art.Hat(wear)); DrawBits(now, art.GripX, art.GripY); Present(); if (debug) Lag();
            bubble.Put(now < sayUntil ? say : "", sayIcon, (int)Math.Round(fly.At.X * F), (int)Math.Round(fly.At.Y * F) - 13 * K, dpi, HomeScreen().WorkingArea, feet: (int)Math.Round(fly.At.Y * F) + 8 * K);
        }
        void EndGrip() { if (grip == 0) return; if (grip != 4) fly.Carry(new V(fly.At.X, fly.At.Y + depth * Flight.Cell), new V(0, 0)); grip = 0; Hush(); }
        // 调试：画完的那一刻，手离窗口边差多少像素
        int lagN; double lagSum, lagMax; void Lag() { Rectangle r; if (!Win.Where(perch, out r)) return; double d = Math.Abs(r.Left + perchOff - fly.At.X * F) + Math.Abs(r.Top - fly.At.Y * F); lagN++; lagSum += d; lagMax = Math.Max(lagMax, d); }
        void Down(double x) { V a = fly.At; perch = IntPtr.Zero; walking = false; Stay(HomeScreen(), x); fly.Carry(a, new V(0, 0)); fly.Release(new V(0, 0)); }
        // 自己飞到一个窗口顶上去
        bool GoUp()
        {
            List<Win> l = Win.Seen(Now); List<int> ok = new List<int>(); List<double> xs = new List<double>();
            for (int i = 0; i < l.Count; i++) if (l[i].H != perch && l[i].Stand) for (int t = 0; t < 6; t++) { double x = l[i].R.Left + 14 * K + rnd.NextDouble() * Math.Max(1, l[i].R.Width - 28 * K); if (Win.Ok(l, i, x, K) && !Taken(x, l[i].H, 50 * K)) { ok.Add(i); xs.Add(x); break; } }
            if (ok.Count == 0) return false; int n = rnd.Next(ok.Count); Perch(l[ok[n]], xs[n]); walking = false; fly.FlyAway(); return true;
        }
        static RectangleF World() { Rectangle v = SystemInformation.VirtualScreen; return new RectangleF((float)(v.Left / F), (float)(v.Top / F), (float)(v.Width / F), (float)(v.Height / F)); }

        public static void Setup() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f); K = Math.Max(2, (int)Math.Round(2 * dpi)); LoadCfg(); }

        public Pet(int slot) : this(slot, slot) { }
        Pet(int slot, int spot)
        {
            this.slot = slot; if (slot == 0) { homeScreen = mainScreen; homeFrac = mainFrac; anchor = HomePx(); } else Stay(Find(mainScreen), SpotX(spot)); All.Add(this);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Text = Main ? "Flying Clawd" : "Flying Clawd " + (slot + 1); Cursor = Cursors.Hand;
            bubble.Clicked = BubbleClick; bubble.Dismissed = DismissSupport;
            fly.Home = Home; fly.Bounds = World; if (debug) bubble.DebugFile = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "bubble" + slot + ".png"); last = lastActive = Now; nextIdle = Now + 8; Dress();
            menu.Font = new Font("Microsoft YaHei UI", 12.5f * dpi, GraphicsUnit.Pixel); menu.Renderer = new Skin(dpi); menu.ImageScalingSize = new Size((int)(26 * dpi), (int)(22 * dpi)); menu.Padding = new Padding((int)(3 * dpi)); menu.Opening += (s, e) => FillMenu(); FillMenu();
            V h = Home(); fly.Carry(new V(h.X, World().Top + 90), new V(0, 0)); fly.Release(new V(0, 0));   // 登场：跳伞下来
            if (Main) foreach (string f in Directory.GetFiles(Signal.Dir)) File.Delete(f);   // 没开着的时候攒下的旧信号
            if (Main) CreateTray();
            if (trayHidden) CreateHandle();
            timer.Interval = trayHidden ? 250 : 15; timer.Tick += (s, e) => Tick(); timer.Start();
        }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }

        // ---------------- 菜单
        static ToolStripMenuItem Item(string t, bool on, Action a) { ToolStripMenuItem m = new ToolStripMenuItem(t) { Checked = on }; if (a != null) m.Click += (s, e) => a(); return m; }
        ToolStripMenuItem Sub(string t, ToolStripMenuItem parent = null)
        {
            ToolStripMenuItem m = Item(t, false, null);
            m.DropDown.Font = menu.Font; m.DropDown.Renderer = menu.Renderer;
            m.DropDown.ImageScalingSize = menu.ImageScalingSize; m.DropDown.Padding = menu.Padding;
            if (parent==null) menu.Items.Add(m); else parent.DropDownItems.Add(m);
            return m;
        }
        void FillMenu()
        {
            menu.Items.Clear(); Session top = Mine();
            menu.Items.Add(new ToolStripMenuItem(top == null || Label(top, "").Length == 0 ? Ui.T("自由活动中", "Free time") : (top.Cli ? top.Closed ? Ui.T("恢复", "Resume ") : Ui.T("去", "Go to ") : Ui.T("去会话：", "Open session: ")) + Label(top, "")) { Tag = "head", Image = Pic(null, wear), ImageScaling = ToolStripItemImageScaling.None, Font = new Font(menu.Font, FontStyle.Bold) }); menu.Items[0].Click += (s, e) => Jump(top); menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem hat = Img(Sub(Ui.T("服装", "Hats")), Pic(null, wear ?? "beanie")); hat.DropDownItems.Add(Img(Item(Ui.T("随机（点我换一顶）", "Random (shuffle)"), hats[slot] == null, () => SetHat(null)), Ico("dizzy"))); hat.DropDownItems.Add(Img(Item(Ui.T("不戴", "No hat"), hats[slot] == "none", () => SetHat("none")), Pic(null, null)));
            foreach (Hat h in Art.Hats) { string n = h.Name; hat.DropDownItems.Add(Img(Item(Art.Names[n].Text + (h.Own ? "" : Ui.T("（官方）", " (original)")), hats[slot] == n, () => SetHat(n)), Pic(null, n))); }
            bool edge; ToolStripMenuItem act = Img(Sub(Ui.T("做个动作", "Actions")), Pic("wave", wear));
            var actionGroups = new Dictionary<string,ToolStripMenuItem>();
            foreach (Anim a in Art.Anims.Values)
            {
                if (!a.Fits(wear) || !Art.Names.ContainsKey(a.Name) || a.Name == "blanket") continue;
                bool ready=CanShowProp(a.Name);
                if(!ready && a.Name!="redPacket")continue;
                string n = a.Name;
                if (n == "lurk" ? !CanPeek(260 * K, out edge) : perch == IntPtr.Zero && LedgeOnly(n)) continue;
                string title = ActionGroup(a);
                ToolStripMenuItem category;
                if (!actionGroups.TryGetValue(title,out category))
                {
                    category = Img(Sub(title,act),Pic(n,a.OnlyHat));
                    actionGroups[title] = category;
                }
                var action = Img(Item(Art.Names[n].Text + (a.Own ? "" : Ui.T("（官方）", " (original)")), false, () => {
                    if (!a.Fits(wear) || !CanShowProp(n)) return;
                    CancelVisit(); lastActive = Now; todo.Clear(); trip = null; peek = 0;
                    if (n == "walk") { StartWalk(); return; }
                    if (n == "lurk") { if (Want0() == null) StartPeek(260 * K); return; }
                    if (n == "race" || n == "skate" || n == "sweep") { if (Want0() == null) StartTrip(n); return; }
                    walking = false; napUntil = 0; todo.Enqueue(n);
                    if (cur != null && Want() == null) Cut(Now);
                }), Pic(n, a.OnlyHat));
                action.Tag = n;
                if(!ready)
                {
                    action.Text+=Ui.T("（等同屏伙伴空闲）"," (waiting for a nearby crab)");
                    action.Enabled=false;
                }
                category.DropDownItems.Add(action);
            }
            ToolStripMenuItem size = Img(Sub(Ui.T("大小", "Size")), Ico("search")); foreach (int k in new int[] { 1, 2, 3, 4, 5, 6 }) { int kk = k; size.DropDownItems.Add(Item(k + Ui.T(" 倍像素", "× pixels"), k == K, () => { if(K!=kk) { foreach(Pet pet in All)pet.CancelVisit(); Prop.ClearSurfaceItems(); } K = kk; foreach (Pet p in All) { p.fly.Settle(p.Home()); p.force = true; } Save(); })); }
            menu.Items.Add(Img(Item(Ui.T("安静点（少动）", "Quiet mode"), quiet, () => { quiet = !quiet; foreach (Pet p in All) p.walking = false; Save(); }), Ico("zzz")));
            if (Main)
            {
                ToolStripMenuItem t = Img(Sub(Ui.T("番茄钟和提醒", "Focus && reminders") + (focusEnd > 0 ? Ui.T("（专注 ", " (focus ") + TimeLeft(focusEnd) + Ui.T("）", ")") : breakEnd > 0 ? Ui.T("（休息 ", " (break ") + TimeLeft(breakEnd) + Ui.T("）", ")") : "")), Ico("clock"));
                foreach (int m in new int[] { 25, 50 }) { int mm = m; t.DropDownItems.Add(Item(Ui.T("专注 ", "Focus for ") + m + Ui.T(" 分钟", " min"), false, () => BeginFocus(mm))); }
                if (focusEnd > 0 || breakEnd > 0) t.DropDownItems.Add(Item(Ui.T("停止番茄钟", "Stop timer"), false, () => focusEnd = breakEnd = 0));
                foreach (int m in new int[] { 10, 30, 60 }) { int mm = m; t.DropDownItems.Add(Item(m + Ui.T(" 分钟后提醒我", " min reminder"), false, () => remind.Add(new double[] { Now + mm * 60, mm }))); }
                if (remind.Count > 0) t.DropDownItems.Add(Item(Ui.T("清空提醒（", "Clear reminders (") + remind.Count + Ui.T(" 个）", ")"), false, () => remind.Clear()));
            }
            if (sessions.Count > 0) menu.Items.Add(Img(Item(Ui.T("别忙了（回到自由活动）", "Return to free time"), false, () => { foreach (Session s in sessions) { s.Working = false; s.Free(); } }), Ico("fish")));
            bool on; using (RegistryKey r = Registry.CurrentUser.OpenSubKey(RunKey)) on = r != null && r.GetValue(RunName) != null;
            menu.Items.Add(Item(Ui.T("开机自动启动", "Start with Windows"), on, () => { using (RegistryKey r = Registry.CurrentUser.CreateSubKey(RunKey)) { if (on) r.DeleteValue(RunName, false); else r.SetValue(RunName, "\"" + Application.ExecutablePath + "\""); } }));
            AddLanguageMenu();
            AddProjectMenu();
            menu.Items.Add(Item(trayHidden || All[0].away ? Ui.T("显示全部桌宠", "Show all pets") : Ui.T("隐藏全部桌宠", "Hide all pets"), false, TogglePets));
            menu.Items.Add(new ToolStripSeparator());
            if (sessions.Exists(x => x.Closed)) menu.Items.Add(Item(Ui.T("不用留着这个会话了", "Forget this session"), false, () => { foreach (Session s in sessions) if (s.Closed) gone.Add(s.Id); sessions.RemoveAll(x => x.Closed); }));
            if (!Main) menu.Items.Add(Item(Ui.T("送走这只", "Send this pet away"), false, () => { foreach (Session s in sessions) gone.Add(s.Id); sessions.Clear(); GoAway(); }));
            menu.Items.Add(Item(Ui.T("退出", "Quit"), false, () => Application.Exit()));
        }
        // 菜单里的小图：某个动作的样子，或者戴上某顶帽子的样子
        static readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>();
        static Bitmap Pic(string anim, string hat)
        {
            Bitmap b; string key = anim + "|" + hat; if (pics.TryGetValue(key, out b)) return b; Canvas c = new Canvas();
            if (anim != null) { Anim a = Art.Anims[anim]; c.DrawFrame(a.F[a.A >= 0 ? a.A : a.F.Count * 2 / 5], false); } else c.DrawFrame(Art.Anims["wave"].F[0], false); c.Wear(Art.Hat(hat));
            return pics[key] = Look.Thumb(c.Px, Canvas.W, Canvas.H, (int)(26 * dpi), (int)(22 * dpi));
        }
        static ToolStripMenuItem Img(ToolStripMenuItem m, Image i) { m.Image = i; m.ImageScaling = ToolStripItemImageScaling.None; m.Padding = new Padding(0, (int)(2 * dpi), 0, (int)(2 * dpi)); return m; }
        static Bitmap Ico(string n) { Bitmap b; if (!pics.TryGetValue("i:" + n, out b)) pics["i:" + n] = b = Look.IconBmp(n, (int)(20 * dpi)); return b; }
        string wear; double nextWear;   // 现在头上戴的
        // 按每一只当下实际戴的帽子判断，随机模式也生效。
        bool OutfitAllows(string name)
        {
            Anim a;
            return name == "up" || name == "mouse" || (Art.Anims.TryGetValue(name, out a) && a.Fits(wear));
        }
        void WearHat(string next)
        {
            if (wear == next) return;
            wear = next; force = true;
            if (station != null && !station.Motion.Fits(wear)) CancelVisit();
            if (cur != null && !cur.Fits(wear)) { Cut(Now); held = false; }
            if (trip != null && !OutfitAllows(trip)) { trip = null; tripV = 0; }
            if (fish != null && !OutfitAllows(fish)) { fish = null; nextFish = 0; }
            int pending = todo.Count;
            while (pending-- > 0)
            {
                string name = todo.Dequeue();
                if (OutfitAllows(name)) todo.Enqueue(name);
            }
        }
        // 随机换一顶，尽量不跟别的撞
        void Dress()
        {
            nextWear = Now + 60 * (15 + rnd.NextDouble() * 25); if (hats[slot] != null) { WearHat(hats[slot] == "none" ? null : hats[slot]); return; }
            List<string> l = new List<string>(); foreach (Hat h in Art.Hats) { bool used = h.Name == wear; foreach (Pet p in All) used |= p != this && p.wear == h.Name; if (!used) l.Add(h.Name); }
            WearHat(rnd.Next(12) == 0 || l.Count == 0 ? null : l[rnd.Next(l.Count)]);
        }
        void SetHat(string n) { hats[slot] = n; Dress(); Save(); }

        static void LoadCfg()
        {
            string[] lines = File.Exists(Cfg) ? File.ReadAllLines(Cfg) : new string[0];
            Ui.Load(lines);
            foreach (string line in lines)
            {
                int i = line.IndexOf('='), n; if (i < 0) continue; string k = line.Substring(0, i), v = line.Substring(i + 1); double d;
                if (k == "size" && int.TryParse(v, out n) && n >= 1 && n <= 12) K = n;
                else if (k == "home" && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 0 && d <= 1) mainFrac = d;
                else if (k == "screen") mainScreen = v;
                else if (k == "quiet") quiet = v == "1";
                else if (k == "autoUpdate") autoUpdate = v != "0";
                else if (k == "lastCheck") long.TryParse(v, out lastCheck);
                else if (k == "skipped") skipped = v;
                else if (k == "support") support.Read(v);
                else if (k.StartsWith("hat") && int.TryParse(k.Substring(3), out n) && n >= 0 && n < MAX && (v == "none" || Art.Hat(v) != null)) hats[n] = v;
            }
        }
        static void Save()
        {
            StringBuilder s = new StringBuilder("size=" + K + "\r\nhome=" + mainFrac.ToString(CultureInfo.InvariantCulture) + "\r\nscreen=" + mainScreen + "\r\nquiet=" + (quiet ? 1 : 0) + "\r\n");
            s.Append("language=" + Ui.Preference + "\r\n");
            s.Append("support=" + support + "\r\n");
            s.Append("autoUpdate=" + (autoUpdate ? 1 : 0) + "\r\nlastCheck=" + lastCheck + "\r\nskipped=" + skipped + "\r\n");
            for (int i = 0; i < MAX; i++) if (hats[i] != null) s.Append("hat" + i + "=" + hats[i] + "\r\n");
            try { File.WriteAllText(Cfg, s.ToString()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        // ---------------- 会话
        static void Poll()
        {
            string[] files = Directory.GetFiles(Signal.Dir, "*.sig"); Array.Sort(files, StringComparer.Ordinal);
            foreach (string f in files)
            {
                string[] p; try { p = File.ReadAllText(f, Encoding.UTF8).Split('\n'); File.Delete(f); } catch (IOException) { continue; }
                long ticks;
                long.TryParse(Path.GetFileNameWithoutExtension(f).Split('-')[0], out ticks);
                if (p.Length >= 5) Route(p[0], p[1], p[2], p[3], p[4], p.Length > 5 ? p[5] : "", p.Length > 6 ? p[6] : "", p.Length > 7 ? p[7] : "", ticks);
            }
            if (Now >= nextLive) { nextLive = Now + 2; Live(); }
            CheckSeen();
            foreach (Pet q in All) foreach (Session s in q.sessions)
            {
                bool fresh = s.Read();
                if (fresh) s.Seen = Math.Max(s.Seen, s.ActivityAt(Now));
                q.TrackAgents(s,Now);
                q.CheckActivity(s,Now);
                foreach (string[] o in s.Out) q.Tell(s, o[0], o[1]); s.Out.Clear(); foreach (string n in s.In) q.Got(s, n); s.In.Clear();
                if (!fresh) continue; if (s.News) { s.News = false; if (s.Working) s.ReportAt = Now; }
                if (Now >= q.sayUntil && q.atHome && !s.CompactPending && s.ResultUntil <= Now) q.WarnFull(s);
                if (!s.Working) continue; s.EventAt = q.lastActive = Now;
                if (s.Choice.Text.Length > 0) { if (s.Pend != "choose") q.sayUntil = 0; s.Hold("choose", s.Choice, Now); } else if (s.Pend == "choose") s.Free();   // 有新动静：说明你已经批准了 / 选好了
                if (s.Stopped) { s.Working = false; s.Stopped = false; s.Free(); q.Say(Label(s, "\n") + Talk.Say("stop", ""), 4); }
            }
            foreach (Pet q in All.ToArray())
            {
                q.ExpireSessions(Now);
                if (!q.Main && q.fadeAt < 0 && q.sessions.Count == 0 && !q.leaving && !q.down && !q.menu.Visible && Now >= q.sayUntil) q.GoAway();
            }
        }
        // ---------------- Claude Code 自己记着哪些会话正开着（~/.claude/sessions/<进程号>.json）：每 2 秒看一眼，一个会话一只
        static double nextLive; static readonly HashSet<string> gone = new HashSet<string>(); static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static string Claude { get { string d = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"); return string.IsNullOrEmpty(d) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude") : d; } }
        static long Num(Dictionary<string, object> j, string k) { object v; return j.TryGetValue(k, out v) && v != null && !(v is string) ? Convert.ToInt64(v) : 0; }
        static string Txt(Dictionary<string, object> j, string k) { object v; return j.TryGetValue(k, out v) ? v as string ?? "" : ""; }
        static readonly Dictionary<string, double> skip = new Dictionary<string, double>();
        // 终端窗口已经关掉、但一小时内还用过的会话：也来一只
        static double nextScan;
        // A transcript may be incomplete at the first poll; only skip it while the file is unchanged.
        static readonly Dictionary<string, DateTime> unrecognized = new Dictionary<string, DateTime>();
        static Session ReadHistory(string id, string path, double now)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var s = new Session { Id = id, Listed = true };
            s.Follow(path); s.CatchUp();
            s.Seen = s.ActivityAt(now);
            return s;
        }
        static void FindClosed(HashSet<string> open)
        {
            if (Now < nextScan) return;
            nextScan = Now + 15;
            string root = Path.Combine(Claude, "projects");
            if (!Directory.Exists(root)) return;
            DateTime since = DateTime.UtcNow.AddSeconds(-idleGone);
            foreach (string dir in Directory.GetDirectories(root)) foreach (FileInfo f in new DirectoryInfo(dir).EnumerateFiles("*.jsonl"))
            {
                // Background recovery should never evict a live session or keep cycling
                // through old conversations when all eight pets have been assigned.
                if (All.Count >= MAX && !All.Exists(q => !q.leaving && q.sessions.Count == 0)) return;
                string id = Path.GetFileNameWithoutExtension(f.Name);
                DateTime modified = f.LastWriteTimeUtc, rejected;
                if (modified < since || open.Contains(id) || gone.Contains(id) ||
                    (unrecognized.TryGetValue(f.FullName, out rejected) && rejected == modified)) continue;
                if (All.Exists(q => q.sessions.Exists(s => s.Id == id))) continue;
                try
                {
                    Session closed = ReadHistory(id, f.FullName, Now);
                    if (closed == null || !closed.Cli || closed.Cwd.Length == 0 || Now - closed.Seen >= idleGone)
                    {
                        unrecognized[f.FullName] = modified;
                        continue;
                    }
                    unrecognized.Remove(f.FullName);
                    closed.FindName(Now); closed.Title = closed.Named; closed.Shut();
                    Pick().sessions.Add(closed);
                    if (debug) Log("   found a closed terminal session: " + closed.Title);
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { } catch (InvalidOperationException) { }
            }
        }
        static string LogOf(string id) { if (!Regex.IsMatch(id, @"\A[0-9a-zA-Z_-]{1,128}\z")) return null; string p = Path.Combine(Claude, "projects"); if (Directory.Exists(p)) foreach (string d in Directory.GetDirectories(p)) { string f = Path.Combine(d, id + ".jsonl"); if (File.Exists(f)) return f; } return null; }
        static bool Running(int pid)
        {
            try { using (Process p = Process.GetProcessById(pid)) return !p.HasExited; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
        static void Live()
        {
            string dir = Path.Combine(Claude, "sessions"); if (debug && Environment.GetEnvironmentVariable("CLAWD_NOLIVE") == "1") return; long ms = (long)(DateTime.UtcNow - Epoch).TotalMilliseconds; double now = Now;
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>(); HashSet<string> open = new HashSet<string>();
            foreach (string file in Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json") : new string[0])
            {
                int pid; if (!int.TryParse(Path.GetFileNameWithoutExtension(file), out pid)) continue;
                try
                {
                    if (!Running(pid)) continue;
                    string text;
                    using (StreamReader rd = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8)) text = rd.ReadToEnd();
                    Dictionary<string, object> j = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>; if (j == null || Txt(j, "sessionId").Length == 0) continue;
                    j["pid"] = pid; list.Add(j); open.Add(Txt(j, "sessionId"));
                }
                catch (ArgumentException) { } catch (InvalidOperationException) { } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (System.ComponentModel.Win32Exception) { }
            }
            list.Sort((a, b) => Math.Max(Num(b, "promptedAt"), Num(b, "statusUpdatedAt")).CompareTo(Math.Max(Num(a, "promptedAt"), Num(a, "statusUpdatedAt"))));
            foreach (Dictionary<string, object> j in list)
            {
                string id = Txt(j, "sessionId"), status = Txt(j, "status"), cwd = Txt(j, "cwd").TrimEnd('\\', '/'); long stamp = Num(j, "statusUpdatedAt"), asked = Num(j, "promptedAt"); bool busy = status == "busy"; double wait; string nm = Txt(j, "name"); if (nm.StartsWith("scratch-")) nm = ""; names[id] = names[Txt(j, "hostSessionId")] = nm; if (nm.Length > 0) names[nm] = nm;
                if (gone.Contains(id) || (skip.TryGetValue(id, out wait) && now < wait && !busy && ms - asked >= 20000)) continue;
                Pet pet = null; Session s = null; foreach (Pet q in All) foreach (Session x in q.sessions) if (x.Id == id) { pet = q; s = x; }
                bool fresh = s == null;
                double prompted = asked > 0 ? now - Math.Max(0, ms - asked) / 1000.0 : double.NegativeInfinity;
                if (fresh)
                {
                    s = ReadHistory(id, LogOf(id), now) ?? new Session { Id = id, Seen = double.NegativeInfinity };
                    s.Seen = Math.Max(s.Seen, prompted);
                    if (double.IsNegativeInfinity(s.Seen) && busy && stamp > 0) s.Seen = now - Math.Max(0, ms - stamp) / 1000.0;
                    if (now - s.Seen >= idleGone) { skip[id] = now + 20; continue; }
                    pet = Pick();
                    s.Start = now - Math.Max(0, ms - asked) / 1000.0; s.EventAt = now;
                    pet.sessions.Add(s); pet.lastActive = now;
                    if (busy && s.Choice.Text.Length > 0) s.Hold("choose", s.Choice, now);
                }
                if (!s.Following) { string log = LogOf(id); if (log != null) { s.Follow(log); s.CatchUp(); } }
                s.Listed = true; s.Asked = asked; s.Host = Txt(j, "hostSessionId");
                // Prefer explicit CLI/Desktop metadata over the presence of a host identifier.
                s.Identify(Txt(j, "entrypoint"), cwd);
                if (s.EntryPoint.Length == 0) s.Cli = s.Host.Length == 0;
                s.Seen = Math.Max(s.Seen, Math.Max(s.ActivityAt(now), prompted));
                int pid = (int)Num(j, "pid");
                if (s.Closed && s.EndedPid == pid && s.Seen <= s.EndedAt) continue;
                if (s.Closed && s.Cli && now - s.OpenedAt < 30 && !busy && !quiet &&
                    pet.atHome && pet.Pending() == null && pet.Want0() == null && pet.todo.Count == 0)
                    pet.todo.Enqueue("wink");
                if (s.Closed || s.Pid != pid) { s.WinAt = -99; s.Win = IntPtr.Zero; s.OpenedAt = -99; }
                s.Closed = false; s.Pid = pid;
                string name = Txt(j, "name");
                if (name.StartsWith("scratch-") || name == s.Project || name.Length == 0 || (s.Cli && Txt(j, "nameSource") != "user"))
                {
                    s.FindName(now);
                    name = s.Named.Length > 0 || name.StartsWith("scratch-") || name == s.Project ? s.Named : name;
                }
                if (name.Length > 0 || fresh) s.Title = name;
                if (stamp != s.Stamp)
                {
                    s.Stamp = stamp; s.IdleAt = 0;
                    if (busy && !s.Working) { s.Working = true; s.ResumeCompactionNotice(now,false); s.Free(); pet.walking = false; pet.todo.Clear(); if (!fresh) { s.Start = now; s.Reset(); } } else if (!busy && s.Working) s.IdleAt = now + 2;
                }
                if (!s.CompactPending && s.IdleAt > 0 && now >= s.IdleAt) { s.IdleAt = 0; if (s.Working) pet.Finish(s); }   // 已经停了，但没收到「完成」信号：也算做完
            }
            foreach (Pet q in All) { foreach (Session x in q.sessions) if (x.Cli && x.Listed && !open.Contains(x.Id)) x.Shut(); q.sessions.RemoveAll(x => x.Listed && !x.Cli && !open.Contains(x.Id)); }   // 会话关掉了；终端里的先留着
            FindClosed(open);
        }

        static void Route(string cmd, string id, string project, string task, string msg, string log, string cwd = "", string entry = "", long signalTicks = 0)
        {
            if (cmd == "hello") { ShowPets(); return; }
            if (debug && cmd == "dump") { foreach (Pet q in All) q.Dump(); return; }
            // t:on:<窗口标题>:<第几只>:<离左边多远>  直接站到这个窗口上；t:film:<名字>:<几格>:<隔几毫秒>:<第几只>
            if (debug && cmd.StartsWith("t:on:")) { string[] a = cmd.Split(':'); Pet q = All[int.Parse(a[3])]; foreach (Win w in Win.Seen(Now + 1)) { StringBuilder b = new StringBuilder(128); Native.GetWindowText(w.H, b, 128); if (b.ToString() != a[2]) continue; q.EndGrip(); q.Perch(w, w.R.Left + int.Parse(a[4])); q.fly.Settle(q.Home()); q.lagN = 0; q.lagSum = q.lagMax = 0; Log("   #" + q.slot + " stands on " + a[2]); return; } Log("   no window " + a[2]); return; }
            if (debug && cmd == "t:props") { Log("   things standing around: " + Prop.All.Count + ", another snowman here would be " + (All[0].Blocked("snowman") ? "refused" : "fine")); return; }
            if (debug && cmd == "t:top") { foreach (Pet q in All) Native.SetWindowPos(q.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); Log("   partial updates refused so far: " + partial); return; }
            if (debug && cmd.StartsWith("t:film:")) { string[] a = cmd.Split(':'); film = new Film { Who = All[int.Parse(a[5])], Name = a[2], Left = int.Parse(a[3]), Gap = int.Parse(a[4]) / 1000.0 }; return; }
            if (debug && cmd.StartsWith("t:")) { Pet q = All[0]; if (cmd.StartsWith("t:mouse:")) { string[] a = cmd.Split(':'); fakeMouse = new Point((int)(q.HomePx()) + int.Parse(a[2]), (int)(q.Home().Y * F) - int.Parse(a[3])); return; } if (cmd == "t:click") { q.cur = null; q.clickAt = Now; q.watchUntil = Now + 14; q.chase = true; return; }
                if (cmd == "t:menu") { q.FillMenu(); q.Shot(q.menu, "menu.png"); int n = 0; foreach (ToolStripItem it in q.menu.Items) { ToolStripMenuItem mi = it as ToolStripMenuItem; if (mi != null && mi.HasDropDownItems && n < 2) q.Shot(mi.DropDown, "menu" + ++n + ".png"); } return; }
                if (cmd.StartsWith("t:keep:")) { foreach (Pet z in All) foreach (Session x in z.sessions) if (x.Id == cmd.Substring(7) && File.Exists(z.bubble.DebugFile)) File.Copy(z.bubble.DebugFile, Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "keep-" + x.Id + "-" + (int)(Now * 10) + ".png"), true); return; } if (cmd == "t:go" || cmd == "t:phone") { forceGo = cmd == "t:go"; return; } if (cmd.StartsWith("t:near:")) { fakeMouse = new Point(-9000, -9000); foreach (Pet z in All) foreach (Session x in z.sessions) if (x.Id == cmd.Substring(7)) fakeMouse = new Point((int)z.HomePx(), (int)(z.Home().Y * F) - 10 * K); return; } if (cmd.StartsWith("t:tap:")) { foreach (Pet z in All) foreach (Session x in z.sessions) if (x.Id == cmd.Substring(6)) { z.bubble.Clicked(); return; } return; } if (cmd == "t:old") { foreach (Pet z in All) foreach (Session x in z.sessions) x.PendAt -= 660; return; } if (cmd.StartsWith("t:front:")) { fakeFront = cmd.Substring(8); return; } if (cmd.StartsWith("t:click:")) { foreach (Pet z in All) foreach (Session x in z.sessions) if (x.Id == cmd.Substring(8)) { z.down = true; z.dragging = false; z.PokeDown(); z.Drop(); return; } return; } if (cmd.StartsWith("t:dbl:")) { foreach (Pet z in All) foreach (Session x in z.sessions) if (x.Id == cmd.Substring(6)) { jumped = -9; for (int i = 0; i < 2; i++) { z.down = true; z.dragging = false; z.PokeDown(); z.Drop(); } return; } return; } if (cmd.StartsWith("t:multi:")) { for (int i = int.Parse(cmd.Substring(8)); i > 0; i--) { q.down = true; q.dragging = false; q.PokeDown(); q.Drop(); } return; } if (cmd.StartsWith("t:shot:")) { using (Bitmap b = Look.Thumb(q.art.Px, Canvas.W, Canvas.H, 300, 240)) b.Save(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "shot-" + cmd.Substring(7) + ".png")); return; }
                if (cmd == "t:poke") { q.down = true; q.dragging = false; q.PokeDown(); return; } if (cmd == "t:unpoke") { q.Drop(); return; } if (cmd == "t:lurk") { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   peek " + q.StartPeek(400 * K) + "\r\n"); return; }
                if (cmd.StartsWith("t:hat:")) { string hat = cmd.Substring(6); if (Art.Hat(hat) != null) q.WearHat(hat); return; }
                if (cmd.StartsWith("t:act:")) {
                    string[] args=cmd.Split(':'); string an=args[2]; int slotNumber;
                    if(args.Length>3 && int.TryParse(args[3],out slotNumber)){
                        q=All.Find(p=>p.slot==slotNumber); if(q==null)return;
                    }
                    q.CancelVisit(); q.todo.Clear(); q.trip = null; q.held = false; q.cur = null; q.nextIdle = Now + 60; if (an == "race" || an == "skate" || an == "sweep") { bool go = q.StartTrip(an); File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   trip " + an + " " + go + " from " + (int)q.tripA + " to " + (int)q.tripB + "\r\n"); } else q.todo.Enqueue(an); return; }
                if (cmd == "t:pic") { using (Bitmap b = Look.Thumb(q.art.Px, Canvas.W, Canvas.H, 300, 240)) b.Save(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "pic-" + (q.cur == null ? "none" : q.cur.Name) + ".png")); File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   " + (q.cur == null ? "none" : q.cur.Name) + " shift " + q.Shift() + " perched " + (q.perch != IntPtr.Zero) + "\r\n"); return; }
                if (cmd == "t:focus") focusEnd = Now + 4; else if (cmd == "t:remind") { alarmUntil = 0; breakEnd = 0; remind.Add(new double[] { Now + 1, 10 }); } else if (cmd == "t:rub") { alarmUntil = 0; for (int i = 0; i < 6; i++) q.Rub(100 + i % 2 * 40); } else if (cmd == "t:quiet") quiet = !quiet; else if (cmd == "t:fish") foreach (Pet p in All) p.nextFish = 0.01; return; }
            if (debug && cmd == "up") { foreach (Pet q in All) { bool ok = q.GoUp(); File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   #" + q.slot + " up " + ok + " to " + (int)q.HomePx() + "," + (int)(q.Home().Y * F) + "\r\n"); } return; }
            if (debug && cmd == "walk") { foreach (Pet q in All) { q.StartWalk(); File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   #" + q.slot + " walks " + q.walking + " from " + (int)q.HomePx() + " to " + (int)q.walkTo + " (placed at " + (int)q.anchor + ")\r\n"); } return; }
            if (debug && cmd.StartsWith("letgo:")) { string[] a = cmd.Split(':'); Pet q = All[int.Parse(a[1])]; q.fly.Carry(new V(int.Parse(a[2]) / F, int.Parse(a[3]) / F), new V(0, 0)); q.LetGo(new V(int.Parse(a[4]), 0)); File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dump.txt"), "   gear " + q.fly.Gear + " will stay at " + (int)q.HomePx() + "," + (int)(q.Home().Y * F) + (q.perch != IntPtr.Zero ? " on a window" : " on the taskbar") + "\r\n"); return; }
            if (id.Length == 0) return;
            Pet pet = null; Session s = null;
            foreach (Pet q in All) foreach (Session x in q.sessions) if (x.Id == id) { pet = q; s = x; }
            double now = Now;
            if(cmd=="agent-start" || cmd=="agent-stop")
            {
                if(msg.Length==0 || gone.Contains(id))return;
                if(s==null)
                {
                    if(cmd=="agent-stop")return;
                    pet=Pick();s=new Session{Id=id,Project=project,Seen=now,EventAt=now,Start=now};
                    s.Identify(entry,cwd);s.Follow(log);s.CatchUp();
                    pet.sessions.Add(s);
                }
                pet.AgentEvent(s,msg,cmd=="agent-start",signalTicks,now);
                return;
            }
            if (cmd == "end")
            {
                // SessionEnd can arrive before the 2-second process scan, or after the registry file vanished.
                // Closing a terminal is not a user request to discard the conversation.
                if (msg == "clear" || gone.Contains(id)) { gone.Add(id); if (s != null) pet.sessions.Remove(s); return; }
                if (s == null || !s.Listed || s.EntryPoint.Length == 0)
                {
                    Session history = ReadHistory(id, string.IsNullOrEmpty(log) ? LogOf(id) : log, now);
                    if (s == null)
                    {
                        if (history == null || now - history.Seen >= idleGone) { nextScan = 0; return; }
                        history.Identify(entry, cwd);
                        if (!history.Cli || history.Cwd.Length == 0) return;
                        pet = Pick(); s = history; pet.sessions.Add(s);
                    }
                    else if (history != null)
                    {
                        s.Identify(history.EntryPoint, history.Cwd);
                        s.Seen = Math.Max(s.Seen, history.Seen);
                    }
                }
                s.Identify(entry, cwd);
                if (s.Cli) { s.Shut(now); return; }
                // Keep unknown IDs eligible for closed-CLI discovery when the transcript arrives late.
                if (s.EntryPoint.Length == 0) nextScan = 0;
                else gone.Add(id);
                pet.sessions.Remove(s);
                return;
            }
            if (cmd == "postcompact")
            {
                if (s != null) s.EndCompact(now,signalTicks);
                return;
            }
            if (cmd == "precompact" && msg != "manual" && (msg != "auto" || s == null || !s.Working)) return;
            if (cmd == "thinking") { gone.Remove(id); skip.Remove(id); }
            else if (gone.Contains(id) || (s != null && s.Closed)) return;
            if (s == null) { pet = Pick(); s = new Session { Id = id }; pet.sessions.Add(s); }
            bool firstLog = !s.Following;
            s.Follow(log);
            if (firstLog && s.Following && (cmd == "precompact" || cmd == "thinking" || (entry.Length == 0 && s.EntryPoint.Length == 0))) s.CatchUp();
            s.Identify(entry, cwd);
            if (cmd == "precompact")
            {
                if (msg == "manual") { s.Seen = now; s.Free(); pet.lastActive = now; }
                s.BeginCompact(msg, now,signalTicks);
                if (s.CompactPending) { pet.special = null; pet.specialSession = null; pet.fish = null; }
                return;
            }
            if (cmd == "thinking") { s.Closed = false; s.ResumeCompactionNotice(now,firstLog); }
            pet.lastActive = now; if (cmd != "attention" || s.Seen == 0) s.Seen = now;
            if (project.Length > 0) s.Project = project; if (task.Length > 0) s.Task = task;
            if (cmd == "thinking") { if (s.CompactPending) s.CancelCompact(); if (!s.Working) { s.Start = now; s.Reset(); } s.EventAt = now; s.Free(); s.Working = true; pet.todo.Clear(); pet.sayUntil = 0; pet.walking = false; }
            else if (cmd == "done")
            {
                pet.Finish(s);
            }
            else if (cmd == "attention")
            {
                Match m = Regex.Match(msg, "permission to use (.+?)\\.?$", RegexOptions.IgnoreCase); bool ask = msg.IndexOf("permission", StringComparison.OrdinalIgnoreCase) >= 0;
                if (ask) {
                    string tool = Signal.Clip(m.Groups[1].Value, 20);
                    s.Hold("choose", m.Success ? new Ui.Phrase("快来！想用 " + tool + "，等你点头", "Allow " + tool + "?") : new Ui.Phrase("快来！等你点个头", "Waiting for approval"), now);
                    pet.sayUntil = 0;
                }
                else if (msg.IndexOf("waiting for your input", StringComparison.OrdinalIgnoreCase) >= 0) { if (s.Pend.Length == 0 && !s.Working && !Viewing(s)) { s.Hold("ask", new Ui.Phrase("喂~轮到你啦", "Your turn!"), now); s.GenericWait=true; s.PendSmall = true; } }
                else pet.Say(Label(s, "\n") + Signal.Clip(msg.Length > 0 ? msg : Ui.T("需要你看一下", "Please take a look"), 40), 8, "call");
            }
        }
        // 新会话：先找闲着的，没有就新来一只；满了就换掉最久没动静的，都在忙就跟活最少的挤一挤
        static Pet Pick()
        {
            // The main form owns the tray and message loop. Reuse it if a session arrives mid-departure.
            if (All[0].leaving) { All[0].FinishDeparture(); }
            foreach (Pet p in All) if (p.sessions.Count == 0 && !p.leaving) return p;
            for (int i = 1; i < MAX; i++) { bool used = false; foreach (Pet p in All) used |= p.slot == i; if (!used) { Pet n = new Pet(i, FreeSpot()); if (!trayHidden) n.Show(); return n; } }
            Pet best = null; double seen = double.MaxValue;
            foreach (Pet p in All) { bool busy = false; double t = double.NegativeInfinity; foreach (Session s in p.sessions) { busy |= s.Working || Mini.HasActive(s); t = Math.Max(t, s.Seen); } if (!p.leaving && !busy && t < seen) { seen = t; best = p; } }
            if (best != null) { best.sessions.Clear(); return best; }
            foreach (Pet p in All) if (!p.leaving && (best == null || p.sessions.Count < best.sessions.Count)) best = p;
            return best;
        }
        // 第一个没人站着的位置（你把别的拖到那儿去了就跳过）
        static int FreeSpot()
        {
            string scr = Find(mainScreen).DeviceName;
            for (int i = 1; i < MAX; i++) { double x = SpotX(i); bool taken = false; foreach (Pet p in All) taken |= !p.leaving && p.HomeScreen().DeviceName == scr && Math.Abs(p.HomePx() - x) < Gap * 0.6; if (!taken) return i; }
            return rnd.Next(1, MAX);
        }
        void ExpireSessions(double now)
        {
            if (down || leaving || fadeAt >= 0) return;
            if (sessions.RemoveAll(s => now - s.Seen >= idleGone) == 0 || sessions.Count != 0) return;
            Hush();
            if (InSand)
            {
                fadeAt = now;
                if (debug) Log("   #" + slot + " expired in sand, fades away");
            }
            else
            {
                if (debug) Log("   #" + slot + " expired above ground, flies away");
                GoAway();
            }
        }
        void GoAway()
        {
            if (leaving) return;
            CancelVisit();
            EndGrip(); EndHang(); Hush(); EndJob(); letters.Clear(); todo.Clear();
            cur = null; walking = false; peek = 0; trip = null;
            leaving = true; atHome = false; fly.FlyAway();
        }

        void FinishDeparture()
        {
            if (!Main) { Close(); return; }
            leaving = false; fadeAt = -1; alpha = 255; away = true;
            EndGrip(); EndHang(); Busted(); Hush(); perch = IntPtr.Zero; Track();
            Stay(HomeScreen(), HomePx()); Visible = false;
            timer.Interval = 250;
        }

        static string Label(Session s, string end)
        {
            string p = s.Title.Length > 0 ? Signal.Clip(s.Title, 16) : s.Project.StartsWith("scratch-") ? "" : Signal.Clip(s.Project, 14), t = Signal.Clip(s.Task, 16);   // 没选文件夹的会话：临时目录名没有意义
            string l = p.Length > 0 ? p : t; return l.Length > 0 ? (s.Cli ? Ui.T("终端 · ", "Terminal · ") : "") + l + end : "";
        }
        static string Dur(double s) { int n = (int)s; return n < 60 ? n + Ui.T(" 秒", "s") : n < 3600 ? n / 60 + Ui.T(" 分 ", "m ") + n % 60 + Ui.T(" 秒", "s") : n / 3600 + Ui.T(" 小时 ", "h ") + n % 3600 / 60 + Ui.T(" 分", "m"); }
        void Say(string t, double secs) { Say(t, secs, "heart"); }
        void Say(string t, double secs, string icon) { say = t; sayUntil = Now + secs; sayIcon = icon; }
        Session Calling() { Session s = Pending(); return s != null && s.Pend == "choose" && (Now - s.PendAt < 45 || Now < nearUntil) ? s : null; }   // 一开始一直招呼，之后隔一会儿招呼一次
        Session Busy() { Session b = null; foreach (Session s in sessions) if (s.Working && s.Pend != "choose" && (b == null || s.Seen > b.Seen)) b = s; return b; }

        // 现在该一直做的动作：招呼你 > 思考 / 用笔记本 > 打瞌睡
        // 离最后一次用快满一小时了（55 分钟）：刨个坑把自己埋进沙里，只露眼睛；你又来说话就蹦出来，过期了就淡出消失
        bool Burying() { if (fadeAt >= 0) return InSand; if (sessions.Count == 0 || down || leaving) return false; double a = 1e18; foreach (Session s in sessions) { if (s.Working) return false; a = Math.Min(a, Now - s.Seen); } return a > idleGone * 55 / 60; }
        bool InSand { get { return cur != null && cur.Name == "sand"; } }
        string Want() { string w = Want0(); if (w==null && approaching) return "walk"; if (w == null && peek == 0 && trip == null && Burying()) { walking = false; return "sand"; } return w ?? (trip != null ? trip : walking ? "walk" : todo.Count == 0 && Now < napUntil ? "snooze" : null); }   // 没在干活：自由活动，困了就打个盹
        string Want0()
        {
            if (Calling() != null || (Main && Now < alarmUntil)) return "call";
            if (job != null) return job.Act; if (Now < actUntil) return actName;   // 在传消息 / 在听、在看信
            if (SleepingSession() != null) return "blanket";
            Session b = Busy();
            string extra = CurrentSpecial(b);
            if (extra != null) return extra;
            if (b != null)
            {
                // 干活：动作跟着会话此刻在做的事走，每个至少做两秒，免得闪来闪去
                string a = b.ActAt(Now); if (a != workAct && Now - workSince >= 2.2) { workAct = a; workSince = Now; }
                return fish == null && Now - b.ReportAt < 3 ? "wave" : fish ?? workAct;   // 有进展：举手汇报
            }
            if (Main && focusEnd > 0 && todo.Count == 0 && (cur == null || cur.Name != "meditate")) return "read";   // 专注时间：陪你看书
            return null;
        }
        string BubbleIcon()
        {
            if (Main && Now < alarmUntil) return "clock";
            if (Pending() == null && SleepingSession() != null) return "zzz";
            if (Pending() == null && ResultSession() != null) return "gauge";
            if (Now < sayUntil) return sayIcon; Session u = Pending(); if (u != null) return PendIcon(u); Session b = Busy();
            if (b != null && Now - b.ReportAt < 7) return "report"; if (b != null) return fish != null || Now < caughtUntil ? "fish" : workAct == "look" || workAct == "coffee" ? "think" : workAct; return Main && focusEnd > 0 ? "clock" : "heart";
        }
        string sayIcon = "heart"; double muteUntil;
        string BubbleText()
        {
            if (Main && Now < alarmUntil) return alarm.Text;
            if (Now < muteUntil) return "";
            if (Pending() == null)
            {
                Session sleep = SleepingSession(), result = ResultSession();
                if (sleep != null) return Label(sleep,"\n") + Ui.T("正在压缩上下文，眯一会儿…","Compacting context. Nap time…");
                if (result != null)
                {
                    string title = result.Precomputed ? Ui.T("闲置自动压缩","Idle compaction") : Ui.T("上下文压缩","Context compacted");
                    return Label(result," · ") + title + "\n" + result.CompactResult();
                }
            }
            if (Now < sayUntil) return say;
            Session u = Pending(); if (u != null) return PendLine(u);
            Session b = Busy(); int n = 0; foreach (Session s in sessions) if (s.Working) n++;
            if (b != null) { string dur = Now - b.Start >= 20 ? Dur(Now - b.Start) : ""; if (b.StepNo.Length > 0) dur = b.StepNo + (dur.Length > 0 ? " · " + dur : ""); string l = Label(b, dur.Length > 0 ? " · " + dur + "\n" : "\n"); return (l.Length > 0 ? l : dur.Length > 0 ? dur + "\n" : "") + WorkLine(b) + (n > 1 ? Ui.T("（共 ", " (") + n + Ui.T(" 个会话）", " sessions)") : ""); }
            if (Main && focusEnd > 0) return Ui.T("专注中 ", "Focusing · ") + TimeLeft(focusEnd);
            if (Now < hoverUntil && sessions.Count > 0)
            {
                Session s = Mine();
                double idle = Now - s.Seen;
                if (s.Closed)
                {
                    int left = Math.Max(1, (int)Math.Ceiling((idleGone - idle) / 60));
                    return Label(s, "\n") + (InSand ? Ui.T("我在沙里再等你 ", "I'll wait in the sand for ") :
                        Ui.T("窗口关了，我再等你 ", "Terminal closed. I'll wait ")) + left + Ui.T(" 分钟", " min");
                }
                if (InSand) return Label(s, "\n") + Ui.T("我在沙里眯一会儿", "Taking a little sand nap");
                if(cur!=null && Talk.Has("free:"+cur.Name))
                    return Label(s,"\n")+Remark("free:"+cur.Name);
                int m = (int)(idle / 60);
                return Label(s, "\n") + (m < 1 ? Ui.T("刚忙完，歇会儿", "All done. Taking a break!") : Ui.T("光明正大摸鱼 ", "On a break for ") + m + Ui.T(" 分钟", " min"));
            }
            return "";
        }

        // ---------------- 每一帧
        // 到期时卧沙淡出，否则飞走。主宠保留消息循环，有新会话时再回来。
        double fadeAt = -1; int alpha = 255, shownAlpha = 255; bool away;
        void ComeBack() { away = false; Visible = !hiddenFull; force = true; atHome = false; cur = null; timer.Interval = 15; V h = Home(); fly.Carry(new V(h.X, World().Top + 90), new V(0, 0)); fly.Release(new V(0, 0)); if (debug) Log("   #" + slot + " comes back"); }
        bool busyTick;
        void Tick() { if (busyTick || IsDisposed) return; busyTick = true; try { Tick1(); } finally { busyTick = false; } }
        void Tick1()
        {
            double now = Now, dt = Math.Min(0.05, now - last); last = now;
            if (Main && now >= nextPoll) { nextPoll = now + 0.25; Poll(); Clocks(); PollUpdates(now); PollSupport(now); }
            if (IsDisposed) return;
            if (trayHidden) { if (leaving || (fadeAt >= 0 && sessions.Count == 0)) FinishDeparture(); return; }
            if (away) { if (sessions.Count > 0 || now < alarmUntil || focusEnd > 0) ComeBack(); else return; }
            if (fadeAt >= 0)
            {
                double t = (now - fadeAt) / 2.6; if (sessions.Count > 0 || down) { fadeAt = -1; alpha = 255; force = true; }
                else if (t < 1) { alpha = (int)(255 * (1 - t * t)); force = true; if (timer.Interval != 15) timer.Interval = 15; }
                else { FinishDeparture(); return; }
            }
            CheckPerch(now, dt);
            if (now >= nextFull) { nextFull = now + 1; bool f = !down && FullscreenOnHome(); if (f != hiddenFull) { hiddenFull = f; Visible = !f; force = true; if (f) { EndHang(); bubble.Put("", "", 0, 0, dpi, Rectangle.Empty); } } }
            if (hiddenFull) { EndGift(); CancelVisit(); if (leaving) FinishDeparture(); return; }
            if (grip > 0) { if (leaving || dragging) EndGrip(); else { GripTick(now, dt); return; } }
            if (hang > 0 && !leaving) { HangTick(now, dt); return; }
            if (leaving && fly.At.Y * F < SystemInformation.VirtualScreen.Top - 24 * K) { FinishDeparture(); return; }
            if (dragging || leaving || !fly.IsHome)
            {
                if (atHome) { EndGift(); CancelVisit(); atHome = false; cur = null; bubble.Put("", "", 0, 0, dpi, Rectangle.Empty); }
                if (timer.Interval != 15) timer.Interval = 15;
                int steps = Math.Max(1, (int)Math.Ceiling(dt * 120)); for (int i = 0; i < steps; i++) fly.Step(dt / steps);
                art.Draw(fly, false); art.Wear(Art.Hat(wear)); Present(); return;
            }
            if (!atHome) { atHome = true; force = true; fly.Puffs.Clear(); timer.Interval = 30; nextIdle = now + 2 + rnd.NextDouble() * 4; if (dropped == 2 && !quiet && Pending() == null && Want0() == null) todo.Enqueue("startle");
                if (dropped > 0 && rnd.Next(100) < 55) Say(Talk.Say(dropped == 1 ? "fell" : dropped == 2 ? "gone" : "phew", ""), 2.2, dropped == 3 ? "heart" : "dizzy"); dropped = 0; }
            V h = Home(); if (Math.Abs(h.X - fly.At.X) > 0.01 || Math.Abs(h.Y - fly.At.Y) > 0.01) { fly.At = h; force = true; }
            if (Watching) Watch(now);
            if (hang > 0) return;
            if (walking && Want() == "walk")
            {
                double x = HomePx(), step = (Watching ? 42 : peek > 0 ? 34 : 15) * K * dt, to; to = (perch != IntPtr.Zero ? perchR.Left : HomeScreen().WorkingArea.Left) + walkTo; walkLeft = to < x;
                if (walkRel != perch || Math.Abs(to - x) <= step + 1) walking = false; else { SetX(x + (walkLeft ? -step : step)); fly.At = h = Home(); force = true; }
            }
            if (cur == null)
            {
                Point c = Mouse; double ex = c.X - h.X * F, ey = c.Y - (h.Y * F - 14 * K); bool near = Watching && Math.Abs(ex) < 320 * K; int lx = near && Math.Abs(ex) > 12 * K ? Math.Sign(ex) : 0, ly = near && ey < -40 * K ? -1 : 0;
                if(exchange!=null)lx=exchange.Leftward?1:-1;
                if (lx != art.LookX || ly != art.LookY) { art.LookX = lx; art.LookY = ly; force = true; }   // 点过它以后，眼睛跟着鼠标
            }
            if (cur == null) { if (now > nextBlink + 0.13) nextBlink = now + 1.6 + rnd.NextDouble() * 4.2; bool blink = now >= nextBlink; int breath = (now + slot * 0.83) % 2.9 < 1.05 ? 1 : 0; if (blink != art.Blink || breath != art.Breath) { art.Blink = blink; art.Breath = breath; force = true; } }
            if (now >= nextWear && Want0() == null) Dress();
            Fish(now); Travel(now, dt); Peek(); Deliver(now, dt);
            VisitTick(now,dt);
            Act(now);
            double pk = PokeTime(now); if(poofs.RemoveAll(p => now - p.At >= Canvas.PoofSeconds)>0) force=true;
            bool dip = now < dipUntil && pk < 0 && now >= grumpUntil; if (dip != dipped) { dipped = dip; force = true; } if (pk >= 0 || pops.Count > 0 || poofs.Count > 0 || now < grumpUntil) force = true;
            if (film != null && film.Who == this) force = true;
            if (force)
            {
                if (pk >= 0) art.DrawPoke(pk); else if (now < grumpUntil) art.DrawGrump(); else if (dip) art.DrawFrame(Dip, false);
                else if (cur != null) { art.DrawFrame(CurrentPose(), Mirrored(cur.Name), cur.Name != "lurk", cur.Name == "snooze"); if (perch != IntPtr.Zero && (cur.Name == "sit" || cur.Name == "fishing")) art.Dangle(idx, cur.Name == "fishing"); } else art.Draw(fly, true,GiftClaw);
                art.Wear(Art.Hat(wear)); foreach (Smoke p in poofs) if (now >= p.At) art.Poof(p.Box, p.Flip, (now - p.At) / Canvas.PoofSeconds);
                DrawBits(now, 0, 0);
                Present();
            }
            int beat = approaching || (cur != null && CompanionCatalog.CompanionNames.ContainsKey(cur.Name)) || trip != null || job != null || walking || pk >= 0 || pops.Count > 0 || poofs.Count > 0 || now < dipUntil || (perch != IntPtr.Zero && now - movedAt < 1) ? 15 : 30; if (timer.Interval != beat) timer.Interval = beat;   // 在动的时候画得勤一点
            int tall = cur != null && Array.IndexOf(Low, cur.Name) < 0 ? 36 : wear != null ? 31 : 19;
            if (DrawSupport((int)Math.Round(h.X * F) + Shift(), (int)Math.Round(h.Y * F) - tall * K, now)) return;
            Session pend = Pending(); bool shows = pend != null && now >= sayUntil && now >= muteUntil && !(Main && now < alarmUntil);
            Point ms0 = Mouse; double ox = ms0.X - h.X * F - Shift(), oy = h.Y * F - ms0.Y; bool over = Math.Abs(ox) < 14 * K && oy > -2 * K && oy < 24 * K && trip == null && job == null; if (over) hoverUntil = Math.Max(hoverUntil, now + 0.4);
            Session mine = Mine();
            bool result = mine != null && mine.ResultUntil > now && pend == null && now >= alarmUntil && SleepingSession() == null;
            bool detail = mine != null && now >= muteUntil && (result || (now >= sayUntil && (now < hoverUntil || (pend != null && now < nearUntil))));
            if (pend != null) Near(h); bool small = shows && !Full(pend); int bob = small ? (int)Math.Round(Math.Sin(now * 2.6) * 1.4) * (int)Math.Max(1, Math.Round(dpi)) : 0;
            bubble.Put(small ? "." : BubbleText(), small ? PendIcon(pend) : BubbleIcon(), (int)Math.Round(h.X * F) + Shift(), (int)Math.Round(h.Y * F) - tall * K + bob, dpi, HomeScreen().WorkingArea, small, small || !detail || result ? "" : (Used(mine) < 0 && mine.Tokens > 0 ? Ui.T("上下文 ", "Context ") + Wan(mine.Tokens) + " · " : "") + (CacheLeft(mine).Length > 0 ? CacheLeft(mine) + (Used(mine) < 0 && mine.Tokens > 0 ? "\n" : " · ") : "") + (pend != null ? Ui.T("点一下打开", "Click to open") : mine.Closed ? Ui.T("双击恢复", "Double-click to resume") : Ui.T("双击打开", "Double-click to open")), shows, small || !detail ? -1 : Used(mine), (int)Math.Round(h.Y * F) + 6 * K + bob);
        }

        // ---------------- 开车、滑冰、扫地：真的跑出去一段再回来
        string trip; double tripA, tripB, tripV; bool tripBack, tripLeft; IntPtr tripOn;
        bool StartTrip(string n)
        {
            if (!OutfitAllows(n)) return false;
            Rectangle w = perch != IntPtr.Zero ? perchR : HomeScreen().WorkingArea; double x = HomePx(), m = 30 * K, far = (n == "race" ? 420 : n == "skate" ? 170 : 34) * K * (0.7 + rnd.NextDouble() * 0.5);
            double right = w.Right - m - x, left = x - w.Left - m; bool goLeft = left > right && right < far || (Math.Min(left, right) > far && rnd.Next(2) == 0); double d = Math.Min(far, goLeft ? left : right); if (d < (n == "sweep" ? 12 : 45) * K) return false;
            trip = n; tripA = x - w.Left; tripB = tripA + (goLeft ? -d : d); tripV = 0; tripBack = false; tripLeft = goLeft; tripOn = perch; walking = false; return true;
        }
        void Travel(double now, double dt)
        {
            if (trip == null) return; if (perch != tripOn || (Want0() != null && fish != trip)) { trip = null; return; }
            if (cur == null || cur.Name != trip || idx < cur.A || idx > cur.B) return;   // 还在上车 / 下车
            Rectangle w = perch != IntPtr.Zero ? perchR : HomeScreen().WorkingArea; double x = HomePx() - w.Left, to = tripBack ? tripA : tripB, left = Math.Abs(to - x), max = (trip == "race" ? 150 : trip == "skate" ? 48 : 9) * K, acc = max * 1.8;
            tripV = Math.Min(Math.Min(max, tripV + acc * dt), Math.Sqrt(2 * acc * left) + 4 * K); tripLeft = to < x; double step = tripV * dt;
            if (left <= step + 0.5) { SetX(to + w.Left); tripV = 0; if (tripBack) { trip = null; if (fish != null) fishEnd = now; } else tripBack = true; } else SetX(x + (tripLeft ? -step : step) + w.Left);
            fly.At = Home(); force = true;
        }

        // ---------------- 会话之间传消息：离得近就走过去说悄悄话，远的掏出手机发一封信，有时候也直接跑过去说
        class Letter { public Pet To; public string Name, From, Text; public int Stage, Side; public double At, Back; public bool Go; public IntPtr On; public string Act { get { return !Go ? "send" : Stage == 1 ? "whisper" : "walk"; } } }
        Letter job; Pet guest; readonly Queue<Letter> letters = new Queue<Letter>(); string actName = ""; double actUntil; bool faceLeft; static bool? forceGo;
        static readonly Dictionary<string, string> names = new Dictionary<string, string>(); static readonly Dictionary<string, double> mailed = new Dictionary<string, double>();
        static string NameOf(Session s) { return s.Title.Length > 0 ? Signal.Clip(s.Title, 16) : s.Project.Length > 0 && !s.Project.StartsWith("scratch-") ? Signal.Clip(s.Project, 16) : Ui.T("隔壁会话", "Nearby session"); }
        void Tell(Session from, string to, string text)
        {
            to = Regex.Replace(to.Trim(), "\\s*\\[[^\\]]*\\]$", ""); Pet pet = null; Session hit = null; foreach (Pet p in All) foreach (Session x in p.sessions) if (x.Host == to || x.Id == to || (x.Title.Length > 0 && x.Title == to)) { pet = p; hit = x; }
            string name; if (hit != null) name = NameOf(hit); else if (!names.TryGetValue(to, out name)) { if (!to.StartsWith("local_")) return; name = ""; }   // 不是会话（自己的小帮手）：不用送信
            if (hit == from || trayHidden || hiddenFull || leaving || letters.Count > 3) return; if (name.Length == 0) name = Ui.T("隔壁会话", "Nearby session"); if (hit != null) mailed[from.Title + "|" + hit.Id] = Now;
            if (debug) Log("   message " + NameOf(from) + " -> " + name + (pet == null ? " (no pet)" : "") + ": " + text); if (pet == this) { Say(Ui.T("传话给「", "Message to ") + name + Ui.T("」\n", "\n") + text, 4, "mail"); return; }
            letters.Enqueue(new Letter { To = pet, Name = name, From = NameOf(from), Text = text.Length > 0 ? text : Ui.T("有事跟你说", "A note for you") });
        }
        // 收到了消息，但发的那边没有小螃蟹（不在这台电脑、或者很久没用了）：信从天上掉下来
        void Got(Session s, string from)
        {
            double t; string key = from + "|" + s.Id; if (mailed.TryGetValue(key, out t) && Now - t < 180) return; mailed[key] = Now; if (trayHidden || hiddenFull || leaving) return; if (debug) Log("   letter from outside: " + from);
            Rectangle v = Screen.FromPoint(new Point((int)HomePx(), (int)(Home().Y * F) - 5)).Bounds; string n = from.Length > 0 && !from.StartsWith("scratch-") ? Signal.Clip(from, 16) : Ui.T("隔壁会话", "Nearby session"); new Mail(K, new PointF((float)HomePx() + 130 * K, v.Top - 20 * K), Head, false, () => Now, () => Receive(n, "")).Show();
        }
        PointF Head() { return new PointF((float)(fly.At.X * F), (float)(fly.At.Y * F) - 24 * K); }
        void Receive(string from, string text)
        {
            if (IsDisposed || trayHidden || hiddenFull || leaving) return; if (atHome && hang == 0) { actName = "mail"; actUntil = Now + 3.1; walking = false; napUntil = 0; } muteUntil = 0; Say(Ui.T("「", "") + from + Ui.T("」来信", " sent a note") + (text.Length > 0 ? "\n" + text : Ui.T("啦~", "!")), 5.5, "mail"); if (debug) Log("   #" + slot + " gets a letter from " + from);
        }
        void EndJob() { if (job == null) return; if (job.To != null && job.To.guest == this) { job.To.guest = null; job.To.muteUntil = 0; } job = null; }
        bool StepTo(double goal, double dt)
        {
            double x = HomePx(); if (cur == null || cur.Name != "walk") return Math.Abs(goal - x) < 2 * K; double step = 66 * K * dt; walkLeft = goal < x; bool there = Math.Abs(goal - x) <= step + 1; SetX(there ? goal : x + (walkLeft ? -step : step)); fly.At = Home(); force = true; return there;
        }
        void Deliver(double now, double dt)
        {
            if (guest != null && (guest.IsDisposed || guest.job == null || guest.job.To != this)) guest = null;
            if (job == null)
            {
                if (letters.Count == 0 || trip != null || peek > 0 || hang > 0 || down || guest != null || Calling() != null || now < actUntil) return; job = letters.Dequeue(); Pet p = job.To; if (p != null && (p.IsDisposed || p.leaving)) p = job.To = null;
                double d = p == null ? 1e9 : Math.Abs(p.HomePx() - HomePx()); job.At = now; job.Back = HomePx(); job.On = perch; walking = false; napUntil = watchUntil = 0;
                bool reach = p != null && p.atHome && p.trip == null && p.peek == 0 && p.hang == 0 && p.job == null && p.guest == null && !p.down && p.perch == perch && (perch != IntPtr.Zero || p.HomeScreen().DeviceName == HomeScreen().DeviceName);
                job.Go = reach && d < 900 * K && (forceGo ?? (!quiet && (d < 1.6 * Gap || rnd.Next(100) < 45))); faceLeft = p != null ? p.HomePx() < HomePx() : rnd.Next(2) == 0; job.Side = faceLeft ? 1 : -1; if (job.Go) { p.guest = this; p.walking = false; p.watchUntil = 0; }
            }
            Pet t = job.To;
            if (job.Go)
            {
                bool lost = t.IsDisposed || t.leaving || !t.atHome || t.perch != perch || perch != job.On;
                if (job.Stage == 0)
                {
                    if (lost || now - job.At > 16) { job.Stage = 2; job.At = now; if (t.guest == this) t.guest = null; return; } if (!StepTo(t.HomePx() + job.Side * 27 * K, dt)) return;
                    job.Stage = 1; job.At = now; faceLeft = t.HomePx() < HomePx(); t.faceLeft = !faceLeft; t.actName = "listen"; t.actUntil = t.muteUntil = now + 4; Say(Ui.T("悄悄告诉「", "Whispering to ") + job.Name + Ui.T("」\n", "\n") + job.Text, 4, "talk"); if (debug) Log("   #" + slot + " whispers to #" + t.slot);
                }
                else if (job.Stage == 1) { if (!lost && now - job.At < 3.8) return; if (!lost) { t.muteUntil = t.actUntil = 0; t.Say(Talk.Say("got", ""), 2, "heart"); t.Pop("heart", 1); } if (t.guest == this) t.guest = null; job.Stage = 2; job.At = now; }
                else if (perch != job.On || now - job.At > 16 || StepTo(job.Back, dt)) EndJob();
                return;
            }
            if (job.Stage == 0)
            {
                if (now - job.At > 5) { EndJob(); return; } if (cur == null || cur.Name != "send" || idx < 10) return; Letter l = job; l.Stage = 1; l.At = now; Say(Ui.T("发给「", "Sending to ") + l.Name + Ui.T("」\n", "\n") + l.Text, 4.5, "mail"); if (debug) Log("   #" + slot + " launches a letter" + (t == null ? " into the sky" : " to #" + t.slot));
                float x = (float)HomePx() + (faceLeft ? -13 : 13) * K, y = (float)(Home().Y * F) - 32 * K, top = Screen.FromPoint(new Point((int)x, (int)y)).Bounds.Top - 40 * K, side = x + (faceLeft ? -260 : 260) * K;
                new Mail(K, new PointF(x, y), t != null ? new Func<PointF>(t.Head) : () => new PointF(side, top), t == null, () => Now, () => { l.Stage = 2; if (t != null) t.Receive(l.From, l.Text); }).Show();
            }
            else if (job.Stage == 2 || now - job.At > 5) EndJob();
        }

        // ---------------- 摸鱼：干活时隔一会儿偷偷玩一下，再装作没事继续干
        string fish; double fishEnd, nextFish, caughtUntil; string line = "", lineKey = ""; double lineAt;
        void Fish(double now)
        {
            if (job != null || guest != null || now < actUntil) return; Session b = Busy(); if (b == null || quiet || b.CompactPending || Calling() != null || CurrentSpecial(b) != null) { fish = null; nextFish = 0; return; }
            if (nextFish == 0) { nextFish = now + 12 + rnd.NextDouble() * 18; return; }
            if (fish != null && trip == fish) fishEnd = Math.Max(fishEnd, now + 0.6);
            if (fish != null && now >= fishEnd) { fish = null; nextFish = now + 18 + rnd.NextDouble() * 25; caughtUntil = now + 2.6; Line("caught", "", now); }
            else if (fish == null && now >= nextFish)
            {
                var pool = new List<string> { "ball", "snack", "music", "bubbles", "dance", "sneeze", "flower", "coffee", "look", "stretch", "race", "phone", "phone", "guitar", "sweep" };
                if (now - b.Start >= 30 && Ready("boba",now,300) && CanShowProp("boba")) pool.Add("boba");
                if (now - b.Start >= 90 && Ready("recharge",now,300) && CanShowProp("recharge")) pool.Add("recharge");
                pool.RemoveAll(n => !OutfitAllows(n) || WouldCoverStation(Art.Anims[n]));
                if (pool.Count == 0) { nextFish = 0; return; }
                fish = pool[rnd.Next(pool.Count)]; if (fish == "flower" && Blocked(fish)) fish = "snack";
                double ms = 0; foreach (Frame f in Art.Anims[fish].F) ms += f.Ms; fishEnd = now + ms / 1000 + (workAct == "laptop" ? 0.9 : 0.1); if ((fish == "race" || fish == "sweep") && !StartTrip(fish)) fish = "snack"; Line("fish:" + fish, "", now);
            }
        }
        void Line(string key, string info, double now) { line = Talk.Say(key, info); lineKey = key; lineAt = now; }
        string WorkLine(Session b)
        {
            if (Now - b.ReportAt < 7) return b.Report.Text;   // 有进展先汇报
            if (fish != null || Now < caughtUntil) return line;
            string d = b.DoingAt(Now); if (d != lineKey || Now - lineAt > 14) { line = Talk.Doing(d); lineKey = d; lineAt = Now; }   // 换了事情就换一句，太久也换一句
            return line;
        }

        // ---------------- 偷看：走出屏幕，从边上探头看一眼，再走回来（那一侧还连着别的屏幕就不玩）
        int peek; double peekFrom; bool peekRight;
        bool Outer(bool right) { Rectangle w = HomeScreen().WorkingArea; Point p = new Point(right ? w.Right + 30 : w.Left - 30, w.Bottom - 30); foreach (Screen s in Screen.AllScreens) if (s.Bounds.Contains(p)) return false; return true; }
        bool CanPeek(double reach, out bool right) { Rectangle w = HomeScreen().WorkingArea; double x = HomePx(); right = w.Right - x < x - w.Left; if (perch != IntPtr.Zero) return false; if (!Outer(right)) right = !right; return Outer(right) && (right ? w.Right - x : x - w.Left) < reach; }
        bool StartPeek(double reach)
        {
            bool right; if (!CanPeek(reach, out right)) return false; Rectangle w = HomeScreen().WorkingArea; peekFrom = HomePx(); SetX(peekFrom); peek = 1; peekRight = right; trip = null;
            walkTo = right ? w.Width + 16 * K : -16 * K; walkRel = IntPtr.Zero; walking = true; return true;
        }
        void Peek()
        {
            if (peek == 0) return; if (Want0() != null || perch != IntPtr.Zero || Watching) { bool lost = peek < 3; peek = 0; walking = false; if (lost) force = true; return; }
            if (peek == 1 && !walking) { peek = 2; Play("lurk", Now); }
            else if (peek == 2 && cur == null) { peek = 3; walkTo = peekFrom - HomeScreen().WorkingArea.Left; walkRel = IntPtr.Zero; walking = true; }
            else if (peek == 3 && !walking) peek = 0;
        }
        void LeaveBehind(int[] px)
        {
            Prop p = new Prop(px, unchecked((int)0xFFD97757), unchecked((int)0xFFBF694D), HomePx(), Home().Y * F, K, perch, perch != IntPtr.Zero ? perchR.Left : 0, () => Now, () => trayHidden || hiddenFull); p.Show(); if (debug) Log("   left something behind at " + (int)HomePx());
        }

        double EdgeGap() { Rectangle w = HomeScreen().WorkingArea; double x = HomePx(); return Math.Min(x - w.Left, w.Right - x); }
        // 偷看的画面要贴着屏幕边
        bool RightEdge() { return peekRight; }
        int Shift() { if (atHome && Now < grumpUntil) return (int)(Now * 24) % 2 == 0 ? K : -K; if (cur == null || cur.Name != "lurk" || !atHome) return 0; Rectangle w = HomeScreen().WorkingArea; return (int)Math.Round((RightEdge() ? w.Right - 27 * K : w.Left + 27 * K) - HomePx()); }
        static readonly string[] Low = { "whisper", "listen", "write", "phone", "sweep", "sit", "helper", "lurk", "laptop", "look", "walk", "read", "coffee", "sneeze", "snack", "dance", "sand" };   // 这些动作不高，气泡贴近一点
        void StartWalk()
        {
            Rectangle w = perch != IntPtr.Zero ? perchR : HomeScreen().WorkingArea; double mid = perch != IntPtr.Zero ? HomePx() : anchor;
            for (int i = 0; i < 12; i++)
            {
                double x = mid + (rnd.NextDouble() * 2 - 1) * 75 * K; if (x < w.Left + 14 * K || x > w.Right - 14 * K || Math.Abs(x - HomePx()) < 18 * K) continue;
                if (Taken(x, perch, 50 * K)) continue;
                walkTo = x - w.Left; walkRel = perch; walking = true; return;
            }
        }
        void Act(double now)
        {
            string want = Want();
            if (want != null && !OutfitAllows(want)) want = null;
            // 对短帧用经过的时间推进，避免把每帧时长向上取整到计时器间隔。
            if (cur != null && now - frameEnd > .2) frameEnd = now;
            while (cur != null && now >= frameEnd)
            {
                idx++; bool keep = cur.Name == want;
                if (keep && cur.B >= 0 && idx > cur.B) idx = cur.A;
                if(idx==cur.Vanish && station==null) Puff(cur.F[idx-1],frameEnd,Mirrored(cur.Name));
                if (idx >= cur.F.Count || (station!=null && cur.Scene!=null && idx>cur.Scene.Rest))
                {
                    if (cur.Name == "flower" || cur.Name == "snowman") LeaveBehind(cur.F[cur.F.Count - 1].Px);
                    if (cur.Name == "dozeBook" && want == null) napUntil = now + 20 + rnd.NextDouble() * 40;
                    if (cur.Name == special) { special = null; specialSession = null; }
                    Cut(now); nextIdle = now + 2 + rnd.NextDouble() * 6; want = Want();
                }
                else frameEnd += Math.Max(1,cur.F[idx].Ms) / 1000.0;
                force = true;
            }
            if (cur != null && cur.Name != want && (want != null || held))
            {
                // 要换动作了：笔记本先收起来，别的直接换
                if (cur.Name == "laptop" || cur.Name == "race" || cur.Name == "sand" || (cur.Name == "blanket" && want != "call"))
                {
                    if (idx <= cur.B)
                    {
                        // 压缩在拉被子途中结束时，从当前姿势反向收起，不跳到熟睡姿势。
                        idx = cur.Name == "blanket" && idx < cur.A ? cur.F.Count - 1 - idx : cur.B + 1;
                        frameEnd = now + cur.F[idx].Ms / 1000.0; force = true;
                    }
                }
                else { if (cur.Name == "snooze" && want == null) todo.Enqueue("stretch"); Cut(now); }   // 睡醒了先伸个懒腰
                if (want == null) held = false;
            }
            if(exchange!=null && cur!=null && cur.Name=="redPacket")exchange.Advance(now);
            if (cur != null) return;
            if (want != null) { held = Play(want, now); }
            else if (todo.Count > 0) { if (Play(todo.Dequeue(), now) && cur.Name == "dizzy") Say(Talk.Say("dizzy", ""), 2.6, "dizzy"); }
            else if (Pending() != null && now >= nextNudge && guest == null && !down && !menu.Visible && peek == 0)
            {
                Session u = Pending(); bool early = now - u.PendAt < 600; nextNudge = now + (now - u.PendAt < 180 ? 18 + rnd.NextDouble() * 14 : early ? 45 + rnd.NextDouble() * 30 : 100);   // 隔一会儿招呼一下
                if (u.Pend == "done") { Play(new string[] { "wave", "wave", "happy" }[rnd.Next(3)], now); Pop("star", 2); } else { Play("call", now); todo.Enqueue("call"); Pop(u.Pend == "ask" ? "huh" : "star", 2); }
            }
            else if (now >= nextIdle && !quiet && exchange==null && guest == null && !Watching && peek == 0 && !down && !menu.Visible)
            {
                List<string> pool = new List<string> { "walk", "walk", "walk", "walk", "look", "look", "look", "up", "up", "up", "wave", "stretch", "dance", "jump", "race", "coffee", "read", "music", "ball", "sneeze", "flower", "bubbles", "snack", "phone", "guitar", "sweep" };
                if (perch != IntPtr.Zero) pool.AddRange(new string[] { "sit", "sit", "sit", "sit", "fishing", "fishing" });   // 站在窗口上：坐下晃腿、钓鱼
                else if (EdgeGap() < 70 * K) pool.AddRange(new string[] { "lurk", "lurk" });   // 靠近屏幕边：躲到外面偷看
                if (DateTime.Now.Month == 12 && DateTime.Now.Day == 31 || DateTime.Now.Month == 1 && DateTime.Now.Day <= 2) pool.AddRange(new string[] { "sparkler", "sparkler", "sparkler" }); int m = DateTime.Now.Month;
                if (m == 12 || m <= 2) { pool.Add("snowman"); pool.Add("skate"); }
                Point ms = Mouse; V me = Home(); if (Math.Abs(ms.X - me.X * F) < 110 * K && me.Y * F - ms.Y > 6 * K && me.Y * F - ms.Y < 95 * K) pool.Add("mouse");   // 鼠标刚好在附近：偶尔自己去抓
                if (now - lastActive > 5 * 60) { pool.Add("snooze"); pool.Add("snooze"); pool.Add("snooze"); }   // 好一会儿没人理它：容易犯困，睡一小会儿再起来玩
                Session wait = Pending(); double age = wait == null ? 0 : now - wait.PendAt;
                if (wait != null)
                {
                    // 等你的时候：先东张西望，久了开始摸鱼，再久就打盹
                    pool = new List<string>(age < 180 ? new string[] { "look", "look", "look", "walk", "walk", "phone", "stretch" } : age < 600 ? new string[] { "phone", "phone", "snack", "coffee", "guitar", "ball", "flower", "music", "read", "walk", "walk", "bubbles", "sweep", "race", "up" } : new string[] { "snooze", "snooze", "snooze", "snooze", "stretch", "phone", "walk", "look", "coffee", "flower", "sweep" });
                    if (perch != IntPtr.Zero) pool.AddRange(new string[] { "sit", "sit", "sit", "fishing" });
                }
                if (wait == null) AddBreaks(pool,now,m);
                else if (age >= 180 && Ready("yawn",now,300)) pool.Add("yawn");
                pool.RemoveAll(candidate => !OutfitAllows(candidate) || !CanShowProp(candidate) ||
                    (candidate != "up" && candidate != "mouse" && WouldCoverStation(Art.Anims[candidate])));
                if (pool.Count == 0) { nextIdle = now + 2; return; }
                string n = pool[rnd.Next(pool.Count)]; if (n == "up") { nextIdle = now + 1; if (perch != IntPtr.Zero && rnd.Next(2) == 0) { Down(HomePx()); return; } if (GoUp()) return; n = "look"; }   // 飞到窗口顶上，或者从窗口上跳伞下来
                if (n == "mouse") { clickAt = now - 1; watchUntil = now + 6; chase = true; return; }
                if ((n == "snowman" || n == "flower") && Blocked(n)) n = "look";   // 旁边已经堆过、种过了
                if (n == "snooze") { if (wait == null && OutfitAllows("dozeBook") && CanShowProp("dozeBook")) { Play("dozeBook", now); return; } napUntil = now + 20 + rnd.NextDouble() * 40; return; } if (n == "walk") { StartWalk(); nextIdle = now + 2 + rnd.NextDouble() * 6; return; }
                if (n == "lurk") { if (!StartPeek(70 * K)) nextIdle = now + 1; return; }
                if (n == "race" || n == "skate" || n == "sweep") { if (!StartTrip(n)) { nextIdle = now + 1; return; } }
                Play(n, now); if (trip == n) held = true;   // 闲着玩的时候不冒气泡
                // 别的闲着的看见了，可能跟着一起玩
                if (n == "wave" || n == "dance" || n == "music" || n == "ball" || n == "jump") foreach (Pet p in All) if (p != this && p.atHome && p.exchange==null && p.cur == null && p.todo.Count == 0 && p.Want() == null && rnd.Next(2) == 0) p.Play(n, now);
            }
        }
        bool held;   // 现在这个动作是「一直做」的那种（不是随便玩一下）
        // 换动作：先蹲一下再起来，手里的东西冒一小团烟，免得一帧之内整个换掉
        class Smoke { public double At; public Rectangle Box; public bool Flip; }
        static readonly Frame Stand = Art.Anims["wave"].F[0], Dip = Art.Anims["wave"].F[4]; readonly List<Smoke> poofs = new List<Smoke>(); double dipUntil = -9, nextBlink; bool dipped;
        bool Mirrored(string n) { return (n=="springScroll" && scrollLeft) || (n=="redPacket" && throwingLeft) || (fromRight && !approaching && station!=null && station.Motion.Name==n) || n == "walk" && walkLeft || n == "lurk" && RightEdge() || (n == trip || n == "race") && tripLeft || (n == "send" || n == "whisper" || n == "listen") && faceLeft; }   // 朝左的动作左右翻过来画
        static bool Smooth(string n) { return n == "walk" || n == "lurk" || n == "look"; }
        void Puff(Frame f, double at, bool flip) { if (cur != null && (cur.Name == "snooze" || cur.Name == "love" || cur.Name == "dizzy" || cur.Name == "whisper" || cur.Name == "listen" || cur.Name == "call")) return; Rectangle b = f.Props; if (b.Width > 2 && b.Height > 2) poofs.Add(new Smoke { At = at, Box = b, Flip = flip }); }
        void Cut(double now)
        {
            EndGift();
            if (station!=null && cur==station.Motion)
            {
                StopStation();
                cur=null; held=false; force=true;
                return;
            }
            if(approaching) StopStation();
            if (cur == null) return; Frame f = cur.F[Math.Min(idx, cur.F.Count - 1)]; if (!Smooth(cur.Name) && f.Differs(Stand.Px) > 40) { dipUntil = now + 0.1; if (cur.Name != "flower" && cur.Name != "snowman" || idx < cur.F.Count) Puff(f, now, Mirrored(cur.Name)); }
            cur = null; force = true;
        }
        // 这个动作要用到的地方，是不是已经摆着雪人或花了
        bool Blocked(string n) { double x = HomePx(), y = Home().Y * F; foreach (Pet p in All) if (p != this && Math.Abs(p.Home().Y * F - y) < 12 && p.HomePx() > x && p.HomePx() - x < 42 * K) return true; foreach (Prop p in Prop.All) if (p.Hits(x + 9 * K, x + 29 * K, y)) return true; return false; }
        bool Play(string n, double now)
        {
            // 排队、跟随其他桌宠、点播都要在开始播放前再次检查。
            Anim anim;
            if (!Art.Anims.TryGetValue(n, out anim) || !anim.Fits(wear)) return false;
            if (LedgeOnly(n) && (perch == IntPtr.Zero || grip > 0)) return false;
            if (GroundOnly(n) && perch != IntPtr.Zero) return false;
            if (n == "blanket" && SleepingSession() == null) return false;
            if(n=="redPacket")return GivePacket(now);
            if(n=="springScroll")
            {
                scrollLeft=!ScrollRoom(false);
                if(scrollLeft && !ScrollRoom(true))return false;
            }
            if (anim.Scene!=null) return StartStation(anim,now);
            if (station!=null) CancelVisit();
            Rectangle need = anim.Need; if (need.Right > 38 && !Smooth(n)) { double x = HomePx(), y = Home().Y * F; bool m = Mirrored(n); double a = x + (m ? Art.Mid - need.Right : need.Left - Art.Mid) * K, b = x + (m ? Art.Mid - need.Left : need.Right - Art.Mid) * K; foreach (Prop p in Prop.All.ToArray()) if (p.Hits(a, b, y)) p.Fade(); }
            StartFrames(anim,0,now);
            return true;
        }
        void StartFrames(Anim anim,int frame,double now)
        {
            if (CompanionCatalog.CompanionNames.ContainsKey(anim.Name)) lastSpecial[anim.Name] = now;
            cur = anim; idx = frame; held = false; force = true;
            if (anim.Scene==null && !Smooth(anim.Name) && atHome && cur.F[frame].Differs(Stand.Px)>25)
            {
                if(now>=dipUntil)dipUntil=now+.1;
                Puff(cur.F[frame],dipUntil-.04,Mirrored(anim.Name));
            }
            if(frame>0)dipUntil=-9;
            frameEnd = Math.Max(now, dipUntil) + cur.F[frame].Ms / 1000.0;
        }

        // 调试：把真正画出来的画面每隔一会儿存一格，拼成一张胶片
        class Film
        {
            public Pet Who; public double Gap, Next; public int Left, Cols = 9; public string Name; readonly List<Bitmap> l = new List<Bitmap>(); const int X = 84, Y = 74, Z = 2;
            public void Shoot(Pet p)
            {
                if (Now < Next) return; Next = Now + Gap; Bitmap b = new Bitmap(X * Z, Y * Z); using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.FromArgb(0x1B, 0x3A, 0x4F)); float ox = (float)(p.fly.At.X * F) - 38 * K, oy = (float)(p.fly.At.Y * F) - 46 * K; Rectangle r;
                    if (p.perch != IntPtr.Zero && Win.Where(p.perch, out r)) { using (SolidBrush w = new SolidBrush(Color.FromArgb(0x5A, 0x6B, 0x78)), t = new SolidBrush(Color.FromArgb(0x8A, 0x9B, 0xA8))) { RectangleF q = new RectangleF((r.Left - ox) / K * Z, (r.Top - oy) / K * Z, r.Width / (float)K * Z, r.Height / (float)K * Z); g.FillRectangle(w, q); q.Height = 16 * Z; g.FillRectangle(t, q); } }
                    else using (SolidBrush w = new SolidBrush(Color.FromArgb(0x30, 0x55, 0x70))) g.FillRectangle(w, 0, (p.HomeScreen().WorkingArea.Bottom - oy) / K * Z, 999, 999);
                    for (int y = 0; y < Y; y++) for (int x = 0; x < X; x++) { int i = Canvas.FX - 38 + x, j = Canvas.FY - 46 + y; if (i < 0 || j < 0 || i >= Canvas.W || j >= Canvas.H) continue; int c = p.art.Px[j * Canvas.W + i]; if ((c >> 24 & 255) > 2) using (SolidBrush q = new SolidBrush(Color.FromArgb(c | unchecked((int)0xFF000000)))) g.FillRectangle(q, x * Z, y * Z, Z, Z); }
                }
                l.Add(b); if (--Left > 0) return; int rows = (l.Count + Cols - 1) / Cols; using (Bitmap o = new Bitmap(Cols * (X * Z + 3), rows * (Y * Z + 3))) { using (Graphics g = Graphics.FromImage(o)) { g.Clear(Color.Black); for (int i = 0; i < l.Count; i++) g.DrawImage(l[i], i % Cols * (X * Z + 3), i / Cols * (Y * Z + 3)); } o.Save(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "film-" + Name + ".png")); } foreach (Bitmap q in l) q.Dispose(); film = null;
            }
        }
        static int partial;
        int lastX = int.MinValue, lastY; static Film film; readonly int[] drawn = new int[Canvas.W * Canvas.H];

        void Present()
        {
            force = false; int w = Canvas.W * K, h = Canvas.H * K, px = (int)Math.Round(fly.At.X * F) - Canvas.FX * K + Shift(), py = (int)Math.Round(fly.At.Y * F) - Canvas.FY * K;
            // 和上一次画的比，只处理变了的那一块；一点没变就只挪位置
            bool whole = dibK != K || !Visible || alpha != shownAlpha; shownAlpha = alpha; int x0 = Canvas.W, y0 = Canvas.H, x1 = -1, y1 = -1; if (whole) { x0 = y0 = 0; x1 = Canvas.W - 1; y1 = Canvas.H - 1; }
            else for (int y = 0, i = 0; y < Canvas.H; y++) for (int x = 0; x < Canvas.W; x++, i++) if (drawn[i] != art.Px[i]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; }
            if (film != null && film.Who == this) film.Shoot(this); if (x1 < 0) { if (px != lastX || py != lastY) Native.MoveTo(Handle, px, py); lastX = px; lastY = py; return; } lastX = px; lastY = py; Array.Copy(art.Px, drawn, drawn.Length);
            if (dibK != K)
            {
                if (dc == IntPtr.Zero) dc = Native.CreateCompatibleDC(IntPtr.Zero);
                Native.BMI bi = new Native.BMI { size = 40, w = w, h = -h, planes = 1, bpp = 32 };
                IntPtr nd = Native.CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0), was = Native.SelectObject(dc, nd);
                if (dib == IntPtr.Zero) old = was; else Native.DeleteObject(dib);
                dib = nd; dibK = K; row = new int[w];
            }
            int n = (x1 - x0 + 1) * K;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0, o = 0; x <= x1; x++) { int c = art.Px[y * Canvas.W + x]; for (int k = 0; k < K; k++) row[o++] = c; }
                for (int k = 0; k < K; k++) Marshal.Copy(row, 0, IntPtr.Add(bits, ((y * K + k) * w + x0 * K) * 4), n);
            }
            if (Native.Refresh(Handle, dc, px, py, w, h, x0 * K, y0 * K, (x1 + 1) * K, (y1 + 1) * K, alpha)) return; if (debug) partial++;
            Native.PT dst = new Native.PT { x = px, y = py }, src = new Native.PT(), sz = new Native.PT { x = w, y = h }; int blend = 0x01000000 | alpha << 16; Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref blend, 2);
        }

        // 家所在的屏幕上有全屏程序（游戏、视频）时躲起来
        bool FullscreenOnHome()
        {
            IntPtr w = Native.GetForegroundWindow(); if (w == IntPtr.Zero) return false; foreach (Pet p in All) if (p.IsHandleCreated && p.Handle == w) return false;
            StringBuilder c = new StringBuilder(64); Native.GetClassName(w, c, 64); string n = c.ToString(); if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd" || n == "Windows.UI.Core.CoreWindow") return false;
            if ((Native.GetWindowLong(w, -20) & 0x80) != 0) return false;   // 截图工具的全屏遮罩不算
            Native.RECT r; if (!Native.GetWindowRect(w, out r)) return false; Rectangle b = HomeScreen().Bounds; return r.l <= b.Left && r.t <= b.Top && r.r >= b.Right && r.b >= b.Bottom;
        }

        // ---------------- 点它：按下马上压扁，松开弹起来，再看情况回应
        class Bit { public string Kind; public double X, Y, Born; }
        double pokeUp = -9, grumpUntil; bool pokeHeld; readonly List<Bit> pops = new List<Bit>(); readonly List<double> pokes = new List<double>();
        bool Solid { get { return atHome && trip == null && peek == 0 && !(cur != null && (cur.Scene!=null || cur.Name=="ingot" || cur.Name=="gift" || cur.Name=="fireworks" || cur.Name=="springScroll" || cur.Name=="redPacket" || cur.Name == "race" || cur.Name == "lurk" || cur.Name == "sand")); } }   // 站着的时候才压得扁
        double PokeTime(double now) { if (!Solid || now < grumpUntil) return -1; if (pokeHeld) return 0; double t = now - pokeUp + 1 / 12.0; return t < 7 / 12.0 ? t : -1; }
        void Pop(string kind, int n) { for (int i = 0; i < n; i++) pops.Add(new Bit { Kind = kind, X = (i % 2 == 0 ? 12 : -17) + rnd.Next(-1, 3), Y = -17 - rnd.Next(0, 5), Born = Now + i * 0.09 }); }
        void DrawBits(double now, int dx, int dy)
        {
            pops.RemoveAll(b => now - b.Born > 0.85);
            foreach (Bit b in pops) { double a = now - b.Born; if (a < 0 || (a > 0.6 && (int)(a * 24) % 2 == 0)) continue; art.Bit(b.Kind, dx + (int)Math.Round(b.X), dy + (int)Math.Round(b.Y - 11 * (1 - Math.Pow(1 - a / 0.85, 2)))); }
        }
        void PokeDown() { if (Solid) { pokeHeld = true; force = true; if (timer.Interval != 15) timer.Interval = 15; } }
        void Clicked()
        {
            double now = Now; if (grip == 2) { hold = 0; Pop("huh", 1); return; }   // 挂着的时候挠它：手一松就掉了
            if (!atHome || leaving) return; pokes.RemoveAll(t => now - t > 2.2); pokes.Add(now); int n = pokes.Count; lastActive = now;
            if (Main && now < alarmUntil) { alarmUntil = 0; Pop("heart", 2); Say(Ui.T("知道啦~", "Got it!"), 1.6); return; }
            if (n == 2 && now - pokes[0] <= SystemInformation.DoubleClickTime / 1000.0 && sessions.Count > 0) { Pop("star", 4); watchUntil = 0; Session go = Mine(); bool shut = go != null && go.Closed, ok = Jump(go); Say(Talk.Say(!ok && go != null && go.Cli ? "noterm" : shut ? "resume" : "pokeOk", ""), !ok ? 4 : 1.8, "heart"); return; }   // 双击：跳到它的会话
            if (n == 1 && (Pending() != null || (now < sayUntil && sayIcon == "done"))) { Open(Mine()); return; }   // 喊你、刚做完：点一下就跳过去
            if (InSand) { Pop("huh", 1); Say(Talk.Say("sand", ""), 2.4, "zzz"); return; }
            if (peek > 0) { Pop("sweat", 2); Say(Talk.Say("pokePeek", ""), 1.8, "anger"); if (peek < 3) { peek = 2; walking = false; cur = null; } return; }
            if (trip != null) { Pop("star", 3); Say(Talk.Say("pokeTrip", ""), 1.6, "report"); return; }
            bool slept = cur != null && cur.Name == "snooze", busy = Want0() != null; walking = false; napUntil = 0;
            if (n >= 6) { pokes.Clear(); watchUntil = 0; todo.Clear(); Pop("star", 4); Say(Talk.Say("poke6", ""), 2.2, "dizzy"); if (!busy) { cur = null; Play("dizzy", now); } return; }
            if (n >= 3) { watchUntil = 0; todo.Clear(); grumpUntil = now + 0.8; Pop("anger", 2); Say(Talk.Say("poke3", ""), 1.6, "anger"); return; }
            if (n == 1 && fish != null && !quiet && Busy() != null && !Busy().CompactPending && Pending() == null)
            {
                fish = "giggle"; fishEnd = now; foreach (Frame frame in Art.Anims[fish].F) fishEnd += frame.Ms / 1000.0;
                Line("fish:giggle","",now); return;
            }
            if (busy) { Pop(n == 1 ? "star" : "sweat", 2); Say(Talk.Say("pokeBusy", ""), 1.8, "heart"); return; }
            if (n==1 && cur!=null && Talk.Has("free:"+cur.Name))
            {
                Pop("star",2); Say(Remark("free:"+cur.Name),2.4,"heart"); return;
            }
            if (slept) { cur = null; force = true; todo.Clear(); todo.Enqueue("stretch"); Pop("huh", 1); Say(Talk.Say("pokeWake", ""), 2, "zzz"); return; }
            Pop(rnd.Next(2) == 0 ? "heart" : "star", n == 1 ? 3 : 2); Say(Talk.Say(n == 1 ? sessions.Count==0 && rnd.Next(4)==0 ? "help" : "poke1" : "poke2", ""), 1.6, "heart");
            if (Watching) { watchUntil = 0; return; }                                                         // 再点一下：不盯着看了
            todo.Clear(); Cut(now); force = true; clickAt = now; watchUntil = now + 12; chase = rnd.Next(100) < 35;   // 开始盯着鼠标，三次里大约有一次会去抓
        }

        // ---------------- 鼠标
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Native.SetForegroundWindow(Handle); menu.Show(Cursor.Position); return; }
            if (e.Button != MouseButtons.Left || leaving) return;
            down = true; dragging = false; downAt = Cursor.Position; grab = new V(fly.At.X * F - downAt.X, fly.At.Y * F - downAt.Y); trail.Clear(); PokeDown();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            hoverUntil = Now + 1.5; Point p = Cursor.Position; if (!down) { Rub(p.X); return; }
            if (!dragging && Math.Abs(p.X - downAt.X) + Math.Abs(p.Y - downAt.Y) < 6) return;
            if (!dragging && grip > 0) { if (grip != 4) grab.Y += depth * K; EndGrip(); }   // 正挂在窗口边上时被拎走
            dragging = true; EndJob(); actUntil = 0; pokeHeld = false; pops.Clear(); peek = 0; walking = false; trip = null; lastActive = Now; trail.Add(new double[] { Now, p.X, p.Y });
            fly.Carry(new V((p.X + grab.X) / F, (p.Y + grab.Y) / F), Speed()); if (timer.Interval != 15) timer.Interval = 15;
        }
        // 在它身上来回蹭：摸摸
        int rubX, rubDir; readonly List<double> rubs = new List<double>();
        void Rub(int x)
        {
            if (Math.Abs(x - rubX) < 2 * K) return; int d = Math.Sign(x - rubX); rubX = x; if (d == rubDir) return; rubDir = d; rubs.Add(Now); rubs.RemoveAll(t => Now - t > 1.3);
            if (rubs.Count < 4 || leaving || !atHome || (cur != null && (cur.Name == "love" || cur.Name == "purr" || cur.Name == "blush"))) return; rubs.Clear(); lastActive = Now; if (trip != null || peek > 0) return; napUntil = 0; walking = false; watchUntil = 0; todo.Clear(); Say(Talk.Say("pat", ""), 1.8, "heart"); if (Want() == null) { Cut(Now); Play(PatReaction(Now), Now); } else Pop("heart", 4);
        }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Drop(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) Drop(); }
        V Speed()
        {
            double now = Now; trail.RemoveAll(t => now - t[0] >= 0.09); if (trail.Count < 2) return new V(0, 0);
            double[] a = trail[0], b = trail[trail.Count - 1]; double dt = Math.Max(0.016, b[0] - a[0]); return new V((b[1] - a[1]) / dt / F, (b[2] - a[2]) / dt / F);
        }
        void Drop()
        {
            if (!down) return; down = false; if (pokeHeld) { pokeHeld = false; pokeUp = Now; }
            if (!dragging)
            {
                Clicked(); return;
            }
            dragging = false;
            if (!quiet && Want0()==null && Pending()==null && Now>=sayUntil && rnd.Next(4)==0)
                Say(Talk.Say("drag",""),2.4,"heart");
            LetGo(Speed());
        }
        // 松手：就在下面落地，以后待在那儿；使劲横着甩就顺着方向滑出去一段再落地
        void LetGo(V v) { LetGo(v, IntPtr.Zero); }
        void LetGo(V v, IntPtr not)
        {
            double x = fly.At.X * F; Screen s = Screen.FromPoint(new Point((int)x, (int)(fly.At.Y * F) - 1)); Rectangle w = s.WorkingArea; v = new V(Math.Max(-1600, Math.Min(1600, v.X)), v.Y);
            x += Flight.Drift(v, w.Bottom / F - fly.At.Y) * F; perch = IntPtr.Zero; Stay(s, Math.Min(Math.Max(x, w.Left + 14 * K), w.Right - 14 * K)); if (Main) Save();
            // 下面有窗口的顶边就落在窗口上，没有就落到任务栏上
            List<Win> l = Win.Seen(Now); Win best = null; for (int i = 0; i < l.Count; i++) if (l[i].H != not && l[i].R.Top >= fly.At.Y * F - 8 * K && Win.Ok(l, i, HomePx(), K) && (best == null || l[i].R.Top < best.R.Top)) best = l[i];
            if (best != null) Perch(best, HomePx());
            if (Math.Abs(v.X) > 1300) { todo.Clear(); todo.Enqueue("dizzy"); }   // 甩得太狠：落地会晕
            fly.Release(v);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            EndGift();
            Mini.CloseFor(this);
            CancelVisit();
            if(Main)Prop.ClearSurfaceItems();
            DisposeTray();
            timer.Stop(); EndJob(); All.Remove(this); perch = IntPtr.Zero; Track(); bubble.Close(); if (dc != IntPtr.Zero) { Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); }
            base.OnFormClosed(e);
        }

        void Shot(ToolStripDropDown d, string name) { d.Size = d.GetPreferredSize(Size.Empty); d.PerformLayout(); using (Bitmap b = new Bitmap(d.Width, d.Height)) { d.DrawToBitmap(b, new Rectangle(Point.Empty, d.Size)); b.Save(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), name)); } }
        // 调试（CLAWD_DEBUG=1 时的 --signal dump）：记下每只的状态，画面存成图
        void Dump()
        {
            string d = Path.GetDirectoryName(Application.ExecutablePath);
            File.AppendAllText(Path.Combine(d, "dump.txt"), string.Format(CultureInfo.InvariantCulture, "{0,6:F1} #{1} x={2:F0} y={10:F0} home={3} leaving={4} hang={11} look={12} trip={13} peek={14} hat={15}{16}{17} anim={5}[{6}] sessions={7} bubble={8} \"{9}\"\r\n",
                Now, slot, fly.At.X * F, atHome, leaving, cur == null ? "-" : cur.Name, idx, sessions.Count, bubble.Visible ? bubble.Box.Width + "x" + bubble.Box.Height : "no", BubbleText().Replace("\n", " / "), fly.At.Y * F, hang, art.LookX + "," + art.LookY, trip ?? "-", peek, wear ?? "-", Pending() == null ? " ctx=" + (Mine() == null ? 0 : Mine().Tokens) + (job != null ? " job=" + job.Act + job.Stage : "") : (job != null ? " job=" + job.Act + job.Stage : "") + " ctx=" + (Mine() == null ? 0 : Mine().Tokens) + " pend=" + Pending().Pend + (Full(Pending()) ? "(full)" : "(small)"), (perch != IntPtr.Zero ? " window" : "") + (grip > 0 ? " grip=" + grip + " depth=" + (int)depth + " sway=" + (int)sway + " hold=" + hold.ToString("0.0", CultureInfo.InvariantCulture) + (oneHand != 0 ? " onehand" : "") : "") + (alpha < 255 ? " alpha=" + alpha : "") + (away ? " away" : "") + (lagN > 0 ? " lag avg " + (lagSum / lagN).ToString("0.0", CultureInfo.InvariantCulture) + " max " + (int)lagMax + " px of " + lagN : "") + (fly.Phase != Phase.Landed && !atHome ? " " + fly.Phase + "/" + fly.Gear : "")));
        }
    }

    static class Program
    {
        static int crashes;
        static void Crash(Exception e) { if (++crashes > 30) return; try { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "crash.txt"), DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        [STAThread]
        static int Main(string[] a)
        {
            if (a.Length > 1 && a[0] == "--signal") { Signal.Send(a[1]); return 0; }
            bool first;
            using (Mutex m = new Mutex(true, "Local\\FlyingClawdPet" + (Environment.GetEnvironmentVariable("CLAWD_DEBUG") == "1" ? "Test" + Environment.GetEnvironmentVariable("CLAWD_TEST") : ""), out first))
            {
                if (!first) { Signal.Send("hello"); return 0; }
                try { if (!Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) Native.SetProcessDPIAware(); } catch (EntryPointNotFoundException) { Native.SetProcessDPIAware(); }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                // 出了小错就记到 crash.txt 里接着跑，别整个退出
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += (s, e) => Crash(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => Crash(e.ExceptionObject as Exception); Pet.Setup();
                Pet firstPet = new Pet(0);
                firstPet.Shown += (sender, e) => {
                    firstPet.ConfirmUpdate(a);
                    if (Environment.GetEnvironmentVariable("CLAWD_DEBUG") != "1")
                        ThreadPool.QueueUserWorkItem(delegate { OneClick.CleanCache(); });
                };
                Application.Run(firstPet); GC.KeepAlive(m);
            }
            return 0;
        }
    }
}
