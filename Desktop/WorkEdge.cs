using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    // Read just the outer frame of the active application. Never query the
    // document title, text, window pixels, or the content of its controls.
    internal struct WorkEdge
    {
        public IntPtr Window;
        public Rectangle Bounds,Area;
        public Point Center;
        public float Dpi,Scale;
        public bool Climbing,Right,Desktop;
        public bool Ready {get{return Scale>0;}}
        public bool Example {get{return Window==IntPtr.Zero;}}

#if !LULU_LINUX
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect {public int X,Y,Right,Bottom;}
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out Rect value,int size);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd,StringBuilder name,int length);
        private static readonly int processId=Process.GetCurrentProcess().Id;

#endif
        internal static WorkEdge Place(IntPtr window,Rectangle bounds,Rectangle area,Rectangle screen,
            float dpi,int height,bool right)
        {
            var empty=new WorkEdge();
            Rectangle visible=Rectangle.Intersect(bounds,area);
            if(visible.Width<275*dpi||visible.Height<130*dpi||bounds.Top>=area.Bottom-85*dpi)return empty;
            // Leave borderless full-screen applications and presentations alone.
            if(bounds.Left<=screen.Left&&bounds.Top<=screen.Top&&bounds.Right>=screen.Right&&bounds.Bottom>=screen.Bottom)return empty;
            int top=Math.Max(bounds.Top,area.Top);
            float space=top-area.Top-5*dpi;
            bool climbing=space<80*dpi;
            float cap=climbing?Math.Min(.58f*dpi,visible.Height/249f):Math.Min(.91f*dpi,space/139f);
            float scale=Math.Min(height*dpi/200,cap);
            int x=visible.Left+(int)(visible.Width*(right?.68f:.32f));
            int margin=(int)Math.Ceiling((climbing?81:75)*scale);
            int maxX=visible.Right-margin-(int)(climbing?Math.Min(120*dpi,visible.Width*.32f):16*dpi);
            x=Math.Max(visible.Left+margin,Math.Min(x,maxX));
            if(x+margin>visible.Right||scale<.48f)return empty;
            return new WorkEdge{Window=window,Bounds=bounds,Area=area,Center=new Point(x,top),
                Dpi=dpi,Scale=scale,Right=right,Climbing=climbing};
        }

        public static WorkEdge Foreground(Point pointer,int height,bool? right)
        {
#if LULU_LINUX
            return X11.Foreground(pointer,height,right);
#else
            var empty=new WorkEdge();
            IntPtr hwnd=Win.GetForegroundWindow();
            if(hwnd==IntPtr.Zero||IsIconic(hwnd)||!Win.IsWindowVisible(hwnd))return empty;
            int pid;
            GetWindowThreadProcessId(hwnd,out pid);
            if(pid==processId)return empty;
            var name=new StringBuilder(100);
            GetClassName(hwnd,name,name.Capacity);
            switch(name.ToString())
            {
                case "Progman":case "WorkerW":return new WorkEdge{Window=hwnd,Desktop=true};
                case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":
                case "#32768":case "#32770":case "Windows.UI.Core.CoreWindow":
                case "XamlExplorerHostIslandWindow":case "MultitaskingViewFrame":return empty;
            }
            if((Win.GetWindowLong(hwnd,-20)&0x80)!=0)return empty;
            Rect r;
            if(DwmGetWindowAttribute(hwnd,9,out r,16)!=0&&!GetWindowRect(hwnd,out r))return empty;
            Rectangle rect=Rectangle.FromLTRB(r.X,r.Y,r.Right,r.Bottom);
            var display=Screen.FromRectangle(rect);
            var work=display.WorkingArea;
            var centre=new Point(work.Left+work.Width/2,work.Top+work.Height/2);
            bool useRight=right??pointer.X<rect.Left+rect.Width/2;
            return Place(hwnd,rect,work,display.Bounds,Win.Density(centre),height,useRight);
#endif
        }
        public static WorkEdge Demo(Rectangle area,float dpi,int height,Point origin)
        {
            float scale=Math.Min(.88f,height/200f)*dpi;
            int half=(int)(136*dpi);
            return new WorkEdge{Area=area,Dpi=dpi,Scale=scale,
                Center=new Point(Math.Max(area.Left+half,Math.Min(origin.X,area.Right-half)),
                    Math.Max(area.Top+(int)(147*scale),Math.Min(origin.Y-(int)(42*dpi),area.Bottom-(int)(66*dpi))))};
        }
    }

    internal enum Visit { None, Window, Icon, Walk }

    // A stable work window earns a visit. An absence earns at most one
    // successful prank and cannot immediately retrigger after a short return.
    internal sealed class VisitSchedule
    {
        private IntPtr window;
        private double firstSeen,lastPoll=-1,nextVisit,nextIcon;
        private bool spent;
        private readonly Random random;
        private Visit last;
        private int run;
        public VisitSchedule():this(Environment.TickCount){}
        internal VisitSchedule(int seed){random=new Random(seed);}
        public void Pause(double now)
        {
            window=IntPtr.Zero;
            nextVisit=Math.Max(nextVisit,now+32);
            nextIcon=Math.Max(nextIcon,now+12);
        }
        public void UsedMotion(Visit kind,double now)
        {
            run=last==kind?run+1:1;
            last=kind;
            nextVisit=now+90;
        }
        public void UsedIcon() { spent=true; }
        public Visit Poll(Options prefs,double now,double idle,bool free,IntPtr foreground,bool desktop=false)
        {
            if(now<lastPoll||now-lastPoll>2.5)window=IntPtr.Zero;
            lastPoll=now;
            if(idle<prefs.Threshold)spent=false;
            bool perch=!desktop&&prefs.Perch&&idle<5;
            bool walk=prefs.Walk&&idle<20;
            bool active=free&&(perch||walk)&&foreground!=IntPtr.Zero;
            if(!active)window=IntPtr.Zero;
            if(!free)return Visit.None;
            if(prefs.Snack&&prefs.Threshold>0&&idle>=prefs.Threshold&&!spent&&now>=nextIcon)
            {
                nextIcon=now+20;
                return Visit.Icon;
            }
            if(!active)return Visit.None;
            if(foreground!=window)
            {
                window=foreground;firstSeen=now;
            }
            if(now-firstSeen<10||now<nextVisit)return Visit.None;
            window=IntPtr.Zero;
            if(!walk)return Visit.Window;
            if(!perch)return Visit.Walk;
            // When both activities are possible, avoid a long streak of one.
            if(run>=2)return last==Visit.Window?Visit.Walk:Visit.Window;
            return random.Next(2)==0?Visit.Window:Visit.Walk;
        }
    }
}
