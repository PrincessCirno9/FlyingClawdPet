using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FlyingClawd
{
    sealed class Release
    {
        public string Tag, Notes; public bool SignedPackage;
        public Version Number;
        public string Url { get { return Project.Home + "/releases/tag/" + Tag; } }
        public bool Newer { get { return Number > new Version(Project.Version); } }

        // 只接受稳定版标签，发布页地址由本地常量拼接。
        public static Release Parse(string json)
        {
            var data = new JavaScriptSerializer { MaxJsonLength = 1048576 }.Deserialize<Dictionary<string, object>>(json);
            object tag, draft, preview, body;
            Version number;
            if (data == null || !data.TryGetValue("draft", out draft) || !false.Equals(draft)
                || !data.TryGetValue("prerelease", out preview) || !false.Equals(preview)
                || !data.TryGetValue("tag_name", out tag) || !(tag is string)
                || !Regex.IsMatch((string)tag, @"\Av?[0-9]{1,9}\.[0-9]{1,9}\.[0-9]{1,9}\z")
                || !Version.TryParse(((string)tag).TrimStart('v'), out number))
                throw new InvalidDataException("Invalid stable release");
            data.TryGetValue("body", out body);
            var result = new Release { Tag = (string)tag, Number = number, Notes = Signal.Clip((body as string ?? "").Trim(), 8000) };
            object assets;
            if (data.TryGetValue("assets", out assets) && assets is System.Collections.IEnumerable) {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (object asset in (System.Collections.IEnumerable)assets) {
                    var fields = asset as IDictionary<string, object>;
                    object name;
                    if (fields != null && fields.TryGetValue("name", out name) && name is string) names.Add((string)name);
                }
                string file = OneClick.Asset(result);
                result.SignedPackage = names.Contains(file) && names.Contains(file + ".sig");
            }
            return result;
        }

        public static string LocalNotes(string notes)
        {
            // 发布说明可分成 ## 中文 和 ## English 两段。单语时保留原文。
            var sections = Regex.Split(notes, @"(?im)^##[ \t]+(中文|English)[ \t]*\r?$");
            for (int i = 1; i + 1 < sections.Length; i += 2)
                if (string.Equals(sections[i], Ui.T("中文", "English"), StringComparison.OrdinalIgnoreCase))
                    return sections[i + 1].Trim();
            return notes;
        }

        internal static T Retry<T>(Func<T> action, CancellationToken token)
        {
            for (int attempt = 0; ; attempt++) {
                token.ThrowIfCancellationRequested();
                try { return action(); }
                catch (WebException e) {
                    var response = e.Response as HttpWebResponse;
                    if (attempt >= 2 || (response != null && (int)response.StatusCode < 500)) throw;
                    if (response != null) response.Close();
                }
                catch (IOException) { if (attempt >= 2) throw; }
                if (token.WaitHandle.WaitOne(600 * (attempt + 1))) token.ThrowIfCancellationRequested();
            }
        }

        public static Release Fetch() { return Retry(FetchOnce, CancellationToken.None); }

        static Release FetchOnce()
        {
            // .NET Framework 旧版默认协议不一定包含 GitHub 要求的 TLS 1.2。
            if (ServicePointManager.SecurityProtocol != 0)
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var request = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Project.Repository + "/releases/latest");
            request.UserAgent = "FlyingClawdPet/" + Project.Version;
            request.Accept = "application/vnd.github+json";
            request.AllowAutoRedirect = false;
            request.Timeout = request.ReadWriteTimeout = 15000;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > 1048576) throw new InvalidDataException();
                var buffer = new char[1048577];
                int length = reader.ReadBlock(buffer, 0, buffer.Length);
                if (length == buffer.Length) throw new InvalidDataException();
                return Parse(new string(buffer, 0, length));
            }
        }
    }

    partial class Pet
    {
        static bool autoUpdate = true, checking;
        static long lastCheck;
        static string skipped = "";
        static Release available;
        static Form updateWindow;
        static Func<Form> updateView;
        static double nextUpdatePoll = 12;

        static bool Due(long ticks)
        {
            return autoUpdate && !checking && (lastCheck <= 0 || ticks < lastCheck || ticks - lastCheck >= TimeSpan.TicksPerDay);
        }

        void PollUpdates(double now)
        {
            if (debug || now < nextUpdatePoll) return;
            nextUpdatePoll = now + 60;
            if (Due(DateTime.UtcNow.Ticks)) CheckUpdate(false);
        }

        void CheckUpdate(bool manual)
        {
            if (checking || installing || debug) return;
            checking = true;
            lastCheck = DateTime.UtcNow.Ticks;
            Save();
            ThreadPool.QueueUserWorkItem(delegate {
                Release result = null;
                var error = new Ui.Phrase("暂时无法检查更新，请稍后重试。", "Can't check for updates right now. Try again later.");
                try { result = Release.Fetch(); }
                catch (WebException ex)
                {
                    using (var response = ex.Response as HttpWebResponse)
                        if (response != null && response.StatusCode == HttpStatusCode.NotFound)
                            error = new Ui.Phrase("未找到公开的正式版本，请稍后再试。", "No public release found yet. Please try again later.");
                }
                catch (Exception) { /* 网络错误或响应格式不正确时保留当前版本。 */ }
                try { BeginInvoke((Action)(() => FinishUpdate(result, manual, error))); }
                catch (InvalidOperationException) { } // 正在退出
            });
        }

        void FinishUpdate(Release result, bool manual, Ui.Phrase error)
        {
            checking = false;
            if (tray == null || (!manual && !autoUpdate)) return;
            projectOnline = result != null; if (result != null) available = result.Newer ? result : null;
            if (result == null || !result.Newer)
            {
                if (manual) OpenUpdateView(() => BuildStatusWindow(result == null ? error.Text : null));
                return;
            }
            if (manual && !installing) { if (updateWindow != null) updateWindow.Close(); ShowUpdate(); }
            else if (skipped != result.Number.ToString() && !trayHidden && !hiddenFull)
            {
                tray.ShowBalloonTip(10000, Ui.T("FlyingClawdPet 有新版本 v", "FlyingClawdPet v") + result.Number, Ui.T("点击查看更新内容，不会自动安装。", "Click for details. Nothing will be installed automatically."), ToolTipIcon.Info);
                if (!away && Pending() == null && Busy() == null) Say(Ui.T("有新版本啦！\n右键查看 v", "New version!\nRight-click for v") + result.Number, 8, "done");
            }
        }

        static void Visit(string url)
        {
            try { using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { } }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(Ui.T("请用浏览器访问\n", "Open this link in your browser:\n") + url, "FlyingClawdPet"); }
        }

        void AddProjectMenu()
        {
            if (available != null && skipped != available.Number.ToString())
                menu.Items.Add(Img(Item(Ui.T("查看新版本 v", "See what's new in v") + available.Number, false, ShowUpdate), Ico("done")));
            var check = Item(checking ? Ui.T("正在检查更新…", "Checking for updates…") : Ui.T("检查更新", "Check for updates"), false, () => All[0].CheckUpdate(true));
            check.Enabled = !checking && !installing;
            menu.Items.Add(check);
            var about = Img(Sub(Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet")), Ico("heart"));
            about.DropDownItems.Add(Item("v" + Project.Version + Ui.T(" · 永久免费", " · Free forever"), false, () =>
                MessageBox.Show("FlyingClawdPet v" + Project.Version + Ui.T(" · 永久免费\n作者  ", " · Free forever\nBy ") + Project.Author + Ui.T("\n\n原创代码采用 GPL-3.0-only 许可，不提供任何担保。\nClawd 形象归 Anthropic 所有。\n\n", "\n\nOriginal code licensed under GPL-3.0-only, without warranty.\nClawd belongs to Anthropic.\n\n") + Project.Home, Ui.T("关于 FlyingClawdPet", "About FlyingClawdPet"))));
            about.DropDownItems.Add(Item(Ui.T("自动检查更新（每天一次）", "Check for updates daily"), autoUpdate, () => { autoUpdate = !autoUpdate; Save(); }));
            about.DropDownItems.Add(Item(Ui.T("偶尔提醒支持作者", "Occasional support requests"), support.Enabled, () => {
                support.Enabled = !support.Enabled;
                All[0].DismissSupport();
                Save();
            }));
            about.DropDownItems.Add(Item(Ui.T("查看 GPL-3.0 许可", "View GPL-3.0 license"), false, () => {
                using (var dialog = LicenseDialog()) dialog.ShowDialog();
            }));
            about.DropDownItems.Add(Img(Item(Ui.T("去 GitHub 点个 Star", "Star on GitHub"), false, () => Visit(Project.Home)), Ico("done")));
            about.DropDownItems.Add(Item(Ui.T("问题反馈", "Report an issue"), false, () => Visit(Project.Home + "/issues")));
            if (OneClick.Installed && !debug) AddConnectionItems(about);
        }
        void AddConnectionItems(ToolStripMenuItem about)
        {
            about.DropDownItems.Add(Item(Ui.T("接入压缩提醒…", "Connect compaction hooks…"), false, () => ConnectHooks("--connect-compact")));
            about.DropDownItems.Add(Item(Ui.T("接入子 Agent 提醒…", "Connect subagent hooks…"), false, () => ConnectHooks("--connect-agents")));
        }
        static void ConnectHooks(string option)
        {
            string setup = Path.Combine(Application.StartupPath, "uninstall.exe");
            try
            {
                if (!File.Exists(setup) || FileVersionInfo.GetVersionInfo(setup).FileVersion != Project.Version + ".0")
                    throw new FileNotFoundException();
                using (Process.Start(new ProcessStartInfo(setup, option) { UseShellExecute = false })) { }
            }
            catch (Exception)
            {
                MessageBox.Show(Ui.T("请运行新版安装包，勾选「接上 Claude Code」。", "Run the latest installer and select Connect to Claude Code."), "FlyingClawdPet");
            }
        }

        static Form LicenseDialog()
        {
            var form = new Form {
                Text = Ui.T("原创代码许可", "Original code license") + " · FlyingClawdPet · GPL-3.0-only",
                StartPosition = FormStartPosition.CenterScreen, Size = new Size(720, 550),
                MaximizeBox = true, MinimizeBox = false, ShowIcon = false
            };
            using (var license = new StreamReader(typeof(Pet).Assembly.GetManifestResourceStream("LICENSE")))
            {
                var text = new TextBox {
                    Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                    Text = "FlyingClawdPet  Copyright (C) 2026 " + Project.Author + "\r\n" + Project.Home +
                        "\r\n\r\n" + license.ReadToEnd().Replace("\r\n", "\n").Replace("\n", "\r\n")
                };
                text.Select(0, 0);
                form.Controls.Add(text);
            }
            return form;
        }

        static void ShowUpdate()
        {
            if (available == null) return;
            if (updateWindow != null && !updateWindow.IsDisposed) { updateWindow.Activate(); return; }
            All[0].DismissSupport();
            Release current = available;
            OpenUpdateView(() => BuildUpdateWindow(current));
        }

        static void OpenUpdateView(Func<Form> build, Point? location = null)
        {
            if (updateWindow != null && !updateWindow.IsDisposed) updateWindow.Close();
            updateView = build;
            updateWindow = build();
            if (location.HasValue)
            {
                updateWindow.StartPosition = FormStartPosition.Manual;
                updateWindow.Location = location.Value;
            }
            updateWindow.FormClosed += (s, e) => { updateWindow = null; updateView = null; };
            updateWindow.Show();
        }

        static void RefreshUpdateLanguage()
        {
            if (!installing && updateWindow != null && !updateWindow.IsDisposed && updateView != null)
                OpenUpdateView(updateView, updateWindow.Location);
        }

        static Form BuildUpdateWindow(Release release)
        {
            var card = new PetCard(dpi, Ui.T("新版本 v", "Version ") + release.Number + Ui.T(" 来啦！", " is here!"),
                Ui.T("当前 v", "Current v") + Project.Version + "    →    v" + release.Number + Ui.T("     ·     稳定版", "     ·     Stable"), "wave", false);
            card.Notes(Release.LocalNotes(release.Notes));
            card.ActionButton(Ui.T("跳过此版本", "Skip version"), 14, 114, 0, () => { skipped = release.Number.ToString(); Save(); });
            card.ActionButton(Ui.T("稍后提醒", "Later"), 207, 104, 1, null);
            if (release.SignedPackage && (OneClick.Installed || debug)) {
                var update = card.ActionButton(Ui.T("立即更新并重启", "Update & restart"), 324, 151, 2, null);
                update.UseMnemonic = false;
                update.Click += (s, e) => { if (!debug || OneClick.TestRoot != null) BeginInstall(card, release, update); };
            }
            else card.ActionButton(Ui.T("前往 GitHub 下载", "Get it on GitHub"), 324, 151, 2, () => Visit(release.Url));
            return card;
        }

        static Form BuildStatusWindow(string error)
        {
            var card = new PetCard(dpi, error == null ? Ui.T("已经是最新版啦！", "You're up to date!") : Ui.T("暂时没查到新版本", "No update found"),
                Ui.T("当前版本 v", "Current v") + Project.Version + Ui.T("    ·    永久免费", "    ·    Free forever"), error == null ? "happy" : "search", true);
            card.Caption(error ?? Ui.T("已检查 GitHub 正式版，暂时不需要更新。", "Checked GitHub. You're running the latest stable release."));
            card.ActionButton(Ui.T("关闭", "Close"), 365, 110, 1, null);
            if (error != null) card.ActionButton(Ui.T("重新检查", "Try again"), 237, 114, 2, () => All[0].CheckUpdate(true));
            return card;
        }
    }
}
