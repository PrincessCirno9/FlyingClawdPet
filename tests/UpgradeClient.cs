using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Diagnostics;

namespace FlyingClawd
{
    // Compiled as an older client with the production updater in a disposable Windows profile tree.
    static class UpgradeClient
    {
        [STAThread]
        static int Main(string[] args)
        {
            string root = Directory.GetParent(Application.StartupPath).FullName;
            if (!root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) ||
                Environment.GetEnvironmentVariable("CLAWD_DEBUG") != "1") return 2;
            if (args.Length == 0) { File.WriteAllText(Path.Combine(root, "restored"), "OK"); return 0; }
            try {
                if (args[0] == "live") {
                    var update = Release.Fetch();
                    if (!update.SignedPackage || update.Tag != args[1]) throw new Exception("No matching signed release");
                    OneClick.TestRoot = root;
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Pet.Setup();
                    var pet = new Pet(0);
                    pet.Shown += (s, e) => pet.ExerciseButton(update);
                    var timeout = new System.Windows.Forms.Timer { Interval = 145000 };
                    timeout.Tick += (s, e) => { Console.Error.WriteLine("Button timeout"); Environment.Exit(3); };
                    timeout.Start();
                    Application.Run(pet);
                } else {
                    var installer = Path.Combine(root, "setup.exe");
                    var version = new Version(FileVersionInfo.GetVersionInfo(installer).FileVersion);
                    var number = new Version(version.Major, version.Minor, version.Build);
                    var release = new Release { Tag = "v" + number, Number = number };
                    byte[] data = File.ReadAllBytes(installer);
                    byte[] sig = File.ReadAllBytes(installer + ".sig");
                    if (args[0] == "tamper") {
                        data[50] ^= 1;
                        try { OneClick.Launch(release, data, sig, CancellationToken.None, root); }
                        catch (CryptographicException) { Console.WriteLine("PASS rejected tampered package"); return 0; }
                        throw new Exception("Tampering was not detected");
                    }
                    OneClick.Launch(release, data, sig, CancellationToken.None, root);
                }
                Console.WriteLine("PASS installer acknowledged staged files");
                return 0;
            } catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }

    partial class Pet
    {
        internal void ExerciseButton(Release update)
        {
            FinishUpdate(update, true, "");
            foreach (Control c in updateWindow.Controls) {
                var b = c as Button;
                if (b == null || b.Text != Ui.T("立即更新并重启", "Update & restart")) continue;
                Console.WriteLine("Clicking " + b.Text);
                b.PerformClick();
                if (!installing) throw new Exception("Update was not started");
                return;
            }
            throw new Exception("Update button missing");
        }
    }
}
