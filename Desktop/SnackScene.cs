using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Lulu
{
    // One continuous performance. A real visit pauses at the chewing pose
    // until the user returns. A preview uses a painted folder and a short wait.
    internal sealed class SnackScene : IDisposable
    {
        internal const float Bite=1.02f,Swallowed=1.87f,EarliestReturn=2.68f,
            PreviewReturn=3.82f,Spit=1.64f,Landed=2.63f,End=3.62f;
        private readonly IconSpot icon;
        private readonly Model model;
        private readonly Options options;
        private readonly Raster raster;
        private readonly Point target;
        private readonly float dpi,scale,side,standX,sitX,floor;
        private float caughtAt=float.PositiveInfinity;
        public readonly Size Size;
        public readonly Point Location;
        public bool Holding {get;private set;}
        public bool Sample {get{return icon.Sample;}}
        public bool Returning {get{return !float.IsPositiveInfinity(caughtAt);}}
        public PointF Mouth {get;private set;}
        public PointF Glyph {get;private set;}
        public byte Alpha {get;private set;}
        public Pose Current {get;private set;}
        public bool VisibleIcon()
        {
#if LULU_LINUX
            return Sample;
#else
            return Sample||ShellIcons.Exposed(icon.Desktop,icon.Center,icon.Size);
#endif
        }
        private static int Clamp(int x,int min,int max){return Math.Max(min,Math.Min(max,x));}
        private static float S(float a,float b,float t){return Mathx.Smooth(a,b,t);}
        private static float Pulse(float a,float b,float c,float d,float t){return S(a,b,t)*S(d,c,t);}
        private static float Bounce(float u){return u>0&&u<1?4*u*(1-u):0;}

        public static IconSpot Example(Rectangle area,Point anchor,float dpi)
        {
            int side=anchor.X>area.Left+area.Width/2?-1:1;
            int pad=(int)(56*dpi);
            int x=Clamp(anchor.X+side*(int)(126*dpi),area.Left+pad,area.Right-pad);
            int y=Clamp(anchor.Y-(int)(94*dpi),area.Top+(int)(172*dpi),area.Bottom-(int)(113*dpi));
            return new IconSpot(new Point(x,y),(int)(48*dpi),IntPtr.Zero,null,area,dpi);
        }
        public SnackScene(Model actor,IconSpot spot,Options prefs,bool waitForInput=false)
        {
            model=actor;options=prefs;icon=spot;dpi=spot.Dpi;
            Rectangle area=spot.Area;
            scale=Math.Min(Math.Min(1.04f,prefs.Height/200f)*dpi,Math.Min(area.Width/270f,area.Height/275f));
            var c=spot.Center;
            side=c.X<area.Left+area.Width/2?1:-1;
            int w=Math.Min(area.Width,(int)Math.Ceiling(402*dpi));
            int h=Math.Min(area.Height,(int)Math.Ceiling(323*dpi));
            Size=new Size(w,h);
            int ground=Clamp(c.Y+(int)Math.Round(98*scale),area.Top+(int)(218*scale+43*dpi),area.Bottom-(int)(13*scale));
            int x=Clamp(c.X+(int)(side*65*scale)-w/2,area.Left,area.Right-w);
            int y=Clamp(ground+(int)(23*scale)-h,area.Top,area.Bottom-h);
            Location=new Point(x,y);
            target=c-new Size(Location);
            floor=ground-y;
            standX=Math.Max(78*scale,Math.Min(w-78*scale,target.X+side*(82*scale+spot.Size*.66f)));
            sitX=Math.Max(64*scale,Math.Min(w-64*scale,target.X+side*3*scale));
            raster=new Raster(2*(int)Math.Ceiling(111*scale),(int)Math.Ceiling(263*scale),scale,241*scale,2);
            if(Sample&&!waitForInput)caughtAt=PreviewReturn;
        }

        internal Pose Choreograph(float t,float r)
        {
            float chew=Pulse(Swallowed,1.97f,2.49f,2.81f,t);
            float glance=Pulse(.08f,.29f,.7f,.93f,t);
            float gulp=Pulse(.82f,1.35f,1.79f,1.94f,t);
            float surprise=Pulse(0,.11f,.24f,.36f,r);
            float grin=Pulse(.24f,.54f,1.29f,1.58f,r);
            float spit=Pulse(1.4f,1.68f,1.91f,2.15f,r);
            float blink=S(.118f,.02f,Math.Abs(t%3.17f-2.28f));
            float hiding=S(2.57f,2.92f,t)*S(.11f,0,r);
            float chewWave=(1+Mathx.Cos((t-Swallowed)*23))*.5f*chew;
            float after=Pulse(2.36f,2.65f,3.07f,3.36f,r);
            float look=side*(-.92f+1.82f*glance+.98f*hiding+.91f*S(0,.32f,r)-.62f*after);
            Pose p=Motion.Sample(Act.Watch,t,t,look,-.34f,look,-.4f,blink,0);
            p.Smirk=grin;
            p.Chew=chewWave;
            p.Wink=Pulse(.79f,.91f,1.05f,1.22f,r);
            p.Blush=Math.Max(grin,.7f*chew);
            p.Surprise=Math.Max(surprise,spit*.88f);
            p.Smile=.14f+.83f*gulp+.48f*chewWave+.35f*grin+.65f*after;
            p.Tilt+=side*(6*glance-5*gulp+8*grin-4*after);
            p.Nod+=5*gulp-7*chewWave+6*surprise+4*grin+10*spit+2.1f*hiding*Mathx.Sin(3*t);
            p.Yaw+=side*(5*glance-3*gulp+4.5f*grin);
            p.Flop+=7*chewWave+13*surprise+8*after;
            p.HatY+=5*chewWave+9*surprise+6*spit;
            p.Blink=Math.Max(p.Blink*(1-grin),.78f*spit);
            p.Stretch+=-.046f*chewWave+.032f*surprise-.024f*hiding;
            p.Cup=Pulse(1.58f,1.96f,2.61f,2.93f,t)*S(.25f,0,r)+.48f*Pulse(1.37f,1.56f,1.77f,2.01f,r);
            float reach=20*glance+86*after+56*gulp;
            p.ArmL+=27*surprise;p.ArmR+=27*surprise;
            if(side>0){p.ArmL+=reach;p.ReachL=29*gulp;}
            else {p.ArmR+=reach;p.ReachR=29*gulp;}
            return p;
        }
        public bool Draw(Bitmap targetImage,float t,bool returned)
        {
            if(returned&&!Returning)caughtAt=Math.Max(t,EarliestReturn);
            float r=Returning?t-caughtAt:-1;
            if(r>=End)return false;
            Holding=t>=2.87f&&r<0;
            float arrive=S(0,.44f,t)*S(End,3.19f,r);
            float down=S(1.74f,2.48f,t)*S(2.16f,1.43f,r);
            float hop=Bounce((t-1.74f)/.74f)+Bounce((r-1.43f)/.73f);
            float walk=1-S(.14f,.72f,t);
            float x=Mathx.Lerp(standX,sitX,down)+side*(34*walk-8*Pulse(.7f,1.14f,1.67f,1.83f,t))*scale;
            float y=floor-scale*(17*hop+5*Math.Abs(Mathx.Sin(t*16))*walk+9*Bounce(r/.28f));
            Pose p=Choreograph(t,r);
            p.StepL+=8*walk*Math.Max(0,Mathx.Sin(t*16));
            p.StepR+=8*walk*Math.Max(0,-Mathx.Sin(t*16));
            p.Lean=side*(3.2f*walk*Mathx.Sin(t*15)-3*hop);
            Current=p;
            Alpha=(byte)Math.Round(255*S(0,.75f,arrive));
            float zoom=.72f+.28f*arrive;
            raster.SetScale(scale*zoom);
            model.Render(raster,p);
            int left=(int)Math.Round(x-raster.Width*.5f),top=(int)Math.Round(y-raster.Floor);
            Mouth=new PointF(left+model.MouthCenter.X,top+model.MouthCenter.Y);
            using(Graphics g=Graphics.FromImage(targetImage))
            {
                g.Clear(Color.Transparent);
                Paint.Smooth(g);
                float portal=S(.83f,1.03f,t)*S(2.87f,Landed,r);
                if(portal>0)Portal(g,t,portal);
                Paint.Oval(g,Paint.C(0x56311e,34),x,floor+1,51*scale*zoom,6*scale*zoom);
                g.DrawImageUnscaled(raster.Image,left,top);
                IconFlight(g,t,r);
                float grin=Pulse(.26f,.56f,1.27f,1.6f,r);
                if(grin>.02f)Glint(g,x+46*scale,y-149*scale,grin,scale);
                if(options.Talk)
                {
                    string words=r>1.63f?"还你，还你！":"嘿嘿，被发现啦！";
                    float show=r>1.63f?Pulse(1.64f,1.87f,3.05f,3.42f,r):Pulse(.12f,.34f,1.31f,1.61f,r);
                    float cx=Math.Max(83*dpi,Math.Min(Size.Width-83*dpi,x));
                    Paint.Bubble(g,words,show,cx,Math.Max(46*dpi,y-207*scale),dpi,options.Girl,(x-cx)/dpi);
                }
            }
            return true;
        }

        private void IconFlight(Graphics g,float t,float r)
        {
            float swallow=S(Bite,Swallowed,t);
            float give=S(Spit,Landed,r);
            float travel=swallow*(1-give);
            float arc=Bounce(travel);
            float bounce=Bounce((r-Landed)/.26f);
            float dx=target.X+side*(3.7f*Mathx.Sin(t*38)*Pulse(.73f,.91f,1,1.12f,t))*dpi;
            float height=Math.Min((r>=Spit?72:46)*scale,Math.Max(0,Math.Min(target.Y,Mouth.Y)-icon.Size*.64f));
            float x=Mathx.Lerp(dx,Mouth.X,travel);
            float y=Mathx.Lerp(target.Y,Mouth.Y,travel)-height*arc-8*scale*bounce;
            Glyph=new PointF(x,y);
            float amount=1-S(.18f,1,travel);
            if(arc>.01f)
            {
                for(int i=1;i<=4;i++)
                {
                    float lag=Mathx.Sat(travel+(r>=Spit?.042f:-.042f)*i);
                    Paint.Oval(g,Paint.C(0xffbf47,(int)(200*arc)),Mathx.Lerp(target.X,Mouth.X,lag),
                        Mathx.Lerp(target.Y,Mouth.Y,lag)-height*Bounce(lag),dpi*(5-i),dpi*(5-i));
                }
            }
            if(amount>.005f&&(Sample||t>.82f&&r<Landed+.26f))
            {
                var state=g.Save();
                g.TranslateTransform(x,y);
                g.RotateTransform(side*(r>=Spit?-1:1)*arc*24);
                float size=icon.Size*amount*(1+.09f*bounce);
                if(icon.Image==null)Folder(g,size);
                else g.DrawImage(icon.Image,-size/2,-size/2,size,size);
                g.Restore(state);
            }
            Burst(g,Mouth.X,Mouth.Y,(t-Swallowed)*1.58f,scale);
            Burst(g,target.X,target.Y,(r-Landed)*1.76f,scale);
        }
        private void Portal(Graphics g,float t,float amount)
        {
            float radius=(icon.Size*.75f+4*dpi)*amount;
            float x=target.X,y=target.Y;
            Paint.Oval(g,Paint.C(0x9d541e,52),x,y+3*dpi,radius*1.12f,radius*1.08f);
            Paint.Oval(g,Paint.C(0xffb441),x,y,radius*1.04f,radius*1.04f);
            Paint.Oval(g,Paint.C(0xffefd3),x,y,radius*.96f,radius*.96f);
            Paint.Oval(g,Paint.C(0xf5c795),x,y+1,radius*.72f,radius*.70f);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathx.Tau/6+t*1.8f;
                float d=radius*(.90f+.14f*Mathx.Sin(t*4+i));
                Paint.Star(g,x+Mathx.Cos(a)*d,y+Mathx.Sin(a)*d,5*dpi*amount,
                    Paint.C((i%2)==0?0xfff9d8:0xf79a39));
            }
        }
        internal static void Folder(Graphics g,float size)
        {
            var state=g.Save();g.ScaleTransform(size/48,size/48);
            Paint.Fill(g,Paint.C(0xb37320,72),-21,-13,43,33,4);
            Paint.Fill(g,Paint.C(0xea9332),-22,-18,20,14,4);
            Paint.Fill(g,Paint.C(0xf5ab38),-22,-14,44,31,4);
            Paint.Fill(g,Paint.C(0xfffced),-19,-10,38,23,2);
            Paint.Fill(g,Paint.C(0xffdc6b),-22,-6,44,24,4);
            Paint.Fill(g,Paint.C(0xffc84a),-22,-1,44,19,4);
            Paint.Heart(g,14,9,5.5f,Paint.C(0xf07851));
            g.Restore(state);
        }
        private static void Glint(Graphics g,float x,float y,float amount,float s)
        {
            Paint.Star(g,x,y,s*12*amount,Paint.C(0xe98c29));
            Paint.Star(g,x,y,s*9*amount,Paint.C(0xfff8da));
            Paint.Star(g,x+11*s,y-10*s,s*4*amount,Paint.C(0xffb339));
        }
        private static void Burst(Graphics g,float x,float y,float u,float s)
        {
            if(u<=0||u>=1)return;
            for(int i=0;i<8;i++)
            {
                float theta=i*Mathx.Tau/8+.25f;
                float d=(15+u*(36+12*(i%3)))*s;
                Paint.Star(g,x+d*Mathx.Cos(theta),y+d*Mathx.Sin(theta)+28*u*u*s,
                    (1-u)*s*(i%2==0?6:4),Paint.C(i%2==0?0xffb72f:0xfff6c8));
            }
        }
        public void Dispose(){raster.Dispose();icon.Dispose();}
    }
}
