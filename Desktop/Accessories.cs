using System;

namespace Lulu
{
    internal sealed partial class Model
    {
        private const int Ivory=0xfff9e8;
        private static readonly Mesh Berry=Mesh.Globe(28,18,delegate(V p)
        {
            return new V(p.X*(1+.39f*p.Y),p.Y,p.Z);
        },delegate(V p){
            return V.Mix(V.RGB(0xd8264b),V.RGB(0xff7071),.48f+.41f*p.Y)*(1/255f);
        });
        private static readonly Mesh Star=Mesh.Globe(60,16,delegate(V p)
        {
            float point=1+.26f*Mathx.Cos(5*(float)Math.Atan2(p.X,p.Y));
            return new V(p.X*point,p.Y*point,p.Z);
        },delegate(V p){
            return V.Mix(V.RGB(0xffac2a),V.RGB(0xffe572),Mathx.Sat(p.Z+.3f*p.Y))*(1/255f);
        });
        private static readonly Mesh SailorCap=Mesh.Lathe(new float[,]{
            {-6,31,32},{-4,34,34},{1,36,36},{3,38,37},{7,37,35},
            {10,33,32},{11,27,26},{11,0,0}
        },48,18,delegate(V p){
            return V.RGB(p.Y<1?Outfit.SailorNavy:Ivory)*(1/255f);
        });
        // Each ring moves progressively to the right as the tip folds over.
        private static readonly float[,] CapRings={
            {0,37,32,0},{6,37,32,0},{10,32,28,1},{12,23,22,8},{12,15,16,20},
            {10,10,12,31},{6,7,9,38},{0,5,6,42},{-7,1,1,46}
        };
        private static readonly Mesh Stocking=new Mesh(44,26,delegate(float u,float v)
        {
            float a=u*Mathx.Tau;
            float x=Mathx.Sin(a)*Mesh.Curve(CapRings,1,v),z=Mathx.Cos(a)*Mesh.Curve(CapRings,2,v);
            float turn=Mathx.Smooth(.37f,.87f,v)*Mathx.Pi;
            return new V(Mesh.Curve(CapRings,3,v)+x*Mathx.Cos(turn),
                Mesh.Curve(CapRings,0,v)-x*Mathx.Sin(turn),z+14*v*v);
        },delegate(V p){
            return V.Mix(V.RGB(0x7269c6),V.RGB(0xbab0fc),.46f+.38f*p.Z/32)*(1/255f);
        });

        // Decorations live on the same head and torso frames as the clothing.
        // The orange remains an independent, catchable part in every outfit.
        private void Badge(Frame patch)
        {
            if(Skin==Outfit.Sailor)
            {
                const int blue=0x254a7d;
                Dot(patch.Move(0,4,0),2.55f,2.55f,1.1f,blue);
                Dot(patch.Move(0,4,.86f),1.22f,1.22f,.58f,Ivory);
                Dot(patch.Move(0,-1.35f,0),1.27f,4.92f,1.1f,blue);
                Dot(patch.Move(0,.76f,0),4.28f,1.06f,1,blue);
                for(int i=-1;i<=1;i+=2)
                    Dot(patch.Move(i*3.18f,-3.92f,0).RZ(i*29),4.27f,1.46f,1.1f,blue);
            }
            else if(Skin==Outfit.Picnic)
            {
                Part(Berry,patch.Size(5.87f,6.4f,2.38f),0xffffff);
                for(int k=-1;k<=1;k++)
                {
                    Dot(patch.Move(2.6f*k,4.8f,1.6f).RZ(47*k),1.42f,3.23f,1.13f,0x53985b);
                    Dot(patch.Move(2.97f*k,k==0?-2.5f:.42f,2.27f),.68f,.96f,.48f,0xffefbc);
                }
            }
            else Part(Star,patch.Size(5.96f,5.96f,2.46f),0xffffff);
        }

        private void Top(Frame body)
        {
            Part(s.Torso,body,Skin==Outfit.Sailor?0xfffdf4:clothes.Palette.Light);
            for(int i=-1;i<=1;i+=2)
            {
                Frame fold=body.Move(16.6f*i,69,34.47f).RY(i*17).RX(-11).RZ(i*22);
                Part(clothes.Collar,fold.Size(1.14f,.91f,1),Skin==Outfit.Sailor?0x3d6ba7:Ivory);
                if(Skin==Outfit.Sailor)
                    Dot(fold.Move(0,1.5f,3.45f),13,.87f,.69f,Ivory);
                Dot(body.Move(i*3.7f,60,41).RZ(i*34),2.48f,6.75f,2.14f,clothes.Palette.Accent);
            }
            Ball(body.Move(0,65,40.64f),4,4,2.72f,clothes.Palette.Accent);
            Badge(body.Move(-22,62.5f,35.6f).RY(-23).RX(-14).Size(.88f));
        }
        private void Headwear(Frame head)
        {
            Frame top=head.Move(0,45,0);
            switch(Skin)
            {
                case Outfit.Sailor:
                    Part(SailorCap,top.RX(-3),0xffffff);
                    Frame badge=top.Move(0,s.Girl?-1:3,s.Girl?43:37.5f).RX(-6);
                    if(s.Girl)Ball(badge.Move(0,0,-5),6.7f,6.2f,7.5f,0xf6bb56);
                    Ball(badge,8,8,2,0xffd16a);
                    Badge(badge.Move(0,0,2.2f).Size(.82f));
                    break;
                case Outfit.Picnic:
                    Frame beret=top.RZ(-6).Move(-2,2,0);
                    Ball(beret,38,10.6f,36,0xe74960);
                    Ball(beret.Move(0,2,0),37.9f,9.5f,36,0xff6571);
                    for(int i=-2;i<=2;i++)
                        Dot(beret.Move(i*10,3+1.4f*(i%2),35.2f-1.34f*i*i).RZ(10*i),1.38f,1.83f,1.1f,0xffe3aa);
                    Frame flower=head.Move(-32,35,s.Girl?44:33).RY(-22).RZ(13);
                    for(int i=0;i<6;i++)
                        Dot(flower.RZ(i*60).Move(0,7.33f,0),4.25f,6.8f,2.9f,Ivory);
                    Ball(flower.Move(0,0,2.4f),5.48f,5.48f,2.62f,0xffbd29);
                    break;
                case Outfit.Night:
                    Part(Stocking,top,0xffffff);
                    Ball(top,39,5.25f,36,0xfff9e9);
                    Frame pom=top.Move(47,-8,15);
                    Ball(pom,10,10,10,Ivory);
                    for(int i=0;i<6;i++)
                        Dot(pom.RZ(i*60).Move(0,7,0),4.64f,4.96f,5.3f,Ivory);
                    Frame star=top.Move(26,s.Girl?-7:-3,s.Girl?43:31).RY(22).RZ(-14);
                    if(s.Girl)Ball(star.Move(0,0,-5),5.2f,5.2f,7.5f,0xffbb47);
                    Badge(star.Size(1.48f));
                    break;
            }
        }
    }
}
