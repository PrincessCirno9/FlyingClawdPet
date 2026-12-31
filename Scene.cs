using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FlyingClawd
{
    // The two marked poses contain the same, complete object. The remainder
    // after Rest is the pack-away motion for previews and single-use playback.
    sealed class SceneSpec
    {
        internal readonly int Ready, Rest, Left, Right, Top;
        internal int Span { get { return Left + Right - 2 * Art.Mid; } }
        readonly Dictionary<Frame, Frame> reflected = new Dictionary<Frame, Frame>();

        internal SceneSpec(string[] p)
        {
            Ready = int.Parse(p[1]); Rest = int.Parse(p[2]);
            Left = int.Parse(p[3]); Top = int.Parse(p[4]); Right = int.Parse(p[5]);
        }

        // The actor may face left. Counter-mirror the furniture in its own
        // rectangle so the television controls and turntable do not jump sides.
        internal Frame FromRight(Frame frame, Frame idle)
        {
            Frame other;
            if (reflected.TryGetValue(frame, out other)) return other;
            var pixels = (int[])frame.Px.Clone();
            for (int y = Top; y < Art.H; y++) for (int x = Left; x < Right; x++)
            {
                int k = y * Art.W + x, source = y * Art.W + (Left + Right - 1 - x);
                if (Skin(frame.Px[k])) continue;
                pixels[k] = Skin(frame.Px[source]) ? idle.Px[source] : frame.Px[source];
            }
            other = new Frame { Px=pixels, HeadX2=frame.HeadX2, HeadY=frame.HeadY, Left=frame.Left, Ms=frame.Ms };
            reflected.Add(frame,other);
            return other;
        }

        static bool Skin(int c)
        {
            return c==unchecked((int)0xFFD97757) || c==unchecked((int)0xFFBF694D) || c==unchecked((int)0xFF000000);
        }
    }

    partial class Prop
    {
        internal readonly Anim Motion;
        internal readonly string SurfaceScreen;
        readonly int pixelSize, itemLeft, itemRight;
        internal Pet Visitor { get; private set; }
        bool inUse;
        internal bool OnSurface(IntPtr window, string screen, int scale)
        {
            return !IsDisposed && scale==pixelSize && window==on && screen==SurfaceScreen;
        }
        internal double SeatX(double windowLeft, bool right)
        {
            return (on==IntPtr.Zero?x:windowLeft+off) + (Art.Mid + (right?Motion.Scene.Span:0))*pixelSize;
        }
        internal int DockBottom { get { return y+pic.Height; } }
        internal bool Free { get { return Visitor==null && !IsDisposed && clock()-born<Life-Canvas.PoofSeconds; } }
        Canvas cleanup;
        void DrawCleanup(double phase)
        {
            if(cleanup==null)cleanup=new Canvas();
            Array.Clear(cleanup.Px,0,cleanup.Px.Length);
            cleanup.Poof(Motion.F[Motion.Scene.Rest].Props,false,phase);
            using(Graphics g=Graphics.FromImage(pic))
            {
                g.Clear(Color.Transparent);
                for(int row=0;row<Art.H;row++)for(int col=0;col<Art.W;col++)
                {
                    int color=cleanup.Px[(Canvas.FY-Art.H+row)*Canvas.W+Canvas.FX-Art.Mid+col];
                    if(color==0)continue;
                    using(var brush=new SolidBrush(Color.FromArgb(color)))
                        g.FillRectangle(brush,col*pixelSize,row*pixelSize,pixelSize,pixelSize);
                }
            }
        }
        internal void Claim(Pet pet, bool usingNow)
        {
            Visitor=pet; inUse=usingNow;
            if(inUse) { Hide(); shown=""; }
        }
        internal void Release(Pet pet, bool keep)
        {
            if(IsDisposed || Visitor!=pet)return;
            Visitor=null;
            if(inUse && !keep){ Dispose(); return; }
            if(inUse) born=clock();
            inUse=false;
            Tick();
        }
        internal bool HoldsSpace(double left,double right,double bottom)
        {
            return Motion!=null && (Visitor!=null || Free) && Hits(left,right,bottom);
        }
        internal static void ClearSurfaceItems()
        {
            foreach(Prop prop in All.ToArray()) prop.Dispose();
        }
    }

    partial class Pet
    {
        // Keep shared objects local to the window or desktop on which they were set down.
        const double VisitRange = 220;
        Prop station;
        bool approaching, fromRight, reused;
        double visitStart, visitSpeed;

        bool WouldCoverStation(Anim motion)
        {
            if (Prop.All.Count==0 || motion.Scene!=null || motion.Need.IsEmpty) return false;
            double x=HomePx(),y=Home().Y*F;
            double left=x+(motion.Need.Left-Art.Mid)*K, right=x+(motion.Need.Right-Art.Mid)*K;
            foreach (Prop item in Prop.All)
                if (SameSurface(item) && item.HoldsSpace(left,right,y)) return true;
            return false;
        }

        bool SceneRoom(double x)
        {
            Rectangle bounds = perch==IntPtr.Zero ? HomeScreen().WorkingArea :
                Rectangle.Intersect(HomeScreen().WorkingArea,perchR);
            return x>=bounds.Left+14*K && x<=bounds.Right-14*K && !Taken(x,perch,24*K);
        }
        bool SameSurface(Prop p)
        {
            return p.OnSurface(perch,HomeScreen().DeviceName,K) &&
                (perch!=IntPtr.Zero || Math.Abs(p.DockBottom-Home().Y*F)<2);
        }
        bool ChooseStation(Anim motion,out Prop found,out bool right)
        {
            found=null; right=false;
            double x=HomePx(), y=Home().Y*F;
            if(y-37*K<HomeScreen().WorkingArea.Top)return false;
            double best=double.MaxValue;
            bool nearby=false;
            foreach(Prop p in Prop.All)
            {
                if(p.Motion!=motion || !SameSurface(p))continue;
                double leftSeat=p.SeatX(perchR.Left,false),rightSeat=p.SeatX(perchR.Left,true);
                double distance=Math.Min(Math.Abs(leftSeat-x),Math.Abs(rightSeat-x));
                if(distance>VisitRange*K)continue;
                nearby=true;
                if(!p.Free || distance>=best)continue;
                bool side=x>(leftSeat+rightSeat)*.5;
                if(!SceneRoom(side?rightSeat:leftSeat))continue;
                found=p;right=side;best=distance;
            }
            if(nearby)return found!=null;

            // Place a new object towards a neighbour when possible, keeping
            // the opposite seat available for them. Never displace another prop.
            double near=double.MaxValue; bool preferLeft=x>HomeScreen().WorkingArea.Left+HomeScreen().WorkingArea.Width*.5;
            foreach(Pet p in All)
            {
                if(p==this || p.perch!=perch || p.leaving || p.away || p.HomeScreen().DeviceName!=HomeScreen().DeviceName ||
                    Math.Abs(p.HomePx()-x)>=near)continue;
                near=Math.Abs(p.HomePx()-x); preferLeft=p.HomePx()<x;
            }
            var spec=motion.Scene;
            for(int attempt=0;attempt<2;attempt++)
            {
                bool flip=attempt==0?preferLeft:!preferLeft;
                double origin=x-(flip?spec.Span*K:0);
                double a=origin+(spec.Left-Art.Mid)*K, b=origin+(spec.Right-Art.Mid)*K;
                Rectangle limit=perch==IntPtr.Zero?HomeScreen().WorkingArea:Rectangle.Intersect(perchR,HomeScreen().WorkingArea);
                if(a<limit.Left+K || b>limit.Right-K || Taken((a+b)*.5,perch,(spec.Right-spec.Left)*K*.5+13*K))continue;
                if(Prop.All.Exists(p=>p.Hits(a-K,b+K,y)))continue;
                right=flip;return true;
            }
            return false;
        }

        bool StartStation(Anim motion,double now)
        {
            if(!atHome || leaving || down || station!=null || trayHidden || hiddenFull || grip!=0 || hang!=0)return false;
            Prop candidate;
            bool right;
            if(!ChooseStation(motion,out candidate,out right))return false;
            fromRight=right;
            reused=candidate!=null;
            var spec=motion.Scene;
            walking=false; napUntil=0;
            if(!reused)
            {
                double x=HomePx()-(right?spec.Span*K:0);
                string screen=HomeScreen().DeviceName;
                candidate=new Prop(motion.F[spec.Ready].Px,unchecked((int)0xFFD97757),unchecked((int)0xFFBF694D),
                    x,Home().Y*F,K,perch,perchR.Left,()=>Now,
                    ()=>trayHidden || All.Exists(p=>p.hiddenFull && p.HomeScreen().DeviceName==screen),motion,screen);
                station=candidate;
                candidate.Claim(this,true);
                StartFrames(motion,0,now);
                return true;
            }
            station=candidate; visitStart=now; visitSpeed=0; approaching=true;
            candidate.Claim(this,false);
            double goal=candidate.SeatX(perchR.Left,right);
            if(Math.Abs(goal-HomePx())<=1)Arrive(now);
            else
            {
                walkLeft=goal<HomePx();
                StartFrames(Art.Anims["walk"],0,now);
                held=true;
            }
            return true;
        }

        void Arrive(double now)
        {
            var item=station;
            SetX(item.SeatX(perchR.Left,fromRight));fly.At=Home();
            approaching=false; item.Claim(this,true);
            StartFrames(item.Motion,item.Motion.Scene.Ready,now);
            if(debug)Log("   #"+slot+" reuses "+item.Motion.Name+" at "+(int)HomePx());
        }
        void StopStation()
        {
            var item=station;
            if(item==null)return;
            bool keep=reused || (cur==item.Motion && idx>=item.Motion.Scene.Ready);
            station=null; approaching=fromRight=reused=false;
            item.Release(this,keep);
        }
        void CancelVisit()
        {
            if(station==null)return;
            bool moving=approaching;
            Anim action=station.Motion;
            StopStation();
            if(cur==action || (moving && cur!=null && cur.Name=="walk")) { cur=null;held=false;force=true; }
        }
        void VisitTick(double now,double dt)
        {
            if(station==null)return;
            Anim motion=station.Motion;
            if(!SameSurface(station) || station.Visitor!=this || !motion.Fits(wear) || !atHome ||
                dragging || (down && approaching) || leaving || trayHidden || hiddenFull || grip!=0 || hang!=0 ||
                (approaching ? cur==null || cur.Name!="walk" : cur!=motion))
            { CancelVisit(); return; }
            if(!approaching)return;
            double goal=station.SeatX(perchR.Left,fromRight);
            if(now-visitStart>6 || !SceneRoom(goal) || Pending()!=null || Want0()!=null ||
                Burying() || Watching || guest!=null || todo.Count!=0)
            { CancelVisit(); return; }
            // Ease into the walk and brake before reaching the keys.
            double x=HomePx(), distance=Math.Abs(goal-x), accel=210*K;
            visitSpeed=Math.Min(visitSpeed+accel*dt,Math.Min(60*K,Math.Sqrt(2*accel*distance)));
            if(distance<=visitSpeed*dt+1) { Arrive(now); return; }
            walkLeft=goal<x;
            SetX(x+(walkLeft?-1:1)*visitSpeed*dt); fly.At=Home(); force=true;
        }
        Frame CurrentPose()
        {
            var pose=cur.F[idx];
            if(scrollLeft && cur.Name=="springScroll")return ReadableScroll(pose);
            if(fromRight && !approaching && cur.Scene!=null)
                return cur.Scene.FromRight(pose,cur.F[cur.Scene.Ready]);
            return pose;
        }
    }
}
