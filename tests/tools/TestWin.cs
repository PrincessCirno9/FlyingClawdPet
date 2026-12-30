// a plain window that moves by itself: TestWin title x y w h step step ...   w:ms wait, m:dx:dy:ms move at even speed, j:dx:dy jump, l:dx:ms drag the left border, min, restore, max
using System; using System.Drawing; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms; using System.Diagnostics;
class T : Form
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c); [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, int f); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); struct R { public int l, t, r, b; }
    protected override bool ShowWithoutActivation { get { return true; } }
    static void Main(string[] a)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4)); timeBeginPeriod(1); T f = new T { Text = a[0], StartPosition = FormStartPosition.Manual, TopMost = true, ShowInTaskbar = false, Bounds = new Rectangle(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])), BackColor = Color.FromArgb(70, 84, 96) };
        f.Shown += (s, e) => { IntPtr h = f.Handle; Thread t = new Thread(() => { for (int i = 5; i < a.Length; i++) { string[] p = a[i].Split(':'); R r; GetWindowRect(h, out r); int w = r.r - r.l, hh = r.b - r.t; Stopwatch c = Stopwatch.StartNew();
            if (p[0] == "w") Thread.Sleep(int.Parse(p[1])); else if (p[0] == "j") SetWindowPos(h, IntPtr.Zero, r.l + int.Parse(p[1]), r.t + int.Parse(p[2]), w, hh, 0x14); else if (p[0] == "min") ShowWindow(h, 7); else if (p[0] == "restore") ShowWindow(h, 4); else if (p[0] == "max") ShowWindow(h, 3);
            else if (p[0] == "m" || p[0] == "l") { bool left = p[0] == "l"; int dx = int.Parse(p[1]), dy = left ? 0 : int.Parse(p[2]); double ms = int.Parse(p[left ? 2 : 3]); for (;;) { double k = Math.Min(1, c.Elapsed.TotalMilliseconds / ms); int x = r.l + (int)(dx * k), y = r.t + (int)(dy * k); SetWindowPos(h, IntPtr.Zero, x, y, left ? r.r - x : w, hh, 0x14); if (k >= 1) break; Thread.Sleep(8); } } }
            f.BeginInvoke((Action)f.Close); }) { IsBackground = true }; t.Start(); };
        Application.Run(f);
    }
}
