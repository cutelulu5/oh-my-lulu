using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckVisits()
        {
            var o=new Options();
            Check(o.Perch&&o.Snack&&o.Threshold==30,"automatic visits on by default");
            string path=Path.GetFullPath("build/test-visits.ini");
            o.Snack=false;
            Check(o.Save(path)&&Options.Read(path).Perch&&!Options.Read(path).Snack,"independent snack preference");
            o.Perch=false;o.Snack=true;
            Check(o.Save(path)&&!Options.Read(path).Perch&&Options.Read(path).Snack,"independent perch preference");
            File.WriteAllText(path,"idle=2\ngirl=1\n");
            o=Options.Read(path);
            Check(o.Perch&&o.Snack&&o.Girl&&o.Threshold==180,"older preferences keep their idle interval");
            Check(PanelArt.Pick(268,270)==Choice.Perch&&PanelArt.Pick(223,343)==Choice.TryPerch&&
                PanelArt.Pick(268,398)==Choice.Snack&&PanelArt.Pick(224,470)==Choice.TrySnack,"separate preview buttons");

            o.Walk=false;
            var timing=new VisitSchedule();
            IntPtr a=new IntPtr(43),b=new IntPtr(73);
            for(int i=0;i<20;i++)
                Check(timing.Poll(o,i,1,true,i<6?a:i<10?b:a)==Visit.None,"unstable foreground earns no visit");
            Check(timing.Poll(o,20,0,true,a)==Visit.Window,"work 10 s in the same window");
            timing.UsedMotion(Visit.Window,20);timing.Pause(31);
            for(int i=32;i<110;i++)Check(timing.Poll(o,i,2,true,b)==Visit.None,"respect work cooldown");
            Check(timing.Poll(o,110,1,true,b)==Visit.Window,"work visit eventually rearms");
            o.Perch=false;
            for(int i=111;i<=125;i++)Check(timing.Poll(o,i,1,true,a)==Visit.None,"perch switch off");
            o.Perch=true;
            for(int i=126;i<=150;i++)Check(timing.Poll(o,i,2,i<135||i>144,b)==Visit.None,"busy pet interrupts work clock");
            for(int i=151;i<181;i++)Check(timing.Poll(o,i,0,true,IntPtr.Zero)==Visit.None,"no active app");
            Check(timing.Poll(o,380,179,true,b)==Visit.None,"no early snack");
            Check(timing.Poll(o,381,180,false,b)==Visit.None,"modal action has priority");
            Check(timing.Poll(o,382,181,true,b)==Visit.Icon,"configured absence");
            Check(timing.Poll(o,398,197,true,b)==Visit.None,"do not poll Explorer continuously");
            Check(timing.Poll(o,402,201,true,b)==Visit.Icon,"retry when an icon becomes visible");
            timing.UsedIcon();
            Check(timing.Poll(o,800,599,true,b)==Visit.None,"one prank per absence");
            timing.Poll(o,801,4,true,b);
            Check(timing.Poll(o,981,184,true,b)==Visit.Icon,"prank rearms after return");
            o.IdleIndex=3;
            Check(timing.Poll(o,1100,303,true,b)==Visit.None,"idle off suppresses icon queries");
            o.IdleIndex=0;o.Snack=false;
            Check(timing.Poll(o,1200,403,true,b)==Visit.None,"snack off suppresses icon queries");

            var screen=new Rectangle(-1920,-120,1920,1080);
            var area=new Rectangle(-1920,-120,1920,1010);
            var normal=new Rectangle(-1590,151,1132,689);
            var edge=WorkEdge.Place(a,normal,area,screen,1.5f,180,false);
            Check(edge.Ready&&!edge.Climbing&&edge.Center.Y==normal.Top&&edge.Center.X<normal.Left+normal.Width/2,
                "perch on window frame, negative display origin");
            var maximized=WorkEdge.Place(a,area,area,screen,1.5f,180,true);
            Check(maximized.Ready&&maximized.Climbing&&maximized.Center.Y==area.Top&&maximized.Center.X<area.Right-180,
                "maximized app avoids caption buttons");
            Check(!WorkEdge.Place(a,screen,area,screen,1.5f,180,true).Ready,"borderless full screen ignored");
            Check(!WorkEdge.Place(a,new Rectangle(-200,85,200,75),area,screen,1,180,true).Ready,"small dialog ignored");
            foreach(bool girl in new[]{false,true})
            {
                var model=new Model(girl);
                o=new Options{Girl=girl};
                foreach(WorkEdge place in new[]{edge,maximized})
                using(var scene=new PerchScene(model,place,o,false))
                using(var img=new Bitmap(scene.Size.Width,scene.Size.Height,PixelFormat.Format32bppPArgb))
                {
                    var right=place.Center+new Size(450,510);
                    for(int i=0;i<20;i++)scene.Look(i*.08f,right);
                    Pose p=scene.Look(1.65f,right);
                    Check(p.Cup==1&&p.LookX>.5f&&p.LookY<0,"follow right and down without mirroring");
                    Check(p.Climb.Active==place.Climbing&&(p.Perch==1)!=place.Climbing,"only the ledge pose clips its body");
                    for(int i=0;i<17;i++)p=scene.Look(1.71f+i*.08f,place.Center-new Size(440,0));
                    Check(p.LookX<-.6f,"follow the pointer back");
                    Check(scene.Draw(img,3.2f,right)&&scene.Alpha==128,"quiet visitor uses normal opacity");
                    int y=place.Center.Y-scene.Location.Y;
                    int x=place.Center.X-scene.Location.X;
                    if(place.Climbing)
                    {
                        Check(p.Nod>2&&p.Climb.RightPaw.Y>p.Climb.LeftPaw.Y&&p.Climb.LeftFoot.Y>p.Climb.RightFoot.Y,
                            "lift chin and brace diagonally");
                        Check(img.GetPixel(x,y+(int)(76*place.Scale)).A>220&&img.GetPixel(x,y+(int)(165*place.Scale)).A>220,
                            "upright head and body below the title bar");
                        Check(img.GetPixel(x,y-(int)(4*place.Scale)).A==0,"no part hangs above the window");
                    }
                    else
                    {
                        Check(img.GetPixel(x,y-(int)(36*place.Scale)).A>220,"head above the sill");
                        Check(img.GetPixel(x,y+(int)(23*place.Scale)).A==0,"torso stays hidden behind the frame");
                        for(int side=-1;side<=1;side+=2)
                            Check(img.GetPixel(x+(int)(side*32*place.Scale),y+(int)(2*place.Scale)).A>200,
                                "both paws visible over the lip");
                    }
                    var moved=place;moved.Center.Offset(80,0);
                    Point old=scene.Location;
                    Check(scene.Track(moved,3.3f)&&scene.Location.X==old.X+80,"track window moves without changing the pet anchor");
                    moved.Window=b;
                    Check(!scene.Track(moved,3.4f)&&!scene.Track(new WorkEdge(),3.4f),"leave after window switch or close");
                    scene.Leave(3.5f);
                    Check(scene.Draw(img,3.6f,right)&&!scene.Draw(img,3.9f,right),"slide away after work");
                }
                using(var visitor=new PerchScene(model,edge,o,false))
                {
                    var close=WorkEdge.Place(a,new Rectangle(-1650,21,974,601),area,screen,1.5f,180,true);
                    Check(close.Scale<edge.Scale&&visitor.Track(close,2)&&visitor.Track(edge,2.1f),"resize with changing space");
                    Check(visitor.Track(maximized,3)&&visitor.Edge.Climbing&&visitor.Track(edge,5)&&!visitor.Edge.Climbing,
                        "stay with the same window through maximize and restore");
                    var smaller=WorkEdge.Place(a,normal,area,screen,1,180,true);
                    int width=visitor.Size.Width;
                    Check(visitor.Track(smaller,6)&&visitor.Size.Width<width,"move onto a lower DPI display");
                    using(var img=new Bitmap(visitor.Size.Width,visitor.Size.Height))
                        Check(visitor.Draw(img,7,smaller.Center)&&visitor.Alpha>0,"render after changing displays");
                }
                CheckClimb(model,o,area,maximized);
                CheckSnack(model,o,area);
            }
        }
        private static void CheckClimb(Model actor,Options options,Rectangle area,WorkEdge window)
        {
            var start=Climb.At(.45f);
            var lift=Climb.At(.77f);
            Check(lift.Drop<start.Drop-10&&Math.Abs((start.LeftPaw.Y-start.Drop)-(lift.LeftPaw.Y-lift.Drop))<.01f,
                "the planted paw stays on the same pixel while the body rises");
            var switched=Climb.At(Climb.Period+2);
            Check(switched.LeftPaw.Y>switched.RightPaw.Y&&switched.RightFoot.Y>switched.LeftFoot.Y,
                "next stroke changes leading paw");
            var last=Climb.At(Climb.Period-.001f);
            var next=Climb.At(Climb.Period+.001f);
            Check(Math.Abs(last.Drop-next.Drop)<.05f&&Math.Abs(last.RightPaw.Y-next.RightPaw.Y)<.05f&&
                Math.Abs(last.LeftFoot.Y-next.LeftFoot.Y)<.05f,"no jump when changing sides");

            foreach(float dpi in new[]{1f,1.5f,2f})
            {
                window.Dpi=dpi;window.Scale=.58f*dpi;
                using(var visitor=new PerchScene(actor,window,options,false))
                using(var canvas=new Bitmap(visitor.Size.Width,visitor.Size.Height,PixelFormat.Format32bppPArgb))
                {
                    foreach(float t in new[]{.25f,.44f,.78f,1.1f,1.42f,2,6.8f,7.55f,7.84f,8.3f,8.61f,9.6f})
                    {
                        var point=window.Center+new Size(t<7?580:-580,480);
                        Check(visitor.Draw(canvas,t,point),"draw climbing pose");
                        Climb c=Climb.At(t);
                        float s=window.Scale;
                        int x=window.Center.X-visitor.Location.X;
                        float y=window.Center.Y-visitor.Location.Y+(Climb.Height+c.Drop)*s;
                        Check(actor.Fruit.Y<actor.FaceCenter.Y&&actor.FaceCenter.Y<actor.MouthCenter.Y,
                            "hat, eyes and smile remain upright");
                        foreach(var grip in new[]{c.LeftPaw,c.RightPaw,c.LeftFoot,c.RightFoot})
                        {
                            int px=(int)Math.Round(x+grip.X*s),py=(int)Math.Round(y-grip.Y*s);
                            Check(canvas.GetPixel(px,py).A>210,"all four points touch the window");
                        }
                    }
                }
            }
            var example=WorkEdge.Demo(area,1.5f,options.Height,new Point(area.Right-80,area.Bottom-30));
            using(var visitor=new PerchScene(actor,example,options,true))
            using(var canvas=new Bitmap(visitor.Size.Width,visitor.Size.Height))
            {
                Check(visitor.Draw(canvas,.6f,example.Center)&&visitor.Edge.Climbing,"first preview the climb");
                Check(visitor.Draw(canvas,4.7f,example.Center)&&!visitor.Edge.Climbing,"then preview the original sill");
                Check(visitor.Draw(canvas,7.45f,example.Center)&&!visitor.Draw(canvas,7.9f,example.Center),"two-pose preview ends");
            }
        }

        private static void CheckSnack(Model model,Options prefs,Rectangle area)
        {
            foreach(float dpi in new[]{1f,1.5f,2f})
            foreach(int side in new[]{-1,1})
            {
                int x=side<0?area.Left+64:area.Right-64;
                var center=new Point(x,area.Top+area.Height/2);
                prefs.Height=side<0?Options.MinHeight:Options.MaxHeight;
                int size=(int)(48*dpi);
                using(var scene=new SnackScene(model,new IconSpot(center,size,new IntPtr(7),new Bitmap(size,size),area,dpi),prefs))
                using(var img=new Bitmap(scene.Size.Width,scene.Size.Height,PixelFormat.Format32bppPArgb))
                {
                    var start=center-new Size(scene.Location);
                    Check(area.Contains(new Rectangle(scene.Location,scene.Size)),"snack stays on pet display");
                    Check(scene.Draw(img,.67f,false)&&scene.Glyph==start&&scene.Alpha==255,"start on original icon");
                    Check(scene.Draw(img,1.39f,false)&&scene.Glyph.Y<start.Y&&scene.Glyph.X!=start.X,"lift icon along an arc");
                    scene.Draw(img,SnackScene.Swallowed,false);
                    Check(Math.Abs(scene.Glyph.X-scene.Mouth.X)<.01&&Math.Abs(scene.Glyph.Y-scene.Mouth.Y)<.01,
                        "icon enters the mouth in 3D, both models and directions");
                    scene.Draw(img,2.14f,false);
                    Check(scene.Current.Chew>.7f&&scene.Current.Cup>.9f,"paws on cheeks while chewing");
                    Check(scene.Draw(img,3600,false)&&scene.Holding&&!scene.Returning,"do not return on an arbitrary timer");
                    Check(img.GetPixel(start.X,start.Y).A==255,"real source remains covered by illusion");
                    scene.Draw(img,3600.1f,true);
                    Check(scene.Returning&&!scene.Holding,"first input begins return");
                    scene.Draw(img,3600.78f,false);
                    Check(scene.Current.Smirk>.9f&&scene.Current.Blush>.8f,"mischievous grin before return");
                    scene.Draw(img,3601.09f,true);
                    Check(scene.Current.Wink>.98f,"second input does not restart wink");
                    scene.Draw(img,3602.15f,false);
                    Check(scene.Glyph.X!=start.X&&scene.Glyph.Y<start.Y,"spit in progress");
                    scene.Draw(img,3603.1f,false);
                    Check(scene.Glyph==start&&img.GetPixel(start.X,start.Y).A==0,"remove cover at the exact original position");
                    Check(!scene.Draw(img,3603.8f,true),"finish once after real input");
                }
                foreach(int y in new[]{area.Top+size/2,area.Bottom-size/2})
                using(var scene=new SnackScene(model,new IconSpot(new Point(x,y),size,IntPtr.Zero,null,area,dpi),prefs))
                using(var img=new Bitmap(scene.Size.Width,scene.Size.Height))
                {
                    Check(area.Contains(new Rectangle(scene.Location,scene.Size))&&scene.Sample,"corner preview within bounds");
                    scene.Draw(img,1.5f,true);
                    Check(scene.Glyph.X>=0&&scene.Glyph.X<img.Width&&scene.Glyph.Y>=0&&scene.Glyph.Y<img.Height,
                        "edge icon stays on screen in flight");
                    scene.Draw(img,SnackScene.PreviewReturn+.92f,false);
                    Check(scene.Current.Wink>.95f&&!scene.Draw(img,7.5f,false),"preview completes without user input");
                }
            }
            using(var scene=new SnackScene(model,new IconSpot(new Point(-960,360),48,new IntPtr(7),null,area,1),prefs))
            using(var img=new Bitmap(scene.Size.Width,scene.Size.Height))
            {
                scene.Draw(img,.11f,true);
                scene.Draw(img,2.05f,false);
                Check(scene.Current.Smirk==0&&scene.Current.Cup>.9f,"early return still finishes the bite");
                scene.Draw(img,SnackScene.EarliestReturn+.94f,false);
                Check(scene.Current.Wink>.9f,"early return gets a wink");
            }
        }

#if !LULU_LINUX
        private static void LiveVisits(DesktopPet app,Options o,Point face)
        {
            Point anchor=app.Position;
            app.ShowPanel(face);Pump(110);
            ClickPanel(277,270);
            Check(app.PanelVisible&&!o.Perch&&o.Snack,"perch toggle keeps panel open");
            ClickPanel(283,396);
            Check(app.PanelVisible&&!o.Perch&&!o.Snack,"snack toggle independent");
            ClickPanel(230,343);Pump(660);
            Check(!app.PanelVisible&&app.ActiveVisit==Visit.Window&&Win.IsWindowVisible(app.VisitHandle)&&
                !Win.IsWindowVisible(app.Handle)&&!Win.IsWindowVisible(app.EffectsHandle),"single perch preview while disabled");
            app.ShowPanel(face);Pump(90);
            Check(app.ActiveVisit==Visit.None&&app.PanelVisible&&Win.IsWindowVisible(app.Handle)&&
                app.Position==anchor,"menu interrupts visit without moving home");
            ClickPanel(235,470);Pump(260);
            Check(!app.PanelVisible&&app.ActiveVisit==Visit.Icon&&Win.IsWindowVisible(app.VisitHandle)&&
                !Win.IsWindowVisible(app.Handle),"snack preview works with idle and prank disabled");
            Check((Win.GetWindowLong(app.VisitHandle,-20)&0x08000020)==0x08000020,"prank is click through and cannot activate");
            var next=app.Reminders.Book.Copy();
            DateTime due=DateTime.Now.AddMinutes(2);
            next.Items.Add(new Appointment{Start=due,Title="互动中也要准时提醒"});
            Check(app.Reminders.Commit(next),"queue a local test reminder");
            Pump(660);
            Check(app.VisitHandle==IntPtr.Zero&&app.ReminderHandle!=IntPtr.Zero&&Win.IsWindowVisible(app.ReminderHandle),
                "scheduled reminders interrupt the prank");
            SendMessage(app.ReminderHandle,0x202,IntPtr.Zero,IntPtr.Zero);Pump(170);
            Check(app.Position==anchor&&Win.IsWindowVisible(app.Handle),"restore from interrupted visit");
            app.Choose(Choice.TrySnack);Pump(7660);
            Check(app.ActiveVisit==Visit.None&&Win.IsWindowVisible(app.Handle)&&app.Position==anchor,
                "complete preview restores original model and position");
            app.Choose(Choice.TryPerch);Pump(180);
            app.Choose(Choice.Hide);Pump(130);
            Check(app.ActiveVisit==Visit.None&&!Win.IsWindowVisible(app.Handle),"hide also dismisses a visitor");
            app.Choose(Choice.Hide);
            LiveIconLayer();
        }

        // Stand in for Explorer with an isolated test surface. No clicks
        // on real desktop items, no shell writes and no user images.
        private static void LiveIconLayer()
        {
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            Point center=new Point(area.Left+area.Width/2,area.Top+area.Height/2);
            using(var fake=new Form{FormBorderStyle=FormBorderStyle.None,TopMost=true,ShowInTaskbar=false,
                StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(center.X-96,center.Y-94,192,188)})
            {
                fake.Show();Pump(100);
                IntPtr foreground=Win.GetForegroundWindow();
                Check(ShellIcons.Exposed(fake.Handle,center,48),"isolated test icon initially exposed");
                var icon=new IconSpot(center,48,fake.Handle,new Bitmap(48,48),area,1);
                using(var visit=new VisitWindow(new Model(true),icon,new Options{Girl=true},0))
                {
                    Check(visit.Frame(1.42,35,center),"begin an automatic snack");
                    Pump(70);
                    Check(Win.WindowFromPoint(center)==fake.Handle&&visit.Frame(3.3,37,center),"real icon reachable under the effect");
                    Check(visit.Frame(240,276,center)&&visit.Interval>=100,"slow down while waiting");
                    Check(visit.Frame(241,0,center)&&visit.Interval<50&&visit.Frame(242,.2,center),"respond to first input");
                    Pump(60);
                    Check(Win.GetForegroundWindow()==foreground&&Win.WindowFromPoint(center)==fake.Handle,
                        "grin does not take focus or intercept mouse");
                    Check(!visit.Frame(245,4,center),"finish returned icon");
                }
                fake.Hide();
                Check(!ShellIcons.Exposed(fake.Handle,center,48),"covered desktop rejected");
            }
        }
#endif
    }
}
