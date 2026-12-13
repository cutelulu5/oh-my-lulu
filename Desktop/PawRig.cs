using System;

namespace Lulu
{
    // A flexible arm for the cheek gesture. Centre lines are sampled at
    // the original sleeve/arm rings. Keeping each radial section intact
    // avoids pinching at the elbow as the forearm comes up to the chin.
    internal sealed class PawRig
    {
        public readonly Mesh Surface;
        private readonly Mesh rest;
        private readonly V[] centers;
        public Frame Sleeve,Hand;
        // Rest the inside of the paw on the same surface as the smile.
        private static readonly V chin=new V(21.3f,-39.5f,Sculpt.Face(21.3f,-39.5f)+9.4f);
        private static readonly V inner=new V(31,-31,Sculpt.Face(31,-31)+6.5f);
        private static readonly V outer=new V(46,-28.3f,Sculpt.Face(46,-28.3f)+14.8f);

        public PawRig(Mesh source)
        {
            rest=source;
            Surface=new Mesh(source);
            centers=new V[rest.Rows+1];
            for(int j=0;j<=rest.Rows;j++)
            {
                int i=j*(rest.Across+1);
                centers[j]=(rest.Vertices[i].P+rest.Vertices[i+rest.Across/2].P)*.5f;
            }
        }

        private static Frame Along(V origin,V tangent,V right)
        {
            V y=tangent.Unit();
            V x=(right-y*V.Dot(y,right)).Unit();
            return new Frame {O=origin,X=x,Y=y,Z=V.Cross(x,y)};
        }

        public void Lift(Frame arm,Frame body,Frame head,int side,Pose p)
        {
            float cup=p.Cup,nest=p.Nest;
            float arc=4*cup*(1-cup),cross=4*nest*(1-nest);
            // The hand targets travel with the jaw. Route the crossing hand
            // below the smile, in front of the collar, on the way to one side.
            V jaw=new V(chin.X*side,chin.Y,chin.Z);
            V cheek=side<0?inner:outer;
            V palm=V.Mix(jaw,cheek,nest);
            if(side<0)palm+=new V(0,-7.5f,8)*cross;
            else palm+=new V(5,2,3)*cross;
            V bent=V.Mix(new V(35.6f*side,49,42),
                side<0?new V(-13,54,49):new V(45,49,39),nest);
            V elbow=V.Mix(arm.Point(new V(side*2,-22,5)),body.Point(bent),cup)
                +body.Direction(new V(6*side,-5,2))*arc;
            V hand=V.Mix(arm.Point(new V(.49f*side,-38,11.3f)),head.Point(palm),cup)
                +body.Direction(new V(4*side,-12,16))*arc;

            if(p.Climb.Active)
            {
                hand=side<0?p.Climb.LeftPaw:p.Climb.RightPaw;
                elbow=V.Mix(arm.O,hand,.46f)+new V(side*10,-4,1);
            }
            else if(p.Perch>0)
            {
                // The forearms reach forward and the fingers wrap over a
                // fixed ledge. Neither paw is dragged around by the turning head.
                float tap=side<0?p.StepL:p.StepR;
                elbow=V.Mix(elbow,new V(42*side,68+tap*.3f,37),p.Perch);
                hand=V.Mix(hand,new V(31.5f*side,75+tap,61),p.Perch);
            }
            V upper=elbow-arm.O,lower=hand-elbow;
            // Sleeve centrelines have a baked-in 5-unit forward curve.
            float joint=Mathx.Smooth(0,.48f,cup);
            if(p.Climb.Active)
            {
                // Centre the cuff on the curved arm at its 22-unit ring.
                // Undo the sleeve's forward offset before aligning its axis.
                V span=upper*(19.5f/22)+lower*(2.5f/16);
                float length=(float)Math.Sqrt(Math.Max(1,V.Dot(span,span)-5.45f*5.45f));
                Sleeve=Along(arm.O,span*-1,arm.X).RX((float)Math.Atan2(5.45f,length)/Mathx.Rad)
                    .Size(1,length/24,1);
            }
            else
            {
                Sleeve=Along(arm.O,V.Mix(arm.Y,(arm.O-elbow).Unit(),joint),arm.X).RX(11*joint);
                Sleeve=Sleeve.Size(1,Mathx.Lerp(1,1.18f,cup),1);
            }
            V right=arm.X;
            int stride=rest.Across+1;
            for(int j=rest.Rows;j>=0;j--)
            {
                V c=centers[j];
                float d=-c.Y;
                // Integral of a clamped linear ramp gives a continuous tangent
                // across the bend and straight sections at both ends.
                float weight=Mathx.Sat((d-12)/20);
                float forearm=10*weight*weight+Math.Max(0,d-32);
                float a=Math.Max(0,d-forearm)/22;
                float b=Math.Min(16,forearm)/16;
                V pos=arm.O+upper*a+lower*b+upper.Unit()*Math.Min(0,d)+lower.Unit()*Math.Max(0,d-38);
                pos=V.Mix(arm.Point(c),pos,joint);
                V direction=V.Mix(arm.Y,V.Mix(upper*(1/22f),lower*(1/16f),weight)*-1,joint);
                Frame section=Along(pos,direction,right);
                right=section.X;
                for(int i=0;i<stride;i++)
                {
                    int index=j*stride+i;
                    Vertex v=rest.Vertices[index];
                    v.P=section.Point(v.P-c);
                    Surface.Vertices[index]=v;
                }
            }
            Hand=Along(hand,V.Mix(arm.Y,(elbow-hand).Unit(),joint),right);
        }
    }
}
