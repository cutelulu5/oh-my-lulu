using System;

namespace Lulu
{
    internal static class Tears
    {
        // The narrow tip points back at the eye. Pale accents are printed on
        // the water, so rotating a drop never changes the facial colours.
        private static readonly Mesh Drop=Mesh.Globe(23,17,delegate(V p)
        {
            float radius=1-.49f*p.Y;
            return new V(p.X*radius,p.Y+.19f*p.Y*p.Y,p.Z*radius);
        },delegate(V p)
        {
            float rim=Mathx.Smooth(.08f,.85f,p.Z);
            V blue=V.Mix(V.RGB(0x3798dc),V.RGB(0x97e9ff),rim);
            float glint=Mathx.Bell((p.X+.38f)/.245f,(p.Y+.14f)/.34f);
            V dye=V.Mix(blue,V.RGB(0xffffff),Mathx.Smooth(.21f,.70f,glint));
            return dye*(1/255f);
        });

        private static V Corner(Frame head,bool girl,int side)
        {
            float x=side*(Eyes.Spacing+Eyes.Radius(girl)*.89f);
            float y=Eyes.Level(girl)-4.2f;
            return head.Point(new V(x,y,Sculpt.Face(x,y)+2.7f));
        }
        public static void Draw(Raster r,Frame head,bool girl,Pose p)
        {
            r.Target=Hit.Cheek;
            for(int side=-1;side<=1;side+=2)
            {
                float size=Mathx.Smooth(.52f,.98f,p.Sad);
                if(size>0)
                {
                    V corner=Corner(head,girl,side);
                    Frame rim=Frame.I.Move(corner.X,corner.Y,corner.Z).RZ(side*71);
                    r.Draw(Drop,rim.Size(2.18f*size,3.5f*size,2.16f*size),0xffffff);
                }
                for(int i=0;i<8;i++)
                {
                    float birth=.36f+.35f*i+(side==1?.067f:0);
                    float age=p.CryTime-birth;
                    bool big=i%2==0;
                    float u=age/(big?.80f:.67f);
                    if(u<=0||u>=1)continue;
                    // Reconstruct the eye at release, then integrate a free
                    // ballistic arc instead of tying a flying tear to the head.
                    Pose at=Motion.Sample(Act.Cry,p.CryClock-age,birth,0,0,0,0,0,0);
                    Frame source=Model.HeadFrame(Model.Root(at),girl,at);
                    V from=Corner(source,girl,side);
                    float dx=side*((big?68:53)+(i%3)*2);
                    float rise=(big?70:34)+(i%3)*6;
                    float fall=big?39:58;
                    float x=from.X+dx*u;
                    float y=from.Y+rise*u-(rise+fall)*u*u;
                    float velocityY=rise-2*(rise+fall)*u;
                    float tilt=(float)Math.Atan2(dx,-velocityY)/Mathx.Rad;
                    float k=Mathx.Smooth(0,.145f,u)*Mathx.Smooth(1,.64f,u)*(girl?.94f:1);
                    float w=(big?4.54f:3.12f)*k;
                    Frame flight=Frame.I.Move(x,y,from.Z+u*17).RZ(tilt);
                    r.Draw(Drop,flight.Size(w,1.76f*w,w),0xffffff);
                }
            }
        }
    }
}
