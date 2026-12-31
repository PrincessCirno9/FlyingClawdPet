// FlyingClawd 桌宠的安装 / 卸载程序。只依赖 Windows 自带的 .NET Framework 4。
// 装到 %USERPROFILE%\FlyingClawd；可选：在 Claude Code 的 settings.json 里加 8 条提醒（先备份，写之前核对其它设置一条不少）、开机启动。
// 测试用：--root <文件夹> 把所有东西都装进这个文件夹；--auto install|uninstall 不弹窗口；--shot <图> 只把窗口画成图
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("FlyingClawd Setup")]

namespace FlyingClawdSetup
{
    // ------------------------------------------------------------------ 东西都放哪儿
    static class Where
    {
        public static string Root;   // 测试时：全部装进这个文件夹
        public static string Home { get { return Root ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
        public static string Dir { get { return Path.Combine(Home, "FlyingClawd"); } }
        public static string Preferences { get { return Path.Combine(Dir, "settings.ini"); } }
        public static string Exe { get { return Path.Combine(Dir, "FlyingClawd.exe"); } }
        public static string Un { get { return Path.Combine(Dir, "uninstall.exe"); } }
        public static string Claude { get { string e = Root == null ? Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") : null; return string.IsNullOrEmpty(e) ? Path.Combine(Home, ".claude") : e; } }
        public static string Settings { get { return Path.Combine(Claude, "settings.json"); } }
        public static string Signals { get { return Path.Combine(Home, ".flyingclawd"); } }
        public static string Link { get { return Path.Combine(Root == null ? Environment.GetFolderPath(Environment.SpecialFolder.Programs) : Path.Combine(Root, "StartMenu"), "FlyingClawd.lnk"); } }
        static string Reg { get { return Root == null ? @"Software\Microsoft\Windows\CurrentVersion\" : @"Software\FlyingClawd-setup-test\"; } }
        public static string RunKey { get { return Reg + "Run"; } }
        public static string UnKey { get { return Reg + @"Uninstall\FlyingClawd"; } }
    }

    // ------------------------------------------------------------------ JSON：读进来、按原来的缩进写回去，顺序不变
    static class Json
    {
        static JavaScriptSerializer S { get { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 }; } }
        public static object Parse(string t) { return S.DeserializeObject(t); }
        public static string Flat(object o) { StringBuilder b = new StringBuilder(); Put(b, o, null, 0); return b.ToString(); }
        public static string Pretty(object o, string unit) { StringBuilder b = new StringBuilder(); Put(b, o, unit, 0); return b.ToString(); }
        static void Line(StringBuilder b, string unit, int depth) { if (unit == null) return; b.Append('\n'); for (int i = 0; i < depth; i++) b.Append(unit); }
        static void Put(StringBuilder b, object o, string unit, int depth)
        {
            Dictionary<string, object> d = o as Dictionary<string, object>; string s = o as string; IList l = o as IList;
            if (o == null) b.Append("null");
            else if (s != null) Str(b, s);
            else if (o is bool) b.Append((bool)o ? "true" : "false");
            else if (d != null)
            {
                if (d.Count == 0) { b.Append("{}"); return; } b.Append('{'); int n = 0;
                foreach (KeyValuePair<string, object> kv in d) { if (n++ > 0) b.Append(','); Line(b, unit, depth + 1); Str(b, kv.Key); b.Append(unit == null ? ":" : ": "); Put(b, kv.Value, unit, depth + 1); }
                Line(b, unit, depth); b.Append('}');
            }
            else if (l != null)
            {
                if (l.Count == 0) { b.Append("[]"); return; } b.Append('['); int n = 0;
                foreach (object x in l) { if (n++ > 0) b.Append(','); Line(b, unit, depth + 1); Put(b, x, unit, depth + 1); }
                Line(b, unit, depth); b.Append(']');
            }
            else if (o is double) b.Append(((double)o).ToString("R", CultureInfo.InvariantCulture));
            else b.Append(Convert.ToString(o, CultureInfo.InvariantCulture));
        }
        static void Str(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (char c in s)
                if (c == '"') b.Append("\\\""); else if (c == '\\') b.Append("\\\\"); else if (c == '\n') b.Append("\\n"); else if (c == '\r') b.Append("\\r"); else if (c == '\t') b.Append("\\t"); else if (c == '\b') b.Append("\\b"); else if (c == '\f') b.Append("\\f");
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c);
            b.Append('"');
        }
    }

    // ------------------------------------------------------------------ Claude Code 的 8 条提醒（hooks）
    static class Hooks
    {
        static readonly string[,] Ev = { { "UserPromptSubmit", "thinking" }, { "Stop", "done" }, { "Notification", "attention" }, { "SessionEnd", "end" },
            { "PreCompact", "precompact" }, { "PostCompact", "postcompact" },
            { "SubagentStart", "agent-start" }, { "SubagentStop", "agent-stop" } };
        static bool Ours(object h) { Dictionary<string, object> d = h as Dictionary<string, object>; object c; return d != null && d.TryGetValue("command", out c) && c is string && ((string)c).IndexOf("FlyingClawd.exe", StringComparison.OrdinalIgnoreCase) >= 0; }
        static Dictionary<string, object> Handler(string signal)
        {
            return new Dictionary<string, object> { { "type", "command" }, { "command", Where.Exe.Replace('\\', '/') }, { "args", new object[] { "--signal", signal } }, { "timeout", 5 } };
        }
        static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }

        // 去掉我们加过的，别人的一条不动
        static void Remove(Dictionary<string, object> root)
        {
            Dictionary<string, object> hooks = Get(root, "hooks") as Dictionary<string, object>; if (hooks == null) return; bool any = false;
            foreach (string ev in new List<string>(hooks.Keys))
            {
                object[] groups = hooks[ev] as object[]; if (groups == null) continue; List<object> keep = new List<object>(); bool cut = false;
                foreach (object g in groups)
                {
                    Dictionary<string, object> gd = g as Dictionary<string, object>; object[] hs = Get(gd, "hooks") as object[]; if (hs == null) { keep.Add(g); continue; }
                    List<object> left = new List<object>(); foreach (object h in hs) if (!Ours(h)) left.Add(h);
                    if (left.Count == hs.Length) keep.Add(g); else { cut = true; if (left.Count > 0) { gd["hooks"] = left.ToArray(); keep.Add(gd); } }
                }
                if (!cut) continue; any = true; if (keep.Count == 0) hooks.Remove(ev); else hooks[ev] = keep.ToArray();
            }
            if (any && hooks.Count == 0) root.Remove("hooks");
        }
        // 已经有的就地更新路径，没有的加在最后
        public enum Selection { All, Compact, Agents }
        static void Add(Dictionary<string, object> root, Selection selection)
        {
            object raw = Get(root, "hooks"); Dictionary<string, object> hooks = raw as Dictionary<string, object>;
            if (hooks == null) { if (raw != null) throw new InvalidDataException("hooks"); root["hooks"] = hooks = new Dictionary<string, object>(); }
            for (int i = 0; i < Ev.GetLength(0); i++)
            {
                if (selection==Selection.Compact && Ev[i, 0] != "PreCompact" && Ev[i, 0] != "PostCompact") continue;
                if (selection==Selection.Agents && Ev[i, 0] != "SubagentStart" && Ev[i, 0] != "SubagentStop") continue;
                object now = Get(hooks, Ev[i, 0]); object[] groups = now as object[]; if (groups == null) { if (now != null) throw new InvalidDataException(Ev[i, 0]); groups = new object[0]; } bool have = false;
                foreach (object g in groups) { object[] hs = Get(g as Dictionary<string, object>, "hooks") as object[]; if (hs != null) for (int k = 0; k < hs.Length; k++) if (Ours(hs[k])) { hs[k] = Handler(Ev[i, 1]); have = true; } }
                if (have) continue; List<object> all = new List<object>(groups); all.Add(new Dictionary<string, object> { { "hooks", new object[] { Handler(Ev[i, 1]) } } }); hooks[Ev[i, 0]] = all.ToArray();
            }
        }

        // 返回空 = 成功；否则是给人看的原因。写之前核对：除了我们的 8 条，其它内容必须和原来完全一样
        public static string Change(bool add, bool deleteIfEmpty, out bool created, Selection selection = Selection.All)
        {
            created = false; string f = Where.Settings;
            try
            {
                bool there = File.Exists(f); if (!there && !add) return ""; string old = there ? File.ReadAllText(f, Encoding.UTF8) : "";
                Dictionary<string, object> root, copy;
                try { root = old.Trim().Length == 0 ? new Dictionary<string, object>() : Json.Parse(old) as Dictionary<string, object>; copy = old.Trim().Length == 0 ? new Dictionary<string, object>() : Json.Parse(old) as Dictionary<string, object>; }
                catch (ArgumentException) { return Ui.T("Claude 的设置文件（settings.json）不是标准格式，我没有动它。", "Invalid Claude settings.json. No changes made."); } catch (InvalidOperationException) { return Ui.T("Claude 的设置文件（settings.json）不是标准格式，我没有动它。", "Invalid Claude settings.json. No changes made."); }
                if (root == null) return Ui.T("Claude 的设置文件（settings.json）不是标准格式，我没有动它。", "Invalid Claude settings.json. No changes made.");
                Remove(copy); string others = Json.Flat(copy);
                try { if (add) Add(root, selection); else Remove(root); } catch (InvalidDataException) { return Ui.T("Claude 设置里的 hooks 写法和平常不一样，我没有动它。", "Unrecognized Claude hooks. No changes made."); }
                Match m = Regex.Match(old, "\\n([ \\t]+)\""); string unit = m.Success ? m.Groups[1].Value : "  ", nl = old.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
                string text = Json.Pretty(root, unit).Replace("\n", nl); if (old.EndsWith("\n") || !there) text += nl; if (text == old) return "";
                Dictionary<string, object> check = Json.Parse(text) as Dictionary<string, object>; if (check == null || Json.Flat(check) != Json.Flat(root)) return Ui.T("写出来的设置对不上，我没有改动。", "Settings did not match. No changes made."); Remove(check); if (Json.Flat(check) != others) return Ui.T("怕弄坏你原来的设置，我没有改动。", "Couldn't verify settings. No changes made.");
                if (there) File.Copy(f, f + ".bak-flyingclawd-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); else { Directory.CreateDirectory(Where.Claude); created = true; }
                if (!add && deleteIfEmpty && root.Count == 0) File.Delete(f); else File.WriteAllText(f, text, new UTF8Encoding(false)); return "";
            }
            catch (IOException e) { return Ui.T("Claude 的设置文件现在写不进去：", "Can't write Claude settings: ") + e.Message; } catch (UnauthorizedAccessException e) { return Ui.T("没有权限改 Claude 的设置文件：", "Access denied to Claude settings: ") + e.Message; }
        }
    }

    // ------------------------------------------------------------------ 开始菜单里的快捷方式
    static class Shortcut
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr fd, uint flags); void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r); void Resolve(IntPtr h, uint flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
        public static void Make(string lnk, string target, string icon, string about)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lnk)); IShellLinkW l = (IShellLinkW)new ShellLink(); l.SetPath(target); l.SetWorkingDirectory(Path.GetDirectoryName(target)); l.SetIconLocation(icon, 0); l.SetDescription(about);
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(lnk, true);
        }
    }

    // ------------------------------------------------------------------ 装、卸
    static class Work
    {
        public static bool Installed { get { return File.Exists(Where.Exe); } }
        public static bool HasClaude { get { return Directory.Exists(Where.Claude); } }
        public static Stream Res(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }

        // 只关掉这个文件夹里的那一只
        static void StopPet()
        {
            foreach (Process p in Process.GetProcessesByName("FlyingClawd"))
                using (p) try { if (string.Equals(p.MainModule.FileName, Where.Exe, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(5000); } } catch (Win32Exception) { } catch (InvalidOperationException) { }
        }
        static void Retry(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (IOException) { if (i >= 12) throw; Thread.Sleep(250); } catch (UnauthorizedAccessException) { if (i >= 12) throw; Thread.Sleep(250); } }

        // 返回要提醒用户的话（没有就是空）；装不成会抛异常
        public static string Install(bool hooks, bool boot, bool launch, bool saveLanguage = false)
        {
            StopPet(); Directory.CreateDirectory(Where.Dir);
            Retry(() => { using (Stream s = Res("FlyingClawd.exe")) using (FileStream o = File.Create(Where.Exe)) s.CopyTo(o); });
            string me = Assembly.GetExecutingAssembly().Location; if (!string.Equals(me, Where.Un, StringComparison.OrdinalIgnoreCase)) Retry(() => { using (FileStream i = File.OpenRead(me)) using (FileStream o = File.Create(Where.Un)) i.CopyTo(o); });
            bool created = false; string note = hooks ? Hooks.Change(true, false, out created) : "";
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Where.UnKey))
            {
                k.SetValue("DisplayName", Ui.T("FlyingClawd 桌宠", "FlyingClawd Desktop Pet")); k.SetValue("DisplayVersion", FlyingClawd.Project.Version); k.SetValue("Publisher", FlyingClawd.Project.Author); k.SetValue("DisplayIcon", Where.Un); k.SetValue("InstallLocation", Where.Dir);
                k.SetValue("UninstallString", "\"" + Where.Un + "\" --uninstall"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)((new FileInfo(Where.Exe).Length + new FileInfo(Where.Un).Length) / 1024)); if (created) k.SetValue("MadeSettings", 1);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Where.RunKey)) { if (boot) k.SetValue("FlyingClawd", "\"" + Where.Exe + "\""); else k.DeleteValue("FlyingClawd", false); }
            try { Shortcut.Make(Where.Link, Where.Exe, Where.Un, Ui.T("FlyingClawd 桌宠", "FlyingClawd Desktop Pet")); } catch (COMException) { } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (saveLanguage && !Ui.SaveLanguage(Where.Preferences))
                note += (note.Length > 0 ? "\n" : "") + Ui.T("语言设置保存失败。", "Could not save your language preference.");
            if (launch) using (Process.Start(new ProcessStartInfo(Where.Exe) { WorkingDirectory = Where.Dir, UseShellExecute = true })) { }
            return note;
        }

        public static string Uninstall()
        {
            StopPet(); bool made = false, x; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Where.UnKey)) made = k != null && k.GetValue("MadeSettings") != null;
            string note = Hooks.Change(false, made, out x);
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Where.RunKey, true)) if (k != null) k.DeleteValue("FlyingClawd", false);
            Registry.CurrentUser.DeleteSubKeyTree(Where.UnKey, false); if (File.Exists(Where.Link)) File.Delete(Where.Link); if (Directory.Exists(Where.Signals)) Directory.Delete(Where.Signals, true);
            // 只删我们自己放的文件；文件夹里还有别的就留着
            foreach (string f in new string[] { Where.Exe, Where.Preferences, Path.Combine(Where.Dir, "crash.txt") }) if (File.Exists(f)) Retry(() => File.Delete(f));
            string me = Assembly.GetExecutingAssembly().Location; Environment.CurrentDirectory = Path.GetTempPath();
            if (!string.Equals(me, Where.Un, StringComparison.OrdinalIgnoreCase)) { if (File.Exists(Where.Un)) Retry(() => File.Delete(Where.Un)); if (Directory.Exists(Where.Dir) && Directory.GetFileSystemEntries(Where.Dir).Length == 0) Directory.Delete(Where.Dir); }
            else leaveBehind = true;
            return note;
        }
        // 正在运行的卸载程序删不掉自己：等它退出后再删自己和空文件夹
        static bool leaveBehind;
        public static void Sweep()
        {
            if (!leaveBehind) return;
            try { using (Process.Start(new ProcessStartInfo("cmd.exe", "/d /c ping -n 3 127.0.0.1 >nul & del /q \"" + Where.Un + "\" & rmdir \"" + Where.Dir + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() })) { } } catch (Win32Exception) { }
        }
    }

    // ------------------------------------------------------------------ 窗口
    class Box : Form
    {
        static readonly Color Paper = Color.FromArgb(0xFA, 0xF9, 0xF5), Ink = Color.FromArgb(0x30, 0x2C, 0x2A), Soft = Color.FromArgb(0x7C, 0x72, 0x69), Orange = Color.FromArgb(0xD9, 0x77, 0x57), Deep = Color.FromArgb(0xC2, 0x5E, 0x3E), Sky = Color.FromArgb(0xF0, 0xE6, 0xD6), Edge = Color.FromArgb(0x4D, 0x40, 0x3A);
        readonly ComboBox language;
        bool languageChanged;
        readonly float s; readonly bool remove; readonly Image pic; readonly Label title, text; readonly CheckBox hooks, boot; readonly Label hookNote, foot; readonly Button go, no;
        int P(double v) { return (int)Math.Round(v * s); }
        Label Txt(string t, float size, Color c, bool bold, int y, int h) { Label l = new Label { Text = t, Font = new Font("Microsoft YaHei UI", size * s, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel), ForeColor = c, AutoSize = false, Location = new Point(P(28), P(y)), Size = new Size(ClientSize.Width - P(56), P(h)), BackColor = Color.Transparent }; Controls.Add(l); return l; }
        CheckBox Check(string t, int y, bool on, bool can) { CheckBox c = new CheckBox { Text = t, Checked = on, Enabled = can, Font = new Font("Microsoft YaHei UI", 14 * s, FontStyle.Regular, GraphicsUnit.Pixel), ForeColor = Ink, Location = new Point(P(28), P(y)), Size = new Size(ClientSize.Width - P(56), P(26)), BackColor = Color.Transparent }; Controls.Add(c); return c; }
        Button Btn(string t, int right, bool main) { Button b = new Button { Text = t, FlatStyle = FlatStyle.Flat, BackColor = main ? Orange : Paper, ForeColor = main ? Color.White : Ink, Font = new Font("Microsoft YaHei UI", 14 * s, main ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel), Size = new Size(P(104), P(36)), Location = new Point(ClientSize.Width - P(right), ClientSize.Height - P(54)), Cursor = Cursors.Hand }; b.FlatAppearance.BorderColor = main ? Deep : Color.FromArgb(0xC9, 0xBD, 0xAE); b.FlatAppearance.MouseOverBackColor = main ? Deep : Sky; Controls.Add(b); return b; }

        public Box(bool remove, float? previewScale = null)
        {
            this.remove = remove;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) s = previewScale ?? Math.Max(1f, g.DpiX / 96f);
            using (Stream r = Work.Res("head.png")) pic = new Bitmap(r);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; BackColor = Paper; DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(P(480), P(remove ? 330 : 436));
            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (ArgumentException) { }
            title = Txt("", 20, Ink, true, 140, 32);
            text = Txt("", 14, Ink, false, 176, remove ? 76 : 50);
            if (!remove)
            {
                bool claude = Work.HasClaude;
                hooks = Check("", 232, claude, claude);
                hookNote = Txt("", 12, Soft, false, 258, 40); hookNote.Left += P(20); hookNote.Width -= P(20);
                bool existingBoot;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Where.RunKey))
                    existingBoot = Work.Installed && k != null && k.GetValue("FlyingClawd") != null;
                boot = Check("", 300, existingBoot, true);
                foot = Txt("", 12, Soft, false, 336, 38);
            }
            language = new ComboBox {
                Name = "language", AccessibleName = "语言 / Language", DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Microsoft YaHei UI", 13 * s, GraphicsUnit.Pixel),
                Location = new Point(P(28), ClientSize.Height - P(49)), Width = P(180)
            };
            language.Items.AddRange(new string[] { "跟随系统 / System", "简体中文", "English" });
            language.SelectedIndex = Array.IndexOf(Ui.Languages, Ui.Mode);
            language.SelectedIndexChanged += (sender, e) => {
                if (language.SelectedIndex < 0) return;
                Ui.Select(Ui.Languages[language.SelectedIndex]);
                languageChanged = true;
                RefreshLabels();
            };
            Controls.Add(language);
            go = Btn("", 132, true); no = Btn("", 246, false);
            go.Name = "confirm"; no.Name = "cancel";
            go.Click += (o, e) => Go(); no.Click += (o, e) => Close();
            AcceptButton = go; CancelButton = no;
            RefreshLabels();
        }

        void RefreshLabels()
        {
            Text = remove ? Ui.T("卸载 FlyingClawd", "Uninstall FlyingClawd") : Ui.T("安装 FlyingClawd", "Install FlyingClawd");
            title.Text = remove ? Ui.T("要卸载 FlyingClawd 吗？", "Uninstall FlyingClawd?") : Work.Installed ? Ui.T("更新 FlyingClawd 桌宠 · 永久免费", "Update FlyingClawd · Free forever") : Ui.T("FlyingClawd 桌宠 · 永久免费", "FlyingClawd · Free forever");
            text.Text = remove ? Ui.T("会删掉程序和它的设置，并把加进 Claude 设置里的 8 条提醒去掉，其它设置不动。", "Removes the app, its settings and its eight Claude hooks. Other settings stay intact.") : Ui.T("每个正在运行的 Claude 会话，都会来一只小螃蟹：忙什么、等你回复、做完了，它都会告诉你。", "One crab per Claude session. See what's running, what needs your attention and what's done.");
            if (!remove)
            {
                hooks.Text = Ui.T("接上 Claude Code", "Connect to Claude Code");
                hookNote.Text = hooks.Enabled ? Ui.T("在 Claude 的设置里加 8 条提醒，改之前自动备份，卸载时去掉。", "Adds eight hooks after a backup. Uninstalling removes them.") : Ui.T("这台电脑上没找到 Claude Code，先当普通桌宠用。以后装了，再运行一次这个安装包就能接上。", "Claude Code not found. Enjoy the pet on its own or run this setup again after installing Claude Code.");
                boot.Text = Ui.T("开机自动启动", "Start with Windows");
                foot.Text = Ui.T("Clawd 形象归 Anthropic 所有。", "Clawd belongs to Anthropic.");
            }
            go.Text = remove ? Ui.T("卸载", "Uninstall") : Work.Installed ? Ui.T("更新", "Update") : Ui.T("安装", "Install");
            no.Text = Ui.T("取消", "Cancel");
        }

        void Go()
        {
            if (finished) { Close(); return; }
            go.Enabled = no.Enabled = language.Enabled = false; Cursor = Cursors.WaitCursor; Update(); string note; bool ok = true;
            try { note = remove ? Work.Uninstall() : Work.Install(hooks.Checked, boot.Checked, Where.Root == null, languageChanged); }
            catch (Exception e) { ok = false; note = e.Message; }
            Cursor = Cursors.Default; Done(ok, note);
        }
        void Done(bool ok, string note)
        {
            SuspendLayout();
            foreach (Control c in new Control[] { hooks, boot, hookNote, foot, language, no }) if (c != null) c.Visible = false;
            title.Text = ok ? remove ? Ui.T("已经卸载了", "Uninstalled") : Ui.T("装好了！", "All set!") : remove ? Ui.T("没有卸载成功", "Uninstall failed") : Ui.T("没有装成功", "Installation failed");
            text.Text = !ok ? note : remove ? Ui.T("谢谢你陪它玩。", "Thanks for keeping me company.") + (note.Length > 0 ? "\n\n" + note : "") : Ui.T("小螃蟹正在跳伞下来。\n左键点托盘图标找回桌宠，右键可隐藏或检查更新。", "Your crab is landing! Click the tray icon to show your pets. Right-click to hide them or check for updates.") + (note.Length > 0 ? Ui.T("\n\n还有一件事没做成：", "\n\nOne more thing: ") + note : hooks.Checked ? Ui.T("\n\n已经开着的 Claude 会话，可能要重新打开才会接上。", "\n\nRestart open Claude sessions to connect them.") : "");
            text.UseMnemonic = false;
            int height = TextRenderer.MeasureText(text.Text, text.Font, new Size(text.Width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;
            text.Height = Math.Max(P(50), height + P(6));
            ClientSize = new Size(P(480), Math.Max(P(330), text.Bottom + P(72)));
            go.Top = ClientSize.Height - P(54); go.Text = Ui.T("完成", "Finish");
            go.Enabled = true; finished = true; CancelButton = go; go.BringToFront();
            ResumeLayout(true);
            go.Focus();
        }
        bool finished; protected override void OnFormClosing(FormClosingEventArgs e) { if (!go.Enabled && !finished) e.Cancel = true; base.OnFormClosing(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; int h = P(122), u = Math.Max(1, P(1)), k = Math.Max(1, (int)(3 * s)); using (SolidBrush b = new SolidBrush(Sky)) g.FillRectangle(b, 0, 0, ClientSize.Width, h); using (SolidBrush b = new SolidBrush(Edge)) g.FillRectangle(b, 0, h, ClientSize.Width, 2 * u);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(pic, new Rectangle((ClientSize.Width - pic.Width * k) / 2, h - pic.Height * k, pic.Width * k, pic.Height * k));
        }
        public void Shot(string file, bool done, string note) { if (done) Done(true, note); using (Bitmap b = new Bitmap(Width, Height)) { Show(); Application.DoEvents(); DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(file); } }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        static int Main(string[] a)
        {
            bool remove = Array.IndexOf(a, "--uninstall") >= 0; string auto = null, shot = null;
            for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "--root") Where.Root = Path.GetFullPath(a[i + 1]); if (a[i] == "--auto") auto = a[i + 1]; if (a[i] == "--shot") shot = a[i + 1]; }
            try { if (File.Exists(Where.Preferences)) Ui.Load(File.ReadAllLines(Where.Preferences)); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (a.Length > 0 && a[0] == "--apply-update") return ApplyUpdate.Run(a);
            if (a.Length > 0 && (a[0] == "--connect-compact" || a[0] == "--connect-agents"))
            {
                if (!Work.Installed || !Work.HasClaude)
                {
                    MessageBox.Show(Ui.T("没有找到桌宠或 Claude Code 的安装目录。", "Could not locate the pet or Claude Code."), "FlyingClawdPet");
                    return 1;
                }
                bool agents = a[0]=="--connect-agents";
                string question=agents ? Ui.T("在 Claude Code 的 settings.json 中接入子 Agent 开始和结束两条提醒？已有设置会先备份。",
                    "Connect SubagentStart and SubagentStop in Claude Code settings.json? Existing settings will be backed up first.") :
                    Ui.T("在 Claude Code 的 settings.json 中接入压缩开始和结束两条提醒？已有设置会先备份。",
                    "Connect two compaction hooks in Claude Code settings.json? Existing settings will be backed up first.");
                if (MessageBox.Show(question,
                    "FlyingClawdPet", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
                bool created;
                string message = Hooks.Change(true, false, out created, agents?Hooks.Selection.Agents:Hooks.Selection.Compact);
                if (created) using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Where.UnKey)) k.SetValue("MadeSettings", 1);
                MessageBox.Show(message.Length > 0 ? message : Ui.T("已经接入。重新打开现有 Claude Code 会话后生效。",
                    "Connected. Reopen existing Claude Code sessions to pick up the change."), "FlyingClawdPet");
                return message.Length == 0 ? 0 : 1;
            }
            if (auto != null)
            {
                string log = Path.Combine(Where.Root ?? Path.GetTempPath(), "setup-log.txt"), note; try { note = auto == "uninstall" ? Work.Uninstall() : Work.Install(Array.IndexOf(a, "--no-hooks") < 0, Array.IndexOf(a, "--boot") >= 0, false); } catch (Exception e) { File.AppendAllText(log, auto + " failed: " + e + "\r\n"); return 1; }
                File.AppendAllText(log, auto + " ok" + (note.Length > 0 ? ", note: " + note : "") + "\r\n"); Work.Sweep(); return 0;
            }
            SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if (shot != null) { using (Box b = new Box(remove)) b.Shot(shot, Array.IndexOf(a, "--done") >= 0, ""); return 0; }
            Application.Run(new Box(remove)); Work.Sweep(); return 0;
        }
    }
}
