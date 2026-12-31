using System;
using System.Drawing.Imaging;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Prop
    {
        internal void AgeForTest(double age) { born=clock()-age; Tick(); }
        internal Bitmap Snapshot { get { return pic; } }
    }
    sealed class TestLedge : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        public TestLedge()
        {
            FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
            var area=Screen.PrimaryScreen.WorkingArea;
            Bounds=new Rectangle(area.Left+30,area.Top+area.Height/2,Math.Min(800,area.Width-60),70);
            ShowInTaskbar=false; Text="FlyingClawdPet isolated windowsill";
        }
    }
    partial class Pet
    {
        int LedgeLeft { get { return perchR.Left; } }
        void CompleteMotion()
        {
            for(int i=0;cur!=null && i<300;i++){ frameEnd=Now-.001; Act(Now); }
            if(cur!=null)throw new Exception("motion did not end "+cur.Name);
        }
        static void UseSurface(Pet pet, double x, TestLedge window)
        {
            pet.perch=IntPtr.Zero;
            if(window==null) pet.Stay(Screen.PrimaryScreen,x);
            else
            {
                Rectangle r;
                if(!Win.Where(window.Handle,out r))throw new Exception("test window missing");
                pet.Perch(new Win { H=window.Handle,R=r },x);
            }
            pet.fly.Settle(pet.Home());pet.atHome=true;
        }
        static void StageActors(Pet p,Pet q,Pet third,TestLedge window,bool reverse)
        {
            p.ResetDemo();q.ResetDemo();third.ResetDemo();
            double mid=window==null?Screen.PrimaryScreen.WorkingArea.Left+Screen.PrimaryScreen.WorkingArea.Width*.5:window.Left+window.Width*.5;
            int sign=reverse?-1:1;
            UseSurface(p,mid-sign*60*K,window);
            UseSurface(q,mid+sign*60*K,window);
            UseSurface(third,mid+sign*135*K,window);
            p.WearHat("cap"); q.WearHat("cap"); third.WearHat("cap");
            foreach(Pet pet in All) { pet.hiddenFull=false;pet.lastSpecial.Clear();pet.movedAt=Now-100; }
        }
        static void SameDrawing(Pet actor,Prop prop,string title)
        {
            var spec=prop.Motion.Scene;
            var canvas=new Canvas();canvas.DrawFrame(actor.CurrentPose(),actor.Mirrored(prop.Motion.Name),false);
            var rest=prop.Motion.F[spec.Ready];
            int off=(int)Math.Round((actor.HomePx()-prop.SeatX(actor.LedgeLeft,false))/K);
            for(int y=spec.Top;y<Art.H;y++)for(int x=spec.Left;x<spec.Right;x++)
            {
                int expected=rest.Px[y*Art.W+x];
                int actual=canvas.Px[(Canvas.FY-Art.H+y)*Canvas.W+Canvas.FX+x-Art.Mid-off];
                if(expected!=actual)throw new Exception(title+" furniture flipped or shifted");
                int visible=prop.Snapshot.GetPixel(x*K,y*K).ToArgb();
                if(expected!=visible)throw new Exception(title+" mismatched standby picture");
            }
        }
        void TestSmoke()
        {
            int temporary=0, shared=0;
            foreach(var a in Art.Anims.Values)
            {
                if(a.Vanish<0)continue;
                ResetDemo();
                if(LedgeOnly(a.Name)){perch=new IntPtr(1);perchR=new Rectangle(40,400,700,200);perchOff=330;}
                WearHat(a.OnlyHat);
                if(!Play(a.Name,Now))throw new Exception("cannot test "+a.Name);
                idx=a.Vanish-1;
                Rectangle box=cur.F[idx].Props;
                if(box.IsEmpty)throw new Exception("empty release pose "+a.Name);
                frameEnd=Now-.001;Act(Now);
                if(a.Scene!=null)
                {
                    shared++;
                    if(poofs.Count!=0 || cur!=null)throw new Exception("smoke during handoff "+a.Name);
                }
                else
                {
                    temporary++;
                    if(poofs.Count!=1 || poofs[0].Box!=box)throw new Exception("bad smoke origin "+a.Name);
                    for(int i=0;i<20 && cur==a;i++){frameEnd=Now-.001;Act(Now);}
                    if(cur==a || poofs.Count!=1)throw new Exception("bad end or double smoke "+a.Name);
                    ResetDemo(); WearHat(a.OnlyHat); Play(a.Name,Now); idx=a.Vanish-1;
                    Cut(Now); Cut(Now);
                    if(poofs.Count!=1 || poofs[0].Box!=box)throw new Exception("early stop lost smoke "+a.Name);
                }
                perch=IntPtr.Zero;
            }
            ResetDemo();
            VerifyActivity(temporary==32 && shared==4,"32 handheld releases emit one puff, 4 shared objects wait for expiry");
        }
        void TestSharing()
        {
            int oldScale=K; K=2;
            var q=new Pet(1); q.Show(); q.timer.Stop();
            var third=new Pet(2); third.Show(); third.timer.Stop();
            using(var win=new TestLedge())
            try
            {
                win.Show();
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--scene-preview")>=0)
                    foreach(string name in new[]{"piano","channels","fishbowl","dj"})
                        CaptureSharing(q,third,name=="fishbowl"?win:null,name);
                foreach(string name in new[]{"piano","channels","dj","fishbowl"})
                foreach(bool reverse in new[]{false,true})
                {
                    var surface=name=="fishbowl"?win:null;
                    StageActors(this,q,third,surface,reverse);
                    VerifyActivity(Play(name,Now) && station!=null && !approaching && Prop.All.Count==1,name+" starts once");
                    var item=station;
                    VerifyActivity(!q.Play(name,Now),"no duplicate while setting up "+name);
                    idx=cur.Scene.Ready; SameDrawing(this,item,name);
                    CompleteMotion();
                    VerifyActivity(item.Visible && item.Free && Prop.All.Count==1,name+" remains after the first pet leaves");
                    if(!reverse)
                        VerifyActivity(WouldCoverStation(Art.Anims["cmd"]),name+" is protected from ambient overlap");
                    item.AgeForTest(77);
                    double startX=q.HomePx();
                    VerifyActivity(q.CanShowProp(name) && q.Play(name,Now) && q.approaching && q.cur.Name=="walk" &&
                        q.HomePx()==startX && item.Visible && item.Visitor==q && !third.Play(name,Now),name+" one reservation, no teleport");
                    double dest=item.SeatX(q.LedgeLeft,!reverse);
                    double now=Now;
                    for(int i=0;i<160 && q.approaching;i++)
                    {
                        double prev=q.HomePx();
                        q.VisitTick(now+i*.035,.035);q.Act(now+i*.035);
                        if(Math.Abs(q.HomePx()-prev)>66*K*.035+1.01)throw new Exception("movement jumped");
                    }
                    VerifyActivity(!q.approaching && q.cur==item.Motion && q.station==item && !item.Visible &&
                        q.idx==item.Motion.Scene.Ready && Math.Abs(q.HomePx()-dest)<.6 && Math.Abs(q.HomePx()-startX)>20*K,
                        name+" walked to the opposite seat and skipped setup");
                    SameDrawing(q,item,name);
                    q.CompleteMotion();
                    VerifyActivity(Prop.All.Count==1 && item.Visible && item.Free && !item.IsDisposed,name+" returns same item and refreshes lifetime");
                    if(surface!=null)
                    {
                        double previous=item.SeatX(q.LedgeLeft,false);
                        win.Left+=17;win.Top+=3;
                        item.AgeForTest(2);
                        Rectangle current;
                        VerifyActivity(Win.Where(win.Handle,out current) && Math.Abs(item.SeatX(current.Left,false)-previous-17)<1 &&
                          item.DockBottom==current.Top,"fishbowl follows host window");
                        win.Left-=17;win.Top-=3;
                    }
                    item.AgeForTest(79.75); VerifyActivity(!item.Free && item.Visible,"smoke on expiry, no new claim");
                    bool puff=false;
                    for(int x=0;x<item.Snapshot.Width;x+=K)for(int y=0;y<item.Snapshot.Height;y+=K)
                    {
                        int color=item.Snapshot.GetPixel(x,y).ToArgb();
                        if(color==0)continue;
                        if(color!=unchecked((int)0xFFF0EEE6) && color!=unchecked((int)0xFFD2D1C7))
                            throw new Exception("expired item still visible behind smoke");
                        puff=true;
                    }
                    VerifyActivity(puff,"native smoke at the object, not at the departing pet");
                    item.AgeForTest(81); VerifyActivity(item.IsDisposed && Prop.All.Count==0,"expired furniture removed");
                }
                StageActors(this,q,third,null,false);
                Play("piano",Now); Cut(Now);
                VerifyActivity(Prop.All.Count==0,"no abandoned object before setup reaches the desktop");
                Play("piano",Now);CompleteMotion();var piano=Prop.All[0];
                q.Play("piano",Now);
                q.sessions.Add(new Session {Id="mock",Working=true,Seen=Now,EventAt=Now});
                q.VisitTick(Now,.02);q.Act(Now);
                VerifyActivity(piano.Free && q.station==null && q.cur.Name=="think","task interrupts approach and releases claim");
                q.sessions.Clear(); q.Cut(Now);q.Play("piano",Now);q.Busted();
                VerifyActivity(q.station==null && piano.Free,"drag releases a reservation");
                StageActors(this,q,third,null,false);
                Play("dj",Now); CompleteMotion();var decks=Prop.All[0];
                q.WearHat(null);
                VerifyActivity(!q.Play("dj",Now) && decks.Free,"wrong outfit cannot borrow a prop");
                q.WearHat("cap"); q.Play("dj",Now);q.WearHat("beanie");
                VerifyActivity(decks.Free && q.station==null && q.cur==null,"outfit change during walk releases prop");
                q.WearHat("cap"); q.Play("dj",Now);TogglePets();
                VerifyActivity(q.station==null && !decks.Visible && decks.Free,"tray hide cancels visits");
                ShowPets(); decks.AgeForTest(4);
                VerifyActivity(decks.Visible,"tray restores stopped prop");
                StageActors(this,q,third,win,false);
                Play("fishbowl",Now);CompleteMotion();var tank=Prop.All[0];
                UseSurface(q,q.HomePx(),null);
                VerifyActivity(!q.Play("fishbowl",Now) && tank.Free,"no cross-window borrow");
                win.Close();tank.AgeForTest(1);
                VerifyActivity(tank.IsDisposed,"closed window removes its prop");
            }
            finally
            {
                q.Close();third.Close();Prop.ClearSurfaceItems();
                K=oldScale;perch=IntPtr.Zero;ResetDemo();
            }
        }

        // Deterministic contact sheets from the player itself. No screen capture
        // and no actual Claude sessions. Include both the walk and the handoff.
        void CaptureSharing(Pet q,Pet third,TestLedge window,string name)
        {
            StageActors(this,q,third,window,false);
            quiet=true; // Only the two staged actions should run during the recording.
            WearHat(name=="dj"?"cap":"beanie"); q.WearHat(name=="dj"?"cap":"bow");
            const int w=196,h=42,cols=12;
            double x0=HomePx()-47*K,baseT=Now;
            int next=-1,arrived=-1,done=-1;
            using(var sheet=new Bitmap(cols*w,32*h))
            {
                for(int f=0;f<cols*32;f++)
                {
                    double t=baseT+.04*f;
                    if(f==12 && !Play(name,t))throw new Exception("preview setup");
                    if(f==next && !q.Play(name,t))throw new Exception("preview reuse");
                    VisitTick(t,.04); Act(t);
                    q.VisitTick(t,.04); q.Act(t);
                    if(f>=12 && cur==null && next<0) next=f+18;
                    if(q.cur!=null && q.cur.Name==name && arrived<0)arrived=f;
                    if(next>=0 && f>=next && q.cur==null && done<0) done=f+24;
                    if(f==done && (Prop.All.Count!=1||!Prop.All[0].Free||Math.Abs(q.HomePx()-HomePx()-40*K)>1))
                        throw new Exception("preview did not use the same "+name);
                    // Skip the idle wait in the preview only. Render the real cleanup effect.
                    if(done>=0 && f>=done && Prop.All.Count>0)
                        Prop.All[0].AgeForTest(80-Canvas.PoofSeconds+.001+(f-done)*.04);
                    int ox=f%cols*w,oy=f/cols*h+h-Art.H;
                    foreach(Prop item in Prop.All)
                    {
                        if(!item.Visible)continue;
                        int left=(int)Math.Round((item.SeatX(perchR.Left,false)-x0)/K)-Art.Mid;
                        for(int y=0;y<Art.H;y++)for(int x=0;x<Art.W;x++)
                        {
                            Color pixel=item.Snapshot.GetPixel(x*K,y*K);
                            if(pixel.A>0)sheet.SetPixel(ox+left+x,oy+y,pixel);
                        }
                    }
                    foreach(Pet p in new[]{this,q})
                    {
                        var canvas=new Canvas();
                        if(p.cur==null){canvas.Blink=f%73==(p==this?47:21);canvas.LookX=p==this?1:-1;canvas.Draw(p.fly,true);}
                        else canvas.DrawFrame(p.CurrentPose(),p.Mirrored(p.cur.Name),false);
                        canvas.Wear(Art.Hat(p.wear));
                        int left=(int)Math.Round((p.HomePx()-x0)/K)-Art.Mid;
                        for(int y=0;y<Art.H;y++)for(int x=0;x<Art.W;x++)
                        {
                            int c=canvas.Px[(Canvas.FY-Art.H+y)*Canvas.W+Canvas.FX-Art.Mid+x];
                            if((uint)c>>24>2)sheet.SetPixel(ox+left+x,oy+y,Color.FromArgb(c));
                        }
                    }
                    if(done>=0 && f==done+22)
                    {
                        if(Prop.All.Count!=0||arrived<0)throw new Exception("preview cleanup failed for "+name);
                        sheet.Save(OutFile("share-"+name+".png"),ImageFormat.Png);
                        File.WriteAllText(OutFile("share-"+name+".txt"),next+" "+(f+1)+" "+arrived+" "+done);
                        return;
                    }
                }
                throw new Exception("preview timed out");
            }
        }
    }
}
