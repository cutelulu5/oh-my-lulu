using System;

namespace Lulu
{
    // A wave is three deliberate sweeps beside the same cheek. Only keep
    // the farthest point of the current sweep, never a pointer history.
    internal sealed class WaveGesture
    {
        private int side,direction,sweeps;
        private float extreme;
        private double started,previous,ready;
        public void Reset(){side=direction=sweeps=0;}
        public bool Update(double now,float x,float y,bool free)
        {
            if(!free||now<ready||Math.Abs(y)>72||Math.Abs(x)<65||Math.Abs(x)>220)
            {
                Reset();return false;
            }
            if(side!=Math.Sign(x)||now-started>1.65||now-previous>.2||now<previous)
            {
                Reset();
                side=Math.Sign(x);started=now;extreme=x;
            }
            previous=now;
            float delta=x-extreme;
            if(direction!=0&&direction*delta>=0){extreme=x;return false;}
            if(Math.Abs(delta)<36)return false;
            direction=Math.Sign(delta);extreme=x;
            if(++sweeps<3||now-started<.18)return false;
            ready=now+12;
            Reset();
            return true;
        }
    }

    // The orange can leave the hat, move to the lips and grow back on
    // the head. The girl's bonnet stays attached throughout the gesture.
    internal struct Treat
    {
        public V From;
        public float Loose,ToMouth,Hidden;
        public static bool InReach(float x,float y)
        {
            x/=27;y/=22;
            return x*x+y*y<=1;
        }
    }

    internal static partial class Motion
    {
        private static void PlayPose(ref Pose p,Act action,float t,float k,int side)
        {
            p.Treat.From=new V(0,160,94);
            switch(action)
            {
                case Act.Feed:
                    float ask=Pulse(t,0,.36f,7.48f,8);
                    float bob=Arc((t%1.75f)/.65f)*ask;
                    p.HatY=7*bob;
                    p.LookY=Mathx.Lerp(p.LookY,1,bob);
                    p.Nod+=4*bob;
                    p.Smile+=ask*(.52f+.18f*bob);
                    p.Cup=.65f*ask;
                    break;
                case Act.Offer:
                    p.Treat.Loose=1;
                    p.Yaw*=1.8f;
                    p.LookX*=1.3f;p.LookY*=1.3f;
                    p.ArmL+=21;p.ArmR+=21;
                    p.Smile=.29f;
                    break;
                case Act.ReturnFruit:
                    p.Treat.Loose=Ease(t,.47f,0);
                    p.HatY=4*Arc((t-.47f)/.18f);
                    p.LookY+=k;
                    p.Surprise=Pulse(t,0,.08f,.27f,.44f);
                    p.Nod+=5*k;
                    p.Blink=Math.Max(p.Blink,Pulse(t,.33f,.43f,.48f,.59f));
                    break;
                case Act.Eat:
                    p.Treat.ToMouth=Ease(t,0,.29f);
                    p.Treat.Loose=Ease(t,.68f,.45f);
                    p.Treat.Hidden=Pulse(t,.12f,.43f,1.54f,1.88f);
                    float bite=Ease(t,.47f,.26f);
                    float chew=Pulse(t,.39f,.5f,1.39f,1.6f);
                    float pleased=Pulse(t,1.41f,1.83f,2.48f,2.85f);
                    p.Chew=chew*(.5f+.5f*Mathx.Cos((t-.43f)*19));
                    p.Cup=Pulse(t,.06f,.45f,1.61f,2.1f);
                    p.Blush=k;
                    p.Smile=.08f+.9f*bite+.49f*p.Chew+.78f*pleased;
                    p.Nod+=3*bite-6*p.Chew+5*pleased;
                    p.Stretch-=.035f*p.Chew;
                    p.Flop+=10*p.Chew;
                    p.Blink=Math.Max(p.Blink,Pulse(t,.29f,.44f,1.32f,1.61f));
                    p.HatY+=7*Arc((t-1.65f)/.45f);
                    p.Tilt+=7*pleased;
                    p.Wink=Pulse(t,1.96f,2.06f,2.27f,2.4f);
                    break;
                case Act.HighFive:
                case Act.Clap:
                    bool hit=action==Act.Clap;
                    float lift=hit?Ease(t,.85f,.36f):k;
                    float pat=hit?Arc(t/.27f):0;
                    float angle=lift*(99+4*S(t*6)-24*pat);
                    if(side>0){p.ArmR+=angle;p.ReachR+=13*lift;}
                    else {p.ArmL+=angle;p.ReachL+=13*lift;}
                    p.Palm=side*lift;
                    p.Tilt+=side*(5*lift-11*pat);
                    p.LookX+=side*.45f*lift;
                    p.Nod+=3*lift;
                    p.Smile+=.63f*lift;
                    if(hit)
                    {
                        Bounce(ref p,t,.19f,.59f,19);
                        p.Smile+=.83f*k;
                        p.Wink=Pulse(t,.25f,.36f,.62f,.75f);
                        p.Blush=k;
                        p.ArmL+=28*k;p.ArmR+=28*k;
                    }
                    break;
                case Act.Cuddle:
                    float sway=S(3.7f*t);
                    p.Cup=k;p.Nest=Ease(t,.42f,.94f);
                    p.Blink=Math.Max(p.Blink,k);p.Blush=k;
                    p.Tilt+=k*(-10+3*sway);
                    p.Stretch-=k*(.043f+.016f*sway);
                    p.Nod+=k*(-4+2*sway);
                    p.Flop+=k*(10+5*S(7.4f*t));
                    p.Smile+=.24f*k;
                    break;
            }
        }
    }
}
