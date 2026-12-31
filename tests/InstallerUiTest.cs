using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FlyingClawdSetup
{
    static class InstallerUiTest
    {
        static void Verify(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            Console.WriteLine("PASS " + label);
        }

        static void CheckForm(Box box, string label)
        {
            var go = (Button)box.Controls["confirm"];
            foreach (Control c in box.Controls)
            {
                if (!c.Visible || c == go) continue;
                if (!box.ClientRectangle.Contains(c.Bounds) || go.Bounds.IntersectsWith(c.Bounds))
                    throw new Exception(label + " overlapping control " + c.Text);
            }
            Verify(box.ClientRectangle.Contains(go.Bounds) && go.Enabled && go.Visible, label);
        }

        [STAThread]
        static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Where.Root = Path.Combine(Path.GetTempPath(), "flyingclawd-tests", "setup-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Where.Claude);
            Console.WriteLine(Where.Root);
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
            foreach (string lang in new[] { Ui.Zh, Ui.En })
            foreach (bool remove in new[] { false, true })
            {
                Ui.Select(lang == Ui.En ? Ui.Zh : Ui.En);
                string key = (remove ? "uninstall-" : "setup-") + lang + "-" + (int)(scale * 100);
                using (var box = new Box(remove, scale))
                {
                    var selector = (ComboBox)box.Controls["language"];
                    var go = (Button)box.Controls["confirm"];
                    selector.SelectedIndex = Array.IndexOf(Ui.Languages, lang);
                    Verify(go.Text == (remove ? Ui.T("卸载", "Uninstall") : Ui.T("安装", "Install")) && Ui.Mode == lang,
                        "live labels " + key);
                    box.Shot(Path.Combine(Where.Root, key + ".png"), false, "");
                    CheckForm(box, "initial controls " + key);
                    box.Shot(Path.Combine(Where.Root, key + "-done.png"), true, "");
                    CheckForm(box, "completion button " + key);
                    go.PerformClick();
                    Verify(box.IsDisposed && !File.Exists(Where.Exe), "Finish only closes " + key);
                }
            }
            try
            {
                Ui.Select(Ui.Auto);
                using (var box = new Box(false))
                {
                    box.Show();
                    ((ComboBox)box.Controls["language"]).SelectedIndex = 2;
                    ((Button)box.Controls["confirm"]).PerformClick();
                    Verify(Work.Installed && File.ReadAllText(Where.Preferences).Contains("language=en"), "setup persists English");
                    File.AppendAllText(Where.Preferences, "size=3\r\nhat0=cat\r\nquiet=1\r\n");
                    ((Button)box.Controls["confirm"]).PerformClick();
                }
                Ui.Load(File.ReadAllLines(Where.Preferences));
                using (var box = new Box(false))
                {
                    box.Show();
                    var choice = (ComboBox)box.Controls["language"];
                    var go = (Button)box.Controls["confirm"];
                    Verify(choice.SelectedIndex == 2 && go.Text == "Update", "manual update reads English");
                    choice.SelectedIndex = 1;
                    go.PerformClick();
                    string settings = File.ReadAllText(Where.Preferences);
                    Verify(settings.Contains("language=zh") && settings.Contains("size=3") && settings.Contains("hat0=cat") &&
                       settings.Contains("quiet=1") && !settings.Contains("language=en"), "manual update preserves existing choices");
                    go.PerformClick();
                }
            }
            finally { if (Work.Installed) Work.Uninstall(); }
            return 0;
        }
    }
}
