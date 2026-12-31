using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace FlyingClawd
{
    partial class Pet
    {
        sealed partial class Mini
        {
            internal void DrawForTest(Bitmap sheet,int left,int bottom,double time)
            {
                using(var pic=Picture(PoseKey(time),1))
                {
                    for(int j=0;j<HeightCells;j++)for(int i=0;i<WidthCells;i++)
                    {
                        var color=pic.GetPixel(i,j);
                        if(color.A>2)sheet.SetPixel(left-Mid+i,bottom-Foot+j,color);
                    }
                }
            }
            internal void DropForTest(double time){ReleasePointer(false,time);}
            internal void PoseForTest(int value,double walking,double time)
            {
                pose=value;aim=walking;poseAt=time;planAt=time+10;
            }
        }

        // Render separate windows into a transparent atlas using the same coordinates
        // as the player. The only time cut skips the wait after both agents stop.
        void CaptureAgents(Session s)
        {
            const int w=196,h=64,cols=12,count=240;
            int center=(int)Math.Round(HomePx()),ground=(int)Math.Round(Home().Y*F);
            int dx=0,dy=0;
            double t0=Now;
            var trace=new List<string>();
            Mini a=null,b=null;
            WearHat("beanie");
            using(var sheet=new Bitmap(w*cols,h*count/cols))
            {
                for(int f=0;f<count;f++)
                {
                    double t=t0+.04*f+(f>=160?297.92:0);
                    if(f==12){AgentEvent(s,"left",true,10,t);a=Mini.Active[0];}
                    if(f==34){AgentEvent(s,"right",true,11,t);b=Mini.Active[1];}
                    if(f==26)a.PoseForTest(1,-4,t);
                    if(f==50)b.PoseForTest(2,5,t);
                    if(f==64)a.PoseForTest(3,2,t);
                    if(f==76)a.Press(new Point(a.FootX,a.FootY));
                    if(f>=76 && f<=103)
                    {
                        double u=(f-76)/27.0;
                        dx=(int)Math.Round(-23-49*u*u*(3-2*u));
                        dy=(int)Math.Round(-20*Math.Sin(u*Math.PI)-5*u);
                        a.MovePointer(new Point(center+dx*K,ground+dy*K));
                    }
                    if(f==103)a.DropForTest(t);
                    if(f==108){AgentEvent(s,"left",false,12,t);AgentEvent(s,"right",false,13,t);}
                    if(f==110){a.PoseForTest(1,4,t);b.PoseForTest(3,-3,t);}
                    if(f==144)b.PoseForTest(1,1,t);
                    if(f==152)AgentEvent(s,"right",true,14,t);
                    if(f==161)b.PoseForTest(2,2,t);
                    if(f==202)b.PoseForTest(1,0,t);
                    int ox=f%cols*w+w/2,oy=f/cols*h+h-2;
                    var canvas=new Canvas();
                    canvas.LookX=f<34||f>=68&&f<182?-1:1;
                    canvas.Blink=f%68<2;
                    canvas.Draw(fly,true);canvas.Wear(Art.Hat(wear));
                    for(int y=0;y<Art.H;y++)for(int x=0;x<Art.W;x++)
                    {
                        int color=canvas.Px[(Canvas.FY-Art.H+y)*Canvas.W+Canvas.FX-Art.Mid+x];
                        if((uint)color>>24>2)sheet.SetPixel(ox-Art.Mid+x,oy-Art.H+y,Color.FromArgb(color));
                    }
                    string row=f.ToString();
                    foreach(var m in Mini.Active.ToArray())
                    {
                        m.Advance(t);
                        if(m.IsDisposed)continue;
                        int mx=(int)Math.Round((m.FootX-center)/(double)K),my=(int)Math.Round((m.FootY-ground)/(double)K);
                        if(Math.Abs(mx)>w/2-8||my<-h+16||my>1)throw new Exception("clipped mini preview");
                        m.DrawForTest(sheet,ox+mx,oy+my,t);
                        row+=" "+m.Id+" "+mx+" "+my;
                    }
                    trace.Add(row);
                }
                if(!a.IsDisposed || b.Returning || b.Cached)throw new Exception("preview failed to resume");
                sheet.Save(OutFile("agents.png"),ImageFormat.Png);
                File.WriteAllLines(OutFile("agents.txt"),trace.ToArray());
            }
            Mini.CloseFor(this);
        }

        static void ClickAgent(Mini m)
        {
            m.Press(new Point(m.FootX,m.FootY));m.ReleasePointer(true);
            VerifyActivity(lastJump==m.Target,"a single click always opens "+m.Target.Id);
        }
        void TestAgents()
        {
            int scale=K;K=2;
            var q=new Pet(1);q.Show();q.timer.Stop();
            try
            {
                ResetDemo();q.ResetDemo();hiddenFull=q.hiddenFull=false;
                var area=Screen.PrimaryScreen.WorkingArea;
                double mid=(area.Left+area.Right)*.5;
                UseSurface(this,mid,null);UseSurface(q,mid+200,null);
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--scene-preview")>=0)
                {
                    var preview=new Session{Id="mini-demo"};sessions.Add(preview);CaptureAgents(preview);sessions.Clear();
                }
                var first=new Session{Id="first",Host="local_first-1234"};
                var extra=new Session{Id="extra",Host="local_extra-1234"};
                var second=new Session{Id="second",Host="local_second-1234"};
                sessions.Add(first);sessions.Add(extra);q.sessions.Add(second);
                int parents=All.Count;
                Route("agent-stop","absent","","","kit","");
                Route("agent-stop","first","","","none","",signalTicks:99);
                Route("agent-start","first","","","none","",signalTicks:95);
                VerifyActivity(Mini.Active.Count==0 && All.Count==parents,"ignore orphan stops and stale starts");
                Route("agent-start","first","","","kit","",signalTicks:101);
                Route("agent-start","first","","","kit","",signalTicks:102);
                Route("agent-start","first","","","cloud","",signalTicks:103);
                Route("agent-start","second","","","kit","",signalTicks:104);
                Route("agent-start","extra","","","kit","",signalTicks:105);
                VerifyActivity(Mini.Active.Count==4 && All.Count==parents,"subagents scoped to session, not display slot");
                var a=Mini.Active[0];var b=Mini.Active[1];var c=Mini.Active[2];var d=Mini.Active[3];
                double t=Math.Ceiling(Now)+1;
                foreach(var m in Mini.Active)m.Advance(t);
                VerifyActivity(a.Visible && a.FootX<mid && b.FootX>mid && d.FootX<a.FootX,"distinct arrival positions");
                TogglePets();VerifyActivity(!a.Visible&&!c.Visible,"tray hides subagents");
                ShowPets();hiddenFull=q.hiddenFull=false;Visible=q.Visible=true;a.Advance(t);c.Advance(t);
                VerifyActivity(a.Visible&&c.Visible,"tray restores subagents");
                ClickAgent(c);ClickAgent(d);ClickAgent(a);
                var pt=new Point(a.FootX,a.FootY);
                lastJump=null;a.Press(pt);a.MovePointer(new Point(pt.X+200,pt.Y-40));a.ReleasePointer(true);
                a.Advance(t+1);
                VerifyActivity(a.FootX>mid && lastJump==null,"dragging does not activate or reparent");
                ClickAgent(a);
                AgentEvent(first,"kit",false,110,t);
                AgentEvent(first,"kit",false,111,t+70);
                AgentEvent(first,"kit",true,109,t+150);
                a.Advance(t+299.99);
                VerifyActivity(a.Cached && !c.Cached && !d.Cached && !b.Cached,"kept for the full 5 minutes");
                ClickAgent(a);
                AgentEvent(first,"kit",true,112,t+299.99);
                a.Advance(t+320);
                VerifyActivity(!a.Cached && !a.Returning && Mini.Active.Count==4,"restart keeps the same pet beyond original deadline");
                AgentEvent(first,"kit",false,114,t+320);
                AgentEvent(first,"kit",false,115,t+350);
                a.Advance(t+619.99);VerifyActivity(a.Cached,"second stop gets a fresh five minutes");
                a.Advance(t+620);VerifyActivity(a.Returning,"repeated stop does not postpone return");
                AgentEvent(first,"kit",true,116,t+620.1);
                a.Advance(t+622);
                VerifyActivity(!a.Returning&&!a.IsDisposed,"restarted agent turns around mid-flight");
                AgentEvent(first,"kit",false,117,t+622);
                a.Advance(t+922);
                UseSurface(this,mid-100,null);
                a.Advance(t+924);
                VerifyActivity(a.Returning&&!a.IsDisposed && Math.Abs(a.FootX-HomePx())<=11*K &&
                    Math.Abs(a.FootY-Home().Y*F)<=7*K,"return follows the moving parent before puff");
                a.Advance(t+924.4);
                VerifyActivity(a.IsDisposed && Mini.Active.Count==3,"smoke finishes before child disposal");
                second.Cli=true;second.Shut();c.Advance(t+3);
                VerifyActivity(c.Cached,"closed CLI puts its child on standby");
                q.Close();VerifyActivity(c.IsDisposed && !b.IsDisposed,"only that host's children close");
                b.Press(new Point(b.FootX,b.FootY));b.Rest(t);b.Advance(t+300);
                VerifyActivity(b.Returning && !b.IsDisposed,"wait for the mouse button before returning");
                b.DropForTest(t+301);b.Advance(t+303);b.Advance(t+304);
                VerifyActivity(b.IsDisposed,"deferred departure after drop");
                sessions.Remove(extra);d.Advance(t+1);d.Advance(t+3);d.Advance(t+4);
                VerifyActivity(Mini.Active.Count==0,"no orphan after forgetting a session");
                UseSurface(this,area.Right-16*K,null);
                var places=new HashSet<int>();
                for(int i=0;i<5;i++)
                {
                    var child=Mini.Start(this,first,"edge-"+i,false,t);
                    child.Advance(t+1);
                    VerifyActivity(child.FootX<=area.Right-7*K && child.FootX>=area.Left+7*K && places.Add(child.FootX),
                        "room on one side for sibling "+i);
                }
                Mini.CloseFor(this);
                UseSurface(this,mid,null);
                var s=new Session{Id="tool",Working=true,Start=Now,Seen=Now,EventAt=Now};
                sessions.Add(s);
                string path=OutFile("agent-events.jsonl");File.WriteAllText(path,"");s.Follow(path);
                File.AppendAllText(path,ToolRow("Agent","call-a",new{})+ToolRow("Task","call-b",new{run_in_background=true})+
                    ToolRow("Workflow","unknown",new{}));
                s.Read();TrackAgents(s,Now);
                VerifyActivity(Mini.Active.Count==0,"wait for an authoritative start before fallback");
                TrackAgents(s,Now+1);
                VerifyActivity(Mini.Active.Count==1&&Mini.Active[0].Fallback,"only foreground Agent or Task counts");
                var provisional=Mini.Active[0];
                File.AppendAllText(path,Json(new{type="user",toolUseResult=new{agentId="reusable"},
                    message=new{content=new[]{new{type="tool_result",tool_use_id="call-a"}}}}));
                s.Read();TrackAgents(s,Now+2);
                VerifyActivity(provisional.Cached&&provisional.Id=="reusable","resolved tool result starts the timer");
                File.AppendAllText(path,ToolRow("Agent","call-c",new{resume="reusable"}));s.Read();TrackAgents(s,Now+3);
                VerifyActivity(!provisional.Cached && Mini.Active.Count==1,"resume call reuses the same child");
                AgentEvent(s,"reusable",true,200,Now+3);
                File.AppendAllText(path,ToolRow("Task","call-d",new{}));s.Read();TrackAgents(s,Now+4);
                VerifyActivity(!provisional.Fallback && Mini.Active.Count==1,"late hooks take over without doubling");
                AgentEvent(s,"reusable",false,201,Now+5);
                VerifyActivity(provisional.Cached,"hook stop remains authoritative");
            }
            finally
            {
                Mini.CloseFor(this);if(!q.IsDisposed)q.Close();K=scale;
                jumpTo=lastJump=null;jumped=-9;ResetDemo();
            }
        }
    }
}
