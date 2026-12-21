using System;

namespace Lulu
{
    internal enum Act
    {
        Watch, Hello, Pat, Laugh, Hop, Heart, Dance, Spin, Toss, Magic, Stretch,
        Nap, Wake, Peek, Carry, Change, Cry, Walk, Cheer, Follow,
        Feed, Offer, Eat, ReturnFruit, HighFive, Clap, Cuddle
    }

    internal static partial class Motion
    {
        private const float TurnStart=.04f,TurnEnd=1.15f;
        internal const float ChangeAt=(TurnStart+TurnEnd)*.5f;

        public static float Duration(Act a)
        {
            switch(a)
            {
                case Act.Watch: case Act.Walk: case Act.Follow: case Act.Carry:
                case Act.Nap: case Act.Offer: case Act.Cuddle: return float.PositiveInfinity;
                case Act.Feed: return 8;
                case Act.Eat: return 2.85f;
                case Act.ReturnFruit: return .65f;
                case Act.HighFive: return 6;
                case Act.Clap: return 1.9f;
                case Act.Cheer: return 4.05f;
                case Act.Hello: return 2.35f;
                case Act.Pat: return 2.52f;
                case Act.Laugh: return 2.55f;
                case Act.Cry: return 3.82f;
                case Act.Hop: return 1.52f;
                case Act.Heart: return 2.62f;
                case Act.Dance: return 4.45f;
                case Act.Spin: return 3.18f;
                case Act.Toss: return 2.45f;
                case Act.Magic: return 3.93f;
                case Act.Stretch: return 3.6f;
                case Act.Peek: return 3.55f;
                case Act.Change: return 1.44f;
                default: return 1.28f;
            }
        }

        private static float S(float x) {return Mathx.Sin(x);}
        private static float Ease(float t,float a,float b) {return Mathx.Smooth(a,b,t);}
        private static float Pulse(float t,float a,float b,float c,float d)
        {
            return Ease(t,a,b)*Ease(t,d,c);
        }
        // A hop uses constant downward acceleration. Brief anticipation and
        // compression at landing keep the soles planted between jumps.
        private static float Arc(float u)
        {
            return u<0 || u>1?0:4*u*(1-u);
        }
        private static void Bounce(ref Pose p,float t,float start,float duration,float height)
        {
            float u=(t-start)/duration;
            float jump=Arc(u);
            float squash=Pulse(u,-.30f,-.12f,-.10f,0)+Pulse(u,1,1.085f,1.10f,1.32f);
            p.Stretch+=-.084f*squash+.044f*jump;
            p.Y+=height*jump;
            p.Flop+=13*squash-8*jump;
            p.HatY+=5*Arc((u-.22f)/1.05f);
        }

        public static Pose Sample(Act action,float clock,float t,float gazeX,float gazeY,
            float eyesX,float eyesY,float blink,float swing,int side=1)
        {
            float duration=Duration(action);
            float k=float.IsInfinity(duration)?0:Pulse(t,0,.31f,duration-.43f,duration);
            if(action==Act.Cuddle)k=Ease(t,0,.4f);
            if(action==Act.Feed||action==Act.Offer)k=0;
            if(action==Act.Nap) k=Ease(t,0,1.7f);
            if(action==Act.Carry) k=Ease(t,0,.16f);
            float watch=1-k*(action==Act.Hello?.74f:action==Act.Carry?.42f:1);
            float breath=S(clock*2.55f);
            Pose p=new Pose {
                Stretch=breath*.0065f, Tilt=.32f*S(clock*1.7f),
                ArmL=.95f*breath, ArmR=.95f*breath,
                Yaw=7.6f*gazeX*watch,Turn=.9f*gazeX*watch,
                Nod=3.6f*gazeY*watch+.23f*S(clock*2.55f-.4f),
                LookX=eyesX*watch,LookY=eyesY*watch,
                Blink=blink,Flop=2.3f*S(clock*2.55f+.3f),
                Smile=.043f+.034f*S(clock*2.55f-.66f)
            };
            switch(action)
            {
                case Act.Watch:
                case Act.Walk:
                case Act.Follow:
                    // A small delayed lift as the gaze settles on the pointer.
                    float interest=Mathx.Sat(Math.Abs(gazeX)*.85f+Math.Abs(gazeY)*.4f);
                    p.Smile+=.077f*interest;
                    p.Nod-=.42f*blink;
                    break;
                case Act.Cheer:
                    // A gentle two-beat wave, then a wink. Keep the face
                    // visible and leave the text still while it is being read.
                    float wave=Pulse(t,.04f,.47f,1.73f,2.19f);
                    p.ArmR+=wave*(101+17*S(10*t));p.ReachR=15*wave;
                    p.Tilt+=k*5.4f;p.Smile+=k*(.78f+.07f*S(5*t));
                    p.Blush=k*.77f;p.Wink=Pulse(t,1.53f,1.64f,1.94f,2.09f);
                    p.Nod+=k*(1+1.2f*S(4.6f*t));p.Flop+=wave*7*S(10*t);
                    break;
                case Act.Hello:
                    p.Smile=k*.76f; p.ArmL+=(95+17*S(t*12))*k;
                    p.ArmR+=9*k; p.Lean=-2.7f*k; p.Tilt-=8*k;
                    p.Wink=Pulse(t,.69f,.78f,.96f,1.09f);
                    p.ReachL=13*k;
                    p.Flop+=9*k*S(t*14);
                    break;
                case Act.Pat:
                    // Hug the chin, blink, then rest the tilted head against
                    // both paws. The gaze leads the tilt by about two frames.
                    p.Cup=Pulse(t,.015f,.43f,1.94f,2.48f);
                    p.Nest=Pulse(t,.94f,1.30f,1.81f,2.26f);
                    float lean=Pulse(t,1,1.38f,1.88f,2.37f);
                    float glance=Pulse(t,.87f,1.18f,1.68f,2.15f);
                    float dip=Pulse(t,.58f,.88f,.91f,1.17f);
                    p.Blink=Math.Max(blink*(1-k),Pulse(t,.73f,.835f,.925f,1.055f));
                    p.LookX-=.34f*glance;
                    p.LookY+=.19f*p.Cup-.22f*dip;
                    p.Tilt+=1.65f*p.Cup-14.4f*lean;
                    p.Yaw-=5.3f*lean;
                    p.Nod+=2*p.Cup-5*dip-2.6f*lean;
                    p.Smile+=.22f*p.Cup+.104f*dip;
                    p.Flop+=5*p.Cup+8*dip+3.2f*lean*S(12*t);
                    p.Stretch-=.017f*p.Cup+.023f*dip;
                    break;
                case Act.Laugh:
                    float giggle=S(t*21);
                    p.Stretch+=.036f*k*giggle; p.Smile=(.90f+.10f*giggle)*k;
                    p.Blink=Math.Max(blink,k); p.Blush=k; p.Nod+=k*(8+2*giggle);
                    p.ArmL-=57*k; p.ArmR-=57*k; p.ReachL=p.ReachR=52*k;
                    p.Tilt+=5*k*S(7*t); p.HatY+=k*4*Math.Abs(giggle);
                    break;
                case Act.Cry:
                    float sob=S(t*14),shiver=S(t*23);
                    p.Sad=k;p.CryTime=t;p.CryClock=clock;
                    p.Smile*=1-k; p.Blink=Math.Max(blink*(1-k),k);
                    p.Nod+=k*(-3.6f+2.4f*sob);
                    p.Tilt+=k*(3.4f*S(t*4.1f)+.73f*shiver);
                    p.Stretch+=k*(-.015f+.018f*sob);
                    p.ArmL-=k*(52+5*sob);p.ArmR-=k*(52-5*sob);
                    p.ReachL=p.ReachR=64*k;
                    p.Flop+=k*(9+6*sob);p.HatY+=k*2.1f*(1+sob);
                    break;
                case Act.Hop:
                    Bounce(ref p,t,.18f,.57f,35);
                    Bounce(ref p,t,.93f,.32f,12);
                    p.LegR=30*k; p.LegL=-16*k;
                    p.ArmL+=k*96; p.ArmR+=k*58; p.Tilt+=8*k;
                    p.Smile=k; p.Wink=Pulse(t,.28f,.36f,.61f,.76f);
                    break;
                case Act.Heart:
                    float hug=Pulse(t,.07f,.59f,2.08f,2.49f);
                    p.ReachL=p.ReachR=52*hug;
                    p.ArmL-=73*hug; p.ArmR-=73*hug;
                    p.Heart=Pulse(t,.32f,.75f,2,2.37f)*(1+.09f*S(12*t));
                    p.Smile=.79f*k; p.Blush=k; p.Nod+=3*k;
                    p.Tilt+=7*k; p.Wink=Pulse(t,1,1.1f,1.42f,1.52f);
                    p.Stretch+=k*.016f*S(12*t);
                    break;
                case Act.Dance:
                    float beat=S(t*8.2f), beat2=S(t*16.4f);
                    p.Glasses=Pulse(t,.22f,.50f,3.86f,4.18f);
                    p.ArmL+=(45+52*beat)*k; p.ArmR+=(45-52*beat)*k;
                    p.ReachR=18*k; p.ReachL=18*k;
                    p.Yaw+=15*k*beat; p.Turn+=12*k*beat;
                    p.Tilt+=-13*k*S(t*8.2f-.38f); p.Lean=5*k*beat;
                    p.StepL=10*Math.Max(beat,0)*k;
                    p.StepR=10*Math.Max(-beat,0)*k;
                    p.LegL=p.StepL*3; p.LegR=p.StepR*3;
                    p.Stretch+=k*.032f*beat2; p.Y+=k*(2+1.9f*beat2);
                    p.X=10*k*beat; p.Smile=.88f*k;
                    p.HatY+=4*k*Math.Abs(beat);
                    break;
                case Act.Spin:
                    float s=Ease(t,.23f,1.91f);
                    p.Turn+=-23*Pulse(t,.02f,.23f,.23f,.50f)+s*720;
                    p.Yaw+=k*11*S(11*t); p.ArmL+=71*k; p.ArmR+=71*k;
                    p.Smile=.94f*Pulse(t,.17f,.42f,1.49f,1.8f);
                    p.Tilt+=Pulse(t,1.58f,1.92f,2.55f,3.1f)*15*S(t*9);
                    p.Dizzy=t>1.70f && t<2.78f;
                    p.Surprise=Pulse(t,1.59f,1.88f,2.55f,2.83f);
                    Bounce(ref p,t,.38f,1.29f,23);
                    break;
                case Act.Toss:
                    float flight=Arc((t-.38f)/1.25f);
                    float rebound=Arc((t-1.63f)/.44f);
                    p.HatY=flight*62+rebound*12;
                    p.HatX=flight*32*S(t*4.8f);
                    p.HatTurn=360*Ease(t,.38f,1.63f)+rebound*19;
                    p.Stretch-=.075f*Pulse(t,.06f,.26f,.3f,.42f)+.049f*Pulse(t,1.59f,1.69f,1.71f,1.94f);
                    p.Nod+=flight*13; p.LookY+=flight;
                    p.LookX+=flight*S(t*4.8f); p.Yaw+=p.HatX*.32f;
                    p.Surprise=flight; p.ArmL+=68*flight; p.ArmR+=68*flight;
                    p.Blink=Math.Max(blink,Pulse(t,1.50f,1.6f,1.72f,1.83f));
                    p.Smile=.75f*Pulse(t,1.69f,1.88f,2.06f,2.43f);
                    break;
                case Act.Magic:
                    p.Orbit=(t-.52f)*4.3f;
                    p.ExtraFruit=Pulse(t,.28f,.75f,3.00f,3.52f);
                    p.LookX+=Mathx.Cos(p.Orbit)*k; p.LookY+=S(p.Orbit)*k;
                    p.Yaw+=p.LookX*12*k; p.Nod+=p.LookY*8*k;
                    p.ArmL+=(66-18*S(p.Orbit))*k; p.ArmR+=(66+18*S(p.Orbit))*k;
                    p.Tilt+=-6*k*Mathx.Cos(p.Orbit);p.Smile=.7f*k;
                    break;
                case Act.Stretch:
                    p.Stretch+=k*.074f; p.Blink=Math.Max(k,blink);
                    p.ArmL+=111*k; p.ArmR+=111*k; p.Nod+=12*k;
                    p.Tilt+=12*k*S(2.1f*t-.6f);
                    p.Surprise=Pulse(t,.5f,1.15f,2.2f,2.8f);
                    p.Blush=k;
                    break;
                case Act.Nap:
                    p.Tilt+=12*k; p.Nod-=k*(15+3*S(clock*1.9f)); p.Flop+=29*k;
                    p.Blink=Math.Max(blink,k); p.ArmL-=51*k; p.ArmR-=51*k;
                    p.ReachL=p.ReachR=51*k;
                    p.Stretch+=(-.18f+.021f*S(clock*1.9f))*k;
                    break;
                case Act.Wake:
                    p.Surprise=k; p.ArmL+=45*k; p.ArmR+=45*k;
                    p.Nod+=5*k; p.Blink=Math.Max(blink,Pulse(t,.53f,.6f,.71f,.8f));
                    Bounce(ref p,t,.13f,.49f,12);
                    break;
                case Act.Peek:
                    float shy=Pulse(t,.02f,.48f,1.33f,1.62f);
                    p.Blink=Math.Max(blink,shy);
                    p.Stretch-=.14f*shy;
                    p.ArmL-=42*shy; p.ArmR-=42*shy;
                    p.ReachL=p.ReachR=74*shy;
                    p.Nod-=18*shy;
                    float boo=Pulse(t,1.43f,1.75f,3,3.52f);
                    p.ArmL+=100*boo; p.ArmR+=100*boo;
                    p.Lean+=4*boo; p.Tilt+=8*boo; p.Smile=boo;
                    p.Wink=Pulse(t,2,2.1f,2.4f,2.58f);
                    Bounce(ref p,t,1.55f,.66f,25);
                    break;
                case Act.Carry:
                    p.Lean=swing*7; p.Y+=6*k; p.ArmL+=48*k; p.ArmR+=48*k;
                    p.Tilt+=-swing*13; p.LegL+=18*S(t*13); p.LegR-=18*S(t*13);
                    p.Surprise=k*.73f;
                    break;
                case Act.Change:
                    p.Turn+=360*Ease(t,TurnStart,TurnEnd); p.ArmR+=67*k; p.ArmL+=67*k;
                    // Keep the lips together as the face passes through profile.
                    p.Smile=Mathx.Lerp(p.Smile,.22f,k);
                    Bounce(ref p,t,.21f,.78f,23);
                    break;
                case Act.Feed: case Act.Offer: case Act.Eat: case Act.ReturnFruit:
                case Act.HighFive: case Act.Clap: case Act.Cuddle:
                    PlayPose(ref p,action,t,k,side);
                    break;
            }
            return p;
        }
    }
}
