using System;
using System.Drawing;

namespace Lulu
{
    // Temporary scenes own their own window. They never move the saved pet,
    // activate the work window or send any input to Explorer.
    internal sealed class VisitWindow : IDisposable
    {
        private readonly Layer layer;
        private readonly Options prefs;
        private readonly PerchScene perch;
        private readonly SnackScene snack;
        private readonly double started;
        private double checkAt;
        private bool shown,closed,passive=true;
        public bool Patted {get;private set;}
        public bool Menu {get;private set;}
        public bool Working {get{return perch!=null&&!perch.Preview;}}
        public IntPtr Handle {get{return layer.Handle;}}
        public Visit Kind {get{return snack==null?Visit.Window:Visit.Icon;}}
        public int Interval {get;private set;}

        public VisitWindow(Model actor,WorkEdge edge,Options settings,double now)
        {
            prefs=settings;started=now;
            perch=new PerchScene(actor,edge,prefs,edge.Example);
            layer=Create("趴窗陪伴",perch.Size);
            layer.Input=delegate(int msg)
            {
                if(passive)return;
                if(msg==0x0202)Patted=true;
                if(msg==0x0205)Menu=true;
            };
        }
        public VisitWindow(Model actor,IconSpot icon,Options settings,double now,bool waitForInput=false)
        {
            prefs=settings;started=now;
            snack=new SnackScene(actor,icon,prefs,waitForInput);
            layer=Create("偷吃图标",snack.Size);
        }
        private Layer Create(string title,Size size)
        {
            var view=new Layer("噜噜桌宠 · "+title,IntPtr.Zero,true);
            view.Resize(size.Width,size.Height);
            view.Top(prefs.OnTop);
            view.Quit=delegate{closed=true;};
            view.LayoutChanged=delegate
            {
                if(!shown)return;
                if(snack!=null||perch.Preview)closed=true;
                else checkAt=0; // Re-read the anchor after monitor or DPI changes.
            };
            return view;
        }
        public bool Frame(double now,double idle,Point pointer)
        {
            if(closed||Menu||Patted)return false;
            float t=(float)(now-started);
            Point location;
            byte opacity;
            if(perch!=null)
            {
                if(!perch.Preview&&now>=checkAt)
                {
                    checkAt=now+.09;
                    WorkEdge next=WorkEdge.Foreground(pointer,prefs.Height,perch.Edge.Right);
                    if(!perch.Track(next,t))return false;
                    if(layer.Canvas.Size!=perch.Size)layer.Resize(perch.Size.Width,perch.Size.Height);
                    if(idle>=12)perch.Leave(t);
                }
                if(!perch.Draw(layer.Canvas,t,pointer))return false;
                // The title bar and tabs must stay usable even under a paw.
                bool pass=prefs.Pass||perch.Edge.Climbing||pointer.Y>=perch.Edge.Center.Y-3*perch.Edge.Dpi;
                if(passive!=pass){layer.PassThrough(pass);passive=pass;}
                location=perch.Location;opacity=perch.Alpha;
                Interval=t<1||perch.Leaving?24:39;
            }
            else
            {
                if(!snack.Sample&&now>=checkAt)
                {
                    checkAt=now+.32;
                    if(!snack.VisibleIcon())return false;
                }
                if(!snack.Draw(layer.Canvas,t,idle<prefs.Threshold))return false;
                location=snack.Location;opacity=snack.Alpha;
                Interval=snack.Holding?125:24;
            }
            layer.Present(location.X,location.Y,opacity);
            if(!shown){layer.Visible(true);shown=true;}
            return true;
        }
        public void Dispose()
        {
            layer.Dispose();
            if(snack!=null)snack.Dispose();
            if(perch!=null)perch.Dispose();
        }
    }
}
