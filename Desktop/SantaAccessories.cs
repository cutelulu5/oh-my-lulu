using System;

namespace Lulu
{
    internal sealed partial class Model
    {
        // These garments are rigid in the head or body frame. Keep their
        // meshes shared, and only build them when the coat is first worn.
        private static class Santa
        {
            private const int Cream=0xfff9ef,Green=0x24603d;
            // Height, radii, centre X/Z and the angle of the folded cap.
            // The front recedes behind the tangerine as the tip bends over.
            private static readonly float[,] cap={
                {41,32,28,0,0,0},{45,38,34,0,0,0},{51,36,22,1,-7,0},
                {56,30,16,4,-15,7},{59,23,12,10,-17,21},{62,15,12,20,-16,45},
                {61,11,10,31,-12,85},{57,8,9,41,-5,121},{52,6,6,47,-2,147},
                {47,0,0,51,0,157}
            };
            public static readonly Mesh Hat=new Mesh(64,36,delegate(float u,float v){
                float a=u*Mathx.Tau,angle=Mesh.Curve(cap,5,v)*Mathx.Rad;
                float fold=Mathx.Sin(7*a+2.8f*v)*Mathx.Sin(Mathx.Pi*v);
                float x=(Mesh.Curve(cap,1,v)+fold)*Mathx.Sin(a);
                float px=Mesh.Curve(cap,3,v)+x*Mathx.Cos(angle),py=Mesh.Curve(cap,0,v)-x*Mathx.Sin(angle);
                float z=Mesh.Curve(cap,4,v)+(Mesh.Curve(cap,2,v)+fold)*Mathx.Cos(a);
                return new V(px,py,z);
            },delegate(V p){
                float light=.55f+.16f*Mathx.Sin(p.X*.28f+p.Y*.19f)+.26f*(p.Y-55)/10;
                light-=.48f*Mathx.Bell((p.X-25+.72f*(p.Y-60))/7,(p.Y-56)/9);
                return Wardrobe.Cloth(0x891922,0xe84839,light);
            });
            public static readonly Mesh Brim=new Mesh(128,16,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Tau;
                float fluff=.43f*Mathx.Sin(23*a+.6f*Mathx.Sin(5*a))+.2f*Mathx.Cos(39*a);
                float r=(6.4f+fluff)*Mathx.Cos(b);
                return new V((35+r)*Mathx.Sin(a),43.1f+3.3f*Mathx.Cos(2*a)-1.4f*Mathx.Sin(a)
                    +(5.7f+fluff)*Mathx.Sin(b),(32+r)*Mathx.Cos(a));
            },delegate(V p){
                float light=.64f+.33f*Mathx.Sin(.25f*(p.Y-42))+.065f*Mathx.Cos(2*p.X);
                return Wardrobe.Cloth(0xd7ad9b,Cream,light);
            });
            public static readonly Mesh Pom=Mesh.Globe(40,24,delegate(V p){
                return p*(1+.024f*Mathx.Cos(16*p.X)*Mathx.Sin(18*p.Y+11*p.Z));
            },delegate(V p){
                float light=.66f+.35f*p.Y-.16f*p.X+.11f*p.Z+.035f*Mathx.Sin(21*p.Y+17*p.X)*Mathx.Cos(15*p.Z);
                return Wardrobe.Cloth(0xd7aa99,0xfffdf8,light);
            });

            // Two soft rolls of striped knitting. The lower edge droops
            // over the strap and the loose end sits on top of the coat.
            public static readonly Mesh Scarf=new Mesh(176,24,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Tau,h=Mathx.Sin(b);
                float roll=8.6f-1.6f*Mathx.Bell(h/.24f,0)+.27f*Mathx.Sin(77*a);
                float r=roll*Mathx.Cos(b);
                return new V((41.4f+r)*Mathx.Sin(a),70.5f-3.3f*Mathx.Cos(a)+3.6f*Mathx.Sin(a)+8.4f*h,
                    (36.8f+r)*Mathx.Cos(a));
            },null);
            public static readonly Mesh End=Mesh.Globe(64,36,delegate(V p){
                float x=Mathx.SignedPow(p.X,.36f),y=Mathx.SignedPow(p.Y,.6f);
                float z=2.4f*Mathx.SignedPow(p.Z,.36f)-1.5f*x*x+.18f*Mathx.Cos(21*x);
                return new V(10.3f*x,12.3f*y+.45f*x*x,z);
            },delegate(V p){
                float light=.7f+.09f*Mathx.Cos(2*p.X)+.23f*Mathx.Smooth(-1,2,p.Z);
                light-=.38f*Mathx.Smooth(5,11,p.Y);
                return Math.Abs(p.Y-.3f)<3.8f?Wardrobe.Cloth(0xe6c7aa,Cream,light):
                    Wardrobe.Cloth(0x10351e,Green,light);
            });
            static Santa()
            {
                Scarf.Pattern(delegate(float u,float v){
                    float a=u*Mathx.Tau,h=Mathx.Sin(v*Mathx.Tau);
                    float light=.46f+.49f*Mathx.Sin(Math.Abs(h)*Mathx.Pi)+.08f*Mathx.Sin(77*a);
                    return Mathx.Cos(11*a)>.06f?Wardrobe.Cloth(0x102e20,Green,light):
                        Wardrobe.Cloth(0xcfb199,Cream,light);
                });
            }
        }

        private void SantaHat(Frame head)
        {
            Part(Santa.Hat,head,0xffffff);
            Part(Santa.Brim,head,0xffffff);
            Part(Santa.Pom,head.Move(50,49,1).Size(12.5f),0xffffff);
        }

        private void SantaDetails(Frame body)
        {
            Part(Santa.Scarf,body,0xffffff,Dye.Scarf);
            Frame end=body.Move(20.4f,53,41.8f).RY(22).RX(-14).RZ(4);
            Part(Santa.End,end,0xffffff,Dye.Scarf);
            for(int j=-3;j<=3;j++)
                Dot(end.Move(j*2.9f,-13.3f+.08f*j*j,.4f-.13f*j*j).RZ(j*4),1.52f,4.7f,1.45f,0xfff8e8);
            for(int j=0;j<2;j++)
            {
                Frame button=body.Move(0,43+j*11.4f,45-j*2.3f).RX(-13);
                Ball(button,4.35f,4.35f,1.6f,0x98231e);
                Ball(button.Move(0,.48f,.74f),3.92f,3.92f,1.58f,0xffc453);
                Ball(button.Move(0,.48f,1.72f),2.66f,2.66f,.88f,0x942b20);
                Dot(button.Move(-1.92f,2.97f,1.86f).RZ(34),1.32f,.61f,.47f,0xfff8c9);
            }

            Frame bag=body.Move(-33.8f,46.5f,41.2f).RY(-23).RZ(-9).Size(.92f);
            Ball(bag,13,13.7f,7.2f,0xd59b57);
            Ball(bag.Move(0,-1.1f,1.5f),12.45f,12.4f,7.8f,0xffefd1);
            Ball(bag.Move(0,-2.4f,2.6f),12,10.6f,7.4f,0xfff9ea);
            for(int side=-1;side<=1;side+=2)
            {
                Dot(bag.Move(side*11.1f,2.3f,1.9f),3.7f,4.8f,4.5f,0x729044);
                Dot(bag.Move(side*4.15f,1.95f,9.1f),1.18f,1.69f,1,0x442820);
                Dot(bag.Move(side*4.15f-.27f,2.58f,10),.38f,.38f,.25f,0xfffcf8);
                Dot(bag.Move(side*6.82f,-1.2f,8.56f).RY(side*29),2.12f,1.57f,.56f,0xf7a8a1);
            }
            Dot(bag.Move(0,-.16f,9.96f),1.6f,1.08f,.88f,0xe89b58);
            Dot(bag.Move(0,13.7f,0),2.12f,2.4f,2.1f,0xfff3d6);
        }
    }
}
