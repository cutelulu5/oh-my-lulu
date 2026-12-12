using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Lulu
{
    internal static class ReminderArt
    {
        public static int Accent(ReminderKind kind)
        {
            switch(kind)
            {
                case ReminderKind.Break:return 0x247e72;
                case ReminderKind.Finish:return 0x8455aa;
                case ReminderKind.Lunch:return 0xc25c25;
                default:return 0xba5017;
            }
        }
        public static int Tint(ReminderKind kind)
        {
            switch(kind)
            {
                case ReminderKind.Break:return 0xdff5eb;
                case ReminderKind.Finish:return 0xf2e9fc;
                case ReminderKind.Lunch:return 0xffedda;
                default:return 0xffeed7;
            }
        }

        // The same four symbols appear on the controls and on the notices.
        public static void Symbol(Graphics g,ReminderKind kind,float x,float y,float radius)
        {
            GraphicsState state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(radius/12,radius/12);
            Color ink=Paint.C(Accent(kind));
            using(var pen=Paint.Stroke(ink,2))
            {
                switch(kind)
                {
                    case ReminderKind.Schedule:
                        Paint.Fill(g,Color.White,-9,-8,18,17,4);
                        Paint.Outline(g,ink,-9,-8,18,17,4,2);
                        g.DrawLine(pen,-8,-2,8,-2);
                        for(int i=-1;i<=1;i+=2)g.DrawLine(pen,4*i,-10,4*i,-6);
                        g.DrawLines(pen,new[]{new PointF(-3,3),new PointF(-1,5),new PointF(3,1)});
                        break;
                    case ReminderKind.Break:
                        g.DrawArc(pen,3,-2,7,8,-85,195);
                        Paint.Fill(g,Color.White,-9,-3,15,12,4);
                        Paint.Outline(g,ink,-9,-3,15,12,4,2);
                        for(int i=0;i<2;i++)g.DrawBezier(pen,-4+i*5,-6,-7+i*5,-9,-2+i*5,-8,-4+i*5,-11);
                        break;
                    case ReminderKind.Lunch:
                        Paint.Oval(g,Color.White,0,-1,8,5);
                        g.DrawArc(pen,-8,-6,16,11,181,178);
                        using(var bowl=new SolidBrush(Paint.C(0xffad54)))g.FillPie(bowl,-10,-10,20,17,0,180);
                        g.DrawArc(pen,-10,-10,20,17,0,180);
                        g.DrawLine(pen,-10,-1,10,-1);g.DrawLine(pen,-4,9,4,9);
                        g.DrawLine(pen,0,-5,7,-10);g.DrawLine(pen,3,-4,11,-7);
                        break;
                    case ReminderKind.Finish:
                        Paint.Oval(g,Paint.C(0xffbe64),0,1,6,6);
                        g.DrawArc(pen,-6,-5,12,12,180,180);
                        g.DrawLine(pen,-10,2,10,2);g.DrawLine(pen,-6,6,6,6);
                        g.DrawLine(pen,0,-10,0,-8);
                        for(int i=-1;i<=1;i+=2)g.DrawLine(pen,7*i,-5,8.5f*i,-6.5f);
                        break;
                }
            }
            g.Restore(state);
        }

        private static bool Fits(Graphics g,string title,float size)
        {
            using(var font=Paint.FontOf(size,true))
                return g.MeasureString(title,font).Width<=302;
        }
        public static void Bubble(Graphics g,Notice n,float x,float y,float scale,float remaining,
            bool side,bool left,bool passive)
        {
            GraphicsState state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            int accent=Accent(n.Kind);
            float size=21;
            while(size>16&&!Fits(g,n.Title,size))size--;
            bool wrap=!Fits(g,n.Title,size);
            int h=wrap?135:113;
            g.TranslateTransform(-166,side?-h*.5f:-h-9);
            for(int i=7;i>=1;i--)
                Paint.Fill(g,Paint.C(0x542b18,2*(8-i)),-i,3-i,332+2*i,h+2*i,20+i);
            Paint.Fill(g,Paint.C(0xfffdf9),0,0,332,h,20);
            Paint.Outline(g,Paint.C(0xe9d6c2),.6f,.6f,330.8f,h-1.2f,20,1.1f);
            using(var brush=new SolidBrush(Paint.C(0xfffdf9)))
            {
                int edge=left?330:2,tip=left?341:-9;
                g.FillPolygon(brush,side?
                    new[]{new PointF(edge,h*.5f-8),new PointF(edge,h*.5f+8),new PointF(tip,h*.5f)}:
                    new[]{new PointF(156,h-2),new PointF(176,h-2),new PointF(166,h+9)});
            }
            Paint.Oval(g,Paint.C(Tint(n.Kind)),30,25,15,15);
            Symbol(g,n.Kind,30,25,10);
            Paint.Text(g,n.Label,50,11,191,28,13.5f,accent,true,false);
            if(n.Sample)
            {
                Paint.Fill(g,Paint.C(Tint(n.Kind)),246,14,43,22,10);
                Paint.Text(g,"预览",246,14,43,22,11.5f,accent,true,true);
            }
            if(!passive)
            {
                Paint.Oval(g,Paint.C(0xf6efe7),308,25,11,11);
                using(var p=Paint.Stroke(Paint.C(0x856858),1.55f))
                {
                    g.DrawLine(p,304,21,312,29);g.DrawLine(p,304,29,312,21);
                }
            }
            if(wrap)
            {
                // Split along text elements so emoji and combining marks stay together.
                int[] elements=StringInfo.ParseCombiningCharacters(n.Title);
                int mid=elements[elements.Length/2];
                string a=n.Title.Substring(0,mid),b=n.Title.Substring(mid);
                while(size>11&&(!Fits(g,a,size)||!Fits(g,b,size)))size-=.5f;
                Paint.Text(g,a,16,41,302,24,size,0x3f291f,true,false);
                Paint.Text(g,b,16,63,302,24,size,0x3f291f,true,false);
            }
            else Paint.Text(g,n.Title,16,40,302,32,size,0x3f291f,true,false);
            Paint.Text(g,n.Line,16,h-42,302,25,14.5f,0x6e5344,false,false);
            Paint.Fill(g,Paint.C(0xf0e9e1),20,h-11,292,3,1.5f);
            Paint.Fill(g,Paint.C(accent,175),20,h-11,Math.Max(2,292*remaining),3,1.5f);
            g.Restore(state);
        }
    }

    // A separate, temporary viewport keeps the desktop anchor, hit map and
    // selected size intact. Use a side bubble on shorter landscape displays.
    internal sealed class NoticeScene : IDisposable
    {
        public const float Duration=11;
        private readonly Model model;
        private readonly bool girl,side,left,passive;
        private readonly Notice notice;
        private readonly Point start,target;
        private readonly Raster raster;
        private readonly float original,peak,dpi;
        private readonly int cx,foot;
        public readonly int Width,Height;
        internal float Scale {get{return raster.Scale;}}

        public NoticeScene(Notice item,Model selected,bool female,Point anchor,Rectangle area,
            float density,float scale,bool pass)
        {
            notice=item;model=selected;girl=female;passive=pass;start=anchor;original=scale;
            dpi=Math.Min(density,Math.Min((area.Width-12)/350f,(area.Height-10)/465f));
            float want=Math.Max(scale*1.39f,dpi*1.17f);
            // If the user's largest pet already consumes most of the height,
            // reserve enough horizontal room for the expanded model first.
            if((area.Height-8-161*dpi)/268f<original*1.10f)
                dpi=Math.Min(dpi,Math.Max(.88f,(area.Width-8-236*original*1.085f)/357f));
            int card=(int)Math.Ceiling(161*dpi);
            float vertical=Math.Min((area.Width-8)/236f,(area.Height-8-card)/268f);
            float across=Math.Min((area.Width-8-357*dpi)/236f,(area.Height-8)/268f);
            side=vertical<want*.9f && across>vertical;
            left=anchor.X>area.Left+area.Width/2;
            peak=Math.Min(want,side?across:vertical);
            // The viewport also has to hold the original size during transitions.
            float limit=Math.Max(original,peak);
            int half=(int)Math.Ceiling(118*limit),pad=side?(int)Math.Ceiling(357*dpi):0;
            int baseline=(int)Math.Ceiling(254*limit),height=(int)Math.Ceiling(267*limit);
            raster=new Raster(half*2,height,original,baseline,2);
            cx=side?half+(left?pad:0):Math.Max(half,(int)Math.Ceiling(175*dpi));
            Width=side?2*half+pad:2*cx;
            Height=height+(side?0:card);
            foot=baseline+(side?0:card);
            target=new Point(Math.Max(area.Left+cx,Math.Min(anchor.X,area.Right-Width+cx)),
                Math.Max(area.Top+foot,Math.Min(anchor.Y,area.Bottom-Height+foot)));
        }
        public void Dispose(){raster.Dispose();}
        private static float Growth(float t)
        {
            return Mathx.Smooth(0,.46f,t)*Mathx.Smooth(Duration,Duration-.46f,t);
        }
        public Point Location(float t)
        {
            float u=Growth(t);
            return new Point((int)Math.Round(Mathx.Lerp(start.X,target.X,u))-cx,
                (int)Math.Round(Mathx.Lerp(start.Y,target.Y,u))-foot);
        }
        public void Draw(Bitmap canvas,float t)
        {
            float u=Growth(t);
            raster.SetScale(Mathx.Lerp(original,peak,u));
            bool greet=notice.Kind==ReminderKind.Schedule;
            Act first=greet?Act.Hello:notice.Trick,second=greet?notice.Trick:Act.Hello;
            float elapsed=Math.Max(0,t-.14f);
            Act action=first;
            if(elapsed>Motion.Duration(first)){elapsed-=Motion.Duration(first);action=second;}
            if(action==second&&elapsed>Motion.Duration(second)){elapsed-=Motion.Duration(second);action=Act.Watch;}
            float blink=Mathx.Smooth(0,.08f,.11f-Math.Abs((t+.2f)%3.48f-1.84f));
            Pose p=Motion.Sample(action,t,elapsed,0,0,0,0,blink,0);
            model.Render(raster,p);
            using(Graphics g=Graphics.FromImage(canvas))
            {
                g.Clear(Color.Transparent);
                Paint.Smooth(g);
                Paint.Effects(g,cx,foot,raster.Scale,action,elapsed,p);
                g.DrawImageUnscaled(raster.Image,cx-raster.Width/2,foot-(int)raster.Floor);
                float pop=Mathx.Smooth(.22f,.52f,t)*Mathx.Smooth(Duration-.19f,Duration-.44f,t);
                if(pop>.04f)
                {
                    float x=cx,y=foot-(girl?209:221)*peak;
                    if(side)
                    {
                        x+=(left?-1:1)*(raster.Width*.5f+178*dpi);
                        y=foot-128*peak;
                    }
                    else y-=Math.Max(0,p.Y+Math.Max(0,p.Stretch)*170+p.HatY-12)*peak;
                    ReminderArt.Bubble(g,notice,x,y,pop*dpi,Mathx.Sat((Duration-t)/Duration),side,left,passive);
                }
            }
        }
    }

    internal sealed class ReminderPopup : IDisposable
    {
        private readonly Layer layer;
        private readonly NoticeScene scene;
        private readonly double started;
        private bool dismiss;
        public IntPtr Handle {get{return layer.Handle;}}
        public bool Sample {get;private set;}
        public ReminderPopup(Notice n,Model model,bool girl,Point anchor,Rectangle area,float dpi,
            float scale,bool pass,double now)
        {
            Sample=n.Sample;
            scene=new NoticeScene(n,model,girl,anchor,area,dpi,scale,pass);
            started=now;
            layer=new Layer("噜噜提醒",IntPtr.Zero,pass);
            layer.Resize(scene.Width,scene.Height);
            if(!pass)layer.Input=delegate(int m){if(m==0x202||m==0x205)dismiss=true;};
            layer.Quit=delegate{dismiss=true;};
            layer.Top(true);
            Frame(now);
            layer.Visible(true);
        }
        public bool Frame(double now)
        {
            float t=(float)(now-started);
            if(dismiss||t>=NoticeScene.Duration)return false;
            Point at=scene.Location(t);
            scene.Draw(layer.Canvas,t);
            layer.Present(at.X,at.Y);
            return true;
        }
        public void Dispose(){layer.Dispose();scene.Dispose();}
    }
}
