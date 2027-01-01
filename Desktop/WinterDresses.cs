using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        public bool HasGatheredSkirt {get{return girl&&((Collection&&Style!=Outfit.Puffer)||Style==Outfit.Rose||Style==Outfit.Christmas||Style==Outfit.LaceDress);}}

        private Mesh GatheredSkirt()
        {
            if(Style==Outfit.LaceDress)return LaceSkirt();
            bool velvet=Style==Outfit.Christmas;
            float[,] profile={
                {3,0,0},{4,25,23},{7,40,36},{11,47,41},{16,51,44},
                {24,52,46},{31,50.3f,45},{38,46.7f,42},{43,42.8f,38.4f},
                {45.8f,40.7f,36.7f},{46.8f,38,34.3f},{47,0,0}
            };
            return new Mesh(112,33,delegate(float u,float v){
                float a=u*Mathx.Tau,y=Mesh.Curve(profile,0,v);
                float fold=1.5f*Mathx.Sin(18*a+.48f*Mathx.Cos(5*a)+.91f*v)
                    *Mathx.Smooth(46,37,y)*Mathx.Smooth(5,17,y);
                return new V((Mesh.Curve(profile,1,v)+fold)*Mathx.Sin(a),y+(velvet?6*Mathx.Smooth(15,45,y):0),
                    (Mesh.Curve(profile,2,v)+fold)*Mathx.Cos(a));
            },null);
        }

        private Mesh SkirtBand(float y)
        {
            float h=Style==Outfit.Rose?.52f:1;
            return Mesh.Lathe(new float[,]{
                {y-2.8f*h,39,35},{y-2.3f*h,42.7f,38.4f},{y,41.6f,37.2f},
                {y+2.2f*h,40.6f,36.6f},{y+2.8f*h,38,34}
            },72,12,null);
        }

        // Sew the straps directly onto the blouse, including the back. At
        // grazing angles a separate, flat strip would lift off the shoulder.
        private static Print VelvetStraps()
        {
            using(var cloth=new Bitmap(960,320,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Color.White);
                for(int x=240;x<960;x+=480)
                for(int layer=0;layer<8;layer++)
                {
                    using(var pen=Paint.Stroke(Paint.C(layer==0?0x85202a:0xbd3435,layer==0?255:65),40-4*layer))
                        for(int i=-1;i<=1;i+=2)
                            g.DrawBezier(pen,x+i*165,73,x+i*140,163,x+i*129,277,x,277);
                }
                g.Flush();
                return new Print(cloth);
            }
        }

        private static Mesh SilkTail()
        {
            // A folded strip with a reverse side and a curled hem.
            return new Mesh(24,16,delegate(float u,float v){
                float a=u*Mathx.Tau,x=2.4f*Mathx.Sin(a)*(1.09f-.3f*v);
                return new V(x,v*14.5f+.21f*x,2.6f*v+.76f*Mathx.Cos(v*5.8f)+.92f*Mathx.Cos(a));
            },null);
        }

        private void DressFabric()
        {
            bool velvet=Style==Outfit.Christmas;
            if(Style==Outfit.LaceDress)LaceFabric();
            else GatheredFabric(velvet);
            BodiceFabric(velvet);
        }

        private void GatheredFabric(bool velvet)
        {
            int seam=velvet?0x701d29:0xb97879,bright=velvet?0xd64d49:0xf7c8bc;
            Leg.Pattern(delegate(float u,float v){
                return Cloth(seam,bright,.44f+.16f*Mathx.Cos(11*u*Mathx.Tau+v));
            });
            Hem.Pattern(delegate(float u,float v){
                return Cloth(seam,bright,.32f+.27f*Mathx.Sin(v*Mathx.Pi)+.11f*Mathx.Sin(11*u*Mathx.Tau));
            });
            Pants.Pattern(delegate(float u,float v){
                float a=u*Mathx.Tau;
                float gather=Mathx.Sin(18*a+.48f*Mathx.Cos(5*a)+.91f*v);
                float fold=.58f+.21f*gather+.09f*Mathx.Sin(9*a+.4f*v)+.06f*Mathx.Cos(31*a-v);
                float light=fold-.32f*Mathx.Smooth(.40f,.17f,v)-.32f*Mathx.Smooth(.69f,.85f,v);
                light+=.12f*Mathx.Cos(35*a+v)*Mathx.Bell((v-.7f)/.12f,0);
                return Cloth(seam,bright,light);
            });
            Waist.Pattern(delegate(float u,float v){return Cloth(seam,bright,.21f+.52f*Mathx.Sin(v*Mathx.Pi));});
        }

        private void BodiceFabric(bool velvet)
        {
            int shade=velvet?0xe1c6b6:Palette.Shade;
            if(velvet)Shirt.Print=VelvetStraps();
            Shirt.Pattern(delegate(float u,float v){
                float fold=Mathx.Sin(13*u*Mathx.Tau+.8f*v);
                return Cloth(shade,Palette.Light,.84f+.08f*fold-.23f*Mathx.Smooth(.38f,.83f,v));
            });
            Sleeve.Pattern(delegate(float u,float v){
                float fold=.12f*Mathx.Cos(9*u*Mathx.Tau+.87f*v);
                return Cloth(shade,Palette.Light,.64f+fold+.18f*Mathx.Sin(v*Mathx.Pi));
            });
            Cuff.Pattern(delegate(float u,float v){
                if(Style==Outfit.LaceDress)return Cloth(0xe4bba7,0xfffcf4,.75f+.25f*Mathx.Sin(11*u*Mathx.Tau));
                return Cloth(shade,velvet?0xfffcf4:0xfbd2c4,.55f+.25f*Mathx.Sin(11*u*Mathx.Tau));
            });
            Collar.Pattern(delegate(float u,float v){
                return Cloth(0xe4bdab,0xfff9ed,.28f+.72f*Mathx.Sin(v*Mathx.Pi));
            });
            Tie.Pattern(delegate(float u,float v){
                return Cloth(0xe1b89d,0xfffaec,.52f+.34f*Mathx.Cos(u*Mathx.Tau)+.1f*Mathx.Cos(v*5.8f));
            });
        }
    }

    internal sealed partial class Model
    {
        private void DressDetails(Frame body)
        {
            if(Skin==Outfit.LaceDress)
            {
                LaceDetails(body);
                return;
            }
            if(Skin==Outfit.Christmas)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Frame pin=body.Move(i*19.6f,54,32).RY(i*28);
                    Dot(pin.Move(i*1.6f,6,1).RZ(i*13),2.7f,6,1.7f,0x2d694e);
                    Dot(pin.Move(-i*2.8f,4.2f,1).RZ(i*51),2.2f,5.1f,1.65f,0x438059);
                    Dot(pin.Move(i*4.4f,3.85f,1.9f),2.2f,2.25f,2,0xc33c32);
                    Dot(pin.Move(i*2.6f,-.2f,1.8f),4.2f,4.2f,3.1f,0xeac7a4);
                    Dot(pin.Move(-i*3.3f,1,2.6f),4.4f,4.4f,3.2f,0xfff4db);
                }
                return;
            }

            for(int i=-1;i<=1;i+=2)
            {
                Frame peterPan=body.Move(i*16,71.5f,29.8f).RY(i*20).RX(-12).RZ(i*14);
                Part(clothes.Collar,peterPan.Size(1.13f,1.24f,1),0xffffff,Dye.Collar);
                Frame bow=body.Move(0,68,36.2f).RZ(i*15).Move(i*6.3f,0,0).RY(i==1?0:180);
                Part(clothes.Bow,bow.Size(6.4f,3.9f,2.9f),0xffffff,Dye.Tie);
                Part(clothes.Tie,body.Move(i*9,51.6f,35.1f).RZ(i*22).Size(1.36f,1.15f,1),0xffffff,Dye.Tie);
            }
            Ball(body.Move(0,68,38.7f),3.8f,3.9f,2.8f,0xffefdc);
            Frame button=body.Move(0,53,35.2f);
            Dot(button,2.95f,2.95f,.87f,0xbc7774);
            Dot(button.Move(0,0,.46f),2.46f,2.46f,.9f,0xffeee0);
            for(int i=-1;i<=1;i+=2)Dot(button.Move(0,0,1.36f).RZ(i*45),.36f,1.38f,.27f,0xac7268);

            // The tiny embroidered sprout and saucer echo the hat.
            Frame patch=body.Move(-20.7f,56,29.7f).RY(-30);
            Dot(patch,5.45f,2.1f,1.2f,0xb37455);
            Dot(patch.Move(0,.36f,.42f),5,1.7f,1.25f,0xffe3af);
            Dot(patch.Move(0,2.77f,1.2f),3.52f,3.63f,1.5f,0xe59c40);
            for(int i=-1;i<=1;i+=2)
                Dot(patch.Move(i*1.24f,7.4f,1.65f).RZ(-i*39),.96f,1.9f,.8f,0x967340);
        }
    }
}
