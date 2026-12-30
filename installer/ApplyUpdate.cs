using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FlyingClawdSetup
{
    // Update only our installed executables. Do not re-run first-install hook or startup choices.
    static class ApplyUpdate
    {
        static void RemoveStage(string file)
        {
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        static Process Launch(string args)
        {
            return Process.Start(new ProcessStartInfo(Where.Exe, args) {
                WorkingDirectory = Where.Dir, UseShellExecute = false
            });
        }

        static void SetDisplayVersion()
        {
            if (Where.Root != null) return;
            using (var k = Registry.CurrentUser.OpenSubKey(Where.UnKey, true)) {
                if (k == null) return;
                k.SetValue("DisplayVersion", FlyingClawd.Project.Version);
                k.SetValue("Publisher", FlyingClawd.Project.Author);
                k.SetValue("EstimatedSize", (int)((new FileInfo(Where.Exe).Length + new FileInfo(Where.Un).Length) / 1024));
            }
        }

        public static int Run(string[] args)
        {
            int pid; Guid id;
            if (args.Length < 3 || !int.TryParse(args[1], out pid) || !Guid.TryParseExact(args[2], "N", out id)) return 2;
            string nonce = id.ToString("N");
            string next = Where.Exe + "." + nonce, unNext = Where.Un + "." + nonce;
            string previous = next + ".bak", unPrevious = unNext + ".bak";
            bool exited = false, changed = false, unChanged = false, restarted = false;
            try
            {
                using (Process parent = Process.GetProcessById(pid))
                using (var ready = EventWaitHandle.OpenExisting(@"Local\FlyingClawd-apply-" + nonce))
                using (var started = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\FlyingClawd-started-" + nonce))
                {
                    if (!string.Equals(parent.MainModule.FileName, Where.Exe, StringComparison.OrdinalIgnoreCase)
                        || !File.Exists(Where.Un) || (File.GetAttributes(Where.Dir) & FileAttributes.ReparsePoint) != 0) return 3;
                    var current = new Version(FileVersionInfo.GetVersionInfo(Where.Exe).FileVersion);
                    if (current >= new Version(FlyingClawd.Project.Version + ".0")) return 4;
                    using (var src = Work.Res("FlyingClawd.exe"))
                    using (var dest = new FileStream(next, FileMode.CreateNew, FileAccess.Write, FileShare.None)) src.CopyTo(dest);
                    File.Copy(Assembly.GetExecutingAssembly().Location, unNext, false);
                    ready.Set();
                    if (!parent.WaitForExit(30000)) return 5;
                    exited = true;
                    File.Replace(next, Where.Exe, previous); changed = true;
                    File.Replace(unNext, Where.Un, unPrevious); unChanged = true;
                    using (var child = Launch("--update-ready " + nonce))
                    {
                        for (int i = 0; i < 200; i++) {
                            if (started.WaitOne(100)) { restarted = true; break; }
                            if (child.HasExited) break;
                        }
                        if (!restarted) {
                            if (!child.HasExited) { child.Kill(); child.WaitForExit(5000); }
                            throw new IOException("The updated app did not start.");
                        }
                    }
                    SetDisplayVersion();
                    return 0;
                }
            }
            catch (Exception problem)
            {
                string reason = problem.Message;
                if (exited && !restarted) {
                    try {
                        if (unChanged) File.Replace(unPrevious, Where.Un, null);
                        if (changed) File.Replace(previous, Where.Exe, null);
                        using (Launch("")) { }
                    } catch (Exception rollback) { reason += Environment.NewLine + rollback.Message; }
                }
                if (Where.Root != null) File.WriteAllText(Path.Combine(Where.Root, "update-error.txt"), reason);
                else if (exited) MessageBox.Show(reason, Ui.T("更新时遇到问题", "Update problem"));
                return 6;
            }
            finally
            {
                RemoveStage(next); RemoveStage(unNext);
                if (restarted) { RemoveStage(previous); RemoveStage(unPrevious); }
            }
        }
    }
}
