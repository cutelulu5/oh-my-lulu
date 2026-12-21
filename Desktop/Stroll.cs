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
        internal const float Rise=.84f,Beat=.28f,Sit=.79f;
        private const int StepLength=28;
        public readonly Point Start;
        public Point End {get;private set;}
        public int Steps {get;private set;}
        public float Duration {get{return Rise+Steps*Beat+Sit;}}
        private readonly Point first;
        private readonly float scale,dx,dy;
        private readonly int direction;

        internal Stroll(Point seat,Point from,Point to,float size)
        {
            Start=seat;first=from;End=to;scale=size;
            direction=to.X>=from.X?1:-1;
            float x=(to.X-from.X)/size,y=(to.Y-from.Y)/size;
            Steps=Math.Max(2,(int)Math.Ceiling(Math.Sqrt(x*x+y*y)/StepLength));
            dx=x/Steps;dy=y/Steps;
        }

        private static Rectangle Room(Rectangle area,float size)
        {
            int margin=(int)Math.Ceiling(96*size);
            return Rectangle.FromLTRB(area.Left+margin,area.Top+(int)Math.Ceiling(240*size),
                area.Right-margin,area.Bottom-(int)Math.Ceiling(8*size));
        }

        // A guided walk stays on one floor. Leave space around the pointer
        // so the pet never needs to stand on the thing the user is pointing at.
        internal static Stroll Toward(Point seat,Rectangle area,float size,Point cursor)
        {
            if(!area.Contains(cursor)||Math.Abs(cursor.X-seat.X)<180*size)return null;
            Rectangle room=Room(area,size);
            int x=cursor.X>seat.X?room.Right:room.Left;
            if(room.Height<0||Math.Abs(x-seat.X)<2)return null;
            Point from=new Point(seat.X,Math.Max(seat.Y,room.Top));
            return new Stroll(seat,from,new Point(x,from.Y),size);
        }

        internal void Follow(float t,Point cursor,bool stop)
        {
            if(!stop&&direction*(cursor.X-Position(t).X)>155*scale)return;
            // Finish the current swing and bring the trailing paw alongside.
            // Shortening the route any earlier would move a foot in mid-step.
            int count=(int)Phase(t)+2;
            if(count>=Steps)return;
            End=Position(Rise+count*Beat);
            Steps=count;
        }

        public static Stroll Pick(Random rng,Point seat,Rectangle area,float size,Point cursor,bool automatic=false)
        {
            // Select a path wholly inside this monitor's working area. Pull
            // the feet under the chin when standing up against the top edge.
            Rectangle bounds=Room(area,size);
            Point from=new Point(seat.X,Math.Max(seat.Y,bounds.Top));
            int left=from.X-bounds.Left,right=bounds.Right-from.X;
            if(bounds.Height<0||Math.Max(left,right)<2)return null;
            Point target=from;
            for(int i=0;i<12;i++)
            {
                // Take more short steps. Prefer the open side to a tiny
                // shuffle into the nearest edge, even on a narrow monitor.
                int sign=Math.Min(left,right)<320*size?(left>right?-1:1):(rng.Next(2)==0?-1:1);
                int room=sign<0?left:right;
                int span=Math.Min(room,(int)(size*(320+rng.Next(225))));
                if(span==room)span=Math.Max(2,(int)(span*(.84+.16*rng.NextDouble())));
                int slope=(int)Math.Round(span*(rng.NextDouble()*.46-.22));
                int y=Math.Max(bounds.Top,Math.Min(bounds.Bottom,from.Y+slope));
                target=new Point(from.X+span*sign,y);
                // For automatic walks reject the whole corridor occupied by
                // the pet, not just the end point. A preview can still play
                // on a tiny display where no unobstructed route is possible.
                float along=sign*(cursor.X-from.X),pad=92*size;
                float enter=Mathx.Sat((along-pad)/span),leave=Mathx.Sat((along+pad)/span);
                float a=Mathx.Lerp(from.Y,y,enter),b=Mathx.Lerp(from.Y,y,leave);
                if(along < -pad||along>span+pad||cursor.Y<Math.Min(a,b)-259*size||cursor.Y>Math.Max(a,b)+29*size)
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
            float lift=arc*(girl?10:11.5f),toe=arc*(12-31*part);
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
            // Lower the hips, leaving the planted soles and seated rig alone.
            p.Y+=stand*((girl?24:26)+2.6f*arc);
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
