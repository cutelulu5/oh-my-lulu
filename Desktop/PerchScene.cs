using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Lulu
{
    // With room above the window, the paws rest on its lip. Near the top
    // of the screen the pet climbs on the front of the window, head up.
    internal sealed class PerchScene : IDisposable
    {
        private readonly Model actor;
        private Raster raster;
        private readonly WorkEdge demoLedge;
        private const float DemoSwitch=4.1f;
        private readonly PetVisibility visibility;
        private float gx,gy,ex,ey,previous=-1,depart=-1;
        private WorkEdge edge;
        private Point pivot;
        private float arrival;
        public Size Size {get;private set;}
        public readonly bool Preview;
        public byte Alpha {get;private set;}
        public WorkEdge Edge {get{return edge;}}
        public Point Location {get{return edge.Center-new Size(pivot);}}
        public bool Leaving {get{return depart>=0;}}

        public PerchScene(Model model,WorkEdge start,Options prefs,bool preview)
        {
            actor=model;Preview=preview;
            visibility=new PetVisibility(prefs);
            edge=start;
            if(preview&&start.Example)
            {
                demoLedge=start;
                start.Climbing=true;
                start.Scale=Math.Min(start.Scale,.77f*start.Dpi);
                start.Center.Y=Math.Max(start.Area.Top+(int)(9*start.Dpi),
                    Math.Min(start.Center.Y-(int)(172*start.Scale),start.Area.Bottom-(int)(249*start.Scale)));
            }
            Track(start,0);
        }
        public bool Track(WorkEdge next,float t)
        {
            if(!next.Ready||next.Window!=edge.Window)return false;
            float d=next.Dpi;
            bool resize=raster==null||Math.Abs(d-edge.Dpi)>.01f;
            if(resize)
            {
                if(raster!=null)raster.Dispose();
                Size=new Size((int)Math.Ceiling(276*d),(int)Math.Ceiling(211*d));
                // Reserve the tallest pose once. Varying clearance above
                // a moving window must not allocate a new mesh buffer per tick.
                float max=.91f*d;
                int w=2*(int)Math.Ceiling(96*max);
                raster=new Raster(w,(int)Math.Ceiling(244*max),next.Scale,222*max,2);
            }
            if(resize||next.Climbing!=edge.Climbing)
            {
                int band=(int)Math.Ceiling(48*d);
                pivot=new Point(Size.Width/2,next.Climbing?(int)Math.Ceiling(6*d):Size.Height-band);
                arrival=t;
                gx=gy=ex=ey=0;
                visibility.Reset();
            }
            edge=next;
            return true;
        }
        public void Leave(float t){if(depart<0)depart=t;}
        private static float Tap(float t)
        {
            float a=t%5.6f;
            return 6*Mathx.Smooth(1.59f,1.79f,a)*Mathx.Smooth(2.02f,1.83f,a)
                +3*Mathx.Smooth(2.13f,2.25f,a)*Mathx.Smooth(2.43f,2.29f,a);
        }
        internal Pose Look(float t,Point pointer)
        {
            float dt=previous<0?.06f:Math.Max(0,Math.Min(.15f,t-previous));
            previous=t;
            Climb climb=edge.Climbing?Climb.At(t-arrival):new Climb();
            float dx=(pointer.X-edge.Center.X)/edge.Scale;
            float dy=(edge.Center.Y-pointer.Y)/edge.Scale+(edge.Climbing?Climb.Height+climb.Drop-136:-57);
            float d2=dx*dx+dy*dy;
            float slow=(1-(float)Math.Exp(-dt*5.8f)),fast=(1-(float)Math.Exp(-dt*16));
            float neck=1/(float)Math.Sqrt(d2+260*260),eyes=1/(float)Math.Sqrt(d2+92*92);
            gx+=(dx*neck-gx)*slow;gy+=(dy*neck-gy)*slow;
            ex+=(dx*eyes-ex)*fast;ey+=(dy*eyes-ey)*fast;
            float blink=Mathx.Smooth(.135f,.025f,Math.Abs(t%3.81f-2.51f));
            var p=Motion.Sample(Act.Watch,t,t,gx,gy,ex,ey,blink,0);
            if(edge.Climbing)climb.Apply(ref p,t);
            else
            {
                p.Cup=p.Perch=1;
                p.StepL=Tap(t);p.StepR=Tap(t+2.49f);
                p.Tilt+=3.6f*Mathx.Sin(t*.95f)+gx*3;
                p.Nod+=Mathx.Sin(t*2.9f)*.7f;
                p.Smile+=.16f+.09f*Mathx.Sin(t*1.15f);
                p.Flop+=p.StepL*.8f-p.StepR*.6f;
                p.Stretch-=.035f;
            }
            bool over=d2<62*62;
            bool entering=t-arrival<(edge.Climbing?1.55f:1);
            visibility.Update(t,over,Preview||entering||Leaving?Act.Hello:Act.Watch,t,false);
            visibility.Greet(ref p,t);
            return p;
        }
        public bool Draw(Bitmap target,float t,Point pointer)
        {
            if(demoLedge.Ready&&edge.Climbing&&t>=DemoSwitch)Track(demoLedge,DemoSwitch);
            if(t>=(demoLedge.Ready?7.4f:Preview?6f:36f))Leave(t);
            float entry=t-arrival;
            float show=Mathx.Smooth(0,.49f,entry)*(Leaving?Mathx.Smooth(depart+.35f,depart,t):1);
            if(demoLedge.Ready&&edge.Climbing)show*=Mathx.Smooth(DemoSwitch,DemoSwitch-.50f,t);
            if(Leaving&&show<=0)return false;
            Pose pose=Look(t,pointer);
            float s=edge.Scale;
            raster.SetScale(s);
            actor.Render(raster,pose);
            Alpha=(byte)Math.Round(visibility.Alpha*Mathx.Smooth(0,.38f,show));
            using(Graphics g=Graphics.FromImage(target))
            {
                g.Clear(Color.Transparent);
                Paint.Smooth(g);
                g.TranslateTransform(pivot.X,pivot.Y);
                if(edge.Example)
                {
                    if(edge.Climbing)DemoGlass(g,edge.Dpi,249*s);
                    DemoBar(g,edge.Dpi);
                }
                if(edge.Climbing)
                {
                    int bottom=(int)Math.Round((Climb.Height+pose.Climb.Drop)*s-raster.Floor);
                    g.DrawImageUnscaled(raster.Image,-raster.Width/2,bottom);
                    return true;
                }
                GraphicsState local=g.Save();
                g.ScaleTransform(s,s);
                for(int i=0;i<3;i++)
                    Paint.Oval(g,Paint.C(0x482611,(int)(18*show)),0,1,61-6*i,6-i);
                g.Restore(local);
                float jump=entry>.49f?5*Mathx.Sin((entry-.49f)*15)*Mathx.Smooth(1.10f,.49f,entry):0;
                int y=(int)Math.Round((Raster.Ledge+(1-show)*137-jump)*s-raster.Floor);
                g.SetClip(new RectangleF(-Size.Width/2,-Size.Height,Size.Width,Size.Height+13*s*show));
                g.DrawImageUnscaled(raster.Image,-raster.Width/2,y);
            }
            return true;
        }
        private static void DemoGlass(Graphics g,float dpi,float height)
        {
            // Only the preview needs a stand-in for the application's glass.
            var state=g.Save();g.ScaleTransform(dpi,dpi);
            Paint.Fill(g,Paint.C(0xc8e9ed,128),-127,13,254,height/dpi-11,10);
            Paint.Outline(g,Paint.C(0x8fc1c7,190),-127,13,254,height/dpi-11,10,1.2f);
            using(var streak=Paint.Stroke(Paint.C(0xffffff,170),3))
            {
                g.DrawLine(streak,-108,80,-83,55);
                g.DrawLine(streak,-94,78,-85,69);
                g.DrawLine(streak,88,136,105,119);
            }
            g.Restore(state);
        }
        internal static void DemoBar(Graphics g,float d)
        {
            var state=g.Save();g.ScaleTransform(d,d);
            Paint.Fill(g,Paint.C(0xfff7e9),-128,0,256,34,9);
            Paint.Outline(g,Paint.C(0xe6cbb4),-128,.6f,256,34,9,1.2f);
            Paint.Orange(g,-109,17,7);
            Paint.Text(g,"陪你工作",-96,5,65,25,11.5f,0x845439,true,false);
            Paint.Star(g,77,19,4.6f,Paint.C(0xffbc59));
            Paint.Heart(g,94,16,7.5f,Paint.C(0xf5856d));
            Paint.Star(g,109,14,3.3f,Paint.C(0xffbc59));
            g.Restore(state);
        }
        public void Dispose(){raster.Dispose();}
    }
}
