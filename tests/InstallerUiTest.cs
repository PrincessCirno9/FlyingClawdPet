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
                bool created;
                string original = "{\"hooks\":{\"PreCompact\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"other.exe\"}]}]},\"keep\":true}";
                File.WriteAllText(Where.Settings,original);
                string note = Hooks.Change(true,false,out created,Hooks.Selection.Compact);
                string merged = File.ReadAllText(Where.Settings);
                Verify(!created && note == "" && merged.Contains("other.exe") && merged.Contains("precompact") &&
                    merged.Contains("postcompact") && !merged.Contains("UserPromptSubmit") && !merged.Contains("SessionEnd"),
                    "upgrade opt-in only adds the two compaction hooks");
                Verify(Hooks.Change(true,false,out created,Hooks.Selection.Compact)=="" && merged == File.ReadAllText(Where.Settings),
                    "compaction hook opt-in is idempotent");
                Verify(Hooks.Change(false,false,out created)=="" && Json.Flat(Json.Parse(original)) == Json.Flat(Json.Parse(File.ReadAllText(Where.Settings))),
                    "uninstall preserves other compaction handlers");
                Verify(Hooks.Change(true,false,out created,Hooks.Selection.Agents)=="","connect subagents on an existing install");
                string connected = File.ReadAllText(Where.Settings);
                Verify(connected.Contains("SubagentStart") && connected.Contains("SubagentStop") &&
                    connected.Contains("agent-start") && connected.Contains("agent-stop") && connected.Contains("other.exe") &&
                    !connected.Contains("UserPromptSubmit") && !connected.Contains("precompact") &&
                    Hooks.Change(true,false,out created,Hooks.Selection.Agents)=="" && connected==File.ReadAllText(Where.Settings),
                    "opt-in only adds two subagent hooks once");
                Verify(Hooks.Change(false,false,out created)=="" && Json.Flat(Json.Parse(original))==Json.Flat(Json.Parse(File.ReadAllText(Where.Settings))),
                    "subagent opt-in uninstalls independently");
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
