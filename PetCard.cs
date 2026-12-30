using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace FlyingClawd
{
    // 所有坐标按 96 DPI 设计。像素图直接取自桌宠帧，不放大截图。
    sealed class PetCard : Form
    {
        readonly float scale;
        readonly string heading, detail;
        readonly Bitmap mascot;
        readonly Color accent = Color.FromArgb(177, 74, 44);
        readonly Color secondary = Color.FromArgb(104, 87, 75);
        readonly Color line = Color.FromArgb(223, 208, 190);
        readonly Font normal, bold, small, title;
        readonly int width, height;
        Point drag;
        int P(int n) { return (int)Math.Round(n * scale); }
        Rectangle R(int x, int y, int w, int h) { return new Rectangle(P(x), P(y), P(w), P(h)); }
        Font Face(int n, bool strong) { return new Font("Microsoft YaHei UI", n * scale, strong ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }

        public PetCard(float dpi, string headline, string subtitle, string action, bool compact)
        {
            scale = dpi; heading = headline; detail = subtitle;
            width = 500; height = compact ? 232 : 426;
            normal = Face(14, false); bold = Face(14, true); small = Face(12, false); title = Face(23, true);
            Font = normal; Text = "FlyingClawdPet · " + heading;
            FormBorderStyle = FormBorderStyle.None; AutoScaleMode = AutoScaleMode.None;
            BackColor = Look.Paper; ForeColor = Look.Ink; DoubleBuffered = true;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(P(width), P(height));
            var c = new Canvas();
            Anim anim = Art.Anims[action];
            c.DrawFrame(anim.F[anim.F.Count * 2 / 5], false);
            c.Wear(Art.Hat("party"));
            mascot = Look.Thumb(c.Px, Canvas.W, Canvas.H, P(104), P(83));
            var close = new Button { Text = "×", AccessibleName = Ui.T("关闭", "Close"), FlatStyle = FlatStyle.Flat, TabStop = false,
                Bounds = R(width - 35, 6, 28, 26), BackColor = Look.Warm, ForeColor = secondary, Cursor = Cursors.Hand, Font = bold };
            close.FlatAppearance.BorderSize = 0;
            close.Click += (s, e) => Close();
            Controls.Add(close);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) drag = e.Location; };
            MouseMove += (s, e) => { if (e.Button == MouseButtons.Left && Capture) Location = Point.Subtract(Cursor.Position, new Size(drag)); };
        }

        void Draw(Graphics g, string text, Font font, Color color, Rectangle rect)
        {
            TextRenderer.DrawText(g, text, font, rect, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int h = 124, left = 27, edge = Math.Max(1, P(2));
            using (var warm = new SolidBrush(Look.Warm)) g.FillRectangle(warm, R(0, 0, width, h));
            using (var pen = new Pen(Look.Edge, edge)) {
                pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }
            using (var b = new SolidBrush(line)) {
                g.FillRectangle(b, R(2, h, width - 4, 1));
                if (height > 300) g.FillRectangle(b, R(24, height - 80, width - 48, 1));
            }
            Draw(g, "FlyingClawdPet", bold, accent, R(left, 15, 168, 22));
            Draw(g, heading, title, Look.Ink, R(left, 42, width - 148, 34));
            Draw(g, detail, small, secondary, R(left, 82, width - 120, 22));
            g.DrawImageUnscaled(mascot, P(width - 146), P(h) - mascot.Height);
            Look.Icon(g, "done", P(width - 163), P(46), Math.Max(1, P(2)));
            Look.Icon(g, "done", P(width - 42), P(78), Math.Max(1, P(1)));
        }

        public Button ActionButton(string caption, int x, int w, int style, Action click)
        {
            var b = new Button { Text = caption, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                Bounds = R(x, height - 60, w, 38), BackColor = style == 2 ? accent : Look.Paper,
                ForeColor = style == 2 ? Color.White : style == 1 ? Look.Edge : secondary, Font = style == 2 ? bold : normal };
            b.FlatAppearance.BorderSize = style == 1 ? Math.Max(1, P(1)) : 0;
            b.FlatAppearance.BorderColor = Color.FromArgb(202, 182, 162);
            b.FlatAppearance.MouseOverBackColor = style == 2 ? Color.FromArgb(148, 55, 30) : Look.Warm;
            if (click != null || style != 2) b.Click += (s, e) => { if (click != null) click(); Close(); };
            Controls.Add(b);
            if (style == 1) { CancelButton = b; ActiveControl = b; }
            return b;
        }

        public void Caption(string text)
        {
            Controls.Add(new Label { Text = text, Font = small, ForeColor = secondary, Bounds = R(24, 135, 455, 28), UseMnemonic = false });
        }

        public void Notes(string source)
        {
            var panel = new Panel { AutoScroll = true, Bounds = R(26, 139, width - 48, height - 230), TabStop = true };
            Controls.Add(panel);
            int y = 0;
            if (string.IsNullOrWhiteSpace(source)) source = Ui.T("请前往 GitHub 发布页查看这次更新的完整说明。", "See the GitHub release page for full details.");
            string[] rows = source.Replace("\r", "").Split('\n');
            if (!source.TrimStart().StartsWith("#")) rows = (Ui.T("## 这次更新了什么\n", "## What's new\n") + source.Replace("\r", "")).Split('\n');
            int count = 0;
            foreach (string raw in rows)
            {
                string t = raw.Trim();
                if (t.Length == 0 || t == "---") continue;
                bool header = t.StartsWith("#");
                bool bullet = Regex.IsMatch(t, @"^[-*+] ");
                t = Regex.Replace(t, @"^(?:#+\s*|[-*+] )", "");
                t = Regex.Replace(t, @"\[([^\]]+)\]\([^)]+\)", "$1").Replace("**", "").Replace("`", "");
                int x = bullet ? P(20) : 0;
                if (header && y > 0) y += P(6);
                Font font = header ? bold : normal;
                int w = panel.Width - P(28) - x;
                int h = TextRenderer.MeasureText(t, font, new Size(w, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + P(4);
                if (bullet) panel.Controls.Add(new Label { Text = "●", ForeColor = accent, Font = small, Bounds = new Rectangle(0, y + P(1), x, P(22)) });
                panel.Controls.Add(new Label { Text = t, UseMnemonic = false, Font = font, ForeColor = header ? accent : Look.Ink,
                    Bounds = new Rectangle(x, y, w, h) });
                y += h + P(6);
                if (++count >= 60) break;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { mascot.Dispose(); normal.Dispose(); bold.Dispose(); title.Dispose(); small.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
