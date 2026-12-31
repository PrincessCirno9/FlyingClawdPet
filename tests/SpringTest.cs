using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Pet
    {
        static void PaintSpringPet(Bitmap sheet,Pet pet,int x,int y,double now)
        {
            var canvas=new Canvas();
            if(pet.cur!=null)canvas.DrawFrame(pet.CurrentPose(),pet.Mirrored(pet.cur.Name),false);
            else
            {
                canvas.LookX=pet.exchange==null?0:pet.exchange.Leftward?1:-1;
                canvas.Draw(pet.fly,true,pet.GiftClaw);
            }
            canvas.Wear(Art.Hat(pet.wear));
            foreach(var puff in pet.poofs)
                if(now-puff.At>=0 && now-puff.At<Canvas.PoofSeconds)
                    canvas.Poof(puff.Box,puff.Flip,(now-puff.At)/Canvas.PoofSeconds);
            for(int j=-50;j<0;j++)for(int i=-30;i<30;i++)
            {
                int pixel=canvas.Px[(Canvas.FY+j)*Canvas.W+Canvas.FX+i];
                if((uint)pixel>>24>2)sheet.SetPixel(x+i,y+j,Color.FromArgb(pixel));
            }
        }

        // Both characters, the release point, and the moving window are sampled
        // from the desktop player. No transcript, desktop capture or mouse input.
        void TestDelivery(Pet other,bool reverse,bool preview)
        {
            ResetDemo();other.ResetDemo();
            var area=Screen.PrimaryScreen.WorkingArea;
            int cx=area.Left+area.Width/2,sign=reverse?-1:1;
            UseSurface(this,cx-46*sign*K,null); UseSurface(other,cx+46*sign*K,null);
            WearHat("caishen");other.WearHat("beanie");
            lastSpecial.Clear();lastActive=Now-25;
            var actions=new List<string>();AddBreaks(actions,Now,2);
            VerifyActivity(Offers("redPacket")&&actions.Contains("redPacket"),"real partner unlocks giver menu and idle pool");
            double t0=Now;
            int previous=0,seen=0,reaction=0;
            const int w=160,h=64,cols=10,frames=130;
            using(var sheet=new Bitmap(w*cols,h*(frames/cols)))
            {
                Packet packet=null;
                for(int i=0;i<frames;i++)
                {
                    double now=t0+i*.04;
                    if(i==6)
                    {
                        if(!Play("redPacket",now))throw new Exception("cannot start gift");
                        packet=exchange;
                        VerifyActivity(packet.Leftward==reverse && other.exchange==packet &&
                            !other.Offers("redPacket"),"one reservation and correct facing");
                    }
                    Act(now);other.Act(now);
                    int ox=i%cols*w+w/2,oy=i/cols*h+h-1;
                    if(preview)
                    {
                        PaintSpringPet(sheet,this,ox-sign*46,oy,now);
                        PaintSpringPet(sheet,other,ox+sign*46,oy,now);
                    }
                    if(packet!=null && packet.Visible && !packet.IsDisposed)
                    {
                        int x=(int)Math.Round((packet.Center.X-cx)/(double)K);
                        int y=(int)Math.Round((packet.Center.Y-area.Bottom)/(double)K);
                        if(seen==0 && (x!=sign*(-46+17) || y!=-16))throw new Exception("release skipped a pixel");
                        if(seen>0 && sign*(x-previous)<0)throw new Exception("reversed flight");
                        if(packet.Opening>0 && (x!=sign*(46-17) || y!=-11-packet.Lift || other.GiftClaw!=-sign*packet.Lift))
                            throw new Exception("missed claw");
                        if(cur!=null && !cur.F[idx].Props.IsEmpty)throw new Exception("double envelope");
                        previous=x;seen++;
                        if(preview)using(var frame=packet.Picture(1))
                        {
                            for(int j=0;j<frame.Height;j++)for(int k=0;k<frame.Width;k++)
                            {
                                var color=frame.GetPixel(k,j);
                                if(color.A>2)sheet.SetPixel(ox+x+k-Packet.Mid,oy+y+j-Packet.Base,color);
                            }
                        }
                    }
                    if(other.cur!=null && other.cur.Name=="happy")reaction++;
                }
                VerifyActivity(seen>30 && reaction>0 && exchange==null && other.exchange==null && packet.IsDisposed,
                    "single packet arrives, opens and releases both actors "+(reverse?"left":"right"));
                VerifyActivity(letters.Count==0 && other.letters.Count==0 && job==null && other.job==null &&
                    sayUntil==0 && other.sayUntil==0,"no simulated Claude message or automatic text");
                if(preview)sheet.Save(OutFile(reverse?"packet-left.png":"packet-right.png"),ImageFormat.Png);
            }
        }

        void TestSpring()
        {
            int scale=K;K=2;
            ResetDemo();hiddenFull=false;Visible=true;
            var area=Screen.PrimaryScreen.WorkingArea;
            int mid=area.Left+area.Width/2;
            UseSurface(this,mid,null); WearHat("caishen");
            var unavailable=FindAction("redPacket");
            VerifyActivity(Offers("springScroll") && unavailable!=null && !unavailable.Enabled && !Play("redPacket",Now),
                "no phantom recipient, solo scroll available");
            UseSurface(this,area.Right-15*K,null);
            VerifyActivity(Play("springScroll",Now) && scrollLeft,"scroll swaps sides near monitor edge");
            var scroll=cur;
            for(idx=0;idx<scroll.F.Count;idx++)
            {
                var canvas=new Canvas();canvas.DrawFrame(CurrentPose(),Mirrored(cur.Name),false);
                for(int y=0;y<Art.H;y++)for(int x=40;x<51;x++)
                {
                    int pixel=canvas.Px[(Canvas.FY-Art.H+y)*Canvas.W+Canvas.FX+Art.Mid-51+x-40];
                    if(pixel!=scroll.F[idx].Px[y*Art.W+x])throw new Exception("reversed greeting");
                }
            }
            VerifyActivity(true,"all three Chinese characters stay readable on the left");
            ResetDemo();UseSurface(this,mid-50*K,null);
            var q=new Pet(1);q.Show();q.timer.Stop();q.hiddenFull=false;
            try
            {
                foreach(bool reverse in new[]{false,true})
                    TestDelivery(q,reverse,Array.IndexOf(Environment.GetCommandLineArgs(),"--scene-preview")>=0);
                foreach(string interrupt in new[]{"hat","work","approval","sand","clock","drag","hidden","target work","target dragged","target hidden"})
                {
                    ResetDemo();q.ResetDemo();WearHat("caishen");q.hiddenFull=false;
                    double start=Now;
                    if(!Play("redPacket",start))throw new Exception("no packet for "+interrupt);
                    Packet active=exchange;
                    for(int i=1;i<=46;i++)Act(start+.04*i);
                    if(!active.Visible)throw new Exception("packet did not launch");
                    var session=new Session{Id="demo",Seen=Now,EventAt=Now};
                    if(interrupt=="hat")WearHat("cap");
                    if(interrupt=="work"){sessions.Add(session);session.Working=true;}
                    if(interrupt=="approval"){sessions.Add(session);session.Hold("choose","?",Now);}
                    if(interrupt=="clock")alarmUntil=Now+10;
                    if(interrupt=="sand"){sessions.Add(session);session.Seen=Now-3400;}
                    if(interrupt=="drag")Busted();
                    if(interrupt=="hidden"){TogglePets(); ShowPets(); hiddenFull=q.hiddenFull=false;Visible=q.Visible=true;}
                    if(interrupt=="target work"){q.sessions.Add(session);session.Working=true;}
                    if(interrupt=="target dragged")q.Busted();
                    if(interrupt=="target hidden")q.hiddenFull=true;
                    if(atHome)Act(start+1.9);
                    VerifyActivity(active.IsDisposed && exchange==null && q.exchange==null && q.cur==null,
                        "packet cancels cleanly on "+interrupt);
                }
                q.Close(); ResetDemo();WearHat("caishen");UseSurface(this,mid,null);
                var s=new Session{Id="red-mini"};sessions.Add(s);
                Mini mini=Mini.Start(this,s,"mini-id",false,Now);
                mini.Advance(Now+1);
                double begin=Now+1;
                VerifyActivity(GiftTarget()==mini && Play("redPacket",begin) && mini.Present!=null,"mini can receive without another main pet");
                for(int i=1;i<104;i++){double t=begin+i*.04;Act(t);mini.Advance(t);}
                VerifyActivity(exchange==null && mini.Present==null && !mini.IsDisposed &&
                    mini.Target==s && !mini.Cached,"mini stays attached without changing its lifetime");
            }
            finally
            {
                EndGift();Mini.CloseFor(this);if(!q.IsDisposed)q.Close();K=scale;ResetDemo();
            }
        }
    }
}
