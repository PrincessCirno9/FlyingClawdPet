// Exercise a packaged pet's actual updater against the public release feed.
// Run from a fresh temporary folder with a copy of FlyingClawd.exe.
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Drawing.Imaging;

class LiveReleaseTest
{
    static Type pet;
    static Form instance;
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Field(string name) { return pet.GetField(name, Any).GetValue(instance); }
    static void Call(string name) { pet.GetMethod(name, Any).Invoke(instance, null); }
    static void Require(bool ok, string msg) { if (!ok) throw new Exception(msg); Console.WriteLine("PASS " + msg); }

    [STAThread]
    static int Main(string[] args)
    {
        string root = Application.StartupPath;
        if (!root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(root, "settings.ini"))) return 2;
        string suffix = "release" + Guid.NewGuid().ToString("N");
        string testDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".flyingclawd", "test" + suffix);
        Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", Path.Combine(root, "fake"));
        Environment.SetEnvironmentVariable("CLAWD_DEBUG", null);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            Assembly binary = Assembly.LoadFrom(Path.Combine(root, "FlyingClawd.exe"));
            pet = binary.GetType("FlyingClawd.Pet", true);
            Console.WriteLine("Running " + binary.GetName().Version);
            // Pet caches the updater's mode once. Signal.Dir chooses its directory on each access.
            Require(!(bool)Field("debug"), "packaged update checks enabled");
            Environment.SetEnvironmentVariable("CLAWD_TEST", suffix);
            Environment.SetEnvironmentVariable("CLAWD_DEBUG", "1");
            string signalDir = (string)binary.GetType("FlyingClawd.Signal").GetProperty("Dir", Any).GetValue(null, null);
            Require(signalDir == testDir && Directory.GetFileSystemEntries(testDir).Length == 0, "isolated signal directory");
            Call("Setup");
            instance = (Form)Activator.CreateInstance(pet, new object[] { 0 });
            var tray = (NotifyIcon)Field("tray");
            bool showTray = Array.IndexOf(args, "--show-tray") >= 0;
            if (!showTray) tray.Visible = false;
            bool shown = false;
            tray.BalloonTipShown += (s,e) => shown = true;
            instance.Show();
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < 30 && ((long)Field("lastCheck") == 0 || (bool)Field("checking")))
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(25);
            }
            Require((long)Field("lastCheck") != 0 && !(bool)Field("checking"), "startup check completed");
            object release = Field("available");
            Require(release != null, "newer version received from GitHub");
            string tag = (string)release.GetType().GetField("Tag").GetValue(release);
            Require(tag == args[0], "expected tag " + tag);
            Call("FillMenu");
            ContextMenuStrip menu = tray.ContextMenuStrip;
            bool found = false;
            ToolStripMenuItem manual = null;
            foreach (ToolStripItem item in menu.Items)
            {
                if (item.Text.Contains(tag)) { Console.WriteLine(item.Text); found = true; }
                if (item.Text == "检查更新" || item.Text == "Check for updates") manual = item as ToolStripMenuItem;
            }
            Require(found && manual != null, "update visible in tray menu");
            pet.GetMethod("Shot", Any).Invoke(instance, new object[] { menu, "menu.png" });
            Console.WriteLine("Pet message: " + Field("say"));
            manual.PerformClick();
            clock.Restart();
            while (clock.Elapsed.TotalSeconds < 15 && ((bool)Field("checking") || clock.Elapsed.TotalSeconds < 2))
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(25);
            }
            Form dialog = Field("updateWindow") as Form;
            Require(dialog != null && dialog.Visible && dialog.Text.Contains(tag.TrimStart('v')), "manual update dialog " + tag);
            using (Bitmap image = new Bitmap(dialog.Width, dialog.Height)) {
                dialog.DrawToBitmap(image, new Rectangle(Point.Empty, dialog.Size));
                image.Save(Path.Combine(root, "dialog.png"), ImageFormat.Png);
            }
            if (showTray) Console.WriteLine("Windows BalloonTipShown=" + shown);
            dialog.Close();
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally {
            if(instance != null) instance.Close();
            if(Directory.Exists(testDir) && Directory.GetFileSystemEntries(testDir).Length == 0) Directory.Delete(testDir);
        }
    }
}
