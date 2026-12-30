using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace FlyingClawd
{
    static class OneClick
    {
#if UPGRADE_TEST
        internal static string TestRoot;
#else
        internal static readonly string TestRoot = null;
#endif
        public static string Asset(Release r) { return "FlyingClawdPet-" + r.Tag + "-Setup.exe"; }
        public static bool Installed
        {
            get {
                string path = Path.Combine(TestRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "FlyingClawd", "FlyingClawd.exe");
                return string.Equals(Application.ExecutablePath, path, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void Verify(byte[] data, byte[] signature, Version expected, string path)
        {
            using (var rsa = new RSACryptoServiceProvider(new CspParameters(24) { Flags = CspProviderFlags.CreateEphemeralKey }))
            using (var key = new StreamReader(typeof(OneClick).Assembly.GetManifestResourceStream("update.pub")))
            {
                rsa.PersistKeyInCsp = false;
                rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(key.ReadToEnd()), Exponent = new byte[] { 1, 0, 1 } });
                if (!rsa.VerifyData(data, "SHA256", signature)) throw new CryptographicException("Invalid package signature.");
            }
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                output.Write(data, 0, data.Length);
            var version = FileVersionInfo.GetVersionInfo(path);
            if (version.CompanyName != Project.Author || version.FileVersion != expected.ToString(3) + ".0")
                throw new InvalidDataException("Incorrect package version.");
        }

        static byte[] Download(string url, int limit, Action<int> progress, CancellationToken token)
        {
            return Release.Retry(delegate {
                string target = url;
                for (int i = 0; i < 4; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var uri = new Uri(target);
                    if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 ||
                        (uri.Host != "github.com" && uri.Host != "release-assets.githubusercontent.com" &&
                         uri.Host != "objects.githubusercontent.com")) throw new InvalidDataException();
                    var req = (HttpWebRequest)WebRequest.Create(uri);
                    req.UserAgent = "FlyingClawdPet/" + Project.Version;
                    req.AllowAutoRedirect = false;
                    req.Timeout = req.ReadWriteTimeout = 20000;
                    using (token.Register(req.Abort))
                    using (var response = (HttpWebResponse)req.GetResponse())
                    {
                        if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
                        {
                            target = new Uri(uri, response.Headers["Location"]).AbsoluteUri;
                            continue;
                        }
                        long size = response.ContentLength;
                        if (response.StatusCode != HttpStatusCode.OK || size > limit) throw new InvalidDataException();
                        using (var input = response.GetResponseStream())
                        using (var result = new MemoryStream())
                        {
                            byte[] buffer = new byte[32768];
                            int n;
                            while ((n = input.Read(buffer, 0, buffer.Length)) != 0)
                            {
                                token.ThrowIfCancellationRequested();
                                if (result.Length + n > limit) throw new InvalidDataException();
                                result.Write(buffer, 0, n);
                                if (progress != null && size > 0) progress((int)(100L * result.Length / size));
                            }
                            if (result.Length == 0 || (size >= 0 && result.Length != size)) throw new InvalidDataException();
                            return result.ToArray();
                        }
                    }
                }
                throw new InvalidDataException();
            }, token);
        }

        public static void Apply(Release r, Action<int> progress, CancellationToken token)
        {
            if (!r.Newer || !Installed || !r.SignedPackage) throw new InvalidOperationException();
            string name = Asset(r);
            string url = Project.Home + "/releases/download/" + r.Tag + "/" + name;
            byte[] signature = Download(url + ".sig", 1024, null, token);
            byte[] data = Download(url, 67108864, progress, token);
            token.ThrowIfCancellationRequested();
            progress(101);
            Launch(r, data, signature, token, TestRoot);
        }

        internal static void Launch(Release r, byte[] data, byte[] signature, CancellationToken token, string testRoot)
        {
            if (!r.Newer) throw new InvalidOperationException();
            string nonce = Guid.NewGuid().ToString("N");
            string cache = Path.Combine(testRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FlyingClawdPet", "updates");
            Directory.CreateDirectory(cache);
            string path = Path.Combine(cache, nonce + ".exe");
            bool accepted = false;
            try
            {
                Verify(data, signature, r.Number, path);
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var sha = SHA256.Create())
                using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\FlyingClawd-apply-" + nonce))
                {
                    if (!Convert.ToBase64String(sha.ComputeHash(locked)).Equals(Convert.ToBase64String(sha.ComputeHash(data)))) throw new InvalidDataException();
                    token.ThrowIfCancellationRequested();
                    string arguments = "--apply-update " + Process.GetCurrentProcess().Id + " " + nonce;
                    if (testRoot != null) arguments += " --root \"" + testRoot + "\"";
                    using (var setup = Process.Start(new ProcessStartInfo(path, arguments) { UseShellExecute = false, WorkingDirectory = cache }))
                    {
                        for (int i = 0; i < 150; i++) {
                            if (ready.WaitOne(100)) { accepted = true; return; }
                            if (setup.HasExited) break;
                        }
                        throw new IOException("Installer did not acknowledge the update.");
                    }
                }
            }
            finally { try { if (!accepted) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        public static bool Acknowledge(string[] args)
        {
            Guid nonce;
            if (args.Length != 2 || args[0] != "--update-ready" || !Guid.TryParseExact(args[1], "N", out nonce)) return false;
            try {
                using (var ready = EventWaitHandle.OpenExisting(@"Local\FlyingClawd-started-" + args[1])) return ready.Set();
            } catch (WaitHandleCannotBeOpenedException) { return false; }
        }

        public static void CleanCache()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlyingClawdPet", "updates");
            try {
                if (!Directory.Exists(dir)) return;
                foreach (string file in Directory.GetFiles(dir, "*.exe")) {
                    Guid id;
                    if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out id) &&
                        File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddHours(-1)) File.Delete(file);
                }
            } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    partial class Pet
    {
        internal void ConfirmUpdate(string[] args)
        {
            if (!OneClick.Acknowledge(args)) return;
            Say(Ui.T("我回来啦！\n已更新到 v", "I'm back!\nUpdated to v") + Project.Version, 12, "heart");
        }

        static bool installing;
        static void BeginInstall(PetCard card, Release release, Button button)
        {
            if (installing || checking) return;
            if (!OneClick.Installed) { Visit(release.Url); return; }
            installing = true;
            var cancel = new CancellationTokenSource();
            bool handingOff = false;
            foreach (Control c in card.Controls) if (c is Button && c != card.CancelButton && c.Text != "×") c.Enabled = false;
            ((Button)card.CancelButton).Text = Ui.T("取消", "Cancel");
            card.FormClosing += (s, e) => {
                if (handingOff && installing && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
                else if (!handingOff && installing) cancel.Cancel();
            };
            button.Text = Ui.T("准备下载…", "Preparing…");
            var main = All[0];
            ThreadPool.QueueUserWorkItem(delegate {
                string failure = null;
                try {
                    OneClick.Apply(release, percent => main.Invoke((Action)delegate {
                        cancel.Token.ThrowIfCancellationRequested();
                        handingOff = percent > 100;
                        button.Text = handingOff ? Ui.T("验证并重启…", "Verifying…") :
                            Ui.T("下载 ", "Download ") + percent + "%";
                        if (handingOff) ((Button)card.CancelButton).Enabled = false;
                    }), cancel.Token);
                }
                catch (CryptographicException) { failure = Ui.T("签名校验失败，已阻止安装。", "Signature check failed. Installation blocked."); }
                catch (Exception) { failure = Ui.T("更新未完成。请重试或从 GitHub 手动下载。", "Update failed. Retry or download from GitHub."); }
                try {
                    main.BeginInvoke((Action)delegate {
                        installing = false;
                        bool stopped = cancel.IsCancellationRequested;
                        cancel.Dispose();
                        if (failure == null) { Application.Exit(); return; }
                        if (stopped) return;
                        card.Close();
                        var error = new PetCard(dpi, Ui.T("暂时没能更新", "Update interrupted"),
                            "FlyingClawdPet v" + Project.Version, "search", true);
                        error.Caption(failure);
                        error.ActionButton(Ui.T("手动下载", "GitHub"), 16, 118, 0, () => Visit(release.Url));
                        error.ActionButton(Ui.T("关闭", "Close"), 230, 100, 1, null);
                        error.ActionButton(Ui.T("重试", "Retry"), 344, 130, 2, ShowUpdate);
                        error.Show();
                    });
                } catch (InvalidOperationException) { }
            });
        }
    }
}
