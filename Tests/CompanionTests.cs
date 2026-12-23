using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckCompanions()
        {
            string path=Path.GetFullPath("build/test-companions.ini");
            var o=new Options{Walk=false,Cheer=false,CheerIndex=3,BoySkin=Outfit.Night,GirlSkin=Outfit.Sailor};
            Check(o.Save(path),"save companion choices");
            o=Options.Read(path);
            Check(!o.Walk&&!o.Cheer&&o.CheerIndex==3&&o.Skin==Outfit.Night,"restore boy look and switches");
            o.Girl=true;
            Check(o.Skin==Outfit.Sailor,"girl look independent");
            File.WriteAllText(path,"boySkin="+Options.SkinCount+"\ngirlSkin=-1\ncheerRate=77\ngirl=1\n");
            o=Options.Read(path);
            Check(o.Walk&&o.Cheer&&o.Girl&&o.BoySkin==0&&o.GirlSkin==0&&o.CheerIndex==2,"upgrade and invalid values");
            Check(Outfit.All.Length==Options.SkinCount,"all looks have cards");
            Check(PanelArt.Pick(125,218)==Choice.Play&&PanelArt.Pick(191,218)==Choice.Skins&&
                PanelArt.Pick(270,218)==Choice.Settings,"page buttons");
            Check(PanelArt.Pick(121,270)==Choice.Walk&&PanelArt.Pick(60,270,Choice.Skins)==Choice.Skin0&&
                PanelArt.Pick(250,460,Choice.Skins)==Choice.Skin5&&
                PanelArt.Pick(121,270,Choice.Settings)==Choice.Size,"only visible page can be clicked");
            Check(PanelArt.Pick(80,345)==Choice.TryWalk&&PanelArt.Pick(80,465)==Choice.TryCheer&&
                PanelArt.Pick(75,396)==Choice.Cheer&&PanelArt.Pick(270,520)==Choice.Rate3,"activity preview and timing");
            CheckScheduling(o);
            CheckCheers();
            CheckPaths();
            CheckOutfits();
        }

        private static void CheckScheduling(Options o)
        {
            IntPtr window=new IntPtr(5);
            int walks=0,perches=0,streak=0;
            Visit last=Visit.None;
            var queue=new VisitSchedule(42);
            for(int i=0;i<=3610;i++)
            {
                Visit v=queue.Poll(o,i,1,true,window);
                if(v==Visit.None)continue;
                Check(i%90==10,"shared cooldown after walk or window");
                if(v==Visit.Window)perches++;
                if(v==Visit.Walk)walks++;
                streak=last==v?streak+1:1;
                Check(streak<=2,"no long run of one activity");
                last=v;
                queue.UsedMotion(v,i);
            }
            Check(walks>10&&perches>10&&walks+perches==41,"mixed work activities");
            foreach(bool desktop in new[]{true,false})
            foreach(bool walk in new[]{true,false})
            foreach(bool perch in new[]{true,false})
            {
                var prefs=new Options{Walk=walk,Perch=perch};
                var schedule=new VisitSchedule(24);
                for(int i=0;i<10;i++)Check(schedule.Poll(prefs,i,1,true,window,desktop)==Visit.None,"no early walk");
                Visit v=schedule.Poll(prefs,10,1,true,window,desktop);
                Check(v==Visit.Walk?walk:v==Visit.Window?perch&&!desktop:!walk&&(!perch||desktop),
                    "respect desktop and individual switches");
                schedule.Pause(10);
                for(int i=11;i<42;i++)Check(schedule.Poll(prefs,i,0,true,window,desktop)==Visit.None,"post-interaction pause");
            }
            for(int t=3700;t<3740;t++)
            {
                Check(queue.Poll(o,t,1,false,window)==Visit.None,"do not roam over settings or a drag");
                Check(queue.Poll(o,t,1,true,IntPtr.Zero)==Visit.None,"no wandering over an excluded window");
            }
        }

        private static void CheckCheers()
        {
            var prefs=new Options();
            var voice=new WorkCheers(11);
            for(int i=0;i<60;i++)voice.Observe(prefs,i,0,true);
            Check(!voice.Due(prefs),"no encouragement in first 59 active seconds");
            var preview=new WorkCheers(18);
            preview.Say(true);
            for(int i=0;i<=60;i++)preview.Observe(prefs,i,0,true);
            Check(preview.Due(prefs),"manual cheer preserves the first minute welcome");
            for(int i=60;i<=150;i++)voice.Observe(prefs,i,35,true);
            Check(!voice.Due(prefs),"do not count absence");
            voice.Observe(prefs,151,0,true);
            voice.Observe(prefs,152,0,true);
            Check(voice.Due(prefs),"first line after one active minute");
            int now=152;
            for(int index=0;index<Options.CheerMinutes.Length;index++)
            {
                prefs.CheerIndex=index;
                voice.Say();
                for(int i=1;i<Options.CheerMinutes[index]*60;i++)voice.Observe(prefs,++now,0,true);
                Check(!voice.Due(prefs),"full selected interval "+index);
                voice.Observe(prefs,++now,0,true);
                Check(voice.Due(prefs),"rearm at selected interval "+index);
            }
            prefs.Talk=false;
            Check(!voice.Due(prefs),"speech master switch");
            for(int i=0;i<640;i++)voice.Observe(prefs,++now,0,true);
            prefs.Talk=true;prefs.Cheer=false;
            for(int i=0;i<640;i++)voice.Observe(prefs,++now,0,true);
            prefs.Cheer=true;voice.Observe(prefs,++now,0,true);
            Check(!voice.Due(prefs),"no catch-up chatter after muted period");
            for(int i=0;i<640;i++)voice.Observe(prefs,++now,0,false);
            voice.Observe(prefs,now+1300,0,true);
            Check(!voice.Due(prefs),"no progress from blocked app or sleep gap");
            voice=new WorkCheers(13);
            string last=null;
            for(int bag=0;bag<8;bag++)
            {
                var used=new HashSet<string>();
                for(int i=0;i<WorkCheers.Lines.Length;i++)
                {
                    string line=voice.Say();
                    Check(line.Length>0&&line.Length<=13&&used.Add(line)&&line!=last,"short, unique encouragement "+line);
                    last=line;
                }
            }
        }

        private static void CheckPaths()
        {
            var rng=new Random(114);
            var areaOnlyRight=new Rectangle(0,0,1366,720);
            Point blocked=new Point(150,522),startLeft=new Point(96,620);
            Check(Stroll.Pick(rng,startLeft,areaOnlyRight,1,blocked,true)==null,
                "pause automatic walk when every candidate would cross the cursor");
            Check(Stroll.Pick(rng,startLeft,areaOnlyRight,1,blocked)!=null,
                "explicit preview is available near the pointer");
            for(int n=0;n<300;n++)
            {
                var walk=Stroll.Pick(rng,new Point(683,550),areaOnlyRight,1,Point.Empty);
                int span=Math.Abs(walk.End.X-walk.Start.X);
                Check(span>=320&&span<=544&&span<=28*walk.Steps,"long walk with short steps");
            }
            foreach(var area in new[]{new Rectangle(0,0,1366,720),new Rectangle(-1390,-150,1280,950),
                new Rectangle(1920,-560,850,1560),new Rectangle(0,0,800,540)})
            foreach(float dpi in new[]{1,1.5f,2.5f})
            foreach(int height in Options.Heights)
            foreach(int x in new[]{area.Left,area.Left+area.Width/2,area.Right})
            foreach(int y in new[]{area.Top,area.Top+area.Height/2,area.Bottom})
            {
                float scale=Math.Min(height*dpi/200,Math.Min(area.Width/239f,area.Height/296f));
                var start=DesktopPet.LimitToArea(new Point(x,y),area,scale);
                var walk=Stroll.Pick(rng,start,area,scale,Point.Empty);
                Check(walk!=null&&walk.Position(0)==start&&walk.Position(walk.Duration)==walk.End&&
                    walk.End!=start&&walk.Duration<=7.25f,"safe endpoints "+start+" / "+area);
                Check(DesktopPet.LimitToArea(walk.End,area,scale)==walk.End,"no restart drift "+walk.End);
                var bubble=BubbleSpot.Place(area,start,scale,dpi,Act.Cheer);
                float s=bubble.Scale;
                Check(s>0&&bubble.X-109*s>=area.Left&&bubble.X+109*s<=area.Right&&
                    (bubble.Below?bubble.Y+47*s<=area.Bottom:bubble.Y-47*s>=area.Top),"bubble contained "+start+" / "+area);
                bool inside=true,planted=true;
                for(int n=0;n<walk.Steps;n++)
                {
                    PointF contact=PointF.Empty;
                    for(int k=1;k<=3;k++)
                    {
                        float t=Stroll.Rise+Stroll.Beat*(n+.25f*k);
                        Point anchor=walk.Position(t);
                        var pose=new Pose();walk.Apply(ref pose,t,false);
                        int side=(n%2==0?-1:1)*Math.Sign(walk.End.X-start.X);
                        V foot=side<0?pose.Stride.Left:pose.Stride.Right;
                        var pt=new PointF(anchor.X+foot.X*scale,anchor.Y-foot.Y*scale);
                        if(k==1)contact=pt;
                        if(Math.Abs(pt.X-contact.X)>.002||Math.Abs(pt.Y-contact.Y)>.002)planted=false;
                        if(anchor.X-86*scale<area.Left||anchor.X+86*scale>area.Right||
                            anchor.Y-240*scale<area.Top||anchor.Y+5*scale>area.Bottom)inside=false;
                    }
                }
                Check(inside&&planted,"stationary sole within working area "+area+" "+scale);
            }
        }

#if !LULU_LINUX
        private static void LiveCompanions(DesktopPet app,Options prefs)
        {
            if(!prefs.OnTop)app.Choose(Choice.Top);
            Point origin=app.Position;
            Point menuPoint=new Point(origin.X,origin.Y-(int)(110*app.Image.Scale));
            app.ShowPanel(menuPoint);Pump(95);
            ClickPanel(191,217);ClickPanel(60,460);
            Check(app.PanelVisible&&!prefs.Girl&&prefs.Skin==Outfit.Sailor,"wardrobe dresses boy");
            ClickPanel(224,82);ClickPanel(250,301);
            Check(app.PanelVisible&&prefs.Girl&&prefs.Skin==Outfit.Night&&prefs.BoySkin==Outfit.Sailor,
                "switching role preserves both choices without closing wardrobe");
            ClickPanel(60,303);
            Check(prefs.GirlSkin==Outfit.Classic&&app.PanelVisible,"return to classic");
            ClickPanel(160,303);
            Check(prefs.GirlSkin==Outfit.Picnic&&prefs.BoySkin==Outfit.Sailor,"dress girl");
            ClickPanel(58,218);ClickPanel(271,521);
            Check(app.PanelVisible&&prefs.CheerIndex==3,"ten minute setting");
            ClickPanel(126,270);ClickPanel(126,397);
            Check(!prefs.Walk&&!prefs.Cheer&&app.PanelVisible,"independent automatic activity switches");
            ClickPanel(84,466);Pump(380);
            string first=app.Caption;
            Check(!app.PanelVisible&&app.State==Act.Cheer&&!String.IsNullOrEmpty(first)&&!prefs.Talk&&
                !prefs.Cheer&&app.Opacity==255,"explicit cheer with automatic captions disabled");
            app.Choose(Choice.TryCheer);Pump(195);
            Check(app.Caption!=first,"two explicit cheers differ");
            app.ShowPanel(menuPoint);Pump(100);
            ClickPanel(79,346);Pump(1350);
            Point midway=app.Position;
            Check(app.State==Act.Walk&&midway!=origin&&!app.PanelVisible&&!prefs.Walk,"manual walk takes real steps");
            Rect win;
            Check(GetWindowRect(app.Handle,out win)&&win.X+app.Image.Width/2==midway.X&&
                (int)Math.Round(win.Y+app.Image.Floor)==midway.Y,"real window follows the feet");
            Point cheek=new Point(midway.X,midway.Y-(int)(131*app.Image.Scale));
            app.HandleMouse(0x201,cheek);app.HandleMouse(0x202,cheek);Pump(180);
            Check(app.State==Act.Pat&&app.Position==midway&&prefs.Position==midway,"pat stops movement in place");
            app.Choose(Choice.TryWalk);Pump(1260);
            Point interrupted=app.Position;
            app.ShowPanel(menuPoint);Pump(245);
            Check(app.PanelVisible&&app.Position==interrupted&&prefs.Position==interrupted&&app.State!=Act.Walk,
                "opening settings stops and saves the current step");
            ClickPanel(79,345);
            for(int i=0;app.State==Act.Walk&&i<80;i++)Pump(100);
            Point arrived=app.Position;
            Check(app.State==Act.Watch&&arrived!=interrupted&&prefs.Position==arrived&&
                Win.IsWindowVisible(app.Handle),"sit at the new saved location");
            string path=Path.GetFullPath("build/test-walk.ini");
            Check(prefs.Save(path)&&Options.Read(path).Position==arrived,"restart position after walk");
            app.Choose(Choice.TryPerch);Pump(220);app.ShowPanel(menuPoint);Pump(140);
            Check(app.Position==arrived&&app.ActiveVisit==Visit.None,"perching now returns to the last landing");
            ClickPanel(79,344);Pump(1200);
            var book=app.Reminders.Book.Copy();
            book.Items.Add(new Appointment{Start=DateTime.Now.AddMinutes(2),Title="散步中的提醒"});
            Check(app.Reminders.Commit(book),"test reminder queued during walk");
            Pump(710);
            Check(app.ReminderHandle!=IntPtr.Zero&&app.State!=Act.Walk&&prefs.Position==app.Position,
                "priority reminder saves and interrupts walk");
            Point alarm=app.Position;
            SendMessage(app.ReminderHandle,0x202,IntPtr.Zero,IntPtr.Zero);Pump(165);
            Check(app.Position==alarm&&Win.IsWindowVisible(app.Handle),"no snap back after alarm");
        }

#endif
        private static void CheckOutfits()
        {
            using(var r=new Raster(236,288,1,273,2))
            foreach(bool girl in new[]{false,true})
            {
                var actor=new Model(girl);
                var route=new Stroll(Point.Empty,Point.Empty,new Point(girl?-285:285,69),1);
                var fabrics=new HashSet<int>();
                for(int i=0;i<Options.SkinCount;i++)
                {
                    actor.Skin=i;
                    actor.Render(r,new Pose());
                    Check(fabrics.Add(r.Image.GetPixel(120,241).ToArgb()),"distinct printed fabric "+i);
                    Check(r.At((int)actor.Fruit.X,(int)actor.Fruit.Y-8)==Hit.Orange,"catchable orange in look "+i);
                    for(int a=0;a<360;a+=10)
                    {
                        actor.Render(r,new Pose{Turn=a});
                        Check(DetachedPixels(r)<4,"continuous silhouette at "+a+" for look "+i+" girl="+girl);
                    }
                    for(float t=0;t<route.Duration;t+=.12f)
                    {
                        var pose=Motion.Sample(Act.Walk,t,t,.4f,.3f,.4f,.3f,0,0);
                        route.Apply(ref pose,t,girl);actor.Render(r,pose);
                        bool clipped=false;
                        for(int x=0;x<r.Width;x++)clipped|=r.At(x,0)!=Hit.None||r.At(x,r.Height-1)!=Hit.None;
                        for(int y=0;y<r.Height;y++)clipped|=r.At(0,y)!=Hit.None||r.At(r.Width-1,y)!=Hit.None;
                        Check(!clipped&&DetachedPixels(r)<4&&actor.Fruit.Y<actor.FaceCenter.Y&&
                            actor.FaceCenter.Y<actor.MouthCenter.Y,"upright connected steps at "+t+" for look "+i);
                    }
                }
            }
        }
    }
}
