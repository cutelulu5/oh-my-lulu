using System;
using System.Drawing;
using System.Windows.Forms;

namespace Lulu
{
    // Only this part of the desktop controller depends on WinForms and Explorer.
    internal sealed partial class DesktopPet : ApplicationContext
    {
        private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        private NotifyIcon tray;
        private Icon boyIcon,girlIcon;
        private readonly IconRequest icons=new IconRequest();
        private int Interval {get{return timer.Interval;}set{timer.Interval=value;}}
        private void StartTimer()
        {
            timer.Interval=25;
            timer.Tick+=delegate{FrameStep();};
            timer.Start();
        }
        private void StopTimer() {timer.Stop();timer.Dispose();}
        // A non-activating background window can miss moves and releases
        // outside its bounds. Only sample during a press begun on this pet.
        partial void TrackRotation(Point cursor,double now)
        {
            Rotate(Win.RightButtonHeld()?0x200:0x205,cursor,now);
        }
        private void CreateTray()
        {
            boyIcon=MakeIcon(faces.Boy);
            girlIcon=MakeIcon(faces.Girl);
            tray=new NotifyIcon();
            tray.MouseClick+=delegate(object s,MouseEventArgs e)
            {
                if(e.Button==MouseButtons.Left&&hidden){ShowPet();return;}
                ShowPanel(Win.CursorPoint());
            };
        }
        private void UpdateTray()
        {
            tray.Icon=settings.Girl?girlIcon:boyIcon;
            tray.Text=(settings.Girl?"噜妹":"噜噜")+" · "+(hidden?"单击显示桌宠":settings.Pass?"鼠标穿透中，点击管理":"点击打开桌宠面板");
            if(!test&&!tray.Visible)tray.Visible=true;
        }
        private static Icon MakeIcon(Bitmap portrait)
        {
            using(var small=new Bitmap(48,48))
            {
                using(Graphics g=Graphics.FromImage(small))
                {
                    Paint.Smooth(g);
                    g.DrawImage(portrait,new Rectangle(0,1,48,46));
                }
                IntPtr h=small.GetHicon();
                try {using(Icon i=Icon.FromHandle(h))return (Icon)i.Clone();}
                finally {Win.DestroyIcon(h);}
            }
        }
        private void RefreshIcon(bool female)
        {
            Icon old=female?girlIcon:boyIcon;
            Icon current=MakeIcon(female?faces.Girl:faces.Boy);
            if(female)girlIcon=current;
            else boyIcon=current;
            if(female==settings.Girl)tray.Icon=current;
            if(planner!=null&&!planner.IsDisposed)
            {
                if(planner.Icon==old)planner.Icon=current;
                planner.Invalidate();
            }
            old.Dispose();
        }
        private void Warn(string text,bool balloon=false)
        {
            if(balloon)
                tray.ShowBalloonTip(3000,"噜噜桌宠",text,ToolTipIcon.Info);
            else MessageBox.Show(text,"噜噜桌宠",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        private bool PlannerActive
        {
            get{return planner!=null&&!planner.IsDisposed&&planner.Visible&&planner.WindowState!=FormWindowState.Minimized;}
        }
        private void ShowPlanner()
        {
            if(planner==null||planner.IsDisposed)
            {
                planner=new PlannerForm(reminders,faces,settings.Girl,Win.CursorPoint(),PreviewNotice);
                planner.Icon=settings.Girl?girlIcon:boyIcon;
                planner.Show();
            }
            if(planner.WindowState==FormWindowState.Minimized)planner.WindowState=FormWindowState.Normal;
            planner.BringToFront();
            planner.Activate();
        }
        private double requestedAt=-1;
        private bool LookingForIcon {get{return requestedAt>=0;}}
        partial void CancelLookup()
        {
            if(requestedAt<0)return;
            icons.Cancel();
            requestedAt=-1;
        }
        private void RequestSnack(double now)
        {
            if(icons.Start(workingArea,density,Environment.TickCount))requestedAt=now;
        }
        private bool PollSnack(bool free,double now,double idle)
        {
            if(requestedAt>=0)
            {
                IconSpot spot;
                if(!free||!settings.Snack||settings.Threshold==0||idle<settings.Threshold||now-requestedAt>3)
                    CancelLookup();
                else if(icons.Take(out spot))
                {
                    requestedAt=-1;
                    if(spot!=null)
                    {
                        if(spot.Area==workingArea&&ShellIcons.Exposed(spot.Desktop,spot.Center,spot.Size))
                        {
                            visits.UsedIcon();
                            StartVisit(new VisitWindow(Actor,spot,settings,now),now);
                            return true;
                        }
                        spot.Dispose();
                    }
                }
            }
            return false;
        }
        partial void CloseHost()
        {
            icons.Dispose();
            tray.Visible=false;tray.Dispose();
            boyIcon.Dispose();girlIcon.Dispose();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)DisposePet();
            base.Dispose(disposing);
        }
    }
}
