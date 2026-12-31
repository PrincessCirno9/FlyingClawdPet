using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FlyingClawd
{
    static class TerminalTest
    {
        [STAThread]
        static int Main(string[] args)
        {
            string root = Application.StartupPath;
            Environment.SetEnvironmentVariable("CLAWD_DEBUG", "1");
            Environment.SetEnvironmentVariable("CLAWD_TEST", "term-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("CLAWD_IDLE", null);
            Environment.SetEnvironmentVariable("CLAWD_NOLIVE", null);
            Environment.SetEnvironmentVariable("CLAWD_TERM", args.Length > 0 ? args[0] : "cmd");
            Environment.SetEnvironmentVariable("CLAWD_CLAUDE", Path.Combine(root, "FakeClaude.exe"));
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", Path.Combine(root, "cfg"));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Pet.Setup(); Pet.TestTerminal(); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally { if (Directory.GetFileSystemEntries(Signal.Dir).Length == 0) Directory.Delete(Signal.Dir); }
        }
    }
    partial class Pet
    {
        static void AssertTerm(bool pass, string label)
        {
            if (!pass) throw new Exception(label);
            Console.WriteLine("PASS " + label);
        }
        static string Transcript(string entry, string dir, int minutes)
        {
            return new JavaScriptSerializer().Serialize(new {
                type = "assistant", isSidechain = false, entrypoint = entry, cwd = dir,
                timestamp = DateTime.UtcNow.AddMinutes(-minutes).ToString("o"),
                message = new { content = new[] { new { type = "text", text = "ready" } } }
            }).Replace("\":", "\" : ") + "\n";
        }
        static void TestFlight(Pet p)
        {
            p.nextFull = p.nextPoll = double.PositiveInfinity;
            for (int i = 0; i < 500 && !p.IsDisposed && p.leaving; i++)
            {
                p.last = Now - .05;
                p.Tick();
            }
        }
        public static void TestTerminal()
        {
            AssertTerm(debug && idleGone == 3600 && Path.GetFileName(testExe) == "FakeClaude.exe", "isolated stand-in, real 60 minute threshold");
            var root = Application.StartupPath;
            var cwd = Directory.CreateDirectory(Path.Combine(root, "我的 测试;a")).FullName;
            string logs = Directory.CreateDirectory(Path.Combine(Claude, "projects", "test")).FullName;
            string registrations = Path.Combine(Claude, "sessions");
            string id = "abcde123-4567-4000-8000-abcdef012345";
            string file = Path.Combine(logs, id + ".jsonl");
            File.WriteAllText(Path.Combine(root, "cfgdir.txt"), Claude);
            File.WriteAllText(file, Transcript("cli", cwd, 4));
            File.WriteAllText(Path.Combine(logs, "desktop-one.jsonl"), Transcript("claude-desktop-3p", cwd, 3));
            File.WriteAllText(Path.Combine(logs, "headless-run.jsonl"), Transcript("sdk-cli", cwd, 5));
            File.WriteAllText(Path.Combine(logs, "too-old-cli.jsonl"), Transcript("cli", cwd, 61));
            var p = new Pet(0); p.Show(); p.timer.Stop(); p.nextFull = p.nextPoll = double.PositiveInfinity;
            p.fly.Settle(p.Home()); p.atHome = true; fakeFront = "none";
            Live();
            AssertTerm(p.sessions.Count == 1 && All.Count == 1 && p.sessions[0].Id == id && p.sessions[0].Closed, "recover only a recent CLI without sessions directory");
            Session a = p.sessions[0];
            double before = a.Seen;
            AssertTerm(a.Cli && a.Cwd == cwd && Math.Abs(Now - before - 240) < 6, "original directory and activity clock recovered");
            Directory.CreateDirectory(registrations);
            Route("t:dbl:" + id, "", "", "", "", "");
            var watch = Stopwatch.StartNew();
            while (Directory.GetFiles(registrations).Length == 0 && watch.Elapsed.TotalSeconds < 6) Thread.Sleep(50);
            AssertTerm(Directory.GetFiles(registrations).Length == 1, "double click launched stand-in");
            string started = File.ReadAllText(Path.Combine(root, "started.txt"));
            AssertTerm(started.Trim() == "--resume " + id + " | folder " + cwd, "exact session ID and working directory with spaces and semicolon");
            Live();
            AssertTerm(All.Count == 1 && p.sessions.Count == 1 && !a.Closed && a.Pid > 0, "same pet reattached to reopened terminal");
            AssertTerm(p.todo.Contains("wink"), "wink follows an actual CLI reattachment");
            int pid = a.Pid;
            string reg = Path.Combine(registrations, pid + ".json");
            File.Delete(reg);
            Live();
            AssertTerm(a.Closed && p.Mine() == a && !p.leaving && !gone.Contains(id), "missing registration without SessionEnd still retains the crab");
            File.WriteAllText(reg, new JavaScriptSerializer().Serialize(new { pid, sessionId = id, entrypoint = "cli",
                cwd, hostSessionId = "local_test-host-123", status = "idle", statusUpdatedAt = (long)(DateTime.UtcNow - Epoch).TotalMilliseconds }));
            Live();
            AssertTerm(!a.Closed && a.Pid == pid && All.Count == 1, "transient registration gap reattaches the same live PID");
            Route("end", id, "p", "", "prompt_input_exit", file);
            Route("end", id, "p", "", "other", file);
            Route("done", id, "p", "", "", file);
            Route("attention", id, "p", "", "waiting for your input", file);
            Live();
            AssertTerm(a.Cli && a.Closed && !gone.Contains(id) && p.sessions.Contains(a), "close beats stale PID registration even with a host ID");
            AssertTerm(a.Pend.Length == 0 && !a.Working, "late hooks do not re-open closed sessions or leave stale badges");
            AssertTerm(Math.Abs(a.Seen - before) < .2, "closing and reconnecting do not reset idle age");
            using (Process child = Process.GetProcessById(pid))
                AssertTerm(child.WaitForExit(11000), "stand-in exits without leaving test terminal running");
            Live();
            AssertTerm(a.Closed && p.Mine() == a && !p.leaving && p.fadeAt < 0, "closed CLI remains available after process and session file disappear");
            p.FillMenu();
            AssertTerm(p.menu.Items[0].Text.StartsWith(Ui.T("恢复", "Resume")), "closed session menu offers resume");
            p.Shot(p.menu, "resume.png");
            p.Hush(); p.hoverUntil = Now + 1;
            a.CacheMin = 5; a.LastCall = DateTime.UtcNow.AddMinutes(-8);
            AssertTerm(p.BubbleText().Contains("56") && CacheLeft(a) == Ui.T("缓存已过期", "Cache expired"),
                "remaining resume time is separate from a five-minute prompt cache");
            p.hoverUntil = 0;
            string fastId = "quick-terminal-00001", fast = Path.Combine(logs, fastId + ".jsonl");
            File.WriteAllText(fast, Transcript("cli", cwd, 3));
            Route("thinking", fastId, "p", "task", "", fast);
            Pet q = All.Find(x => x != p); q.timer.Stop();
            AssertTerm(q.Mine().Cli && q.Mine().Cwd == cwd, "recognize a CLI from the first hook's transcript before any registry poll");
            Route("end", fastId, "p", "", "other", fast);
            AssertTerm(q.sessions.Count == 1 && q.Mine().Closed && q.Mine().Cwd == cwd && !gone.Contains(fastId), "hook ends before process registration is polled");
            Route("end", fastId, "p", "", "clear", fast);
            nextScan = 0; Live();
            AssertTerm(q.sessions.Count == 0 && gone.Contains(fastId), "clear remains an explicit dismissal");
            string lateId = "late-terminal-000001", late = Path.Combine(logs, lateId + ".jsonl");
            File.WriteAllText(late, "{}\n");
            Route("end", lateId, "", "", "other", late);
            nextScan = 0; Live();
            File.AppendAllText(late, Transcript("cli", cwd, 2));
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddSeconds(1));
            nextScan = 0; Live();
            AssertTerm(q.Mine() != null && q.Mine().Id == lateId && q.Mine().Closed, "incomplete transcript can recover after late append");
            Session b = q.Mine();
            b.Seen = Now - 3599;
            q.ExpireSessions(b.Seen + 3599.99);
            AssertTerm(q.sessions.Contains(b) && q.Burying(), "still present just before expiry");
            q.fly.Settle(q.Home()); q.atHome = true; q.cur = null; q.nextFull = double.PositiveInfinity;
            q.Act(Now);
            AssertTerm(q.InSand, "idle pet actually enters sand");
            q.ExpireSessions(b.Seen + 3600);
            AssertTerm(q.fadeAt >= 0 && !q.leaving, "in sand fades at 60 minutes");
            q.fadeAt = Now - 1.3; q.Tick();
            AssertTerm(q.alpha < 255 && q.alpha > 0, "partial opacity during fade");
            q.fadeAt = Now - 3; q.Tick();
            AssertTerm(q.IsDisposed && All.Count == 1, "faded secondary leaves the desktop");
            a.Seen = Now - 3301;
            AssertTerm(p.Burying(), "55 minute burrowing threshold");
            a.Seen = Now;
            AssertTerm(!p.Burying(), "renewed activity cancels burrowing");
            p.cur = null; p.ExpireSessions(a.Seen + 3600);
            AssertTerm(p.leaving && p.fadeAt < 0 && p.fly.Gear == Gear.Jetpack, "unburied main pet flies away at 60 minutes");
            TestFlight(p);
            AssertTerm(!p.IsDisposed && p.away && !p.Visible && p.tray != null && !p.leaving, "main pet hides after flying away and keeps the tray");
            Route("thinking", "new-terminal-12345", "p", "", "", "", cwd, "cli"); p.Tick();
            AssertTerm(!p.away && !p.leaving && p.Visible, "new activity wakes the main pet");
            q = Pick(); q.timer.Stop();
            q.sessions.Add(new Session { Id = "other", Seen = Now - 3601, Cli = true });
            q.ExpireSessions(Now); TestFlight(q);
            AssertTerm(q.IsDisposed && !p.IsDisposed, "unburied secondary flies away and closes");
            p.sessions.Clear();
            var shared = new Session { Id = "still-active", Seen = Now, Cli = true };
            p.sessions.Add(shared);
            p.sessions.Add(new Session { Id = "expired", Seen = Now - 3600, Cli = true });
            p.ExpireSessions(Now);
            AssertTerm(p.Mine() == shared && p.sessions.Count == 1 && !p.leaving && p.fadeAt < 0, "expiry does not dismiss a shared pet with a recent session");
            shared.Seen = Now - 3601;
            p.fly.Settle(p.Home()); p.atHome = true; p.cur = null; p.Act(Now); p.ExpireSessions(Now);
            AssertTerm(p.InSand && p.fadeAt >= 0, "main pet also fades in sand");
            p.fadeAt = Now - 3; p.Tick();
            AssertTerm(!p.IsDisposed && p.away && !p.Visible && p.tray != null, "faded main pet keeps its tray");
            ShowPets();
            AssertTerm(!p.away && p.Visible && p.alpha == 255, "tray restores a fully opaque pet");
            for (int i = 0; i < MAX; i++)
            {
                Pet active = Pick(); active.timer.Stop();
                active.sessions.Add(new Session { Id = "live-" + i, Seen = Now, Cli = true });
            }
            nextScan = 0; FindClosed(new System.Collections.Generic.HashSet<string>());
            AssertTerm(All.Count == MAX && All.TrueForAll(x => x.sessions.Count == 1 && x.Mine().Id.StartsWith("live-")),
                "closed history cannot displace an occupied pet at the limit");
            foreach (Pet active in All.ToArray()) if (!active.Main) active.Close();
            p.Close();
        }
    }
}
