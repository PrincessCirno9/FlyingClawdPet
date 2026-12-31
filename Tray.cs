using System;
using System.Drawing;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Pet
    {
        // 主窗口即使因为会话过期而隐藏，也保留托盘入口。
        static bool trayHidden;
        NotifyIcon tray;
        Icon trayIcon;

        static string TrayText()
        {
            return "FlyingClawdPet v" + Project.Version + Ui.T(" · 左键找回桌宠，右键打开菜单", " · Click to show, right-click for menu");
        }

        void AddLanguageMenu()
        {
            // Keep the entry readable even when the system selected an unfamiliar language.
            var languages = Sub("语言 / Language");
            languages.Enabled = !installing;
            foreach (string language in Ui.Languages)
            {
                string choice = language;
                languages.DropDownItems.Add(Item(Ui.Label(choice), Ui.Mode == choice, () => ChangeLanguage(choice)));
            }
        }

        static void ChangeLanguage(string mode)
        {
            if (installing) return;
            bool wasChinese = Ui.Chinese;
            Ui.Select(mode);
            bool saved = Ui.SaveLanguage(Cfg);
            if (wasChinese != Ui.Chinese)
            {
                // The menu is populated on Opening. Do not clear its items during a click.
                foreach (Pet p in All)
                {
                    if (p.tray != null) p.tray.Text = TrayText();
                    p.nudge = "";
                    if (p.fish != null || Now < p.caughtUntil) p.Line(p.lineKey, "", Now);
                    else { p.lineKey = ""; p.lineAt = -100; }
                    p.Hush();
                    p.force = true;
                }
                RefreshUpdateLanguage();
            }
            if (!saved)
                MessageBox.Show(Ui.T("已切换语言，但无法保存。重启后会恢复原设置。",
                    "Language changed for this session only. Your preference could not be saved."), "FlyingClawdPet");
        }

        void CreateTray()
        {
            try { trayIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
            tray = new NotifyIcon {
                Icon = trayIcon ?? SystemIcons.Application,
                Text = TrayText(),
                ContextMenuStrip = menu
            };
            tray.MouseClick += (sender, e) => { if (e.Button == MouseButtons.Left) ShowPets(); };
            tray.BalloonTipClicked += (sender, e) => ShowUpdate();
            tray.Visible = !debug || Array.IndexOf(Environment.GetCommandLineArgs(), "--show-tray") >= 0;
        }

        static void TogglePets()
        {
            if (trayHidden || All[0].away) { ShowPets(); return; }
            trayHidden = true;
            Mini.HideAll();
            foreach (Pet pet in All)
            {
                if(pet.exchange!=null)pet.exchange.Interrupt(null);
                pet.CancelVisit();
                pet.DismissSupport(); pet.EndHang();
                pet.bubble.Put("", "", 0, 0, dpi, Rectangle.Empty);
                pet.Hide();
                pet.timer.Interval = 250; // 继续读取会话和提醒，暂停绘制。
            }
            foreach (Prop prop in Prop.All) prop.Hide();
            foreach (Form f in new System.Collections.ArrayList(Application.OpenForms))
                if (f is Mail) f.Close();
        }

        static void ShowPets()
        {
            bool restoring = trayHidden;
            trayHidden = false;
            Pet main = All[0];
            if (main.leaving) main.FinishDeparture();
            if (main.fadeAt >= 0) { main.fadeAt = -1; main.alpha = 255; main.force = true; }
            foreach (Pet pet in All)
            {
                if (pet.leaving || (!restoring && !pet.away)) continue;
                pet.hiddenFull = pet.FullscreenOnHome();
                pet.nextFull = 0;
                pet.force = true;
                pet.timer.Interval = 15;
                if (pet.away) pet.ComeBack();
                else pet.Visible = !pet.hiddenFull;
            }
            main.Say(Talk.Say("back", ""), 2.5);
        }

        void DisposeTray()
        {
            if (tray == null) return;
            tray.Visible = false;
            tray.Dispose();
            tray = null;
            if (trayIcon != null) trayIcon.Dispose();
        }
    }
}
