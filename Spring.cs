using System;
using System.Drawing;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Pet
    {
        // The holiday interaction never goes through Claude's message queue.
        // A reservation belongs to the two visible pets, not to a session.
        Packet exchange;
        bool throwingLeft;
        bool scrollLeft;
        int GiftClaw { get { return exchange==null ? 0 : exchange.Lift*(exchange.Leftward?1:-1); } }

        bool ScrollRoom(bool left)
        {
            double x=HomePx(), y=Home().Y*F;
            var area=HomeScreen().WorkingArea;
            double a=x+(left?-28:8)*K,b=x+(left?-8:28)*K;
            if(a<area.Left || b>area.Right || y-37*K<area.Top)return false;
            foreach(Pet p in All)
                if(p!=this && p.Visible && Math.Abs(p.Home().Y*F-y)<37*K &&
                   a<p.HomePx()+12*K && b>p.HomePx()-12*K)return false;
            foreach(Prop p in Prop.All)if(p.Hits(a,b,y))return false;
            return true;
        }

        // Counter-flip the silk, never the words, when the free side is on the left.
        static readonly System.Collections.Generic.Dictionary<Frame,Frame> reverseScroll =
            new System.Collections.Generic.Dictionary<Frame,Frame>();
        static Frame ReadableScroll(Frame pose)
        {
            Frame copy;
            if(reverseScroll.TryGetValue(pose,out copy))return copy;
            int[] px=(int[])pose.Px.Clone();
            for(int y=0;y<Art.H;y++)Array.Reverse(px,y*Art.W+40,11);
            copy=new Frame{Px=px,HeadX2=pose.HeadX2,HeadY=pose.HeadY,Left=pose.Left,Ms=pose.Ms};
            reverseScroll.Add(pose,copy);
            return copy;
        }

        sealed partial class Mini
        {
            internal Packet Present;
            internal bool CanCatch
            {
                get { return !IsDisposed && Visible && !pressed && phase==Phase.Roam && !Returning &&
                    !host.hiddenFull && host.Visible && host.sessions.Contains(Target); }
            }
            internal void Celebrate(double now)
            {
                pose=2;poseAt=now;planAt=now+1.2;
            }
        }

        bool FreeForGift()
        {
            return !IsDisposed && Visible && atHome && !trayHidden && !hiddenFull && !leaving && !away &&
                fadeAt<0 && !dragging && hang==0 && grip==0 && trip==null && peek==0 &&
                !walking && !Watching && guest==null && job==null && letters.Count==0 && station==null &&
                Pending()==null && Busy()==null && SleepingSession()==null && ResultSession()==null &&
                !Burying() && !(Main && (Now<alarmUntil || focusEnd>0)) && Now>=actUntil;
        }

        bool FreeToCatch()
        {
            return FreeForGift() && !down && !menu.Visible && cur==null && todo.Count==0 && Now>=napUntil;
        }

        Form GiftTarget()
        {
            if(exchange!=null || trayHidden || !atHome || away || leaving || hiddenFull)return null;
            Rectangle area=HomeScreen().WorkingArea;
            double x=HomePx(), y=Home().Y*F;
            if(y<area.Top+37*K)return null;
            Form best=null; double cost=double.MaxValue;
            // Pick an idle session first. Mini helpers can join in when there
            // is only one big crab, without redirecting clicks or waking a job.
            foreach(Pet other in All)
            {
                if(other==this || other.exchange!=null || !other.FreeToCatch() ||
                    other.HomeScreen().DeviceName!=HomeScreen().DeviceName)continue;
                double dx=other.HomePx()-x,dy=other.Home().Y*F-y;
                if(Math.Abs(dx)<39*K || other.Home().Y*F<area.Top+35*K)continue;
                double distance=dx*dx+dy*dy;
                if(distance<cost) { best=other;cost=distance; }
            }
            if(best==null)foreach(Mini child in Mini.Active)
            {
                if(child.Present!=null || !child.CanCatch || !area.Contains(child.FootX,child.FootY-1))continue;
                double dx=child.FootX-x,dy=child.FootY-y;
                if(Math.Abs(dx)<19*K || child.FootY<area.Top+32*K)continue;
                double distance=dx*dx+dy*dy;
                if(distance<cost) { best=child;cost=distance; }
            }
            if(best==null)return null;
            double dir=(best is Mini?((Mini)best).FootX:((Pet)best).HomePx())<x?-1:1;
            if(x+dir*22*K<area.Left || x+dir*22*K>area.Right)return null;
            foreach(Prop item in Prop.All)
                if(item.Hits(x+Math.Min(8*dir,22*dir)*K,x+Math.Max(8*dir,22*dir)*K,y))return null;
            return best;
        }

        bool GivePacket(double now)
        {
            Form target=GiftTarget();
            if(target==null || !FreeForGift())return false;
            exchange=new Packet(this,target);
            throwingLeft=exchange.Leftward;
            StartFrames(Art.Anims["redPacket"],0,now);
            if(debug)Log("   gift #"+slot+" -> "+(target is Mini?"helper":"#"+((Pet)target).slot));
            return true;
        }

        void EndGift()
        {
            if(exchange!=null)exchange.Interrupt(this);
        }

        // The overlay is click-through and uses the actual pixels from the
        // last frame held in the giver's claw. No second art copy or timer.
        sealed class Packet : Form
        {
            static readonly Anim motion=Art.Anims["redPacket"];
            static readonly int lastHeld=motion.F.FindLastIndex(f=>!f.Props.IsEmpty);
            static readonly Frame heldPose=motion.F[lastHeld];
            static readonly Rectangle box=heldPose.Props;
            readonly Pet giver,friend;
            readonly Mini tiny;
            readonly int scale;
            readonly Rectangle bounds;
            internal readonly bool Leftward;
            internal double Launch=-1,Duration;
            internal Point Center;
            internal int Lift;
            internal double Opening;
            Point origin;
            internal const int Mid=17, Base=29;
            internal const double Unwrap=.96;
            internal Packet(Pet from,Form to)
            {
                FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
                StartPosition=FormStartPosition.Manual;
                giver=from;friend=to as Pet;tiny=to as Mini;
                bounds=from.HomeScreen().WorkingArea;scale=K;
                Leftward=(tiny!=null?tiny.FootX:friend.HomePx())<from.HomePx();
                if(tiny!=null)tiny.Present=this;
                else {friend.exchange=this;friend.force=true;}
            }
            protected override CreateParams CreateParams
            {
                get { var p=base.CreateParams; p.ExStyle|=0x80000|0x20|0x80|0x08000000|0x8;return p; }
            }
            protected override bool ShowWithoutActivation {get{return true;}}
            internal void Interrupt(Pet interrupted)
            {
                Stop();
                if(interrupted!=giver && giver.cur==motion)giver.Cut(Now);
            }
            internal void Stop()
            {
                if(giver.exchange==this)giver.exchange=null;
                if(friend!=null && friend.exchange==this){friend.exchange=null;friend.force=true;}
                if(tiny!=null && tiny.Present==this)tiny.Present=null;
                Dispose();
            }
            internal bool Ready()
            {
                if(scale!=K || giver.cur!=motion || giver.wear!="caishen" || !giver.FreeForGift())return false;
                if(tiny!=null)return tiny.CanCatch && bounds.Contains(tiny.FootX,tiny.FootY-1);
                return friend.FreeToCatch() && bounds==friend.HomeScreen().WorkingArea;
            }
            Point CatchPoint()
            {
                int sign=Leftward?1:-1;
                int cx=tiny==null?(int)Math.Round(friend.HomePx()):tiny.FootX;
                int cy=tiny==null?(int)Math.Round(friend.Home().Y*F):tiny.FootY;
                // A nearby mini catches overhead so the large envelope does not obscure its face.
                bool above=tiny!=null && Math.Abs(cx-giver.HomePx())<38*K;
                int x=above?cx:cx+sign*(tiny==null?17:11)*K;
                return new Point(Math.Max(bounds.Left+7*K,Math.Min(bounds.Right-7*K,x)),
                    cy-(above?16:tiny==null?11+Lift:8)*K);
            }
            internal void Advance(double now)
            {
                if(!Ready()){Stop();if(giver.cur==motion)giver.Cut(now);return;}
                if(giver.idx<=lastHeld)return;
                Point dest=CatchPoint();
                if(Launch<0)
                {
                    Launch=now;
                    int side=Leftward?-1:1;
                    origin=new Point((int)Math.Round(giver.HomePx())+side*(box.Left+box.Width/2-Art.Mid)*K,
                        (int)Math.Round(giver.Home().Y*F)+(box.Top+box.Height/2-Art.H)*K);
                    double dx=(dest.X-origin.X)/(double)K,dy=(dest.Y-origin.Y)/(double)K;
                    Duration=Math.Min(.95,.52+Math.Sqrt(dx*dx+dy*dy)/420);
                    if(debug)Log("   red packet in flight");
                }
                double t=Math.Min(1,(now-Launch)/Duration),u=t*t*(3-2*t);
                Opening=Math.Max(0,(now-Launch-Duration)/Unwrap);
                if(friend!=null)
                {
                    int up=(int)Math.Round(4*Math.Min(1,Math.Max(0,(t-.65)/.35))*
                        Math.Min(1,Math.Max(0,(1-Opening)/.35)));
                    if(up!=Lift){Lift=up;friend.force=true;dest=CatchPoint();}
                }
                double arc=Math.Min(51*K,15*K+Math.Abs(origin.X-dest.X)*.21);
                arc=Math.Max(0,Math.Min(arc,Math.Min(origin.Y,dest.Y)-bounds.Top-8*K));
                Center=new Point((int)Math.Round(origin.X+(dest.X-origin.X)*u),
                    (int)Math.Round(origin.Y+(dest.Y-origin.Y)*u-4*arc*t*(1-t)));
                if(Opening>=1)
                {
                    Stop();
                    if(tiny!=null)tiny.Celebrate(now);
                    else {friend.Pop("heart",2);friend.Play("happy",now);}
                    if(debug)Log("   red packet opened by "+(tiny==null?"#"+friend.slot:"helper"));
                    return;
                }
                using(var frame=Picture(K)) ShowLayer(this,frame,Center.X-Mid*K,Center.Y-Base*K);
            }
            internal Bitmap Picture(int k)
            {
                var pixels=new Bitmap(Mid*2*k,(Base+9)*k);
                using(var g=Graphics.FromImage(pixels))
                {
                    Action<Brush,int,int,int,int> fill=(b,x,y,w,h)=>g.FillRectangle(b,(Mid+x)*k,(Base+y)*k,w*k,h*k);
                    double p=Opening;
                    int open=(int)Math.Round(4*Math.Min(1,Math.Max(0,(p-.12)*5)));
                    int sink=(int)Math.Round(14*Math.Max(0,(p-.67)/.33));
                    using(var gold=new SolidBrush(Color.FromArgb(242,184,75)))
                    using(var shine=new SolidBrush(Color.FromArgb(255,229,128)))
                    using(var dark=new SolidBrush(Color.FromArgb(156,47,46)))
                    {
                        if(open>0 && sink<14)fill(dark,-5,-7-open+sink,10,open);
                        for(int j=0;j<box.Height-sink;j++)for(int i=0;i<box.Width;i++)
                        {
                            int x=Leftward?box.Right-1-i:box.Left+i;
                            int c=heldPose.Px[(box.Top+j)*Art.W+x];
                            using(var brush=new SolidBrush(Color.FromArgb(c)))
                                fill(brush,i-5,j-7+sink,1,1);
                        }
                        if(open>0 && sink<14)fill(gold,-5,-7+sink,10,1);
                        if(p>.20 && p<.94)
                        {
                            double v=(p-.20)/.74;
                            int y=-6-(int)Math.Round(16*(1-(1-v)*(1-v)));
                            int radius=(int)Math.Round(3*Math.Abs(Math.Cos(v*Math.PI*2))*Math.Min(1,(1-v)*4));
                            fill(gold,-radius,y-2,2*radius+1,5);
                            if(radius>0)
                            {
                                fill(shine,1-radius,y-3,2*radius-1,1);
                                fill(gold,1-radius,y+3,2*radius-1,1);
                                fill(dark,0,y,1,1);
                            }
                            if(v>.28 && v<.91)foreach(int side in new[]{-1,1})
                            {
                                int x=side*(int)Math.Round(5+v*6);
                                fill(shine,x-1,y+side*3,3,1);fill(shine,x,y+side*3-1,1,3);
                            }
                        }
                    }
                }
                return pixels;
            }
        }
    }
}
