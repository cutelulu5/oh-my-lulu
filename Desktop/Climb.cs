using System;

namespace Lulu
{
    // Screen-facing contact points in model units. The animal gains height
    // by planting a paw and the opposite foot, then drawing its body up.
    internal struct Climb
    {
        public const float Height=211,Period=7.6f;
        public bool Active;
        public V LeftPaw,RightPaw,LeftFoot,RightFoot;
        public float Drop;
        private float lean,pull;

        private static float Step(float time,float start,float end)
        {
            return Mathx.Smooth(start,end,time);
        }
        private static V Contact(int side,bool foot,float step,float drop,float slip,bool first)
        {
            // During stance, drop cancels the body's motion in screen space.
            // A moving paw lifts away from the glass and arcs out to the side.
            float arc=4*step*(1-step);
            // The next stride starts with the opposite diagonal raised.
            float height=(first?1:-1)*(1-2*step);
            float rise=drop-28*(1-step+slip);
            if(foot)return new V(side*(38+4*height+5*arc),19+rise+9*height,55-10*arc);
            return new V(side*(57.5f+6*arc-1.8f*height),110+rise+10*height,49-10*arc);
        }
        public static Climb At(float t)
        {
            float u=t%Period;
            bool leftFirst=(int)(t/Period)%2==0;
            float slip=Step(u,6.41f,7.52f);
            float a=Step(u,.07f,.41f),b=Step(u,.72f,1.07f);
            float c=Step(u,.18f,.49f),d=Step(u,.82f,1.15f);
            float push=Step(u,.38f,.8f),finish=Step(u,1.02f,1.53f);
            float catchUp=4*finish*(1-finish);
            float drop=28*(1+slip)-14*(push+finish)-2.1f*catchUp;
            return new Climb{
                Active=true,Drop=drop,
                LeftPaw=Contact(-1,false,leftFirst?a:b,drop,slip,leftFirst),
                RightPaw=Contact(1,false,leftFirst?b:a,drop,slip,!leftFirst),
                LeftFoot=Contact(-1,true,leftFirst?d:c,drop,slip,!leftFirst),
                RightFoot=Contact(1,true,leftFirst?c:d,drop,slip,leftFirst),
                lean=(leftFirst?1:-1)*(-3.8f+7.6f*push+1.5f*(a-push)-1.4f*(b-finish)),
                pull=(a-push)+(b-finish)
            };
        }
        public void Apply(ref Pose pose,float t)
        {
            pose.Climb=this;
            pose.Cup=1;
            pose.Lean=lean+1.2f*Mathx.Sin(t*1.9f);
            pose.X=pose.Lean*1.25f;
            pose.Tilt+=2.1f*Mathx.Sin(t*1.13f)+1.4f*pose.LookX;
            pose.Nod+=7.8f+1.1f*pull;
            pose.LookY=.28f+.68f*pose.LookY;
            pose.Smile+=.2f+.18f*pull;
            pose.Stretch+=.018f*pull;
            pose.Flop+=1.4f*lean+4*pull;
            pose.HatY+=2.2f*pull;
        }
    }
}
