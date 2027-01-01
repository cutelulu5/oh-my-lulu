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
            {-5.5f,31,32},{-3.5f,34.5f,34.5f},{1.2f,36.5f,36.5f},{3.2f,39.2f,38.2f},
            {7.5f,37.8f,36.2f},{10.2f,33.5f,32.5f},{11.2f,26,25},{11.2f,0,0}
        },48,18,delegate(V p){
            return V.RGB(p.Y<1.2f?Outfit.SailorNavy:Ivory)*(1/255f);
        });
        // Khaki explorer bucket hat with forest-green ribbon band for boy Forest skin.
        private static readonly Mesh ExplorerHat=Mesh.Lathe(new float[,]{
            {-6.8f,45.5f,44.5f},{-5.6f,47.2f,46.2f},{-3.4f,42.8f,41.8f},
            {-1.8f,35.6f,34.8f},{3.0f,34.4f,33.6f},{8.2f,30.2f,29.4f},
            {11.0f,21.5f,21.0f},{11.8f,0,0}
        },56,22,delegate(V p){
            if(p.Y>=-2.2f&&p.Y<=2.8f)return V.RGB(Outfit.ForestGreen)*(1/255f);
            float shade=Mathx.Smooth(-7,10,p.Y);
            return V.Mix(V.RGB(0xc4ab82),V.RGB(0xe2cca4),shade)*(1/255f);
        });
        // Each ring moves progressively to the right as the tip folds over.
        private static readonly float[,] CapRings={
            {0,37,32,0},{6,37,32,0},{10,32,28,1},{12,23,22,8},{12,15,16,20},
            {10,10,12,31},{6,7,9,38},{0,5,6,42},{-7,1,1,46}
        };
        private static Mesh MakeStocking(int dark,int light)
        {
            return new Mesh(44,26,delegate(float u,float v)
            {
                float a=u*Mathx.Tau;
                float x=Mathx.Sin(a)*Mesh.Curve(CapRings,1,v),z=Mathx.Cos(a)*Mesh.Curve(CapRings,2,v);
                float turn=Mathx.Smooth(.37f,.87f,v)*Mathx.Pi;
                return new V(Mesh.Curve(CapRings,3,v)+x*Mathx.Cos(turn),
                    Mesh.Curve(CapRings,0,v)-x*Mathx.Sin(turn),z+14*v*v);
            },delegate(V p){
                return V.Mix(V.RGB(dark),V.RGB(light),.44f+.40f*p.Z/32)*(1/255f);
            });
        }
        private static readonly Mesh OriginalStocking=MakeStocking(0x7269c6,0xbab0fc);
        private static readonly Mesh StarryStocking=MakeStocking(0x2d4170,0x5571ad);
        // Soft curved suspender strap hugging the front torso from waist to shoulder.
        private static readonly Mesh Strap=new Mesh(12,18,delegate(float u,float v)
        {
            float x=(u-.5f)*7.4f;
            float y=54+24.5f*v;
            float z=40.8f-9.8f*v-2.2f*v*v;
            float bow=.9f*Mathx.Sin(u*Mathx.Pi);
            return new V(x,y,z+bow);
        },null);

        // Decorations live on the same head and torso frames as the clothing.
        // The orange remains an independent, catchable part in every outfit.
        private void Badge(Frame patch)
        {
            if(Skin==Outfit.Sailor)
            {
                if(s.Girl)
                {
                    Ball(patch,5.8f,4.9f,2.1f,0xfff6e3);
                    for(int i=-2;i<=2;i++)
                        Dot(patch.Move(i*1.9f,1.4f,1.2f).RZ(-i*16),1.3f,3.6f,.9f,0xf7e1c4);
                    Dot(patch.Move(0,-3.4f,1.1f),3.2f,1.4f,.9f,0x6eb2eb);
                }
                else
                {
                    const int gold=0xf4bd44;
                    Dot(patch.Move(0,4,0),2.55f,2.55f,1.1f,gold);
                    Dot(patch.Move(0,4,.86f),1.22f,1.22f,.58f,Outfit.SailorNavy);
                    Dot(patch.Move(0,-1.35f,0),1.27f,4.92f,1.1f,gold);
                    Dot(patch.Move(0,.76f,0),4.28f,1.06f,1,gold);
                    for(int i=-1;i<=1;i+=2)
                        Dot(patch.Move(i*3.18f,-3.92f,0).RZ(i*29),4.27f,1.46f,1.1f,gold);
                }
            }
            else if(Skin==Outfit.Picnic||(Skin==Outfit.Forest&&s.Girl))
            {
                Part(Berry,patch.Size(5.87f,6.4f,2.38f),0xffffff);
                for(int k=-1;k<=1;k++)
                {
                    Dot(patch.Move(2.6f*k,4.8f,1.6f).RZ(47*k),1.42f,3.23f,1.13f,0x53985b);
                    Dot(patch.Move(2.97f*k,k==0?-2.5f:.42f,2.27f),.68f,.96f,.48f,0xffefbc);
                }
            }
            else if(Skin==Outfit.Forest)
            {
                Ball(patch.RZ(-25),5.6f,3.1f,1.6f,0xffd166);
                Dot(patch.Move(-.5f,0,1.1f).RZ(-25),4.6f,.65f,.6f,0x997324);
            }
            else
            {
                Part(Star,patch.Size(5.96f,5.96f,2.46f),0xffffff);
            }
        }

        private void Crescent(Frame f,float scale,int color)
        {
            for(int i=0;i<7;i++)
            {
                float t=(i/6f-.5f)*2.4f;
                float r=(2.1f-1.15f*Math.Abs(t)/1.2f)*scale;
                Dot(f.Move(-Mathx.Cos(t)*4.2f*scale,Mathx.Sin(t)*4.8f*scale,0),r,r,r*.8f,color);
            }
        }

        private void RibbonBow(Frame f,float scale,int main,int center)
        {
            for(int i=-1;i<=1;i+=2)
                Ball(f.Move(i*5.8f*scale,0,0).RZ(-i*12),6.4f*scale,4.3f*scale,2.8f*scale,main);
            Ball(f.Move(0,0,1.6f*scale),3.1f*scale,3.1f*scale,2.4f*scale,center);
        }

        private void Top(Frame body)
        {
            if(Skin==Outfit.Christmas||Skin==Outfit.SantaCoat)
            {
                Part(clothes.Shirt,body,0xffffff,Dye.Top);
                if(Skin==Outfit.SantaCoat)SantaDetails(body);
                return;
            }
            if(Skin==Outfit.Picnic||Skin==Outfit.Night)
            {
                // Original kept skins (草莓野餐 & 星月晚安) for boy.
                Part(s.Torso,body,clothes.Palette.Light,Dye.Top);
                for(int i=-1;i<=1;i+=2)
                {
                    Frame fold=body.Move(16.6f*i,69,34.47f).RY(i*17).RX(-11).RZ(i*22);
                    Part(clothes.Collar,fold.Size(1.14f,.91f,1),Ivory,Dye.Collar);
                    Dot(body.Move(i*3.7f,60,41).RZ(i*34),2.48f,6.75f,2.14f,clothes.Palette.Accent,Dye.Tie);
                }
                Ball(body.Move(0,65,40.64f),4,4,2.72f,clothes.Palette.Accent,Dye.Tie);
                Badge(body.Move(-22,62.5f,35.6f).RY(-23).RX(-14).Size(.88f));
                return;
            }

            if(Skin==Outfit.Starry)
            {
                Part(clothes.Shirt,body,0xffffff,Dye.Top);
                for(int i=-1;i<=1;i+=2)
                {
                    Frame lapel=body.Move(15.2f*i,70.5f,34.8f).RY(i*17).RX(-11).RZ(i*20);
                    Part(clothes.Collar,lapel.Size(1.06f,.86f,1),Ivory,Dye.Collar);
                }
                Dot(body.Move(0,66.5f,39.8f),3.2f,3.2f,2.1f,0x2a3b69);
                Dot(body.Move(0,60.5f,40.8f),2.6f,5.5f,1.8f,0x2a3b69,Dye.Tie);
                Part(Star,body.Move(0,55.5f,42.2f).Size(3.1f,3.1f,1.5f),0xffffff);
                Part(Star,body.Move(0,47.5f,43.0f).Size(3.1f,3.1f,1.5f),0xffffff);
                return;
            }

            Part(s.Torso,body,clothes.Palette.Light,Dye.Top);
            if(Skin==Outfit.Sailor)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Frame fold=body.Move(16.6f*i,69,34.47f).RY(i*17).RX(-11).RZ(i*22);
                    Part(clothes.Collar,fold.Size(1.16f,.92f,1),0x2c5794,Dye.Collar);
                    Dot(fold.Move(0,1.6f,3.45f),13.2f,.85f,.68f,Ivory);
                    Dot(body.Move(i*4.0f,59.5f,41.2f).RZ(i*32),2.55f,6.8f,2.1f,0xe64f4a,Dye.Tie);
                    Part(Strap,body.Move(i*19.5f,0,0).RY(i*24),0x254c84,Dye.Bottom);
                    Ball(body.Move(i*19.5f,57.5f,39.6f).RY(i*24),3.0f,3.0f,2.2f,0xffd166);
                }
                Ball(body.Move(0,65,40.8f),4.1f,4.1f,2.7f,0xf05e58,Dye.Tie);
                Badge(body.Move(19.5f,63.5f,37.2f).RY(22).RX(-12).Size(.72f));
            }
            else if(Skin==Outfit.Forest)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Frame fold=body.Move(15.6f*i,70.2f,34.4f).RY(i*17).RX(-10).RZ(i*18);
                    Part(clothes.Collar,fold.Size(1.0f,.80f,1),0xf5ebd6,Dye.Collar);
                    Dot(body.Move(i*6.5f,66.2f,38.8f).RY(i*10).RZ(i*40),4.2f,8.2f,2.2f,0xf26b3a,Dye.Tie);
                    Part(Strap,body.Move(i*19.5f,0,0).RY(i*24),0x3d6a43,Dye.Bottom);
                    Ball(body.Move(i*19.5f,57.5f,39.6f).RY(i*24),3.1f,3.1f,2.2f,0xb57a42);
                }
                Ball(body.Move(0,66.2f,40.6f),4.2f,4.0f,2.6f,0xd95224,Dye.Tie);
                Dot(body.Move(0,60.5f,40.8f),6.2f,5.6f,2.2f,0xf26b3a,Dye.Tie);
                Badge(body.Move(9.5f,49.5f,42.5f).RY(11).Size(.95f));
            }
        }

        private void GirlDetail(Frame body)
        {
            if(Skin==Outfit.Forest)
            {
                // Delicate pink pinafore suspender straps for Strawberry Sweetheart Dress.
                for(int i=-1;i<=1;i+=2)
                {
                    Part(Strap,body.Move(i*14.5f,-7.5f,-6.2f).Size(.74f,.80f,.90f).RY(i*22),0xf48998,Dye.Bottom);
                    Ball(body.Move(i*14.8f,47.5f,34.4f).RY(i*22),2.1f,2.1f,1.5f,0xfffdf8);
                }
            }
            else if(Skin==Outfit.Starry)
            {
                Crescent(body.Move(0,69.2f,41.2f),.65f,0xffe07a);
            }
        }

        private void Headwear(Frame head)
        {
            Frame top=head.Move(0,45,0);
            // Original kept skins (草莓野餐 & 星月晚安) share their original headwear.
            if(Skin==Outfit.Picnic)
            {
                Frame beret=top.RZ(-6).Move(-2,2,0);
                Ball(beret,38,10.6f,36,0xe74960);
                Ball(beret.Move(0,2,0),37.9f,9.5f,36,0xff6571);
                for(int i=-2;i<=2;i++)
                    Dot(beret.Move(i*10,3+1.4f*(i%2),35.2f-1.34f*i*i).RZ(10*i),1.38f,1.83f,1.1f,0xffe3aa);
                Frame flower=head.Move(-32,35,s.Girl?44:33).RY(-22).RZ(13);
                for(int i=0;i<6;i++)
                    Dot(flower.RZ(i*60).Move(0,7.33f,0),4.25f,6.8f,2.9f,Ivory);
                Ball(flower.Move(0,0,2.4f),5.48f,5.48f,2.62f,0xffbd29);
                return;
            }
            if(Skin==Outfit.Night)
            {
                Part(OriginalStocking,top,0xffffff);
                Ball(top,39,5.25f,36,0xfff9e9);
                Frame pom=top.Move(47,-8,15);
                Ball(pom,10,10,10,Ivory);
                for(int i=0;i<6;i++)
                    Dot(pom.RZ(i*60).Move(0,7,0),4.64f,4.96f,5.3f,Ivory);
                Frame star=top.Move(26,s.Girl?-7:-3,s.Girl?43:31).RY(22).RZ(-14);
                if(s.Girl)Ball(star.Move(0,0,-5),5.2f,5.2f,7.5f,0xffbb47);
                Badge(star.Size(1.48f));
                return;
            }

            if(!s.Girl)
            {
                switch(Skin)
                {
                    case Outfit.SantaCoat:
                        SantaHat(head);
                        break;
                    case Outfit.Sailor:
                        Part(SailorCap,top.RX(-3),0xffffff);
                        Frame badge=top.Move(0,3.2f,37.8f).RX(-6);
                        Ball(badge,7.6f,7.6f,2.0f,0xffd166);
                        Badge(badge.Move(0,0,2.1f).Size(.78f));
                        break;
                    case Outfit.Forest:
                        Part(ExplorerHat,top.Move(0,-1.2f,0).RX(-2),0xffffff);
                        Frame leaf=top.Move(26,1.2f,24.5f).RY(42).RZ(26);
                        Ball(leaf,7.8f,3.4f,1.8f,0x88c057);
                        Dot(leaf.Move(0,0,1.2f),6.2f,.65f,.6f,0x538234);
                        break;
                    case Outfit.Starry:
                        Part(StarryStocking,top,0xffffff);
                        Ball(top,39,5.25f,36,0xfff9ea);
                        Frame pom=top.Move(47,-8,15);
                        Ball(pom,10,10,10,Ivory);
                        for(int i=0;i<6;i++)
                            Dot(pom.RZ(i*60).Move(0,7,0),4.64f,4.96f,5.3f,Ivory);
                        Crescent(top.Move(23,-1.5f,32.5f).RY(26).RZ(-14),1.45f,0xffe07a);
                        break;
                }
                return;
            }

            // New girl headwear: sit cleanly on Lumei's signature face-framing frill without straw-brim stacking.
            switch(Skin)
            {
                case Outfit.Sailor:
                    // Perky coral-pink sailor bow pinned cleanly on the upper-right of her sky-blue frill,
                    // plus a tiny white pearl accent on the opposite side.
                    RibbonBow(head.Move(34,37.5f,39.5f).RY(28).RZ(-26),1.55f,0xf26d7d,0xd9485c);
                    Ball(head.Move(-35,36.5f,39.5f),4.2f,4.2f,3.0f,0xfffdf8);
                    break;
                case Outfit.Forest:
                    Frame beret=top.Move(-4,3.5f,0).RZ(11);
                    Ball(beret,36.5f,10.5f,34.5f,0xf0687b);
                    Ball(beret.Move(0,2.0f,0),35.5f,9.2f,34.0f,0xff8495);
                    for(int i=-2;i<=2;i++)
                        Dot(beret.Move(i*9.5f,2.5f+1.2f*(i%2),33.2f-1.25f*i*i).RZ(9*i),1.3f,1.7f,1.1f,0xffe6b3);
                    Frame flower=head.Move(34,35.5f,42.5f).RY(26).RZ(-16);
                    for(int i=0;i<6;i++)
                        Dot(flower.RZ(i*60).Move(0,6.6f,0),3.8f,6.0f,2.5f,0xffffff);
                    Ball(flower.Move(0,0,2.2f),4.9f,4.9f,2.4f,0xffbe3b);
                    break;
                case Outfit.Starry:
                    // Lilac ribbon bow + golden stars nestled right onto the lavender lace frill.
                    RibbonBow(head.Move(37,34.5f,39.5f).RY(32).RZ(-32),1.32f,0x8d76d4,0xffe07a);
                    Part(Star,head.Move(-35,36.5f,41.5f).RY(-30).Size(5.0f,5.0f,2.2f),0xffffff);
                    Part(Star,head.Move(-42,25.5f,38.5f).RY(-38).Size(3.4f,3.4f,1.7f),0xffffff);
                    break;
            }
        }
    }
}
