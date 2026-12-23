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
#if !LULU_LINUX
        // Simulate a WinForms paint buffer reused by another control. A
        // rounded control must replace every pixel, including its corners.
        private sealed class PaintProbe : Control
        {
            public void Redraw(Control control,Bitmap canvas,Rectangle dirty)
            {
                using(var g=Graphics.FromImage(canvas))
                using(var e=new PaintEventArgs(g,dirty))
                {
                    g.SetClip(dirty);
                    InvokePaint(control,e);
                }
            }
        }

        private static void CheckPlannerPainting()
        {
            var engine=new ReminderEngine(null,42);
            using(var faces=new Portraits(new Model(false),new Model(true)))
            using(var form=new PlannerForm(engine,faces,false,Point.Empty,delegate{}))
            using(var probe=new PaintProbe())
            {
                string[] controls={"schedulePreview","breakPreview","lunchPreview","finishPreview",
                    "breaks","meals","closing","save","new","delete","undo"};
                foreach(string name in controls)
                {
                    var c=form.Controls[name];
                    var button=c as PlannerButton;
                    var toggle=c as PlannerSwitch;
                    int width=toggle!=null?44:button.Play?68:button.Primary?112:name=="undo"?89:84;
                    int height=button!=null&&button.Primary?34:28;
                    foreach(float d in new[]{1.5f,1f,1.25f,1.75f,2f})
                    {
                        c.Size=new Size((int)Math.Round(width*d),(int)Math.Round(height*d));
                        using(var image=new Bitmap(c.Width,c.Height))
                        {
                            for(int step=0;step<3;step++)
                            {
                                if(toggle!=null)toggle.Checked=step!=1;
                                else c.Enabled=step!=1;
                                using(var g=Graphics.FromImage(image))g.Clear(step==1?Color.Black:Color.OrangeRed);
                                probe.Redraw(c,image,c.ClientRectangle);
                                int paper=c.BackColor.ToArgb(),x=c.Width-1,y=c.Height-1;
                                Check(image.GetPixel(0,0).ToArgb()==paper&&image.GetPixel(x,0).ToArgb()==paper&&
                                    image.GetPixel(0,y).ToArgb()==paper&&image.GetPixel(x,y).ToArgb()==paper,
                                    name+" clean corners, DPI "+d+" step "+step);
                                int fillX=toggle==null?c.Width/2:(toggle.Checked?c.Width/4:3*c.Width/4);
                                int fillY=toggle==null?c.Height/6:c.Height/2;
                                Check(image.GetPixel(fillX,fillY).ToArgb()!=paper,name+" still paints the control");
                                image.SetPixel(x,y,Color.Fuchsia);
                                probe.Redraw(c,image,new Rectangle(x-2,y-2,3,3));
                                Check(image.GetPixel(x,y).ToArgb()==paper,name+" clears a dirty corner");
                            }
                        }
                    }
                }
            }
        }
#endif
        private static void CheckReminders()
        {
            DateTime monday=new DateTime(2026,12,14);
            DateTime start=monday.AddHours(10);
            var r=new ReminderEngine(null,47);
            Check(r.Book.BreakOn&&r.Book.LunchOn&&r.Book.FinishOn&&!r.Book.WeekdaysOnly&&r.Book.WorkMinutes==60
                &&r.Book.LunchAt==690&&r.Book.FinishAt==1080,"reminder defaults");
            Check(PanelArt.Pick(221,25)==Choice.Reminders,"planner button");
            var first=new Appointment{Start=start,Title="季度计划 & 进度 <同步>"};
            r.Book.Items.Add(first);
            r.Book.Items.Add(new Appointment{Start=start,Title="茶会",Pattern=Repeat.Daily});
            Check(r.Poll(start.AddMinutes(-3).AddMilliseconds(-1),0,0,true)==null,"not before T-3");
            var n=r.Poll(start.AddMinutes(-3),1,0,true);
            Check(n!=null&&n.Kind==ReminderKind.Schedule&&n.Title==first.Title&&n.Label.Contains("10:00")&&n.Line.Contains("3 分钟"),"greet at T-3");
            Check(r.Poll(start.AddMinutes(-3),2,0,false)==null&&r.Book.Items[1].Notified==DateTime.MinValue,"hold overlapping alarm");
            n=r.Poll(start.AddMinutes(-3).AddSeconds(11),12,0,true);
            Check(n!=null&&n.Title=="茶会","second event at same minute");
            Check(r.Poll(start.AddMinutes(-1),121,0,true)==null,"no duplicate on same occurrence");
            Check(first.Next(start)==null&&r.Book.Items[1].Next(start)==start.AddDays(1),"one-time expiry and daily recurrence");
            n=r.Poll(start.AddDays(1).AddSeconds(-22),86400,0,true);
            Check(n!=null&&n.Line.Contains("马上")&&n.Title=="茶会","waking shortly before start");
            Check(r.Poll(start.AddDays(1),86422,0,true)==null,"no stale alarm");

            var a=new Appointment{Start=start,Pattern=Repeat.Weekly,Title="周一"};
            Check(a.Next(start.AddDays(3))==start.AddDays(7)&&a.Next(start.AddDays(-7))==start,"weekly from start");
            Check(a.Next(start.AddYears(1))==new DateTime(2027,12,20,10,0,0),"weekly after a year");
            a.Pattern=Repeat.Weekdays;
            Check(a.Next(start.AddDays(4).AddMinutes(10))==start.AddDays(7),"Friday to Monday");
            a.Start=start.AddDays(6);
            Check(a.Next(start.AddDays(-2))==start.AddDays(7),"weekday start falls on weekend");
            r=new ReminderEngine(null,2);
            r.Book.Items.Add(new Appointment{Start=monday.AddMinutes(1),Title="跨夜",Pattern=Repeat.Weekdays});
            n=r.Poll(monday.AddMinutes(-2),0,700,true);
            Check(n!=null&&n.Label.Contains("明天 00:01")&&n.Title=="跨夜","midnight and weekend boundary");

            DateTime noon=monday.AddMinutes(690);
            r=new ReminderEngine(null,7);
            Check(r.Poll(noon.AddSeconds(-1),0,0,true)==null,"before 11:30");
            n=r.Poll(noon,1,0,true);
            Check(n!=null&&n.Kind==ReminderKind.Lunch&&n.Label.Contains("11:30"),"lunch 11:30");
            Check(r.Poll(noon.AddSeconds(59),60,0,true)==null,"lunch dedup");
            n=r.Poll(monday.AddHours(18),24000,0,true);
            Check(n!=null&&n.Kind==ReminderKind.Finish&&n.Label.Contains("18:00"),"leave 18:00");
            r.Book.WeekdaysOnly=true;
            Check(r.Poll(noon.AddDays(5),49000,0,true)==null,"skip weekend lunch");
            Check(r.Poll(monday.AddDays(6).AddHours(18),76000,0,true)==null,"skip weekend finish");
            r.Book.WeekdaysOnly=false;r.Book.LunchAt=r.Book.FinishAt=12*60+37;
            DateTime changed=monday.AddDays(6).AddMinutes(757);
            Check(r.Poll(changed,80000,0,false)==null,"hold while dragging");
            Check(r.Poll(changed,80001,0,true).Kind==ReminderKind.Lunch,"custom daily lunch");
            Check(r.Poll(changed,80012,0,true).Kind==ReminderKind.Finish,"custom overlapping finish");
            r.Book.LunchOn=r.Book.FinishOn=false;
            Check(r.Poll(changed.AddDays(1),165012,0,true)==null,"daily reminder switches");
            var queued=new ReminderEngine(null,15);
            queued.Poll(noon,0,0,false);
            Check(queued.Poll(noon.AddSeconds(77),77,0,true).Kind==ReminderKind.Lunch,"hold past the minute while blocked");
            Check(queued.Poll(noon.AddSeconds(80),80,0,true)==null,"held clock alert delivered once");
            queued.Poll(noon.AddDays(1),86400,0,false);
            var rescheduled=queued.Book.Copy();rescheduled.LunchAt+=10;queued.Commit(rescheduled);
            Check(queued.Poll(noon.AddDays(1).AddSeconds(75),86475,0,true)==null,"edited clock clears pending");
            queued.Poll(noon.AddMinutes(10).AddDays(1),87000,0,false);
            var disabled=queued.Book.Copy();disabled.LunchOn=false;queued.Commit(disabled);
            Check(queued.Poll(noon.AddMinutes(11).AddDays(1),87060,0,true)==null,"disabled clock clears pending");
            queued.Poll(monday.AddHours(18),98000,0,false);
            Check(queued.Poll(monday.AddHours(18).AddMinutes(5),98300,0,true)==null,"no stale pending reminder");
            var extras=r.Book.Copy();
            extras.Items.Add(a);
            Check(r.Book.Items.Count==0,"book copy is separate");
            var last=Act.Watch;
            for(int i=0;i<32;i++)
            {
                var example=r.Example((ReminderKind)(i%4),start);
                Check(example.Sample&&example.Trick!=last&&!String.IsNullOrEmpty(example.Line),"fun preview without consecutive repeats");
                last=example.Trick;
            }
            Check(r.Book.Items.Count==0,"preview has no calendar side effects");

            r=new ReminderEngine(null,3);
            r.Book.LunchOn=r.Book.FinishOn=false;
            for(int sec=0;sec<=7200;sec+=10)
            {
                n=r.Poll(start.AddSeconds(sec),sec,sec%30,true);
                if(sec==3600||sec==7200)
                    Check(n!=null&&n.Kind==ReminderKind.Break&&n.Title.Contains(sec/3600+" 小时"),"actual continuous duration");
                else if(n!=null)throw new Exception("Unexpected break at "+sec);
            }
            Check(r.WorkMinutes==120,"work session spans two alarms");
            Check(ReminderEngine.Duration(75)=="1 小时 15 分钟"&&ReminderEngine.Duration(9)=="9 分钟","work text formats");
            r.Poll(start.AddSeconds(7499),7499,299,true);
            Check(r.WorkMinutes==124,"short inactivity kept");
            r.Poll(start.AddSeconds(7500),7500,300,true);
            Check(r.WorkMinutes==0,"real rest resets timer");
            r.Poll(start.AddSeconds(7501),7501,0,true);
            r.Poll(start.AddSeconds(7803),7803,0,true);
            Check(r.WorkMinutes==0,"sleep and resume resets timer");
            r.Book.WorkMinutes=1;
            Check(r.Poll(start.AddSeconds(7863),7863,60,true)==null,"no break while already idle");
            n=r.Poll(start.AddSeconds(7873),7873,0,true);
            Check(n!=null&&n.Title.Contains("1 分钟"),"custom interval on return");
            var off=r.Book.Copy();off.BreakOn=false;
            Check(r.Commit(off)&&r.WorkMinutes==0&&r.Poll(start.AddSeconds(7993),7993,0,true)==null,"disable breaks resets session");
            var session=new WorkSession();
            session.Observe(start,0,40);session.Observe(start.AddMinutes(1),60,100);
            Check(session.Minutes==0,"do not count time before first activity");
            session.Observe(start.AddMinutes(2),120,0);
            session.Observe(start.AddMinutes(6),360,240);
            session.Observe(start.AddMinutes(7),420,0);
            Check(session.Minutes==0,"catch idle reset even if tick missed");
            session.Observe(start.AddMinutes(8),480,0);
            session.Observe(start.AddHours(2),485,0);
            Check(session.Minutes==0,"wake with wall clock gap");

            string path=Path.GetFullPath("build/test-reminders.xml");
            var stored=new ReminderBook{LunchAt=751,FinishAt=1100,WorkMinutes=77,WeekdaysOnly=true,LastLunch=noon};
            stored.Items.Add(first);
            stored.Save(path);stored.Save(path);
            r=new ReminderEngine(path,19);
            Check(r.Book.Items.Count==1&&r.Book.Items[0].Title==first.Title&&r.Book.WorkMinutes==77&&
                r.Book.FinishAt==1100&&r.Book.LunchAt==751&&r.Book.WeekdaysOnly&&r.Book.LastLunch==noon,"local settings round trip");
            Check(r.Poll(start.AddMinutes(-2),0,0,true)==null,"no repeat after restart");
            DateTime customLunch=monday.AddMinutes(751);
            Check(r.Poll(customLunch,8000,0,true).Kind==ReminderKind.Lunch,"custom time on disk");
            r=new ReminderEngine(path,18);
            Check(r.Poll(customLunch.AddSeconds(3),0,0,true)==null,"lunch dedup after restart");
            string bad="<reminders version='1' breakOn='0' work='0'/>";
            File.WriteAllText(path,bad);
            r=new ReminderEngine(path,23);
            Check(r.ReadOnly&&!r.Commit(stored)&&File.ReadAllText(path)==bad,"do not overwrite malformed files");
            File.WriteAllText(path,"<!DOCTYPE reminders><reminders/>");
            Check(new ReminderEngine(path,98).ReadOnly,"reject DTD in local file");
            stored.Save(path);
            CheckNoticeLayout();
        }

        private static void CheckNoticeLayout()
        {
            var engine=new ReminderEngine(null,3);
            var n=engine.Example(ReminderKind.Schedule,DateTime.Today);
            n.Title=new string('圆',40);
            n.Trick=Act.Hop;
            var boy=new Model(false);var girl=new Model(true);
            var areas=new[]{new Rectangle(-1920,0,1920,1032),new Rectangle(0,0,1366,728),
                new Rectangle(-1280,-120,1280,672),new Rectangle(0,0,1024,600),new Rectangle(0,0,800,560)};
            for(int i=0;i<areas.Length;i++)
            {
                Rectangle area=areas[i];
                bool female=i%2==0;
                float dpi=i==3?1:1.5f;
                float scale=Math.Min(area.Height/296f,Options.Heights[i==2?0:3]*dpi/200);
                var anchor=DesktopPet.LimitToArea(new Point(i%2==0?area.Left:area.Right,area.Top),area,scale);
                using(var scene=new NoticeScene(n,female?girl:boy,female,anchor,area,dpi,scale,false))
                using(var canvas=new Bitmap(scene.Width,scene.Height,PixelFormat.Format32bppPArgb))
                {
                    Check(scene.Location(0)==scene.Location(NoticeScene.Duration),"return to pet anchor");
                    Check(area.Contains(new Rectangle(scene.Location(1),canvas.Size)),"notice stays in work area "+i);
                    scene.Draw(canvas,.94f);
                    Check(scene.Scale>scale*(i==4?1.05f:1.15f),"zoom when notifying "+i);
                    scene.Draw(canvas,2.95f);
                    for(int x=0;x<canvas.Width;x+=8)
                        if(canvas.GetPixel(x,0).A!=0||canvas.GetPixel(x,canvas.Height-1).A!=0)throw new Exception("vertical clipping "+i);
                    for(int y=0;y<canvas.Height;y+=8)
                        if(canvas.GetPixel(0,y).A!=0||canvas.GetPixel(canvas.Width-1,y).A!=0)throw new Exception("horizontal clipping "+i);
#if LULU_LINUX
                    if(i==1)canvas.Save("build/test-wide.png");
#else
                    if(i==1)canvas.Save("build/test-wide.png",ImageFormat.Png);
#endif
                    scene.Draw(canvas,NoticeScene.Duration);
                    Check(Math.Abs(scene.Scale-scale)<.001f,"restore size");
                }
            }
        }

#if !LULU_LINUX
        private static void PlannerInteraction(DesktopPet app,Options o,Point face)
        {
            Point anchor=app.Position;
            app.ShowPanel(face);Pump(125);
            ClickPanel(220,25);
            Pump(200);
            PlannerForm window=null;
            foreach(Form f in Application.OpenForms)if(f is PlannerForm)window=(PlannerForm)f;
            Check(window!=null&&window.Visible&&!app.PanelVisible,"open planner via panel");
            // A separate running desktop pet (or another always-on-top tool)
            // can cover the native CheckBox. Bring just the fixture forward.
            window.TopMost=true;window.BringToFront();Pump(100);
            Check(Screen.FromControl(window).WorkingArea.Contains(window.Bounds),"planner fits desktop");
            Point header=window.PointToScreen(new Point(window.ClientSize.Width/2,window.ClientSize.Height/15));
            IntPtr headerPoint=new IntPtr((header.Y<<16)|(header.X&0xffff));
            Check(SendMessage(window.Handle,0x84,IntPtr.Zero,headerPoint)==new IntPtr(2),"planner header acts as titlebar");
            var c=window.Controls;
            var title=(TextBox)c["title"];var date=(DateTimePicker)c["date"];
            var time=(DateTimePicker)c["start"];var repeat=(ComboBox)c["repeat"];
            var list=(ListBox)c["list"];
            var save=(Button)c["save"];var minutes=(NumericUpDown)c["interval"];
            var lunch=(DateTimePicker)c["lunch"];var finish=(DateTimePicker)c["finish"];
            Check(minutes.Value==60&&repeat.SelectedIndex==0&&repeat.Text=="仅一次","editable defaults");
            save.PerformClick();
            var engine=app.Reminders;
            Check(engine.Book.Items.Count==0,"reject blank appointment");
            title.Text="提前三分钟提醒";
            date.Value=DateTime.Today.AddDays(-1);save.PerformClick();
            Check(engine.Book.Items.Count==0,"reject past one-time event");
            date.Value=DateTime.Today.AddDays(1);time.Value=DateTime.Today.AddHours(14.5);
            save.PerformClick();
            Check(engine.Book.Items.Count==1&&engine.Book.Items[0].Start==DateTime.Today.AddDays(1).AddHours(14.5)&&
                list.Visible&&list.Items.Count==1,"add an appointment");
            IntPtr firstRow=new IntPtr((list.ItemHeight/2<<16)|80);
            SendMessage(list.Handle,0x201,new IntPtr(1),firstRow);
            SendMessage(list.Handle,0x202,IntPtr.Zero,firstRow);
            Check(title.Text=="提前三分钟提醒"&&c["delete"].Visible,"select appointment to edit");
            title.Text="新的时间 & 名字";repeat.SelectedIndex=3;save.PerformClick();
            Check(engine.Book.Items.Count==1&&engine.Book.Items[0].Pattern==Repeat.Weekly&&
                engine.Book.Items[0].Title=="新的时间 & 名字","edit a recurring appointment");
            list.SelectedIndex=0;((Button)c["delete"]).PerformClick();
            Check(engine.Book.Items.Count==0&&!list.Visible&&c["undo"].Visible,"delete and empty view");
            ((Button)c["undo"]).PerformClick();
            Check(engine.Book.Items.Count==1&&list.Visible&&!c["undo"].Visible,"undo delete");
            minutes.Value=42;
            var toggle=c["breaks"];
            IntPtr togglePoint=new IntPtr((toggle.Height/2<<16)|(toggle.Width/2));
            Point centre=toggle.PointToScreen(new Point(toggle.Width/2,toggle.Height/2));
            Check(Win.WindowFromPoint(centre)==toggle.Handle,"break switch exposed before click at "+centre);
            SendMessage(toggle.Handle,0x201,new IntPtr(1),togglePoint);
            SendMessage(toggle.Handle,0x202,IntPtr.Zero,togglePoint);
            Pump(90);
            Check(!minutes.Enabled&&!engine.Book.BreakOn&&engine.Book.WorkMinutes==42,"interval and break switch click "+minutes.Enabled+"/"+engine.Book.BreakOn+"/"+engine.Book.WorkMinutes);
            ((CheckBox)c["breaks"]).Checked=true;
            lunch.Value=DateTime.Today.AddHours(DateTime.Now.Hour).AddHours(2).AddMinutes(15);
            finish.Value=lunch.Value.AddHours(5);
            ((CheckBox)c["meals"]).Checked=true;((CheckBox)c["closing"]).Checked=true;
            ((CheckBox)c["weekdays"]).Checked=true;
            Check(engine.Book.LunchOn&&engine.Book.FinishOn&&engine.Book.WeekdaysOnly&&
                engine.Book.LunchAt==lunch.Value.Hour*60+15&&engine.Book.FinishAt==finish.Value.Hour*60+15,"daily UI commits");
            Pump(100);
            using(var bmp=new Bitmap(window.Width,window.Height))
            {
                window.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                bmp.Save("build/test-planner.png",ImageFormat.Png);
            }
            title.Focus();Pump(100);
            Check(title.Focused&&title.CanFocus,"typing field starts focused");
            var foreground=Win.GetForegroundWindow();
            foreach(string name in new[]{"schedulePreview","lunchPreview","breakPreview","finishPreview"})
            {
                ((Button)c[name]).PerformClick();
                Pump(185);
                Check(app.ReminderHandle!=IntPtr.Zero&&Win.IsWindowVisible(app.ReminderHandle)&&
                    !Win.IsWindowVisible(app.Handle),"show live "+name);
                Check(Win.GetForegroundWindow()==foreground&&title.Focused,"reminder does not steal typing focus");
                int style=Win.GetWindowLong(app.ReminderHandle,-20);
                Check((style&0x08000008)==0x08000008&&(style&0x20)==0,"reminder styles");
            }
            Check(engine.Book.Items.Count==1&&engine.Book.Items[0].Notified==DateTime.MinValue,"preview is separate");
            SendMessage(app.ReminderHandle,0x202,IntPtr.Zero,IntPtr.Zero);Pump(165);
            Check(app.ReminderHandle==IntPtr.Zero&&Win.IsWindowVisible(app.Handle)&&app.Position==anchor&&o.Height==Options.MinHeight,
                "click to dismiss and restore");
            window.Close();Pump(110);
            app.Choose(Choice.Pass);app.Choose(Choice.Hide);
            var next=engine.Book.Copy();
            var now=DateTime.Now;
            var eventStart=now.Date.AddHours(now.Hour).AddMinutes(now.Minute+2);
            next.Items.Add(new Appointment{Start=eventStart,Title="测试真实计时"});
            engine.Commit(next);
            Pump(870);
            Check(app.ReminderHandle!=IntPtr.Zero&&Win.IsWindowVisible(app.ReminderHandle)&&
                engine.Book.Items[1].Notified==eventStart,"real timer fires with idle and speech off while hidden");
            Check((Win.GetWindowLong(app.ReminderHandle,-20)&0x20)!=0,"reminder honors mouse pass through");
            Pump((int)(NoticeScene.Duration*1000)+300);
            Check(app.ReminderHandle==IntPtr.Zero&&!Win.IsWindowVisible(app.Handle)&&o.Pass&&app.Position==anchor,
                "auto close and restore hidden");
            app.Choose(Choice.Pass);app.Choose(Choice.Hide);
            Check(Win.IsWindowVisible(app.Handle)&&!o.Pass,"restore after hidden reminder");
        }
#endif
    }
}
