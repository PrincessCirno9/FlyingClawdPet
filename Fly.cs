// Flying Clawd 桌宠：住在任务栏上，拎走后自己飞回家。
// 造型和飞行规则参考 Claude 桌面版 Code 页的 Clawd。形象归 Anthropic，不在代码许可范围内。
// 只依赖 Windows 自带的 .NET Framework 4。编译见 build.cmd。
// 每一格（cell）固定占 K×K 个屏幕像素，K 是整数，所以没有糊边。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FlyingClawd
{
    struct V { public double X, Y; public V(double x, double y) { X = x; Y = y; } }
    class Puff { public double X, Y, VX, VY, Life, Age; }
    enum Phase { Carried, Falling, Starting, Flying, Settling, Landed }
    enum Gear { None, Hop, Parachute, Jetpack }

    // ------------------------------------------------------------------ 飞行（单位：1 格 = 16/11）
    class Flight
    {
        public const double Cell = 16.0 / 11.0;
        const double G = 1500;
        public Phase Phase = Phase.Landed; public Gear Gear = Gear.Hop;
        public V At, Vel; public double Time, PhaseTime = 99, Lean, Thrust, Progress;
        public bool Hang;   // 两手抓着鼠标挂在下面
        public List<Puff> Puffs = new List<Puff>();
        double leanV, startedAt, duration = 1, lastPuff; V from, goal, leave, arrive; bool toss; double tossY;   // toss：按惯性抛出去，不走固定曲线
        static readonly Random luck = new Random(); double slow = 1, wind, swayRate = 3.4, swaySize = 2.4;   // 每次开伞都不一样：落得多慢、被风吹向哪边、晃得多快多大
        public Func<V> Home; public Func<RectangleF> Bounds;

        static double Cl(double v, double lo, double hi) { return Math.Min(Math.Max(v, lo), hi); }
        static double Ease(double k, double t) { return 1 - Math.Exp(-k * t); }
        public bool IsHome { get { return Phase == Phase.Landed && PhaseTime > (Gear == Gear.Parachute ? 0.92 : Gear == Gear.Hop ? 0.6 : 0.75); } }

        void Enter(Phase p) { Phase = p; PhaseTime = 0; }
        public void FlyAway() { Gear = Gear.Jetpack; Enter(Phase.Starting); }
        public void Settle(V h) { At = h; Vel = new V(0, 0); Phase = Phase.Landed; PhaseTime = 99; Puffs.Clear(); }
        public void Bounce() { Gear = Gear.Hop; Phase = Phase.Landed; PhaseTime = 2 / 12.0; }
        public void Carry(V p, V v) { if (Phase != Phase.Carried) { Enter(Phase.Carried); Gear = Gear.None; } At = In(p); Vel = v; }

        static Gear Pick(V a, V h)
        {
            double up = h.Y - a.Y, side = Math.Abs(h.X - a.X);
            if (up < -14) return Gear.Jetpack;                       // 要去的地方在上面：只能飞
            if (up < 110) return side < 700 ? Gear.Hop : Gear.Jetpack;
            return side > 5 * up ? Gear.Jetpack : Gear.Parachute;
        }
        static double FallTime(double vy, double up) { return Cl((-vy + Math.Sqrt(Math.Max(0, vy * vy + 2 * G * up))) / G, 0.12, 1.1); }
        // 松手时带着的速度会让它再飘出去多远
        public static double Drift(V v, double up) { return v.X * (1 - Math.Exp(-2.5 * FallTime(Cl(v.Y, -1100, 300), Math.Max(0, up)))) / 2.5; }

        public void Release(V v)
        {
            V h = Home(); double top = Bounds().Top + 72;
            double lift = -Math.Sqrt(2 * G * Math.Max(0, At.Y - top));
            Vel = new V(Cl(v.X, -1600, 1600), Cl(v.Y, Math.Max(lift, -1100), 300));
            Gear = Pick(At, h); toss = false;
            double d = Math.Sqrt((h.X - At.X) * (h.X - At.X) + (h.Y - At.Y) * (h.Y - At.Y));
            if (Gear == Gear.Parachute) { slow = 0.6 + luck.NextDouble() * 1.2; wind = (luck.NextDouble() * 2 - 1) * 30; swayRate = 2.3 + luck.NextDouble() * 2.2; swaySize = 1.5 + luck.NextDouble() * 2; Enter(Phase.Falling); }
            else if (Gear == Gear.Jetpack) Enter(Phase.Starting);
            else if (h.Y - At.Y > 6) { StartCurve(h, FallTime(Vel.Y, h.Y - At.Y)); toss = true; tossY = Vel.Y; Enter(Phase.Flying); }
            else { StartCurve(h, Cl(0.32 + d / 600, 0.34, 0.6)); Enter(Phase.Flying); }
        }

        public void Step(double t)
        {
            Time += t; PhaseTime += t; V h = Home();
            if (Phase == Phase.Landed) At = new V(At.X + (h.X - At.X) * Ease(18, t), At.Y + (h.Y - At.Y) * Ease(18, t));
            else if (Phase == Phase.Carried) { double k = Math.Exp(-12 * t); Vel = new V(Vel.X * k, Vel.Y * k); }
            else if (Gear == Gear.Parachute) Chute(h, t);
            else if (Gear == Gear.Jetpack) Jet(h, t);
            else Follow(h, t);
            Swing(h, t); Drift(t);
        }

        V In(V p)
        {
            RectangleF b = Bounds(); V h = Home();
            return new V(Cl(p.X, Math.Min(b.Left + 34, h.X), Math.Max(b.Right - 34, h.X)), Cl(p.Y, Math.Min(b.Top + 28, h.Y - 36), Math.Max(b.Bottom - 4, h.Y)));
        }
        void Move(double t) { At = In(new V(At.X + Vel.X * t, At.Y + Vel.Y * t)); }
        void AddPuff(double x, double y, double vx, double vy, double life) { Puffs.Add(new Puff { X = x, Y = y, VX = vx, VY = vy, Life = life }); }

        void Land(V h)
        {
            Vel = new V(0, 0); Lean = leanV = 0; Enter(Phase.Landed);
            for (int s = -1; s <= 1; s += 2) for (int n = 1; n <= 2; n++) AddPuff(h.X + s * 9 * Cell, h.Y - 2, s * 55 * n, -14 * n, 0.3 + 0.08 * n);
        }

        void Chute(V h, double t)
        {
            if (Phase != Phase.Falling) { if (Phase == Phase.Starting && PhaseTime > 0.34) Enter(Phase.Flying); Follow(h, t); return; }
            Vel.Y += G * t; Vel.X *= Math.Exp(-2.5 * t); Move(t);
            double up = Math.Max(1, h.Y - At.Y);
            if ((Vel.Y > 0 && PhaseTime > 0.2) || up < 70)
            {
                StartCurve(h, Cl(Cl(Math.Max(up / 120, Math.Abs(h.X - At.X) / 300), 1.2, 4) * slow, 0.9, 6.5));
                leave = new V(0.5 * Vel.X * duration, Cl(Vel.Y * duration, 0, 1.2 * up)); arrive = new V(0, 0.8 * up);
                Enter(Phase.Starting);
            }
        }

        void Jet(V h, double t)
        {
            if (Phase == Phase.Starting)
            {
                Thrust = 0.2; double k = Math.Exp(-9 * t);
                Vel = new V(Vel.X * k, Vel.Y * k + 900 * t); Move(t);
                if (PhaseTime > 0.25) Enter(Phase.Flying);
                return;
            }
            bool set = Phase == Phase.Settling;
            V r = new V(h.X, set ? h.Y + 3 : h.Y - 36);
            double i = set ? 44 : 20, a = set ? 11 : 7.2;
            double ox = i * (r.X - At.X) - a * Vel.X, oy = i * (r.Y - At.Y) - a * Vel.Y;
            double c = Math.Min(1, 2600 / Math.Max(Math.Sqrt(ox * ox + oy * oy), 1));
            Vel.X += ox * c * t; Vel.Y += oy * c * t;
            double l = Math.Sqrt((r.X - At.X) * (r.X - At.X) + (r.Y - At.Y) * (r.Y - At.Y)), u = Math.Sqrt(Vel.X * Vel.X + Vel.Y * Vel.Y);
            double d = Math.Min(1, (40 + 30 * Math.Sqrt(l)) / Math.Max(u, 1e-6));
            Vel.X *= d; Vel.Y *= d;
            Thrust = set ? 0.35 : Cl(Math.Max(0.55 - oy * c / 1400, u * d / 800), 0.4, 1);
            Move(t);
            bool there = Math.Abs(r.X - At.X) < 6 && (set ? At.Y >= h.Y - 1 : Math.Abs(r.Y - At.Y) < 10 && Math.Sqrt(Vel.X * Vel.X + Vel.Y * Vel.Y) < 140);
            if (set && there) Land(h); else if (there) Enter(Phase.Settling);
        }

        void StartCurve(V to, double secs) { from = At; goal = to; leave = arrive = new V(0, 0); startedAt = Time; duration = secs; }
        V Curve(double e)
        {
            double a = 2 * e * e * e - 3 * e * e + 1, b = e * e * e - 2 * e * e + e, c = 3 * e * e - 2 * e * e * e, d = e * e * e - e * e;
            return new V(a * from.X + b * leave.X + c * goal.X + d * arrive.X, a * from.Y + b * leave.Y + c * goal.Y + d * arrive.Y);
        }
        void Follow(V h, double t)
        {
            goal = new V(goal.X + (h.X - goal.X) * Ease(8, t), goal.Y + (h.Y - goal.Y) * Ease(8, t));
            double n = Progress = Cl((Time - startedAt) / duration, 0, 1); V was = At;
            if (toss)
            {
                double s = Time - startedAt, k = (1 - Math.Exp(-2.5 * Math.Min(s, duration))) / (1 - Math.Exp(-2.5 * duration)), end = from.Y + tossY * duration + G * duration * duration / 2;
                s = Math.Min(s, duration); At = new V(from.X + (goal.X - from.X) * k, from.Y + tossY * s + G * s * s / 2 + (goal.Y - end) * n);
            }
            else At = Gear == Gear.Hop ? new V(from.X + (goal.X - from.X) * n, from.Y + (goal.Y - from.Y) * n * n - 52 * n * (1 - n)) : In(Curve(n));
            if (Gear == Gear.Parachute) At = In(new V(At.X + wind * Math.Min(1, duration / 2.5) * Math.Pow(Math.Sin(Math.PI * n), 2), At.Y));
            Vel = new V((At.X - was.X) / Math.Max(t, 0.001), (At.Y - was.Y) / Math.Max(t, 0.001));
            if (n >= 1) Land(h);
        }
        void Swing(V h, double t)
        {
            if (Phase == Phase.Landed) return;
            double n = Cl(-Vel.X * 0.009, -4, 4);
            if (Gear == Gear.Parachute && Phase != Phase.Falling) n = Cl(-Vel.X * 0.006, -3, 3) + Math.Sin(Time * swayRate) * swaySize * Cl((h.Y - At.Y) / 90, 0, 1);
            leanV += ((n - Lean) * 130 - leanV * 9) * t; Lean += leanV * t;
        }
        void Drift(double t)
        {
            if (Gear == Gear.Jetpack && Phase != Phase.Carried && Phase != Phase.Landed && Time - lastPuff > 1 / 36.0)
            { lastPuff = Time; for (int s = -1; s <= 1; s += 2) AddPuff(At.X + s * 11 * Cell, At.Y + 8, s * 8, 70, 0.28); }
            foreach (Puff p in Puffs) { p.Age += t; p.VX *= Math.Exp(-6 * t); p.VY *= Math.Exp(-6 * t); p.X += p.VX * t; p.Y += p.VY * t; }
            Puffs.RemoveAll(p => p.Age >= p.Life);
        }
    }

    // ------------------------------------------------------------------ 画（以格为单位，脚底中间是原点）
    class Canvas
    {
        public const int W = 206, H = 172, FX = 103, FY = 113;
        public readonly int[] Px = new int[W * H];
        const int Body = unchecked((int)0xFFD97757), Black = unchecked((int)0xFF000000), Grey = unchecked((int)0xFF8B8B8B), Dark = unchecked((int)0xFF5F5E5A),
            Rust = unchecked((int)0xFFC6613F), Cream = unchecked((int)0xFFEBDBBC), Flame = unchecked((int)0xFFE8743B),
            Yellow = unchecked((int)0xFFF2B84B), Belly = unchecked((int)0xFFBF694D);
        delegate void Put(int c, int x, int y, int w, int h);

        static int R(double v) { return (int)Math.Floor(v + 0.5); }
        static double Cl(double v, double lo, double hi) { return Math.Min(Math.Max(v, lo), hi); }
        static int Tick(double t) { return (int)Math.Floor(t * 12); }

        void Rect(int c, int x, int y, int w, int h)
        {
            for (int j = Math.Max(0, y + FY); j < Math.Min(H, y + h + FY); j++)
                for (int i = Math.Max(0, x + FX); i < Math.Min(W, x + w + FX); i++) Px[j * W + i] = c;
        }

        public int LookX, LookY, Breath; public bool Blink;   // 站着时眼睛往哪边看、正吸气还是呼气、是不是在眨眼
        int headX2, headY, headOver; bool headOn, headFlip, headZzz;   // 头在哪：中线（两倍）、头顶那一行、帽子最多压住几行；帽子只照着这里贴
        void Head(double cx, int top) { headOn = true; headFlip = false; headX2 = R(2 * (FX + cx)); headY = FY + top; headOver = 9; headZzz = false; }
        public void Draw(Flight f, bool resting, int raisedClaw=0)
        {
            Array.Clear(Px, 0, Px.Length);
            // 看不见的抓手（透明度 1/255）：腿缝、眼睛旁边也能点到
            bool chute = f.Gear == Gear.Parachute && (f.Phase == Phase.Starting || f.Phase == Phase.Flying);
            int hh = chute ? 45 : 20; Head(0, -16);
            Rect(0x01000000, -13, -hh, 26, hh + 1);
            foreach (Puff p in f.Puffs)
            {
                int s = 3 - (int)Math.Floor(p.Age / p.Life * 3); if (s <= 0) continue;
                Rect(Grey, R((p.X - f.At.X) / Flight.Cell - s / 2.0), R((p.Y - f.At.Y) / Flight.Cell - s / 2.0), s, s);
            }
            if (resting)
            {
                int b = Breath; Head(0, -16 + b); Rect(Body, -8, -16 + b, 16, 12 - b);
                Rect(Body, -12, -12 + b + Math.Min(0,raisedClaw), 4, 4);
                Rect(Body, 8, -12 + b - Math.Max(0,raisedClaw), 4, 4);
                foreach (int x in new int[] { -8, -4, 2, 6 }) Rect(Body, x, -4, 2, 4);
                Eyes(Rect, Blink ? "shut" : "open", LookX, -14 + LookY + b);
            }
            else if (f.Phase == Phase.Landed) Landed(f);
            else Airborne(f);
        }

        // 官方动画的一帧：56×37 格，第 27 列是身子中间，最底下一行是脚底
        public void DrawFrame(Frame fr, bool flip, bool hit = true, bool zzz = false)
        {
            Array.Clear(Px, 0, Px.Length); int[] f = fr.Px;
            headOn = fr.HeadX2 != 0; headFlip = flip != fr.Left; headX2 = 2 * FX + (flip ? 2 * Art.Mid - fr.HeadX2 : fr.HeadX2 - 2 * Art.Mid); headY = FY - Art.H + fr.HeadY; headOver = 9; headZzz = zzz;
            if (hit) Rect(0x01000000, -13, -20, 26, 21);
            for (int y = 0; y < Art.H; y++) for (int x = 0; x < Art.W; x++) { int c = f[y * Art.W + x]; if (c != 0) Px[(FY - Art.H + y) * W + FX + (flip ? Art.Mid - 1 - x : x - Art.Mid)] = c; }
        }

        // 被戳：按住时压扁，松开弹起来（官方落地那一下的画面）
        public void DrawPoke(double t) { Draw(new Flight { Phase = Phase.Landed, Gear = Gear.Hop, PhaseTime = t }, false); }
        // 不高兴：闭眼站着
        public void DrawGrump() { Array.Clear(Px, 0, Px.Length); Head(0, -16); Rect(0x01000000, -13, -20, 26, 21); Torso(Rect, -12, 4, 4, 4, 4); Eyes(Rect, "shut", 0, -14); }
        // 冒出来的小东西：爱心、星星、生气、汗滴、问号
        static readonly Dictionary<string, string[]> Bits = new Dictionary<string, string[]> {
            { "heart", new[] { "RR.RR", "RRRRR", "RRRRR", ".RRR.", "..R.." } }, { "star", new[] { "..Y..", "..Y..", "YYYYY", ".YYY.", "Y...Y" } }, { "anger", new[] { ".R.R.", "RR.RR", ".....", "RR.RR", ".R.R." } },
            { "sweat", new[] { "..B..", ".BBB.", "BBBBB", "BWBBB", ".BBB." } }, { "huh", new[] { ".YYY.", "...Y.", "..YY.", ".....", "..Y.." } } };
        public void Bit(string n, int x, int y)
        {
            string[] g; if (!Bits.TryGetValue(n, out g)) return;
            for (int j = 0; j < g.Length; j++) for (int i = 0; i < g[j].Length; i++) { char c = g[j][i]; if (c != '.') Rect(unchecked((int)(c == 'R' ? 0xFFC6413F : c == 'Y' ? 0xFFF2B84B : c == 'B' ? 0xFF6A9BCC : 0xFFFFFFFF)), x + i, y + j, 1, 1); }
        }

        // 坐在窗口边上：腿垂在边下面晃；钓鱼：线再往下放一截
        public void Dangle(int i, bool rod)
        {
            int[] at = { -8, -4, 2, 6 }; for (int k = 0; k < 4; k++) { int s = R(Math.Sin(i * 0.45 + (k % 2) * 2.2) * 1.4); Rect(Body, at[k], 0, 2, 2); Rect(Body, at[k] + s, 2, 2, 3); }
            if (rod && i < 44) { int n = Math.Min(16, i), bob = i > 34 ? i % 2 * 2 : 0; Rect(Grey, 24, 0, 1, n + bob); Rect(Rust, 23, n + bob, 3, 2); Rect(Cream, 23, n + bob + 2, 3, 1); }
        }

        // 服装层：帽子贴在这个姿势的头顶上，帽檐往下补到贴住头；举过头顶的胳膊、感叹号这些在帽子前面，Zzz 挪到帽子上面
        readonly List<int> arms = new List<int>();
        public void Wear(Hat h)
        {
            if (h == null || !headOn) return; int over = Math.Min(h.Over, headOver), left = (int)Math.Floor((headX2 - h.W) / 2.0 + 0.5), top = headY + over - h.Rows, mid = headX2 / 2; arms.Clear();
            if (headZzz) for (int y = h.Rows; y < headY; y++) for (int x = 0; x < W; x++) if (Px[y * W + x] == Grey) { Px[y * W + x] = 0; Px[(y - h.Rows + over) * W + x] = Grey; }
            for (int j = 0; j < h.Rows; j++) for (int i = 0; i < h.W; i++)
            {
                int p = h.Px[j * h.W + (headFlip ? h.W - 1 - i : i)], X = left + i, Y = top + j; if (p == 0 || X < 0 || X >= W || Y < 0 || Y >= H) continue;
                int was = Px[Y * W + X]; bool skin = was == Body || was == Belly || was == Black, none = (was >> 24 & 255) < 2;
                if (skin && Y < headY) { arms.Add(Y * W + X); continue; }
                if (!none && !skin) continue; Px[Y * W + X] = p;
                if (none && j == h.Rows - 1 && over > 0 && X >= mid - 8 && X < mid + 8) for (int d = 1; d < 4 && Y + d < H && (Px[(Y + d) * W + X] >> 24 & 255) < 2; d++) Px[(Y + d) * W + X] = p;
            }
            // 手挡在帽子前面：帽子上挨着手的一圈暗一点，看得出是手（透明度记成 254，只暗一次）
            foreach (int o in arms) foreach (int n in new int[] { o - 1, o + 1, o + W })
            {
                int c = n >= 0 && n < Px.Length ? Px[n] : 0; if ((c >> 24 & 255) != 255 || c == Body || c == Belly || c == Black) continue;
                Px[n] = unchecked((int)0xFE000000) | (c >> 16 & 255) * 62 / 100 << 16 | (c >> 8 & 255) * 62 / 100 << 8 | (c & 255) * 62 / 100;
            }
        }

        // 变出 / 收起手里的东西时冒的一小团烟；box 是那样东西在画面里占的地方
        public const double PoofSeconds = .34;
        public void Poof(Rectangle box, bool flip, double t)
        {
            double cx = box.Left + box.Width / 2.0 - Art.Mid, cy = box.Top + box.Height / 2.0 - Art.H; if (flip) cx = -cx;
            for (int i = 0; i < 9; i++)
            {
                double a = i * 2.4, k = Math.Sqrt((i + 0.5) / 9) * (0.55 + 0.6 * t); int s = 5 - (int)(t * 5) - (i % 3 == 2 ? 1 : 0); if (s <= 0) continue;
                Rect(unchecked((int)(i % 2 == 0 ? 0xFFF0EEE6 : 0xFFD2D1C7)), R(cx + Math.Cos(a) * box.Width / 2.0 * k - s / 2.0), R(cy + Math.Sin(a) * box.Height / 2.0 * k - s / 2.0), s, s);
            }
        }

        // 两只手扒着窗口边：原点就是那条边。depth 脚在边下面几格，sway 身子甩向哪边，lift 被颠起来几格，
        // beat 第几拍，one 只剩哪只手（-1 左、1 右、0 两只），reach 正在往下滑、手还没够着边
        public int GripX, GripY;   // 身子此刻偏了多少、脚在哪一行：冒的小东西跟着走
        public void DrawGrip(double depth, double sway, double lift, int beat, bool wild, string eyes, int look, int one, bool reach)
        {
            Array.Clear(Px, 0, Px.Length); sway = Cl(sway, -9, 9);
            int d = R(depth - Math.Abs(sway) / 5 - lift), top = d - 16, bx = R(sway * 0.5) + one * 5, lean = R(sway * 0.5); GripX = bx; GripY = d;
            Rect(0x01000000, bx - 13, top - 4, 26, 22); Head(bx, top);
            for (int side = -1; side <= 1; side += 2)
            {
                int hand = side < 0 ? -12 : 8, body = hand + bx, hy = reach ? Math.Min(-2, top - 4) : -2;
                if (one != 0 && side != one) { Rect(Body, body, top + (beat % 2 == 0 ? 3 : -3), 4, beat % 2 == 0 ? 4 : 7); continue; }   // 滑脱的那只手在空中乱挥
                if (one != 0) body = hand + R(sway * 0.3);
                if (d >= 14 || reach) { int to = Math.Max(hy + 2, top - 2), n = Math.Max(Math.Abs(body - hand), to - hy); for (int i = 0; i <= n; i++) Rect(Body, R(hand + (body - hand) * i / (double)n), R(hy + (to - hy) * i / (double)n), 4, 4); }
                else Rect(Body, body, d > 6 ? -2 : top + 4, 4, 4);
            }
            for (int k = 0; k < 3; k++) Rect(Body, bx - 8 + R(lean * k / 3.0), top + 4 * k, 16, 4);
            int[] at = { -8, -4, 2, 6 }; int lx = bx + lean + (Math.Abs(sway) > 5 ? Math.Sign(sway) : 0), q = wild ? beat : beat / 4;
            for (int k = 0; k < 4; k++) Rect(Body, at[k] + lx, d - 4, 2, (k + q) % 2 == 0 ? (wild ? 5 : 4) : 3);
            Eyes(Rect, eyes, bx + look, top + 2);
        }

        static void Eyes(Put e, string k, int x, int y)
        {
            foreach (int i in new int[] { x - 6, x + 4 })
                if (k == "open") e(Black, i, y, 2, 2);
                else if (k == "wide") e(Black, i, y - 1, 2, 3);
                else if (k == "shut") e(Black, i, y + 1, 2, 1);
                else { e(Black, i - 1, y + 1, 1, 1); e(Black, i, y, 2, 1); e(Black, i + 2, y + 1, 1, 1); }
        }
        static void Torso(Put e, int arm, int a, int b, int c, int d)
        {
            int h = arm < -16 ? 6 : 4;
            e(Body, -8, -16, 16, 12); e(Body, -12, arm, 4, h); e(Body, 8, arm, 4, h);
            e(Body, -8, -4, 2, a); e(Body, -4, -4, 2, b); e(Body, 2, -4, 2, c); e(Body, 6, -4, 2, d);
        }

        void Airborne(Flight f)
        {
            int a = Tick(f.Time), lean = R(f.Lean), look = (int)Cl(R(f.Vel.X / 350), -1, 1), l = R(lean / 8.0);
            Put s = (c, x, y, w, h) =>
            {
                for (int k = 0; k < h; k++) Rect(c, x + R(lean * Cl(Math.Floor((y + k + 16) / 4.0) / 3, 0, 1)), y + k, w, 1);
            };
            if (f.Hang)
            {
                bool wild = Math.Abs(f.Vel.X) + Math.Abs(f.Vel.Y) > 260;
                if (a % 8 < 4) Torso(s, -20, 4, 3, 4, 3); else Torso(s, -20, 3, 4, 3, 4);
                Eyes(Rect, wild ? "wide" : "happy", l + (wild ? look : 0), -14);
            }
            else if (f.Phase == Phase.Carried)
            {
                bool wild = Math.Abs(f.Vel.X) + Math.Abs(f.Vel.Y) > 120, kick = wild || a % 14 < 2; int r = a % 2;
                int arm = wild && r == 1 ? -19 : -12;
                if (!kick) Torso(s, arm, 4, 5, 5, 4); else if (r == 0) Torso(s, arm, 5, 3, 5, 3); else Torso(s, arm, 3, 5, 3, 5);
                Eyes(Rect, wild ? "wide" : "open", l + look, -14);
            }
            else if (f.Gear == Gear.Jetpack)
            {
                bool st = f.Phase == Phase.Starting; int leg = st ? 1 : 3;
                Jets(s, f.Thrust, a % 2); Torso(s, -12, leg, leg, leg, leg); Eyes(Rect, st ? "wide" : "open", l + look, -14);
            }
            else if (f.Gear == Gear.Parachute && f.Phase != Phase.Falling)
            {
                bool st = f.Phase == Phase.Starting; int k = Tick(f.PhaseTime);
                Parachute(-lean, !st ? 1 : k == 0 ? 0.25 : k == 1 ? 0.55 : k == 2 ? 1.08 : 1);
                if (a % 8 < 4) Torso(s, -20, 4, 3, 4, 3); else Torso(s, -20, 3, 4, 3, 4);
                Eyes(Rect, st ? "wide" : "happy", l, -14);
            }
            else { Torso(s, a % 2 == 0 ? -18 : -20, 3, 4, 4, 3); Eyes(Rect, "wide", l + look, -14); }
        }

        void Landed(Flight f)
        {
            int r = Tick(f.PhaseTime); bool sag = f.Gear == Gear.Parachute && r < 7, over = sag && r < 4;
            Action drop = () => Dome(-7 * Math.Max(0, r - 3), new int[] { -34, -25, -22, -21, -17, -10, -3 }[r],
                new int[] { 18, 17, 14, 14, 15, 16, 17 }[r], new int[] { 9, 9, 8, 7, 6, 4, 3 }[r]);
            if (sag && !over) drop();
            if (f.Gear == Gear.Jetpack && r < 3)
                Jets((c, x, y, w, h) => Rect(c, x - Math.Sign(x) * 3 * r, y + new int[] { 4, 3, 0 }[r], w, h), 0, 0);
            if (r < 2)
            {
                int t = 3 - r;
                Head(0, t - 15); Rect(Body, -9, t - 15, 18, 13 - t); Rect(Body, -13, t - 11, 4, 4); Rect(Body, 9, t - 11, 4, 4);
                foreach (int x in new int[] { -9, -4, 2, 7 }) Rect(Body, x, -2, 2, 2);
                Eyes(Rect, "shut", 0, t - 13);
            }
            else
            {
                int t = r - (f.Gear == Gear.Parachute ? 4 : 2); bool joy = t >= 0 && t < 5; int up = t == 0 || t == 2 ? 2 : t == 1 ? 3 : 0;
                Put s = (c, x, y, w, h) => Rect(c, x, y - up, w, h);
                Head(0, -16 - up); Torso(s, joy ? -20 : -12, 4, 4, 4, 4);
                if (over) Eyes(s, "wide", 0, -12); else Eyes(s, joy ? "happy" : "open", 0, -14);
            }
            if (over) drop();
        }

        void Dome(int cx, int top, int r, int rows)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int o = 0; o < rows; o++)
                {
                    double s = (rows - 1 - o) / (double)rows; int c = R(r * Math.Sqrt(1 - s * s)); double l = 2 * c / 5.0;
                    foreach (int k in pass == 1 ? new int[] { 1, 3 } : new int[] { 0 })
                    { int i = R(k * l), e = pass == 1 ? R((k + 1) * l) : 2 * c; Rect(pass == 1 ? Cream : Rust, cx - c + i, top + o, e - i, 1); }
                }
        }
        void Parachute(int tilt, double open)
        {
            int r = Math.Max(3, R(18 * open));
            int[,] cords = { { 1 - r, -11 }, { -R(r * 0.35), -9 }, { R(r * 0.35), 8 }, { r - 2, 10 } };
            for (int k = 0; k < 4; k++) for (int i = 0; i <= 11; i++)
                Rect(Grey, R(tilt + cords[k, 0] + (cords[k, 1] - tilt - cords[k, 0]) * i / 11.0), -31 + i, 1, 1);
            int a = R(12 * Math.Min(1, 0.45 + open * 0.6)); Dome(tilt, -31 - a, r, a);
        }
        static void Jets(Put e, double thrust, int n)
        {
            foreach (int r in new int[] { -13, 9 })
            {
                e(Rust, r, -18, 4, 1); e(Grey, r, -17, 4, 11); e(Dark, r < 0 ? r : r + 3, -17, 1, 11); e(Dark, r + 1, -6, 2, 1);
                if (thrust <= 0) continue;
                int i = R(thrust * 8) + n;
                e(Yellow, r + 1, -5, 2, i); e(Flame, r + 3 * (1 - n), -5, 1, (i + 1) / 2); e(Flame, r + 1 + n, i - 5, 1, 2);
            }
        }
    }

    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential)] public struct BMI { public int size, w, h; public short planes, bpp; public int comp, img, xp, yp, used, imp, c0; }
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref PT dst, ref PT size, IntPtr src, ref PT srcPt, int key, ref int blend, int flags);
        [StructLayout(LayoutKind.Sequential)] struct LayerInfo { public int size; public IntPtr dst, at, extent, src, from; public int key; public IntPtr blend; public int flags; public IntPtr dirty; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindowIndirect(IntPtr h, ref LayerInfo i);
        static readonly IntPtr box = Marshal.AllocHGlobal(64);
        // 只把变了的那一块交给系统（l, t, r, b 是窗口里的像素）
        public static bool Refresh(IntPtr h, IntPtr dc, int x, int y, int w, int hh, int l, int t, int r, int b, int alpha)
        {
            int[] v = { x, y, w, hh, 0, 0, 0x01000000 | alpha << 16, 0, l, t, r, b }; Marshal.Copy(v, 0, box, v.Length);
            LayerInfo i = new LayerInfo { size = Marshal.SizeOf(typeof(LayerInfo)), at = box, extent = IntPtr.Add(box, 8), src = dc, from = IntPtr.Add(box, 16), blend = IntPtr.Add(box, 24), flags = 2, dirty = IntPtr.Add(box, 32) }; return UpdateLayeredWindowIndirect(h, ref i);
        }
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        public delegate bool EnumProc(IntPtr h, IntPtr p);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr p);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PE { public int size, use, pid; public IntPtr heap; public int module, threads, parent, pri, flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string exe; }
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(int flags, int pid);
        [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)] static extern bool First(IntPtr h, ref PE e);
        [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)] static extern bool Next(IntPtr h, ref PE e);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        // 每个进程是谁启动的，叫什么
        public static Dictionary<int, KeyValuePair<int, string>> Parents()
        {
            Dictionary<int, KeyValuePair<int, string>> d = new Dictionary<int, KeyValuePair<int, string>>(); IntPtr h = CreateToolhelp32Snapshot(2, 0); if (h == new IntPtr(-1)) return d;
            PE e = new PE { size = Marshal.SizeOf(typeof(PE)) }; if (First(h, ref e)) do d[e.pid] = new KeyValuePair<int, string>(e.parent, e.exe.ToLowerInvariant()); while (Next(h, ref e)); CloseHandle(h); return d;
        }
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr mod, WinEventProc f, int pid, int thread, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
        public static void MoveTo(IntPtr h, int x, int y) { SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x15); }   // 只挪位置：不改大小、不改前后、不抢焦点
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr d);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr d, ref BMI b, uint u, out IntPtr bits, IntPtr s, uint o);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr d);
    }

}
