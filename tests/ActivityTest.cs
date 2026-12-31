using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace FlyingClawd
{
    static class ActivityTest
    {
        [STAThread]
        static int Main()
        {
            Environment.SetEnvironmentVariable("CLAWD_DEBUG","1");
            Environment.SetEnvironmentVariable("CLAWD_TEST","acts"+Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("CLAWD_NOLIVE","1");
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR",Path.Combine(Application.StartupPath,"cfg"));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Pet.Setup(); Pet.TestActivity(); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally { if (Directory.GetFileSystemEntries(Signal.Dir).Length == 0) Directory.Delete(Signal.Dir); }
        }
    }

    partial class Pet
    {
        static void VerifyActivity(bool pass,string label)
        {
            if (!pass) throw new Exception(label);
            Console.WriteLine("PASS "+label);
        }
        static string OutFile(string name) { return Path.Combine(Application.StartupPath,name); }
        static void TestAtlas()
        {
            string[] previewHats={"cap","grad","straw","bow","tophat","beanie","cowboy","cap","crown","beanie","cat","daisy","straw","cap",null,null,null,null,null,null,
                "cap","grad","straw","tophat","bow","beanie","party","cat","chef","santa","halo","bow","cap","straw","beanie","daisy",null,null,null,null,
                "cap","straw","tophat","bow","daisy","beanie","cap","halo","straw","cowboy","daisy","cap","chef","bow","cat","santa"};
            var meta=new List<object>();
            const int cols=24;
            int count=0, checkedFrames=0;
            foreach (string key in CompanionCatalog.CompanionNames.Keys) count+=Art.Anims[key].F.Count;
            using(var atlas=new Bitmap(cols*Art.W,(count+cols-1)/cols*Art.H,PixelFormat.Format32bppArgb))
            {
                int at=0;
                foreach (string key in CompanionCatalog.CompanionNames.Keys)
                {
                    Anim a=Art.Anims[key];
                    string hat=a.OnlyHat??previewHats[meta.Count];
                    int start=at;
                    List<int> ms=new List<int>();
                    foreach (Frame f in a.F)
                    {
                        if (f.HeadX2!=54 || f.HeadY<12 || f.Ms<1) throw new Exception("anchor or timing "+key);
                        var canvas=new Canvas();
                        canvas.DrawFrame(f,false,false);
                        canvas.Wear(Art.Hat(hat));
                        int index=at-start;
                        if(a.Vanish>=0 && index>=a.Vanish && index<a.Vanish+10)
                            canvas.Poof(a.F[a.Vanish-1].Props,false,(index-a.Vanish)/10.0);
                        for(int y=0;y<Art.H;y++) for(int x=0;x<Art.W;x++)
                        {
                            int px=canvas.Px[(y+Canvas.FY-Art.H)*Canvas.W+x+Canvas.FX-Art.Mid];
                            if(px!=0) atlas.SetPixel(at%cols*Art.W+x,at/cols*Art.H+y,Color.FromArgb(px));
                        }
                        at++; ms.Add(f.Ms);
                        foreach(Hat h in Art.Hats)
                        {
                            if(!a.Fits(h.Name))continue;
                            int x0=(f.HeadX2-h.W+1)/2,y0=f.HeadY+h.Over-h.Rows;
                            if(y0<0)throw new Exception("hat offscreen "+key);
                            for(int y=0;y<h.Rows;y++)for(int x=0;x<h.W;x++)
                            {
                                if(h.Px[y*h.W+x]==0)continue;
                                int c=f.Px[(y0+y)*Art.W+x0+x];
                                if(c!=0 && c!=unchecked((int)0xFFD97757) && c!=unchecked((int)0xFFBF694D))
                                    throw new Exception("hat intersects prop or eye "+key+" "+h.Name+" "+ms.Count);
                            }
                            checkedFrames++;
                        }
                        int black=0;
                        for(int y=0;y<Art.H;y++)
                        {
                            int width=0;
                            for(int x=0;x<Art.W;x++)
                            {
                                if(f.Px[y*Art.W+x]!=unchecked((int)0xFF000000)){width=0;continue;}
                                black++;
                                if(++width>2)throw new Exception("eye too wide "+key);
                            }
                        }
                        if(black!=4 && black!=8 && !(key=="wink" && black==6))throw new Exception("unexpected eye "+key+" "+ms.Count+" "+black);
                    }
                    if(a.F[0].Differs(a.F[a.F.Count-1].Px)!=0)throw new Exception("uneven endpoints "+key);
                    meta.Add(new { key, start, ms, hat, needs=a.OnlyHat, loop=new[]{a.A,a.B} });
                }
                atlas.Save(OutFile("actions.png"),ImageFormat.Png);
            }
            File.WriteAllText(OutFile("actions.json"),new JavaScriptSerializer().Serialize(meta));
            VerifyActivity(meta.Count==65 && Art.Anims.Count==107 && Art.Hats.Count==17,
                count+" frames, "+checkedFrames+" hat/frame checks and square or closed eyes");
        }
        void ResetDemo()
        {
            EndGift(); watchUntil=0;
            CancelVisit();
            Prop.ClearSurfaceItems();
            if(perch==new IntPtr(1)) { perchR=new Rectangle(40,400,700,200);perchOff=330; }
            cur=null; held=false; special=null; specialSession=null; fish=null; peek=0; trip=null; walking=false;
            workAct="think"; workSince=-99; todo.Clear(); poofs.Clear(); sayUntil=napUntil=actUntil=nearUntil=0;
            focusEnd=alarmUntil=0; nextIdle=nextNudge=nextPoll=nextFull=double.PositiveInfinity;
            sessions.Clear(); atHome=true; fly.Settle(Home()); dipUntil=-9; lastActive=Now; quiet=false;
        }
        void TestTransitions()
        {
            foreach(string n in CompanionCatalog.CompanionNames.Keys)
            {
                Anim a=Art.Anims[n];
                if(n=="redPacket")continue; // Needs a partner. Covered by TestSpring.
                perch=IntPtr.Zero;
                ResetDemo();
                int allowed=0;
                foreach(Hat hat in Art.Hats)
                {
                    WearHat(hat.Name);
                    if(OutfitAllows(n))allowed++;
                }
                WearHat(null);
                if(allowed!=(a.OnlyHat==null?Art.Hats.Count:1) || OutfitAllows(n)!=(a.OnlyHat==null))throw new Exception(n+" outfit filter");
                if(a.OnlyHat!=null)
                {
                    if(Play(n,Now))throw new Exception(n+" played without its hat");
                    WearHat(a.OnlyHat); Play(n,Now); idx=a.F.Count/2;
                    todo.Enqueue(n); todo.Enqueue("wave");
                    WearHat(null);
                    if(cur!=null||todo.Count!=1||todo.Peek()!="wave")throw new Exception(n+" failed to clear on change");
                    Prop.ClearSurfaceItems();
                    WearHat(a.OnlyHat); todo.Clear();
                    ToolStripItem found=FindAction(n);
                    if(found==null)throw new Exception("matching hat menu "+n);
                    WearHat(null); found.PerformClick();
                    if(todo.Count!=0)throw new Exception("stale menu "+n);
                }
                foreach(string mode in new[]{"end","work","approval","clock","sand","drag"})
                {
                    perch=LedgeOnly(n)?new IntPtr(1):IntPtr.Zero;
                    ResetDemo(); WearHat(a.OnlyHat??"cap");
                    var s=new Session { Id="test", Seen=Now, EventAt=Now };
                    sessions.Add(s);
                    if(n=="blanket")s.BeginCompact("manual", Now-1);
                    if(!Play(n,Now)||cur!=a||idx!=0)throw new Exception("start "+n);
                    idx=a.F.Count/2;frameEnd=Now+1;
                    if(mode=="drag"){ Busted(); if(cur!=null||atHome)throw new Exception("drag "+n); continue; }
                    s.CancelCompact();
                    if(mode=="work")s.Working=true;
                    if(mode=="approval")s.Hold("choose","ok?",Now);
                    if(mode=="clock")alarmUntil=Now+10;
                    if(mode=="sand")s.Seen=Now-3400;
                    for(int step=0;step<200 && cur==a;step++){frameEnd=Now-.001;Act(Now);}
                    string expected=mode=="work"?"think":mode=="approval"||mode=="clock"?"call":mode=="sand"?"sand":n=="dozeBook"?"snooze":null;
                    if((cur==null?null:cur.Name)!=expected)throw new Exception(n+" → "+mode+" got "+(cur==null?"-":cur.Name));
                }
                VerifyActivity(true,n+" · all hats, finish, work, approval, clock, sand, drag");
            }
        }
        bool Offers(string name) { return FindAction(name)!=null; }
        ToolStripItem FindAction(string name)
        {
            FillMenu();
            foreach (ToolStripItem menuItem in menu.Items)
            {
                if (menuItem.Text != Ui.T("做个动作","Actions")) continue;
                foreach (ToolStripMenuItem group in ((ToolStripMenuItem)menuItem).DropDownItems)
                    foreach(ToolStripItem action in group.DropDownItems)
                        if ((string)action.Tag==name && action.Text.StartsWith(Art.Names[name].Text, StringComparison.Ordinal)) return action;
            }
            return null;
        }
        void TestWardrobe()
        {
            ResetDemo();
            int count = 0;
            foreach (Anim a in Art.Anims.Values) if (a.OnlyHat != null)
            {
                count++;
                WearHat(null);
                if (OutfitAllows(a.Name) || Play(a.Name, Now)) throw new Exception("bare "+a.Name);
                foreach (Hat h in Art.Hats)
                {
                    WearHat(h.Name);
                    if (OutfitAllows(a.Name) != (h.Name == a.OnlyHat)) throw new Exception("wardrobe "+a.Name);
                }
            }
            VerifyActivity(count == 28, "19 new and 9 previous outfit actions");
            WearHat("straw");
            foreach(string name in new[]{"ingot","gift","fireworks","springScroll"})
            {
                WearHat(Art.Anims[name].OnlyHat); lastSpecial.Clear(); lastActive=Now-21;
                var choices=new List<string>();AddBreaks(choices,Now,6);
                VerifyActivity(Offers(name) && choices.Contains(name),"seasonal outfit, menu and idle move "+name);
                Play(name,Now);WearHat("cap");
                VerifyActivity(cur==null && !Offers(name),"outfit change ends "+name);
            }
            WearHat("straw");
            VerifyActivity(!Offers("sit") && !Offers("fishing") && !Offers("fishbowl"),"ledge actions require a window");
            perch = new IntPtr(1); perchR = new Rectangle(40,400,700,200); perchOff = 330;
            VerifyActivity(Offers("sit") && Offers("fishing") && Offers("fishbowl"),"straw hat fishing on a ledge");
            foreach (Hat h in Art.Hats)
            {
                WearHat(h.Name);
                if (!OutfitAllows("sit") || !OutfitAllows("fishbowl") || !OutfitAllows("blanket") || !OutfitAllows("sand"))
                    throw new Exception("shared actions missing "+h.Name);
            }
            WearHat(null);
            VerifyActivity(Offers("sit") && Offers("fishbowl") && Offers("feedBird") && Offers("cocoa") && !Offers("fishing"),"no hat required for swinging legs or watching fish");
            perch = IntPtr.Zero;
            VerifyActivity(!StartTrip("skate"),"wrong outfit cannot start sliding");
            WearHat("beanie");
            VerifyActivity(StartTrip("skate") && Play("skate",Now),"beanie skate starts");
            WearHat("cap");
            VerifyActivity(cur == null && trip == null && tripV == 0 && !Offers("skate"),"changing hats stops both movement and art");
        }
        static string Json(object v) { return new JavaScriptSerializer().Serialize(v)+"\n"; }
        static string Mark(string id,bool precomputed, int after)
        {
            return Json(new { type="system",subtype="compact_boundary",uuid=id,
                timestamp=DateTime.UtcNow.ToString("o"), compactMetadata=new {
                    trigger="auto", precomputed, preTokens=180000,postTokens=after,cumulativeDroppedTokens=780000 } });
        }
        void TestBlanketLoop()
        {
            ResetDemo(); WearHat("beanie");
            Anim a=Art.Anims["blanket"];
            Frame first=a.F[a.A], last=a.F[a.B];
            VerifyActivity(a.A>0 && a.F.Count-1-a.B==a.A && first.Differs(last.Px)==0 &&
                first.HeadX2==last.HeadX2 && first.HeadY==last.HeadY,"sleep loop joins on an identical pose");
            int duration=0, movement=0;
            for(int i=a.A;i<=a.B;i++)
            {
                Frame f=a.F[i], next=a.F[i==a.B?a.A:i+1];
                int eyes=Array.FindAll(f.Px,p=>p==unchecked((int)0xFF000000)).Length;
                if (eyes!=4 || f.HeadY!=first.HeadY || f.HeadX2!=first.HeadX2)
                    throw new Exception("wake pose leaked into the sleep loop at "+i);
                for(int x=14;x<40;x++)
                    if (f.Px[36*Art.W+x]!=first.Px[36*Art.W+x]) throw new Exception("hem moved at "+i);
                if(f.Ms>120 || f.Differs(next.Px)>24) throw new Exception("sleep discontinuity at "+i);
                movement+=f.Differs(next.Px); duration+=f.Ms;
            }
            VerifyActivity(movement>0 && first.Ms+last.Ms<=120,"closed eyes, anchored hat and hem, no extra pause at wrap");
            var s=new Session { Id="loop", Seen=Now };
            sessions.Add(s);
            s.BeginCompact("manual",Now-1);
            double t=Now; Act(t);
            int wraps=0, previous=idx;
            double finish=t+duration*5/1000.0;
            for(int i=0;i<a.A;i++) finish+=a.F[i].Ms/1000.0;
            for(int tick=0;t<finish+.07;tick++)
            {
                t+=tick%3==0?.017:.015; Act(t);
                if(cur!=a || idx>a.B)throw new Exception("sleep stopped before completion");
                if(idx<previous)wraps++;
                if(wraps>0 && idx<a.A)throw new Exception("sleep replayed the entrance");
                previous=idx;
            }
            VerifyActivity(wraps==5,"five timed breathing cycles without waking or replaying the entrance");
            for(int step=0;step<a.A;step++)
            {
                ResetDemo(); sessions.Add(s); s.CancelCompact(); s.BeginCompact("manual",Now-1);
                Act(Now);
                for(int i=0;i<step;i++){frameEnd=Now-.001;Act(Now);}
                Frame partial=a.F[idx]; s.EndCompact(Now); Act(Now);
                if(idx<=a.B || partial.Differs(a.F[idx].Px)!=0)
                    throw new Exception("short compact jumped at pose "+step);
            }
            VerifyActivity(true,"early completion reverses the tuck from every entrance frame");
        }
        void TestCompaction()
        {
            ResetDemo(); WearHat("beanie");
            string log=OutFile("session.jsonl");
            File.WriteAllText(log,"");
            Directory.CreateDirectory(Claude);
            File.WriteAllText(Path.Combine(Claude,"settings.json"),"{\"autoCompactWindow\":200000}");
            nextLimits=0;
            Route("thinking","abc","Demo","","",log,"","cli");
            var s=Mine(); s.Tokens=180000; s.Model="claude-test"; s.Warned=85;
            VerifyActivity(Used(s)==.9 && Want0()!="blanket","high context alone never starts sleep");
            Route("precompact",s.Id,"","","manual",log);
            VerifyActivity(s.CompactPending && !s.Sleeping(Now),"manual compact grace period");
            s.CompactStart=Now-1; Act(Now);
            VerifyActivity(cur.Name=="blanket" && BubbleIcon()=="zzz","manual compaction sleeps only during a wait");
            for(int i=0;i<cur.F.Count*3;i++){frameEnd=Now-.001;Act(Now);}
            VerifyActivity(cur.Name=="blanket" && idx>=cur.A && idx<=cur.B,"sleep loop stays under the blanket");
            bubble.DebugFile=OutFile("sleep.png"); Tick();
            Route("postcompact",s.Id,"","","manual",log);
            VerifyActivity(!s.Sleeping(Now) && Used(s)<0 && s.AfterCompact==0,"post wakes without inventing a token count");
            File.AppendAllText(log,Mark("first",false,42000));
            Poll(); Act(Now);
            VerifyActivity(cur.Name=="blanket"&&idx>cur.B,"short wake tail");
            for(int i=0;i<20 && cur.Name=="blanket";i++){frameEnd=Now-.001;Act(Now);}
            VerifyActivity(cur.Name!="blanket" && s.Tokens==42000 && s.Warned==0 && Used(s)==.21 &&
                BubbleText().Contains("138,000")&&BubbleText().Contains("76.7%"),"wake and update 180,000 → 42,000 · 21% used");
            bubble.DebugFile=OutFile("result.png"); Tick();
            File.AppendAllText(log,Json(new{type="assistant",timestamp=DateTime.UtcNow.AddHours(-1).ToString("o"),
                message=new{model="claude-test",usage=new{input_tokens=179999},content=new object[0]}}));
            Poll(); VerifyActivity(s.Tokens==42000,"replayed history cannot replace compacted usage");
            s.ResultUntil=0;
            File.AppendAllText(log,Mark("first",false,42000));Poll();
            VerifyActivity(s.ResultUntil==0,"duplicate boundary silent");
            s.Working=false;
            Route("precompact",s.Id,"","","auto",log);
            VerifyActivity(!s.CompactPending && Want0()!="blanket","idle background hook ignored");
            File.AppendAllText(log,Mark("computed-in-background",true,35000));Poll();
            VerifyActivity(s.ResultUntil==0 && !s.Sleeping(Now),"background compaction has no visible notice or nap");
            Route("thinking",s.Id,"","","",log);
            VerifyActivity(s.ResultUntil>Now && s.Tokens==35000 && !s.Sleeping(Now),"deferred notice on the next prompt");
            Route("precompact",s.Id,"","","auto",log);
            File.AppendAllText(log,Mark("idle",true,32000)); Poll();
            Route("postcompact",s.Id,"","","auto",log);
            VerifyActivity(!s.CompactPending && s.Precomputed && s.Tokens==32000 && Used(s)==.16 &&
                Want0()!="blanket" && BubbleText().Contains("148,000"),"precomputed boundary on resume is instant and accurate");
            long started=DateTime.UtcNow.AddMilliseconds(-80).Ticks;
            Route("precompact",s.Id,"","","auto",log,"","",started);
            Route("postcompact",s.Id,"","","auto",log,"","",DateTime.UtcNow.Ticks);
            VerifyActivity(!s.CompactPending && s.Tokens==32000 && BubbleText().Contains("148,000"),
                "late start and end signals cannot overwrite an already read boundary");
            Route("precompact",s.Id,"","","auto",log); s.CompactStart=Now-1;
            VerifyActivity(Want0()=="blanket","blocking automatic compaction sleeps");
            s.Hold("choose","Approve?",Now);
            VerifyActivity(Want0()=="call","approval beats a nap"); s.Free();
            File.AppendAllText(log,Mark("auto",false,38000)); Poll();
            VerifyActivity(!s.Sleeping(Now) && s.Tokens==38000,"boundary wakes without PostCompact");
            var recovered=new Session{Id="abc"}; recovered.Follow(log); recovered.CatchUp();
            VerifyActivity(recovered.ResultUntil==0 && recovered.Tokens==38000,"cold start restores counts without stale notice");
            File.AppendAllText(log,Mark("missing",false,0));Poll();
            VerifyActivity(Used(s)<0 && !s.CompactResult().Contains("180,000"),"missing postTokens yields no fabricated savings");
            File.AppendAllText(log,Json(new{type="assistant",timestamp=DateTime.UtcNow.ToString("o"),message=new {
                model="claude-test",usage=new{input_tokens=1000,cache_read_input_tokens=20000,cache_creation_input_tokens=5000},content=new object[0]}}));Poll();
            VerifyActivity(s.Tokens==26000&&s.CompactResult().Contains("154,000")&&s.CompactResult().Contains(Ui.T("约","About")),
                "next real usage is marked approximate when used as fallback");
            s.BeginCompact("manual",Now-301); CheckActivity(s,Now);
            VerifyActivity(!s.CompactPending,"missing end signal recovers");
            s.BeginCompact("manual",Now-1); s.Shut();
            VerifyActivity(!s.CompactPending&&s.ResultUntil==0,"closed CLI stops compaction");
        }
        static string ToolRow(string name, string id, object input)
        {
            return Json(new {type="assistant",timestamp=DateTime.UtcNow.ToString("o"),message=new {
                content=new[]{new{type="tool_use",id,name,input}} }});
        }
        void TestCues()
        {
            ResetDemo();
            string path=OutFile("events.jsonl"); File.WriteAllText(path,"");
            Session s=new Session{Id="events",Working=true,Start=Now,Seen=Now,EventAt=Now};
            sessions.Add(s);s.Follow(path);
            File.AppendAllText(path,ToolRow("Bash","b1",new{command="dotnet build demo"}));s.Read();
            VerifyActivity(s.TakeCue(Now+4)==null&&s.TakeCue(Now+5.1)=="buildWait"&&s.TakeCue(Now+6)==null,"build waits five seconds and fires once");
            File.AppendAllText(path,ToolRow("PowerShell","b2",new{command="Get-Content demo"}));s.Read();
            VerifyActivity(s.TakeCue(Now+8.1)=="logs","other long shell command");
            var file=new{file_path="test.cs"};
            for(int i=0;i<3;i++)File.AppendAllText(path,ToolRow("Read","r"+i,file));
            s.Read(); VerifyActivity(s.TakeCue(Now)=="scrollDocs","three reads");
            File.AppendAllText(path,ToolRow("Edit","e1",file)+ToolRow("Read","r4",file)+ToolRow("Edit","e2",file));s.Read();
            VerifyActivity(s.TakeCue(Now)=="duck","edit read edit on one file");
            string task=ToolRow("TaskUpdate","t1",new{status="completed",taskId="1"});
            File.AppendAllText(path,task); s.Read(); VerifyActivity(s.TakeCue(Now)=="checklist","task completed");
            File.AppendAllText(path,task); s.Read(); VerifyActivity(s.TakeCue(Now)==null,"task event deduplicated");
            s.Reset();s.Start=Now-13;File.AppendAllText(path,ToolRow("Read","r5",file));s.Read();
            VerifyActivity(s.TakeCue(Now)=="idea"&&s.TakeCue(Now+31)=="hourglass"&&s.TakeCue(Now+32)==null,"idea and wait occur once per turn");
            s.Reset();s.Start=Now;
            foreach(string[] pair in new[]{
                new[]{"git push origin main","cloudPush"},new[]{"Copy-Item sample.txt another.txt","copyPages"},
                new[]{"mv a b","fileAway"},new[]{"ping example.invalid","ping"},new[]{"Test-Connection example.invalid","ping"},
                new[]{"echo git push origin main",""},new[]{"echo cp a b",""},new[]{"mvn test",""}})
            {
                File.AppendAllText(path,ToolRow("Bash","cmd",new{command=pair[0]}));s.Read();
                VerifyActivity((s.TakeCue(Now)??"")==pair[1],"command classification "+pair[0]);
            }
            File.AppendAllText(path,ToolRow("Bash","git",new{command="git merge feature"}));s.Read();
            VerifyActivity(s.TakeCue(Now)=="mergePaths","actual Git branch command");
            File.AppendAllText(path,ToolRow("Bash","log",new{command="echo git merge feature"}));s.Read();
            VerifyActivity(s.TakeCue(Now)==null,"printed Git command ignored");
            for(int k=0;k<3;k++)File.AppendAllText(path,ToolRow("Edit","write"+k,file));
            s.Read();VerifyActivity(s.TakeCue(Now)=="indent","three edit calls in a row");
            File.AppendAllText(path,ToolRow("WebFetch","visit",new{url="https://example.invalid"})+
                Json(new{type="user",message=new{content=new[]{new{type="tool_result",is_error=true,tool_use_id="visit",content="HTTP 404 Not Found"}}}}));
            s.Read();VerifyActivity(s.TakeCue(Now)=="notFound","explicit web error");
            File.AppendAllText(path,ToolRow("WebFetch","ok",file)+
                Json(new{type="user",message=new{content=new[]{new{type="tool_result",is_error=false,tool_use_id="ok",content="HTTP 404 Not Found"}}}}));
            s.Read();VerifyActivity(s.TakeCue(Now)==null,"page text cannot pretend to be a 404");
            File.AppendAllText(path,ToolRow("TodoWrite","plan",new{todos=new[]{new{status="completed",content="one"},
                new{status="in_progress",content="two"},new{status="pending",content="three"}}}));
            s.Read();VerifyActivity(s.TakeCue(Now)=="reportChart","second stage in a multi-step plan");
            ResetDemo(); wear="chef"; lastSpecial.Clear(); lastActive=Now-100;
            var pool=new List<string>(); AddBreaks(pool,Now,12);
            VerifyActivity(pool.Contains("pancake")&&!pool.Contains("snowglobe"),"chef hat admits pancake only");
            WearHat("santa"); pool.Clear(); AddBreaks(pool,Now,6);
            VerifyActivity(!pool.Contains("snowglobe"),"snow globe only in winter");
            pool.Clear();AddBreaks(pool,Now,1); VerifyActivity(pool.Contains("snowglobe"),"winter with Santa hat");
            Play("snowglobe",Now);pool.Clear();AddBreaks(pool,Now+200,1);
            VerifyActivity(!pool.Contains("snowglobe"),"cooldown enforced");
            ResetDemo(); WearHat(null); lastSpecial.Clear(); previousPat=-99;
            VerifyActivity(PatReaction(Now)=="love" && PatReaction(Now+5)=="blush","second head rub gets a blush");
            WearHat("cat");VerifyActivity(PatReaction(Now+6)=="purr","cat ears keep priority");
            WearHat("chef");
            VerifyActivity(IdleTreats(Now,13).Contains("steamer") && !IdleTreats(Now,13).Contains("balloon"),"outfit-only selection");
            VerifyActivity(!IdleTreats(Now,13).Contains("wish") && IdleTreats(Now,21).Contains("wish"),"wish only at night");
            VerifyActivity(!IdleTreats(Now,13).Contains("kite") && IdleTreats(Now,13).Contains("skipRope"),"ground activities");
            perch = new IntPtr(1); perchR = new Rectangle(40,400,700,200); perchOff=330; movedAt=Now-21;
            VerifyActivity(IdleTreats(Now,13).Contains("kite") && !IdleTreats(Now,13).Contains("fireflies") &&
                !IdleTreats(Now,13).Contains("skipRope") && IdleTreats(Now,20).Contains("fireflies"),"day and evening ledge activities");
            perch=IntPtr.Zero; BeginFocus(25); Act(Now);
            VerifyActivity(cur.Name=="meditate" && focusEnd>Now,"focus starts with one breath");
            for(int tick=0;tick<180 && cur.Name=="meditate";tick++){frameEnd=Now-.001;Act(Now);}
            VerifyActivity(cur.Name=="read","focus continues with reading");
            ResetDemo(); quiet=true; BeginFocus(25); Act(Now);
            VerifyActivity(cur.Name=="read","quiet mode skips the focus intro");
        }
        public static void TestActivity()
        {
            TestDialogue();
            TestAtlas();
            var pet=new Pet(0);pet.Show();pet.timer.Stop();fakeFront="none";
            try { pet.Stay(Screen.PrimaryScreen,Screen.PrimaryScreen.WorkingArea.Left+Screen.PrimaryScreen.WorkingArea.Width*.5);
                pet.TestTransitions();pet.TestWardrobe();pet.TestSpring();pet.TestAgents();pet.TestSharing();pet.TestSmoke();pet.TestBlanketLoop();pet.TestCompaction();pet.TestCues();
            } finally {pet.Close();}
        }
    }
}
