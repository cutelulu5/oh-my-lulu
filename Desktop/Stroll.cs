using System;
using System.Drawing;

namespace Lulu
{
    // Both feet are expressed relative to the floor, in camera space.
    // The supporting sole is independent of the swaying hip and shoulders.
    internal struct Stride
    {
        public float Stand,ToeL,ToeR;
        public V Left,Right;
    }

    internal sealed class Stroll
    {
        internal const float Rise=.84f,Beat=.32f,Sit=.79f;
        public readonly Point Start,End;
        public readonly int Steps;
        public float Duration {get{return Rise+Steps*Beat+Sit;}}
        private readonly Point first;
        private readonly float scale,dx,dy;
        private readonly int direction;

        internal Stroll(Point seat,Point from,Point to,float size)
        {
            Start=seat;first=from;End=to;scale=size;
            direction=to.X>=from.X?1:-1;
            float x=(to.X-from.X)/size,y=(to.Y-from.Y)/size;
            Steps=Math.Max(2,(int)Math.Ceiling(Math.Sqrt(x*x+y*y)/32));
            dx=x/Steps;dy=y/Steps;
        }

        public static Stroll Pick(Random rng,Point seat,Rectangle area,float size,Point cursor,bool automatic=false)
        {
            // Select a path wholly inside this monitor's working area. Pull
            // the feet under the chin when standing up against the top edge.
            int margin=(int)Math.Ceiling(96*size);
            int top=area.Top+(int)Math.Ceiling(246*size);
            int bottom=area.Bottom-(int)Math.Ceiling(8*size);
            Point from=new Point(seat.X,Math.Max(seat.Y,top));
            int left=from.X-area.Left-margin,right=area.Right-margin-from.X;
            if(bottom<top||Math.Max(left,right)<2)return null;
            Point target=from;
            for(int i=0;i<12;i++)
            {
                int sign=Math.Min(left,right)<110*size?(left>right?-1:1):(rng.Next(2)==0?-1:1);
                int room=sign<0?left:right;
                int span=Math.Min(room,(int)(size*(158+rng.Next(230))));
                if(span==room)span=Math.Max(2,(int)(span*(.72+.28*rng.NextDouble())));
                int slope=(int)Math.Round(span*(rng.NextDouble()*.68-.32));
                int y=Math.Max(top,Math.Min(bottom,from.Y+slope));
                target=new Point(from.X+span*sign,y);
                // For automatic walks reject the whole corridor occupied by
                // the pet, not just the end point. A preview can still play
                // on a tiny display where no unobstructed route is possible.
                float ratio=Mathx.Sat((cursor.X-from.X)/(float)(target.X-from.X));
                float nearX=Mathx.Lerp(from.X,target.X,ratio);
                float nearY=Mathx.Lerp(from.Y,y,ratio)-115*size;
                if(Math.Abs(nearX-cursor.X)>92*size||Math.Abs(nearY-cursor.Y)>144*size)
                    return new Stroll(seat,from,target,size);
            }
            return automatic?null:new Stroll(seat,from,target,size);
        }

        private float Phase(float t){return Math.Max(0,Math.Min(Steps,(t-Rise)/Beat));}
        private float Standing(float t)
        {
            return Mathx.Smooth(.09f,Rise-.1f,t)*Mathx.Smooth(Duration-.04f,Duration-Sit+.08f,t);
        }
        public Point Position(float t)
        {
            if(t<=0)return Start;
            if(t>=Duration-Sit)return End;
            float u=Phase(t)/Steps;
            return new Point((int)Math.Round(Mathx.Lerp(first.X,End.X,u)),
                (int)Math.Round(Mathx.Lerp(Mathx.Lerp(Start.Y,first.Y,Standing(t)),End.Y,u)));
        }

        private V Foot(int side,bool girl,float step,Point origin,float lift)
        {
            // Each landing has a fixed screen position. Subtract the actual
            // pixel-rounded origin so a planted foot cannot slide at low DPI.
            float along=(first.X-origin.X)/scale+dx*step;
            float height=(origin.Y-first.Y)/scale-dy*step;
            float width=girl?17.4f:20;
            return new V(side*width*.66f+along+4*direction,
                (girl?10.5f:11.6f)+height+lift,
                5-side*direction*width*.75f+along*direction*.42f);
        }

        public void Apply(ref Pose p,float t,bool girl)
        {
            float stand=Standing(t);
            if(stand<=0)return;
            float phase=Phase(t);
            int i=Math.Min(Steps-1,(int)phase);
            float part=phase-i,arc=Mathx.Sin(part*Mathx.Pi);
            int swing=(i%2==0?1:-1)*direction;
            float planted=i,landing=Mathx.Lerp(Math.Max(0,i-1),Math.Min(Steps,i+1),Mathx.Smooth(0,1,part));
            float amount=Mathx.Smooth(0,.72f,phase)*Mathx.Smooth(Steps,Steps-.72f,phase);
            float rhythm=swing*Mathx.Cos(part*Mathx.Pi)*amount;
            float lift=arc*(girl?12:14),toe=arc*(14-36*part);
            Point origin=t<Rise?first:Position(t);
            p.Stride=new Stride{Stand=stand,
                Left=Foot(-1,girl,swing<0?landing:planted,origin,swing<0?lift:0),
                Right=Foot(1,girl,swing>0?landing:planted,origin,swing>0?lift:0),
                ToeL=swing<0?toe:0,ToeR=swing>0?toe:0};
            float rock=-swing*arc;
            float squat=4*stand*(1-stand);
            p.Turn=Mathx.Lerp(p.Turn,49*direction+4*rhythm,stand);
            p.Yaw=Mathx.Lerp(p.Yaw,-21*direction+.55f*p.Yaw-5*rhythm,stand);
            p.LookX=Mathx.Lerp(p.LookX,.4f*direction+.39f*p.LookX,stand);
            p.LookY*=1-.58f*stand;
            p.X+=stand*(rock*3.4f-direction*1.7f);
            p.Y+=stand*((girl?29:32)+3.1f*arc);
            p.Stretch-=.049f*squat;
            p.Lean+=stand*(1.8f*rock-1.35f*direction);
            p.Tilt+=stand*(-2.7f*rock+1.1f*rhythm);
            p.Nod+=stand*(1.7f-1.7f*arc)-7*squat;
            p.ArmL+=stand*(5+6*arc)+27*squat;
            p.ArmR+=stand*(5+6*arc)+27*squat;
            p.ReachL+=stand*(6-32*rhythm);
            p.ReachR+=stand*(6+32*rhythm);
            p.Smile+=(.68f+.08f*arc)*stand;
            p.Flop+=stand*(8*arc-3*rhythm)+6*squat;
            p.HatY+=stand*2.6f*arc;
        }
    }
}
