using System;

namespace Lulu
{
    internal sealed partial class Model
    {
        private Mesh walkingFoot;
        private bool LongRoll { get { return Skin==Outfit.Scarf||Skin==Outfit.Pajamas; } }
        private bool Rolled { get { return LongRoll||Skin==Outfit.Overalls||Skin==Outfit.Knit; } }
        private float CuffHeight {get{return LongRoll?6.2f:Rolled?7.1f:9.5f;}}

        // The sole follows the floor, the ankle only part of the swing.
        // Use that same ankle for both the top of the foot and the cuff.
        private static Frame WalkingAnkle(V hip,V contact,float turn)
        {
            V up=V.Mix(Frame.I.Y,(hip-contact).Unit(),.45f).Unit();
            V forward=V.Cross(Frame.I.RY(turn).X,up).Unit();
            return new Frame{O=contact,X=V.Cross(up,forward),Y=up,Z=forward};
        }

        private static Frame Shin(Frame ankle,float height)
        {
            return new Frame{O=ankle.O+ankle.Y*height,X=ankle.X,Y=ankle.Z,Z=ankle.Y*(-1)};
        }

        private static Frame BlendPose(Frame a,Frame b,float t)
        {
            return new Frame{O=V.Mix(a.O,b.O,t),X=V.Mix(a.X,b.X,t),
                Y=V.Mix(a.Y,b.Y,t),Z=V.Mix(a.Z,b.Z,t)};
        }

        private static Frame WalkingLeg(Frame leg,Frame end,float walk,float width,float depth)
        {
            Frame bent=end.Size(width,depth,1);
            bent.O=leg.O;
            bent.Z=end.O-leg.O;
            return BlendPose(leg,bent,walk);
        }

        private Mesh WalkingFoot(Mesh shoe,Frame sole,Frame ankle,Frame end,float walk)
        {
            if(walkingFoot==null)walkingFoot=new Mesh(shoe);
            Frame shin=ankle.Size(s.Girl?12.8f:14.2f,s.Girl?11.7f:12.4f,s.Girl?13.2f:14.4f);
            if(!s.Girl)shin.Y=(end.O-ankle.O)*(12.4f/CuffHeight);
            int stride=shoe.Across+1;
            for(int i=0;i<shoe.Vertices.Length;i+=stride)
            {
                float y=shoe.Vertices[i].P.Y;
                Frame ring=BlendPose(sole,shin,walk*Mathx.Smooth(-.2f,.93f,y));
                for(int j=i;j<i+stride;j++)
                {
                    Vertex v=shoe.Vertices[j];
                    v.P=ring.Point(v.P);
                    walkingFoot.Vertices[j]=v;
                }
            }
            return walkingFoot;
        }
    }

    internal sealed partial class Wardrobe
    {
        private Mesh moving;

        // Transform each ankle ring into the garment's (non-uniformly scaled)
        // coordinate system, leaving the upper print and attachments in place.
        private static V Local(V v,Frame axes)
        {
            return new V(V.Dot(v,axes.X),V.Dot(v,axes.Y),V.Dot(v,axes.Z));
        }
        private static Frame LocalEnd(Frame end,Frame axes)
        {
            return new Frame{O=Local(end.O-axes.O,axes),X=Local(end.X,axes),
                Y=Local(end.Y,axes),Z=Local(end.Z,axes)};
        }

        public Mesh WalkingCut(Mesh source,Frame body,Frame left,Frame right,float walk)
        {
            if(moving==null)moving=new Mesh(Pants){Print=Pants.Print};
            body.X=body.X*(1/V.Dot(body.X,body.X));
            body.Y=body.Y*(1/V.Dot(body.Y,body.Y));
            body.Z=body.Z*(1/V.Dot(body.Z,body.Z));
            left=LocalEnd(left,body);right=LocalEnd(right,body);
            Array.Copy(source.Vertices,moving.Vertices,source.Vertices.Length);

            // StandingCut makes two trouser openings below pattern height 37.
            // Keep the centre seams attached to the waist. The adjacent columns
            // on each half wrap a complete circle, including the inner fold.
            int stride=Pants.Across+1,half=Pants.Across/2;
            int top=(int)Math.Ceiling((37-3)*Pants.Rows/88f);
            float span=88f*top/Pants.Rows-3;
            float hem=Style==Outfit.Puffer?16:18.5f;
            for(int col=1;col<Pants.Across;col++)
            {
                if(col==half)continue;
                float a=Mathx.Tau*(col/(float)Pants.Across-.5f);
                Frame end=col<half?left:right;
                float theta=Mathx.Tau*(Math.Abs(col-half)-1)/(half-2);
                V radial=end.X*(-Math.Sign(a)*Mathx.Cos(theta))+end.Y*Mathx.Sin(theta);
                V seat=Pants.Vertices[top*stride+col].P;
                V normal=new V(Mathx.Sin(a),0,Mathx.Cos(a));
                for(int row=0;row<top;row++)
                {
                    int i=row*stride+col;
                    V p=source.Vertices[i].P;
                    float h=3+88f*row/Pants.Rows;
                    float t=Mathx.Sat((h-6)/span);
                    float fold=Mathx.Smooth(6,3,h);
                    V ring=end.O+radial*(hem-fold*6)-end.Z*(fold*3);
                    V drape=V.Mix(ring,seat,Mathx.Smooth(0,1,t));
                    drape+=V.Mix(radial,normal,t)*(11*t*(1-t));
                    // The apron front hangs loose over the moving legs.
                    float loose=Style==Outfit.Apron?Mathx.Smooth(24,9,h):Mathx.Smooth(40,14,h);
                    V cloth=V.Mix(p,drape,loose);
                    cloth.Y=Mathx.Lerp(ring.Y,seat.Y,t);
                    moving.Vertices[i].P=V.Mix(p,cloth,walk);
                }
            }
            return moving;
        }
    }
}
