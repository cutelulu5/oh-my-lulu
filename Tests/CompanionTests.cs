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
            File.WriteAllText(path,"boySkin="+Options.BoySkinCount+"\ngirlSkin=-1\ncheerRate=77\ngirl=1\n");
            o=Options.Read(path);
            Check(o.Walk&&o.Cheer&&o.Girl&&o.BoySkin==0&&o.GirlSkin==0&&o.CheerIndex==2,"upgrade and invalid values");
            Check(Outfit.All.Length==18&&Outfit.GirlAll.Length==18,"eighteen looks per character");
            File.WriteAllText(path,"boySkin=6\ngirlSkin=7\ngirl=1\n");
            o=Options.Read(path);
            Check(o.BoySkin==Outfit.Christmas&&o.Skin==Outfit.Rose&&Outfit.For(true,o.Skin).Name=="豆沙粉裙",
                "previous wardrobe slots stay valid");
            o.BoySkin=Outfit.SantaCoat;
            o.GirlSkin=Outfit.LaceDress;
            Check(o.Save(path),"save different final cards");
            o=Options.Read(path);
            Check(o.Girl&&o.Skin==Outfit.LaceDress&&o.BoySkin==Outfit.SantaCoat,"restore each character's last outfit");
            File.WriteAllText(path,"boySkin=6\ngirlSkin="+Options.GirlSkinCount+"\n");
            o=Options.Read(path);
            Check(o.BoySkin==Outfit.Christmas&&o.GirlSkin==Outfit.Classic,"reject invalid girl skin independently");
            foreach(bool girl in new[]{false,true})
            {
                var list=new WardrobeList();
                int limit=WardrobeList.Limit(girl);
                for(int i=0;i<Options.SkinCount(girl);i++)
                {
                    list.Reveal(girl,i);
                    Rectangle card=WardrobeList.Card(i,list.Offset);
                    Choice slot=Choice.Skin0+i;
                    Check(WardrobeList.View.Contains(card)&&
                        PanelArt.Pick(card.Left+1,card.Top+1,Choice.Skins,girl,list.Offset)==slot&&
                        PanelArt.Pick(card.Right-1,card.Bottom-1,Choice.Skins,girl,list.Offset)==slot&&
                        PanelArt.OnPage(slot,Choice.Skins,girl)&&!PanelArt.OnPage(slot,Choice.Play,girl),
                        "pointer and keyboard reach each card "+girl+" "+i);
                }
                Check(list.Offset==limit&&WardrobeList.Thumb(girl,limit).Bottom==WardrobeList.View.Bottom,
                    "final row and thumb aligned");
                list.Wheel(girl,120);
                Check(list.Offset==limit-75&&PanelArt.Pick(60,249,Choice.Skins,girl,list.Offset)==Choice.Skin6&&
                    PanelArt.Pick(60,246,Choice.Skins,girl,list.Offset)==Choice.None&&
                    PanelArt.Pick(60,545,Choice.Skins,girl,list.Offset)==Choice.None,
                    "clipped rows stop at the edges of the viewport");
                list.Wheel(girl,1200);
                for(int d=0;d<120;d++)list.Wheel(girl,-1);
                Check(list.Offset==75,"trackpad deltas accumulate");
                list.Begin(girl,65,307);
                list.Move(girl,309);
                Check(!list.Release()&&list.Offset==75,"minor movement preserves click");
                list.Begin(girl,65,307);
                list.Move(girl,214);
                Check(list.Release()&&list.Offset==168,"dragging fabric scrolls without dressing");
                Rectangle thumb=WardrobeList.Thumb(girl,list.Offset);
                list.Begin(girl,311,thumb.Top+10);
                list.Move(girl,600);
                Check(list.Release()&&list.Offset==limit,"drag thumb to bottom");
                list.Begin(girl,311,251);
                Check(list.Release()&&list.Offset==0,"track click to top");
                Check(list.Navigate(girl,Choice.Skin2,0,3)==Choice.Skin5&&
                    list.Navigate(girl,Choice.Skins,0,18)==Choice.Skin17&&list.Offset==limit&&
                    list.Navigate(girl,Choice.Skin17,0,-18)==Choice.Skin0&&list.Offset==0,
                    "vertical navigation, End and Home follow the focused card");
                o.Girl=girl;
                o.Skin=17;
                o.Save(path);
                Check(Options.Read(path).Skin==17,"restore new outfit");
            }
            Check(PanelArt.Pick(125,218)==Choice.Play&&PanelArt.Pick(191,218)==Choice.Skins&&
                PanelArt.Pick(270,218)==Choice.Settings,"page buttons");
            Check(PanelArt.Pick(121,270)==Choice.Walk&&PanelArt.Pick(60,270,Choice.Skins)==Choice.Skin0&&
                PanelArt.Pick(160,460,Choice.Skins)==Choice.Skin7&&
                PanelArt.Pick(250,460,Choice.Skins,true)==Choice.Skin8&&
                PanelArt.Pick(111,460,Choice.Skins,true)==Choice.None&&
                PanelArt.Pick(121,270,Choice.Settings)==Choice.Size,"only visible page can be clicked");
            Check(PanelArt.Pick(80,345)==Choice.TryWalk&&PanelArt.Pick(80,465)==Choice.TryCheer&&
                PanelArt.Pick(75,396)==Choice.Cheer&&PanelArt.Pick(270,520)==Choice.Rate3,"activity preview and timing");
            CheckScheduling(o);
            CheckCheers();
            CheckPaths();
            CheckClothSampling();
            CheckViewRotation();
            CheckOutfits();
            CheckWardrobeCards();
        }

        private static void CheckViewRotation()
        {
            foreach(int dpi in new[]{1,2,3})
            {
                var view=new ViewRotation();
                var origin=new Point(-320,200);
                view.Begin(origin,dpi,dpi);
                Check(!view.Move(origin+new Size(4*dpi,-3*dpi),.01)&&view.Release(.02)&&!view.Active,
                    "right click tolerates pointer jitter");
                view.Begin(origin,dpi,dpi);
                Check(view.Move(origin+new Size(70*dpi,0),1)&&view.Turn==90,"quarter turn at any DPI");
                var smile=new Pose{Smile=1};
                view.Apply(ref smile,false);
                Check(smile.Smile==ViewRotation.PreviewSmile&&smile.Smile<.41f,"closed smile from first drag frame");
                Check(!view.Move(origin+new Size(350*dpi,300*dpi),1.2)&&view.Turn==90&&
                    view.Pitch==ViewRotation.MaxPitch,"full revolution and upper pitch limit");
                view.Move(origin+new Size(350*dpi,299*dpi),1.3);
                Check(view.Pitch<ViewRotation.MaxPitch,"pitch responds immediately on reversal");
                view.Move(origin+new Size(-105*dpi,-200*dpi),1.4);
                Check(view.Turn== -135&&view.Pitch==ViewRotation.MinPitch&&!view.Release(1.5),
                    "reverse sweep does not open the menu");
                view.Update(30,true);
                var p=new Pose();
                view.Apply(ref p,true);
                Check(view.Active&&p.View.HasValue&&p.Stride.Stand==1&&view.Turn== -135,
                    "wardrobe holds the standing view");
                view.Update(37.9,false);
                Check(view.Turn== -135,"inspection time starts after closing the panel");
                smile=new Pose{Smile=1};
                view.Apply(ref smile,false);
                Check(smile.Smile==p.Smile&&smile.Smile==ViewRotation.PreviewSmile,"both roles hold the same quiet smile");
                view.Update(38.275,false);
                Check(Math.Abs(view.Turn+67.5)<.01f,"take the short way home");
                smile=new Pose{Smile=1};
                view.Apply(ref smile,false);
                Check(smile.Smile==ViewRotation.PreviewSmile,"no teeth when easing back");
                view.Begin(origin,dpi,dpi);
                view.Move(origin+new Size(70*dpi,0),38.3);
                Check(Math.Abs(view.Turn-22.5f)<.01f,"continue from the visible angle");
                view.Release(38.4);
                view.Update(48,false);
                Check(!view.Captured&&!view.Active&&view.Turn==0&&view.Pitch==0,"return to normal");
                smile=new Pose{Smile=1};
                view.Apply(ref smile,false);
                Check(smile.Smile==1,"interaction smile restored outside inspection");
            }
        }

        private static void CheckClothSampling()
        {
            using(var image=new Bitmap(17,17))
            {
                var print=new Print(image,true);
                print.Pixels[0]=0xff0000;
                print.Pixels[1]=0x00ff00;
                print.Pixels[17]=0x0000ff;
                print.Pixels[18]=0xffffff;
                Check(print.Sample(.5f,.5f)==0x7f7f7f&&print.Sample(.25f,0)==0xbf3f00,
                    "smooth interpolation of each cloth colour channel");
                print.Pixels[print.Pixels.Length-1]=0xeaceac;
                Check(print.Sample(-.3f,-1)==0xff0000&&print.Sample(17,17)==0xeaceac,
                    "clamp texture lookups at both ends of the garment");
                for(int i=0;i<print.Pixels.Length;i++)print.Pixels[i]=(i%2==0?0xffffff:0);
                Print half=print.ForScale(2);
                Check(half.Width==9&&half.Height==9&&half.Sample(4,4)==0x7f7f7f&&half==print.ForScale(2),
                    "average alternating threads and reuse the reduced texture");
                Check(print.ForScale(5)==print&&print.ForScale(.6f).Width==5&&print.Sample(4,4)==0xffffff,
                    "shrinking the pet preserves the full-resolution fabric");
            }
        }

        private static void CheckWardrobeCards()
        {
            var prefs=new Options{BoySkin=Outfit.SantaCoat,GirlSkin=Outfit.LaceDress};
            using(var faces=new Portraits(new Model(false,prefs.BoySkin),new Model(true,prefs.GirlSkin)))
            foreach(float dpi in new[]{1f,1.75f})
            using(var panel=new Bitmap((int)Math.Ceiling(PanelArt.W*dpi),(int)Math.Ceiling(PanelArt.H*dpi)))
            foreach(bool girl in new[]{false,true})
            {
                prefs.Girl=girl;
                for(int selected=0;selected<Options.SkinCount(girl);selected++)
                {
                    prefs.Skin=selected;
                    var list=new WardrobeList();
                    list.Reveal(girl,selected);
                    using(var g=Graphics.FromImage(panel))
                    {
                        g.Clear(Color.Transparent);
                        g.ScaleTransform(dpi,dpi);
                        PanelArt.Draw(g,prefs,faces,false,false,Choice.None,Choice.Skins,list.Offset);
                    }
                    for(int i=0;i<Options.SkinCount(girl);i++)
                    {
                        if(!WardrobeList.View.Contains(WardrobeList.Card(i,list.Offset)))continue;
                        // Sample the top of the selected badge, above the white tick.
                        Rectangle card=WardrobeList.Card(i,list.Offset);
                        int x=(int)((card.Right-13)*dpi),y=(int)((card.Top+9)*dpi);
                        Outfit look=Outfit.For(girl,i);
                        int expected=i==selected?look.Ink:look.Paper;
                        Check((panel.GetPixel(x,y).ToArgb()&0xffffff)==expected&&
                            PanelArt.Pick(x/dpi,y/dpi,Choice.Skins,girl,list.Offset)==Choice.Skin0+i,
                            "visible wardrobe selection and hit target "+girl+" "+i+" at "+dpi);
                    }
                }
            }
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
        private static void LiveRotation(DesktopPet app,Options prefs,Action<Point> cursor)
        {
            Point origin=app.Position;
            float scale=app.Image.Scale;
            Point face=origin-new Size(0,(int)(130*scale));
            Point back=face-new Size((int)Math.Round(Math.Max(96*Win.Density(origin),140*scale)),0);
            Action<int,Point> send=delegate(int msg,Point where){
                cursor(where);
                SendMessage(app.Handle,msg,IntPtr.Zero,IntPtr.Zero);
            };
            app.ShowPanel(face);Pump(110);
            ClickPanel(256,218);
            PetPanel panel=OpenPanel();
            var middle=new PointF(app.Image.Width/2,app.Image.Floor-91*scale);
            Point small=PanelPoint(panel,100,293),large=PanelPoint(panel,236,293);
            PanelMouse(panel,0x201,small,true);Pump(145);
            Size narrow=SmileBounds(app.Image,middle);
            PanelMouse(panel,0x200,large,true);Pump(145);
            Size wide=SmileBounds(app.Image,middle);
            Check(panel.Capture&&wide.Width>1.5f*narrow.Width&&wide.Height>1.5f*narrow.Height,
                "full-size live feedback during drag "+narrow+" -> "+wide);
            PanelMouse(panel,0x202,large,false);
            ClickPanel(291,25);
            Check(!app.PanelVisible&&prefs.SmileSize==130,"keep size but end preview on close");
            send(0x204,face);
            Check(Win.GetCapture()==app.Handle,"right button captures the pet");
            send(0x200,back);Pump(480);
            send(0x200,face);Pump(110);
            var r=app.Image;
            CheckClosedSmile(r.Image,r.Width/2,(int)(r.Floor-115*scale),(int)(26*scale));
            send(0x205,face);Pump(100);
            CheckClosedSmile(r.Image,r.Width/2,(int)(r.Floor-115*scale),(int)(26*scale));
            send(0x204,face);send(0x205,back);Pump(100);
            Check(!app.PanelVisible&&Win.GetCapture()!=app.Handle&&app.Position==origin&&
                app.State==Act.Watch&&app.Opacity==255,"right drag outside turns without moving or fading");
            Func<int> greenBag=delegate{
                int matches=0;
                for(int y=48;y<=85;y+=2)
                for(int x=-19;x<=19;x+=2)
                {
                    Color c=app.Image.Image.GetPixel(app.Image.Width/2+(int)(x*scale),(int)(app.Image.Floor-y*scale));
                    if(c.G>c.R+12&&c.G>c.B+9)matches++;
                }
                return matches;
            };
            Check(greenBag()>120,"rear of schoolbag is visible after release");
            send(0x204,face);send(0x205,face+new Size(2,1));Pump(110);
            Check(app.PanelVisible,"slight right click jitter still opens menu");
            ClickPanel(191,217);
            app.Choose(Choice.Girl);app.Choose(Choice.Skin9);Pump(90);
            Check(app.PanelVisible&&prefs.Girl&&greenBag()>120,"keep angle across characters and clothes");
            send(0x204,face);send(0x205,back);Pump(120);
            Check(app.PanelVisible&&greenBag()<100,"fast half turn keeps wardrobe open and returns to the front");
            send(0x204,face);send(0x200,face+new Size(60,60));send(0x215,face);
            send(0x205,face);Pump(120);
            Check(app.PanelVisible&&Win.GetCapture()!=app.Handle,"lost capture cancels rotation and ignores late release");
            send(0x204,face);send(0x205,face);Pump(110);
            Check(!app.PanelVisible,"ordinary right click toggles the panel");
            send(0x204,face);send(0x205,back);Pump(410);
            Check(!app.PanelVisible&&greenBag()>120,"quick drag outside without a move event");
            Point left=face-new Size(37,19);
            send(0x201,face);send(0x200,left);send(0x202,left);Pump(150);
            Check(app.State==Act.Hop&&app.Position==origin-new Size(37,19),"left button still moves after rotation");
            app.Choose(Choice.Pass);
            send(0x204,left);send(0x205,left);Pump(80);
            Check(!app.PanelVisible&&Win.GetCapture()!=app.Handle,"click-through suppresses rotations");
        }

        private static void WardrobeKeys(PetPanel panel,params Keys[] keys)
        {
            foreach(Keys key in keys)
            {
                var message=Message.Create(panel.Handle,0x100,(IntPtr)(int)key,IntPtr.Zero);
                Check(panel.PreProcessMessage(ref message),"wardrobe handles "+key);
            }
            Pump(60);
        }
        private static void LiveWardrobe(DesktopPet app,Options prefs)
        {
            ClickPanel(191,217);
            Check(app.PanelVisible,"enter wardrobe tab");
            PetPanel panel=OpenPanel();
            int original=prefs.Skin;
            Point from=PanelPoint(panel,160,495),to=PanelPoint(panel,160,345);
            Point origin=panel.Location;
            PanelMouse(panel,0x201,from,true);
            PanelMouse(panel,0x200,to,true);
            PanelMouse(panel,0x202,to,false);
            Pump(80);
            Check(app.PanelVisible&&panel.Location==origin&&prefs.Skin==original,"drag list without moving panel or changing clothes");
            ClickPanel(60,430);
            Check(app.PanelVisible&&prefs.Skin==Outfit.School,"click midway through continuous scroll");
            Point p=panel.PointToScreen(to);
            SendMessage(panel.Handle,0x20a,new IntPtr(-240<<16),new IntPtr((p.Y<<16)|(p.X&0xffff)));
            Pump(80);
            Check(app.PanelVisible&&prefs.Skin==Outfit.School,"wheel leaves current skin and panel in place");
            ClickPanel(260,493);
            Check(prefs.BoySkin==Outfit.Pajamas&&app.PanelVisible,"wheel to last outfit");
            ClickPanel(224,82);
            Check(app.PanelVisible&&prefs.Girl,"switch to Lumei at the end of the list");
            ClickPanel(260,493);
            Check(prefs.GirlSkin==Outfit.Rain&&prefs.BoySkin==Outfit.Pajamas,"matching positions when changing role");
            ClickPanel(80,82);
            Check(app.PanelVisible&&!prefs.Girl,"switch back to Lulu at the end of the list");
            ClickPanel(311,252);ClickPanel(60,290);
            Check(prefs.BoySkin==Outfit.Classic,"scrollbar reaches first outfit");
            ClickPanel(311,535);ClickPanel(260,493);
            Check(prefs.BoySkin==Outfit.Pajamas&&app.PanelVisible,"scrollbar reaches last outfit");
            WardrobeKeys(panel,Keys.Home,Keys.Down,Keys.Enter);
            Check(prefs.Skin==Outfit.Sailor,"Home and Down reveal the second row");
            WardrobeKeys(panel,Keys.End,Keys.Up,Keys.Space);
            Check(prefs.Skin==Outfit.Knit,"End and Up reveal the penultimate row");
            WardrobeKeys(panel,Keys.End,Keys.Enter);
            ClickPanel(58,218);ClickPanel(191,217);ClickPanel(60,493);
            Check(prefs.Skin==Outfit.Apron,"returning to the wardrobe reveals the worn outfit");
        }
        private static void LiveCompanions(DesktopPet app,Options prefs)
        {
            if(!prefs.OnTop)app.Choose(Choice.Top);
            Point origin=app.Position;
            Point menuPoint=new Point(origin.X,origin.Y-(int)(110*app.Image.Scale));
            app.ShowPanel(menuPoint);Pump(95);
            LiveWardrobe(app,prefs);
            ClickPanel(311,252);ClickPanel(60,380);
            Check(app.PanelVisible&&!prefs.Girl&&prefs.Skin==Outfit.Sailor,"wardrobe dresses boy");
            ClickPanel(224,82);ClickPanel(260,296);
            Check(app.PanelVisible&&prefs.Girl&&prefs.Skin==Outfit.Night&&prefs.BoySkin==Outfit.Sailor,
                "switching role preserves both choices without closing wardrobe");
            ClickPanel(63,493);
            Check(prefs.GirlSkin==Outfit.Christmas&&prefs.BoySkin==Outfit.Sailor,"red pinafore");
            ClickPanel(161,493);
            Check(prefs.GirlSkin==Outfit.Rose&&app.PanelVisible,"rose dress");
            ClickPanel(80,82);ClickPanel(60,460);
            Check(!prefs.Girl&&prefs.BoySkin==Outfit.Christmas&&prefs.GirlSkin==Outfit.Rose,
                "ribbon coat keeps Lumei's dress");
            ClickPanel(160,460);
            Check(prefs.BoySkin==Outfit.SantaCoat&&prefs.GirlSkin==Outfit.Rose,"separate seventh indices");
            ClickPanel(224,82);ClickPanel(260,493);
            Check(prefs.GirlSkin==Outfit.LaceDress&&app.PanelVisible,"embroidered Christmas dress");
            ClickPanel(80,82);
            Check(prefs.Skin==Outfit.SantaCoat&&app.PanelVisible,"return to Lulu's Santa coat");
            ClickPanel(224,82);
            Check(prefs.Girl&&prefs.Skin==Outfit.LaceDress&&app.PanelVisible,"return to Lumei's last card");
            ClickPanel(60,303);
            Check(prefs.GirlSkin==Outfit.Classic&&app.PanelVisible,"return to classic");
            ClickPanel(124,303);
            Check(prefs.GirlSkin==Outfit.Picnic&&prefs.BoySkin==Outfit.SantaCoat,"dress girl");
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
                for(int i=0;i<Options.SkinCount(girl);i++)
                {
                    actor.Skin=i;
                    actor.Render(r,new Pose());
                    int sample=17;
                    for(int y=202;y<260;y+=4)
                    for(int x=90;x<150;x+=4)sample=unchecked(31*sample+r.Image.GetPixel(x,y).ToArgb());
                    Check(fabrics.Add(sample),"distinct printed fabric "+i);
                    Check(r.At((int)actor.Fruit.X,(int)actor.Fruit.Y-8)==Hit.Orange,"catchable orange in look "+i);
                    for(int a=0;a<360;a+=10)
                    {
                        actor.Render(r,new Pose{Turn=a});
                        Check(DetachedPixels(r)<4,"continuous silhouette at "+a+" for look "+i+" girl="+girl);
                    }
                    foreach(float up in new[]{.5f,1f})
                    foreach(float pitch in new[]{ViewRotation.MinPitch,ViewRotation.MaxPitch})
                    for(int a=0;a<360;a+=45)
                    {
                        Pose p=new Pose();
                        ViewRotation.Inspect(ref p,girl,a,pitch,up);
                        actor.Render(r,p);
                        bool clipped=false;
                        for(int x=0;x<r.Width;x++)
                            clipped|=r.At(x,(int)r.Floor-211)!=Hit.None||r.At(x,(int)r.Floor+7)!=Hit.None;
                        Check(!clipped&&DetachedPixels(r)<4,"connected view at "+a+" pitch "+pitch+
                            " stand "+up+" for look "+i+" girl="+girl);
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
            CheckCoatFit();
            CheckLaceDress();
            CheckRaincoat();
            CheckMovingCuffs();
        }

        private static void CheckMovingCuffs()
        {
            // Look at the trailing half of the heel just as it leaves the
            // ground. A rigid instep used to poke out above the shorts here.
            using(var r=new Raster(246,124,1.5f,103,2){Picking=true})
            foreach(bool girl in new[]{false,true})
            for(int style=girl?Outfit.School:Outfit.OrangeShorts;style<Options.SkinCount(girl);style++)
            {
                var actor=new Model(girl,style);
                bool boots=style==Outfit.Puffer||girl&&style==Outfit.Rain;
                foreach(int direction in new[]{-1,1})
                foreach(int slope in new[]{-98,0,98})
                {
                    var walk=new Stroll(Point.Empty,Point.Empty,new Point(448*direction,slope),1);
                    foreach(float phase in new[]{7.16f,7.375f})
                    {
                        var p=new Pose();
                        walk.Apply(ref p,Stroll.Rise+phase*Stroll.Beat,girl);
                        actor.Render(r,p);
                        string pose=" girl="+girl+" style="+style+" dir="+direction+" slope="+slope+" phase="+phase;
                        PointF rear=r.Project(direction>0?p.Stride.Left:p.Stride.Right);
                        PointF support=r.Project(direction>0?p.Stride.Right:p.Stride.Left);
                        int floor=(int)(support.Y+(girl?10.5f:11.6f)*r.Scale);
                        Check(r.At((int)support.X,floor-3)==Hit.Foot&&r.At((int)support.X,floor+3)==Hit.None,
                            "supporting foot at ground level"+pose);
                        if(boots)
                        {
                            int covered=0;
                            for(int y=-6;y<=19;y++)
                                if(r.RegionAt((int)rear.X,(int)rear.Y-y)==Dye.Boot)covered++;
                            Check(covered>=15,"boot shaft stays on the swinging heel"+pose);
                        }
                        else if(!girl)
                        {
                            float top=-100;
                            for(int x=0;x<=32;x++)
                            for(int y=-8;y<=36;y++)
                            {
                                int u=(int)rear.X-direction*x,v=(int)rear.Y-y;
                                if(r.At(u,v)==Hit.Foot&&r.RegionAt(u,v)==Dye.None&&r.Image.GetPixel(u,v).A==255)
                                    top=Math.Max(top,(rear.Y-v-.5f)/r.Scale);
                            }
                            Check(top>0&&top<=12,"bare heel ends under the moving cuff at "+top+pose);
                        }
                    }
                }
            }
        }

        private static void CheckRaincoat()
        {
            var actor=new Model(true,Outfit.Rain);
            using(var r=new Raster(236,288,1,273,2){Picking=true})
            foreach(float stand in new[]{0f,.5f,1f,0f})
            {
                var pose=new Pose{Y=24*stand,Stride=new Stride{Stand=stand,
                    Left=new V(-17.4f,10.5f,5),Right=new V(17.4f,10.5f,5)}};
                actor.Render(r,pose);
                int runs=0,rows=0;
                bool blue=false;
                // The placket now lengthens with the standing cut. Exclude
                // the blue collar using the actual picking buffer.
                for(int y=19;y<=67;y++)
                {
                    // Check across the face of the button, including the
                    // blue rim to either side of its dark thread holes.
                    bool here=false;
                    for(int x=-3;x<=2;x++)
                    {
                        Color c=r.Image.GetPixel(r.Width/2+x,(int)(r.Floor-pose.Y)-y);
                        if(c.B>c.R+32&&r.RegionAt(r.Width/2+x,(int)(r.Floor-pose.Y)-y)==Dye.Button)here=true;
                    }
                    if(here)rows++;
                    if(here&&!blue)runs++;
                    blue=here;
                }
                Check(runs==3&&rows>=14,"all raincoat buttons follow the moving skirt "+stand);
                if(stand==1)
                    foreach(int side in new[]{-1,1})
                    {
                        Color cuff=r.Image.GetPixel(r.Width/2+side*17,(int)r.Floor-24);
                        Check(cuff.B>cuff.R+30,"blue boot upper covers the ankle "+side);
                    }
            }
        }

        private static void CheckLaceDress()
        {
            var girl=new Model(true,Outfit.LaceDress);
            using(var r=new Raster(236,288,1,273,2))
            foreach(float stand in new[]{0f,1f,0f})
            {
                var pose=new Pose{Y=24*stand,Stride=new Stride{Stand=stand,
                    Left=new V(-17.4f,10.5f,5),Right=new V(17.4f,10.5f,5)}};
                girl.Render(r,pose);
                // Both embroidered trees should stay visible over the knees.
                foreach(int side in new[]{-1,1})
                {
                    int green=0;
                    for(int x=10;x<=21;x++)
                    for(int y=15;y<=36;y++)
                    {
                        Color color=r.Image.GetPixel(r.Width/2+side*x,(int)(r.Floor-pose.Y)-y);
                        if(color.G>color.R+25&&color.G>color.B+10)green++;
                    }
                    Check(green>10,"Christmas trees visible on either side of the dress, stand="+stand);
                }
            }
        }

        private static void CheckCoatVertices(Sculpt lulu,int style)
        {
            var coat=new Wardrobe(lulu,style);
            var originalPieces=new[]{lulu.Torso,lulu.Foot,lulu.Foot,lulu.Arms[0],lulu.Arms[1]};
            var dressedPieces=new[]{coat.Shirt,coat.Boots[0],coat.Boots[1],coat.CoatArms[0],coat.CoatArms[1]};
            for(int k=0;k<originalPieces.Length;k++)
            {
                Mesh original=originalPieces[k],piece=dressedPieces[k];
                Check(original.Print==null&&piece.Print!=null&&piece.Across==original.Across&&piece.Rows==original.Rows,
                    "use the original surface with a separate print");
                bool sameShape=true;
                for(int i=0;i<original.Vertices.Length;i++)
                {
                    V d=piece.Vertices[i].P-original.Vertices[i].P;
                    sameShape&=V.Dot(d,d)==0;
                }
                Check(sameShape,"coat, sleeves and boots retain Lulu's vertices");
            }
        }
        private static void CheckCoatFit()
        {
            var lulu=new Sculpt(false);
            CheckCoatVertices(lulu,Outfit.Christmas);
            CheckCoatVertices(lulu,Outfit.SantaCoat);
            // A single sample per pixel excludes blends with the new clothing
            // along the lower edge of the face.
            using(var r=new Raster(236,288,1,273,1))
            {
                var model=new Model(false);
                var classic=new int[r.Width*r.Height];
                var dressed=new int[classic.Length];
                var hits=new Hit[classic.Length];
                var poses=new List<Pose>();
                foreach(int turn in new[]{0,45,90,180,315})
                    poses.Add(new Pose{Turn=turn,Yaw=7,LookX=.3f,Smile=.78f});
                foreach(Act a in new[]{Act.Cuddle,Act.HighFive,Act.Clap})
                    poses.Add(Motion.Sample(a,1.3f,1.3f,.4f,.3f,.4f,.3f,0,0));
                foreach(Pose pose in poses)
                {
                    model.Render(r,pose);Snapshot(r,classic);
                    PointF face=model.FaceCenter,mouth=model.MouthCenter,fruit=model.Fruit;
                    for(int i=0;i<hits.Length;i++)hits[i]=r.At(i%r.Width,i/r.Width);
                    model.Skin=Outfit.Christmas;
                    model.Render(r,pose);Snapshot(r,dressed);
                    bool same=true;
                    for(int i=0;i<hits.Length;i++)
                    {
                        same&=hits[i]==r.At(i%r.Width,i/r.Width)&&(classic[i]>>24)==(dressed[i]>>24);
                        if(hits[i]==Hit.Cheek||hits[i]==Hit.Orange)same&=classic[i]==dressed[i];
                    }
                    Check(same,"unchanged silhouette, touch regions, face and orange at "+pose.Turn);
                    model.Skin=Outfit.SantaCoat;
                    model.Render(r,pose);Snapshot(r,dressed);
                    Check(model.FaceCenter==face&&model.MouthCenter==mouth&&model.Fruit==fruit,
                        "the scarf and hat preserve Lulu's face, mouth and fruit positions");
                    // Measure in head coordinates so tilting or resizing the
                    // skull doesn't bring the fur brim or scarf into the sample.
                    Frame head=Model.HeadFrame(Model.Root(pose),false,pose);
                    PointF center=r.Project(head.O);
                    V localY=head.Y*(1/V.Dot(head.Y,head.Y));
                    for(int k=0;k<hits.Length;k++)
                    {
                        if(hits[k]!=Hit.Cheek)continue;
                        int x=k%r.Width,y=k/r.Width;
                        float level=((x+.5f-center.X)*localY.X+(center.Y-y-.5f)*localY.Y)/r.Scale;
                        if(level>=-31&&level<=29)same&=classic[k]==dressed[k]&&r.At(x,y)==Hit.Cheek;
                    }
                    Check(same,"Lulu's original face in the Santa outfit at "+pose.Turn);
                    model.Skin=Outfit.Classic;
                    model.Render(r,pose);Snapshot(r,dressed);
                    for(int i=0;i<classic.Length;i++)same&=classic[i]==dressed[i];
                    Check(same,"no residual winter colours on the original outfit");
                }
            }
        }
    }
}
