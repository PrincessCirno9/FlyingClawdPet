using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Session
    {
        // Fallback for installations without SubagentStart/Stop. A background
        // tool_result acknowledges launch, not completion, so leave those to hooks.
        internal sealed class AgentCall { internal double Earliest; internal string Identity; }
        internal readonly Dictionary<string,AgentCall> ForegroundAgents = new Dictionary<string,AgentCall>();
        internal void AgentResult(string toolId, Dictionary<string,object> row)
        {
            AgentCall call;
            if(!ForegroundAgents.TryGetValue(toolId,out call))return;
            string identity=Str(Get(row,"toolUseResult") as Dictionary<string,object>,"agentId");
            if(identity.Length>0 && identity.Length<=120)call.Identity=identity;
        }
        internal readonly Dictionary<string,long> AgentStamps = new Dictionary<string,long>();
        internal bool HasAgentHooks;
        internal bool ToolStillOpen(string id) { return !Closed && Working && open.ContainsKey(id); }
    }

    partial class Pet
    {
        static void ShowLayer(Form overlay,Bitmap frame,int ox,int oy)
        {
            IntPtr dc=Native.CreateCompatibleDC(IntPtr.Zero),bmp=frame.GetHbitmap(Color.FromArgb(0)),old=Native.SelectObject(dc,bmp);
            try
            {
                Native.PT dst=new Native.PT{x=ox,y=oy},src=new Native.PT(),sz=new Native.PT{x=frame.Width,y=frame.Height};
                int blend=0x01FF0000;
                if(!overlay.Visible)overlay.Show();
                Native.UpdateLayeredWindow(overlay.Handle,IntPtr.Zero,ref dst,ref sz,dc,ref src,0,ref blend,2);
            }
            finally { Native.SelectObject(dc,old);Native.DeleteObject(bmp);Native.DeleteDC(dc); }
        }

        void TrackAgents(Session session, double now)
        {
            if(session.ForegroundAgents.Count==0)return;
            foreach(var pair in new Dictionary<string,Session.AgentCall>(session.ForegroundAgents))
            {
                bool open=session.ToolStillOpen(pair.Key);
                if(!open)
                {
                    Mini.CompleteTool(session,pair.Key,pair.Value.Identity,now);
                    session.ForegroundAgents.Remove(pair.Key);
                }
                else if(!session.HasAgentHooks && now>=pair.Value.Earliest)
                {
                    string id=pair.Value.Identity.Length==0?pair.Key:pair.Value.Identity;
                    Mini.Start(this,session,id,true,now).ToolId=pair.Key;
                }
            }
        }

        void AgentEvent(Session session,string id,bool start,long ticks,double now)
        {
            if(id.Length==0 || session.Closed)return;
            long last;
            if(ticks>0 && session.AgentStamps.TryGetValue(id,out last) && ticks<=last)return;
            if(ticks>0)session.AgentStamps[id]=ticks;
            if(start)
            {
                session.Seen=Math.Max(session.Seen,now);
                session.HasAgentHooks=true;
                session.ForegroundAgents.Clear();
                Mini.Start(this,session,id,false,now);
            }
            else Mini.End(session,id,now);
        }

        // Small, independent layered windows. They never join Pet.All or claim
        // a session slot. Keep the Session itself, even when the parent is shared.
        sealed partial class Mini : Form
        {
            internal static readonly List<Mini> Active=new List<Mini>();
            static readonly Timer pulse=new Timer{Interval=30};
            static readonly Color shell=Color.FromArgb(0xD9,0x77,0x57);
            enum Phase { Arrive, Roam, Drag, Settle, Return, Smoke }
            readonly Pet host;
            internal readonly Session Target;
            internal string Id;
            internal string ToolId;
            internal bool Fallback;
            readonly int place;
            Phase phase;
            double x,y,originX,originY,started,duration,last,aim,planAt,poseAt;
            double parentX,parentY,dropX,dropY;
            int pose;
            IntPtr dropWindow;
            bool detached, pressed, pulled, finishOnDrop;
            Point downPoint; double grabbedX,grabbedY;
            int paintedX=int.MinValue,paintedY,paintedKey=-1;
            internal bool Returning { get { return phase==Phase.Return||phase==Phase.Smoke||finishOnDrop; } }
            internal int FootX { get { return (int)Math.Round(x); } }
            internal int FootY { get { return (int)Math.Round(y); } }

            static Mini()
            {
                pulse.Tick+=(sender,args)=>{
                    double now=Now;
                    foreach(Mini m in Active.ToArray())if(!m.IsDisposed)m.Advance(now);
                };
            }
            Mini(Pet host,Session session,string id,bool fallback,double now)
            {
                this.host=host;Target=session;Id=id;Fallback=fallback;
                FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
                StartPosition=FormStartPosition.Manual;Cursor=Cursors.Hand;
                var occupied=new HashSet<int>();
                foreach(Mini m in Active)if(m.host==host)occupied.Add(m.place);
                int spot=0;while(occupied.Contains(spot))spot++;
                place=spot;last=now;poseAt=now;planAt=now+1+spot*.13;
                ParentPoint();
                x=parentX;y=parentY-8*K;
                Begin(Phase.Arrive,now,.46+Math.Min(spot,5)*.035);
                Active.Add(this);
                if(!pulse.Enabled)pulse.Start();
                if(debug) Log("   mini + #"+host.slot+" · "+id);
            }
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams
            {
                get { var p=base.CreateParams;p.ExStyle|=0x80000|0x80|0x08000000|0x8;return p; }
            }
            internal static Mini Start(Pet parent,Session session,string id,bool fallback,double now)
            {
                Mini same=Active.Find(m=>m.Target==session && m.Id==id && (!fallback||m.Fallback));
                if(same==null&&!fallback)
                {
                    // A late authoritative start adopts a provisional helper instead
                    // of creating a second pet for the same foreground call.
                    same=Active.Find(m=>m.Target==session && m.Fallback && !m.Returning && !m.Cached);
                    if(same!=null)same.Id=id;
                }
                if(same==null)return new Mini(parent,session,id,fallback,now);
                same.Fallback=fallback;
                same.finishOnDrop=false; same.leaveAt=double.PositiveInfinity;
                if(same.phase==Phase.Return||same.phase==Phase.Smoke)
                {
                    same.detached=false;same.dropWindow=IntPtr.Zero;
                    same.Begin(Phase.Arrive,now,.42);
                }
                return same;
            }
            internal static void CompleteTool(Session session,string toolId,string identity,double now)
            {
                Mini m=Active.Find(a=>a.Target==session && a.Fallback && a.ToolId==toolId);
                if(m==null)return;
                if(identity.Length>0)
                {
                    Mini previous=Active.Find(a=>a!=m&&a.Target==session&&a.Id==identity);
                    if(previous!=null)
                    {
                        if(previous.Fallback)previous.leaveAt=now+KeepSeconds;
                        m.Dispose();return;
                    }
                    m.Id=identity;
                }
                m.Rest(now);
            }
            internal static void End(Session session,string id,double now)
            {
                Mini m=Active.Find(a=>a.Target==session&&!a.Fallback&&a.Id==id);
                if(m!=null)m.Rest(now);
            }
            internal static void CloseFor(Pet parent)
            {
                foreach(var m in Active.ToArray())if(parent.Main||m.host==parent)m.Dispose();
            }
            internal static void HideAll()
            {
                foreach(var m in Active.ToArray())m.Conceal();
            }
            internal static bool HasActive(Session session)
            {
                return Active.Exists(m=>m.Target==session&&!m.Returning);
            }
            void Conceal()
            {
                if(pressed)ReleasePointer(false);
                if(Returning){Dispose();return;}
                if(Visible)Hide();
                paintedKey=-1;
            }
            protected override void Dispose(bool disposing)
            {
                if(disposing && Active.Remove(this))
                {
                    if(tip!=null)tip.Dispose();
                    if(Active.Count==0)pulse.Stop();
                    if(debug)Log("   mini - #"+host.slot+" · "+Id);
                }
                base.Dispose(disposing);
            }
            void ParentPoint()
            {
                parentX=host.fly.At.X*F+host.Shift();parentY=host.fly.At.Y*F;
            }
            void Begin(Phase mode,double now,double seconds)
            {
                phase=mode;originX=x;originY=y;started=now;duration=seconds;paintedKey=-1;
            }
            void Return(double now)
            {
                if(Returning)return;
                if(pressed){finishOnDrop=true;return;}
                double distance=Math.Sqrt((x-parentX)*(x-parentX)+(y-parentY)*(y-parentY));
                Begin(Phase.Return,now,Math.Min(1.8,.46+distance/(510*K)));
                if(debug)Log("   mini returns to #"+host.slot+" · "+Id);
            }
            static double Between(double n,double low,double high)
            {
                return Math.Max(low,Math.Min(high,n));
            }
            void RestingPlace(out double goalX,out double ground)
            {
                if(detached)
                {
                    if(dropWindow!=IntPtr.Zero)
                    {
                        Rectangle r;
                        if(Win.Where(dropWindow,out r))
                        {
                            goalX=Between(r.Left+dropX+aim*K,r.Left+7*K,r.Right-7*K);ground=r.Top;return;
                        }
                        dropWindow=IntPtr.Zero;dropX=x;dropY=Screen.FromPoint(new Point(FootX,FootY)).WorkingArea.Bottom;
                    }
                    var area=Screen.FromPoint(new Point((int)dropX,(int)dropY-1)).WorkingArea;
                    goalX=Between(dropX+aim*K,area.Left+7*K,area.Right-7*K);ground=area.Bottom;return;
                }
                Rectangle bounds=host.HomeScreen().WorkingArea;
                if(host.perch!=IntPtr.Zero)bounds=Rectangle.Intersect(bounds,host.perchR);
                ground=parentY;
                double left=parentX-bounds.Left,right=bounds.Right-parentX;
                // Allocate paired positions first, then the roomier side. Never
                // mirror a missing position onto a sibling at a monitor edge.
                int l=Math.Max(0,(int)Math.Floor((left/K-36)/24)+1);
                int rCount=Math.Max(0,(int)Math.Floor((right/K-36)/24)+1);
                int slots=Math.Max(1,l+rCount), column=place%slots, pairs=Math.Min(l,rCount);
                int side=column<2*pairs?(column%2==0?-1:1):l>rCount?-1:1;
                int ring=column<2*pairs?column/2:column-pairs;
                ground-=12*K*(place/slots+(l+rCount==0?2:0));
                goalX=Between(parentX+(side*(25+ring*24)+aim)*K,bounds.Left+7*K,bounds.Right-7*K);
            }
            internal const double KeepSeconds=5*60;
            double leaveAt=double.PositiveInfinity;
            internal bool Cached { get { return !Returning && !double.IsPositiveInfinity(leaveAt); } }
            internal void Rest(double now)
            {
                if(Returning||Cached)return;
                leaveAt=now+KeepSeconds;
                if(debug)Log("   mini resting #"+host.slot+" · "+Id);
            }
            internal void Advance(double now)
            {
                if(IsDisposed)return;
                double dt=Between(now-last,0,.05);last=now;
                if(host.IsDisposed){Dispose();return;}
                if(host.sessions.Contains(Target))
                {
                    ParentPoint();
                    if(Target.Closed || (Fallback && !Target.ToolStillOpen(ToolId)))Rest(now);
                }
                else Return(now);
                if(now>=leaveAt)Return(now);
                if(!detached && !host.atHome && phase==Phase.Arrive)
                { started=now;originX=parentX;originY=parentY-8*K;Conceal();return; }
                if(trayHidden || host.away || host.hiddenFull || !host.Visible)
                { Conceal();return; }
                double gx,gy;
                RestingPlace(out gx,out gy);
                if(phase==Phase.Drag || pressed){Render(now);return;}
                if(phase==Phase.Smoke)
                {
                    if(now-started>=Canvas.PoofSeconds) {Dispose();return;}
                    Render(now);return;
                }
                if(phase==Phase.Return)
                {
                    gx=parentX+(originX<parentX?-10:10)*K;
                    gy=parentY-6*K;
                }
                if(phase!=Phase.Roam)
                {
                    double t=Between((now-started)/duration,0,1);
                    double smooth=t*t*(3-2*t);
                    double h=phase==Phase.Settle?0:phase==Phase.Return?
                        Math.Min(75*K,24*K+Math.Abs(gx-originX)*.13):17*K;
                    x=originX+(gx-originX)*smooth;
                    y=originY+(gy-originY)*(phase==Phase.Settle?t*t:smooth)-4*h*t*(1-t);
                    if(t>=1)
                    {
                        if(phase==Phase.Return)
                        {
                            Begin(Phase.Smoke,now,Canvas.PoofSeconds);
                            if(!quiet && host.sessions.Contains(Target))host.Pop("star",1);
                        }
                        else { phase=Phase.Roam;poseAt=now;planAt=now+.6+place*.13; }
                    }
                }
                else
                {
                    if(now>=planAt)
                    {
                        planAt=now+2.2+rnd.NextDouble()*3.6;
                        poseAt=now;pose=quiet?0:rnd.Next(5);
                        aim=quiet?0:(detached?20:5)*(2*rnd.NextDouble()-1);
                    }
                    double speed=K*dt*(Math.Abs(gx-x)>40*K?70:15);
                    x+=Between(gx-x,-speed,speed);
                    double hop=now-poseAt;
                    if(!quiet && pose==2 && hop<1.1)
                        gy-=4*K*Math.Abs(Math.Sin(hop*Math.PI/.55));
                    y+=Between(gy-y,-100*K*dt,100*K*dt);
                    if(!detached && (Math.Abs(gx-x)>120*K || Math.Abs(gy-y)>40*K))
                        Begin(Phase.Arrive,now,.65);
                }
                Render(now);
            }

            // Scalar poses keep the two little square eyes crisp even at 2x desktop scale.
            const int WidthCells=30,HeightCells=28,Mid=15,Foot=21;
            int PoseKey(double now)
            {
                if(phase==Phase.Smoke)return 100+(int)(20*(now-started)/Canvas.PoofSeconds);
                if(phase!=Phase.Roam)return 20;
                double gx,gy;RestingPlace(out gx,out gy);
                if(Math.Abs(gx-x)>K)return 10+((int)(now*9)%2);
                double t=now-poseAt;
                if(pose==1 && t<1.1)return 2+(int)(t*8)%2;
                if(pose==2 && t<1.15)return 4+(int)(t*7)%2;
                if(pose==3 && t<1.2)return 6+(int)(t*4)%2;
                if(pose==4 && t<1.7)return 8;
                return (t+.73*place)%3.1<.12?1:0;
            }
            internal Bitmap Picture(int key,int k)
            {
                var bmp=new Bitmap(WidthCells*k,HeightCells*k);
                using(Graphics g=Graphics.FromImage(bmp))
                {
                    if(key>=100)
                    {
                        var cloud=new Canvas();
                        cloud.Poof(new Rectangle(Art.Mid-6,Art.H-9,12,9),false,(key-100)/20.0);
                        for(int j=0;j<HeightCells;j++)for(int i=0;i<WidthCells;i++)
                        {
                            int pixel=cloud.Px[(Canvas.FY+j-Foot)*Canvas.W+Canvas.FX+i-Mid];
                            if(pixel!=0)using(var brush=new SolidBrush(Color.FromArgb(pixel)))
                                g.FillRectangle(brush,i*k,j*k,k,k);
                        }
                        return bmp;
                    }
                    using(var hit=new SolidBrush(Color.FromArgb(1,0,0,0)))
                        g.FillRectangle(hit,(Mid-8)*k,(Foot-11)*k,16*k,13*k);
                    int top=key==8?-7:-8;
                    using(var orange=new SolidBrush(shell))
                    {
                        g.FillRectangle(orange,(Mid-4)*k,(Foot+top)*k,8*k,(-top-2)*k);
                        int l=key==20||key==2?-10:key==4?-7:-6;
                        int r=key==20||key==3?-10:key==5?-7:-6;
                        g.FillRectangle(orange,(Mid-6)*k,(Foot+l)*k,2*k,2*k);
                        g.FillRectangle(orange,(Mid+4)*k,(Foot+r)*k,2*k,2*k);
                        for(int i=0;i<4;i++)
                        {
                            bool up=(key==10&&i%2==1)||(key==11&&i%2==0);
                            int dx=i<2?i*2-4:i*2-3;
                            g.FillRectangle(orange,(Mid+dx)*k,(Foot-2)*k,k,(up?1:2)*k);
                        }
                    }
                    int look=key==6?-1:key==7?1:0;
                    foreach(int off in new[]{-3,2})
                        g.FillRectangle(Brushes.Black,(Mid+off+look)*k,(Foot+top+1)*k,k,key==1||key==8?Math.Max(1,k/2):k);
                }
                return bmp;
            }
            void Render(double now)
            {
                int ox=FootX-Mid*K,oy=FootY-Foot*K,key=PoseKey(now),stamp=key+256*K;
                if(Visible && paintedKey==stamp)
                {
                    if(ox!=paintedX||oy!=paintedY)Native.MoveTo(Handle,ox,oy);
                }
                else using(var frame=Picture(key,K))ShowLayer(this,frame,ox,oy);
                paintedKey=stamp;paintedX=ox;paintedY=oy;
            }
            internal void Press(Point pt)
            {
                if(Returning || pressed)return;
                pressed=true;pulled=false;downPoint=pt;grabbedX=x-pt.X;grabbedY=y-pt.Y;
            }
            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                if(Returning || !host.sessions.Contains(Target))return;
                if(tip==null)tip=new ToolTip { InitialDelay=350, AutoPopDelay=4000 };
                string remaining=Cached ? Ui.T(" · 还会待 "," · Staying ")+Math.Max(1,(int)Math.Ceiling((leaveAt-Now)/60))+Ui.T(" 分钟"," min") : "";
                tip.SetToolTip(this,Label(Target,"\n")+Talk.Say(Cached?"mini:rest":"mini:work","")+"\n"+Ui.T("点我回到主会话","Click to open parent session")+remaining);
            }
            ToolTip tip;
            internal void MovePointer(Point pt)
            {
                if(!pressed || (!pulled && Math.Abs(pt.X-downPoint.X)+Math.Abs(pt.Y-downPoint.Y)<5))return;
                pulled=true;phase=Phase.Drag;
                x=pt.X+grabbedX;y=pt.Y+grabbedY;Render(Now);
            }
            internal void ReleasePointer(bool allowClick)
            {
                ReleasePointer(allowClick,Now);
            }
            void ReleasePointer(bool allowClick,double now)
            {
                if(!pressed)return;
                pressed=false;
                if(finishOnDrop){finishOnDrop=false;Return(now);return;}
                if(!pulled)
                {
                    if(allowClick && host.sessions.Contains(Target))
                    {
                        if(debug)Log("   mini opens parent #"+host.slot+" · "+Target.Id);
                        Jump(Target);
                    }
                    return;
                }
                detached=true;aim=0;pose=0;
                var screen=Screen.FromPoint(new Point(FootX,FootY));
                dropX=Between(x,screen.WorkingArea.Left+7*K,screen.WorkingArea.Right-7*K);
                dropY=screen.WorkingArea.Bottom;dropWindow=IntPtr.Zero;
                var windows=Win.Seen(Now);
                for(int i=0;i<windows.Count;i++)
                {
                    var w=windows[i];
                    if(w.R.Top<y-4*K||w.R.Top>=dropY||!Win.Ok(windows,i,x,K))continue;
                    dropWindow=w.H;dropY=w.R.Top;
                }
                if(dropWindow!=IntPtr.Zero) { Rectangle r; if(Win.Where(dropWindow,out r))dropX=x-r.Left;else dropWindow=IntPtr.Zero; }
                Begin(Phase.Settle,now,Math.Max(.12,Math.Min(.65,Math.Sqrt(Math.Abs(dropY-y)/(1300*K)))));
            }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if(e.Button==MouseButtons.Left&&!Returning){Capture=true;Press(Cursor.Position);}
            }
            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e);MovePointer(Cursor.Position); }
            protected override void OnMouseUp(MouseEventArgs e)
            {
                if(e.Button==MouseButtons.Left){ReleasePointer(true);Capture=false;}
                base.OnMouseUp(e);
            }
            protected override void OnMouseCaptureChanged(EventArgs e)
            {
                if(!Capture && (Control.MouseButtons & MouseButtons.Left)!=0)ReleasePointer(false);
                base.OnMouseCaptureChanged(e);
            }
        }
    }
}
