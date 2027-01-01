using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        // Knit the stripes directly into the roll and the hanging ends.
        private Print ScarfPrint(bool hanging)
        {
            int w=hanging?96:1024,h=hanging?256:32;
            using(var image=new Bitmap(w+1,h+1,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(image))
            {
                int blue=Tag(Dye.Scarf,Palette.Accent);
                g.Clear(Ink(Tag(Dye.Stripe,Cream)));
                if(hanging)
                {
                    int band=girl?49:55;
                    for(int y=girl?band:0;y<h;y+=2*band)Strip(g,blue,0,y,w+1,band);
                    for(int x=0;x<w;x+=6)
                    {
                        Strip(g,ThreadShadow,x,0,1,h+1,27);
                        Strip(g,ThreadLight,x+1,0,1,h+1,59);
                    }
                }
                else
                {
                    for(int x=32;x<w;x+=128)Strip(g,blue,x,0,64,h+1);
                    for(int x=0;x<w;x+=8)
                    {
                        Strip(g,ThreadShadow,x,0,1,h+1,36);
                        Strip(g,ThreadLight,x+2,0,1,h+1,65);
                    }
                }
                g.Flush();
                return new Print(image,true);
            }
        }
        private Mesh StripedRoll()
        {
            var roll=new Mesh(128,20,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Tau;
                float r=7.6f*Mathx.Cos(b),z=girl?34:37;
                return new V((z+5+r)*Mathx.Sin(a),75.5f-1.3f*Mathx.Cos(a)-4.2f*Mathx.Cos(a)*Mathx.Cos(a)+7.6f*Mathx.Sin(b),(z+r)*Mathx.Cos(a));
            },null);
            roll.Print=ScarfPrint(false);
            roll.Print.MakeAreas=delegate{return Marked(delegate{return ScarfPrint(false);});};
            roll.Pattern(delegate(float u,float v){
                float light=.54f+.34f*Mathx.Cos(v*Mathx.Tau)+.12f*Mathx.Sin(v*Mathx.Tau);
                return Cloth(0xa6b9d4,0xffffff,light-.16f*Mathx.Sin(2*u*Mathx.Tau));
            });
            return roll;
        }
        private Mesh StripedEnd()
        {
            var end=new Mesh(44,28,delegate(float u,float v){
                float a=u*Mathx.Tau;
                float x=(girl?7.25f:8)*Mathx.SignedPow(Mathx.Sin(a),.53f);
                float z=3.1f*Mathx.SignedPow(Mathx.Cos(a),.55f)-.014f*x*x;
                float d=(girl?42-10*v:48-15*v)-6*Mathx.Smooth(.67f,1,v);
                return new V(x,35+34*v+.02f*x*x,d+z+1.8f*Mathx.Sin(Mathx.Pi*v));
            },null);
            end.Print=ScarfPrint(true);
            end.Print.MakeAreas=delegate{return Marked(delegate{return ScarfPrint(true);});};
            end.Pattern(delegate(float u,float v){
                float light=.71f+.25f*Mathx.Cos(Mathx.Tau*u)-.49f*Mathx.Smooth(.67f,1,v);
                return Cloth(0xa6b9d4,0xfffefd,light);
            });
            return end;
        }

        public float Front(float x,float y)
        {
            float[,] profile=CutProfile;
            float t=(y-3)/88,ratio=x/Mesh.Curve(profile,0,t);
            return Mesh.Curve(profile,1,t)*(float)Math.Sqrt(Math.Max(0,1-ratio*ratio));
        }
    }

    internal sealed partial class Model
    {
        private static class Trims
        {
            // Reuse shaded pieces for the small hardware and soft cloth trims.
            public static readonly Mesh Pearl=Mesh.Globe(30,18,null,delegate(V p){
                float l=.42f+.4f*p.Z+.26f*p.Y-.15f*p.X;
                return Wardrobe.Cloth(0xbbafae,0xffffff,l);
            });
            public static readonly Mesh Flap=Mesh.Globe(40,26,delegate(V p){
                return new V(Mathx.SignedPow(p.X,.49f),Mathx.SignedPow(p.Y,.55f),Mathx.SignedPow(p.Z,.57f));
            },delegate(V p){
                float l=.5f+.35f*p.Z+.21f*p.Y-.1f*p.X;
                return Wardrobe.Cloth(0xb59992,0xffffff,l);
            });
            public static readonly Mesh Loop=Mesh.Globe(32,20,delegate(V p){
                float x=Mathx.SignedPow(p.X,.66f),fold=1+.4f*x;
                return new V(x,p.Y*fold,p.Z*(1-.67f*Mathx.Bell((x+.46f)/.69f,p.Y/.29f)));
            },delegate(V p){
                float l=.33f+.55f*Math.Abs(p.Z)+.17f*p.Y+.17f*p.X;
                return Wardrobe.Cloth(0xba827f,0xffffff,l);
            });
            // Narrow piping follows the actual superellipsoid of the bag.
            public static readonly Mesh Piping=new Mesh(100,8,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Tau;
                float x=.928f*Mathx.SignedPow(Mathx.Sin(a),.49f);
                float y=.924f*Mathx.SignedPow(Mathx.Cos(a),.55f);
                float z=Mathx.Pow(1-Mathx.Pow(Math.Abs(x),2/.49f)-Mathx.Pow(Math.Abs(y),2/.55f),.285f);
                float swell=1+.014f*Mathx.Cos(b);
                return new V(x*swell,y*swell,z+.044f*Mathx.Sin(b));
            },delegate(V p){return Wardrobe.Cloth(0xc5a26f,0xfff7dc,.57f+.22f*p.Y-.12f*p.X);});
            public static readonly Mesh Ribbon=new Mesh(28,14,delegate(float u,float v){
                float a=u*Mathx.Tau;
                float x=Mathx.SignedPow(Mathx.Sin(a),.58f);
                float r=1-.26f*v;
                float hem=.11f*x+.054f*x*x;
                return new V(x*r,2*v-1+hem,(.54f*Mathx.Cos(a)+.13f*x*x+.25f*Mathx.Sin(v*Mathx.Pi))*r);
            },delegate(V p){
                float light=.58f+.37f*Math.Abs(p.Z)-.21f*p.Y-.13f*p.X*p.X;
                return Wardrobe.Cloth(0x985f53,0xfffdfc,light);
            });
            // A flat, curved collar rests against the shoulders behind
            // the bonnet. Its inside edge is tucked into the shirt.
            public static readonly Mesh Bib=new Mesh(84,18,delegate(float u,float v){
                float a=Mathx.Tau*u,b=Mathx.Tau*v;
                float f=.74f+.26f*Mathx.Cos(b),front=Mathx.Cos(a);
                return new V(f*Mathx.Sin(a),.86f*Mathx.Sin(b)-.52f*front*front-.22f*Mathx.Cos(b),f*front);
            },delegate(V p){
                return Wardrobe.Cloth(0xbfa594,0xfffdf7,.81f+.20f*p.Y-.1f*p.X);
            });
            public static readonly Mesh CheckedLoop=Gingham(Loop);
            public static readonly Mesh CheckedEnd=Gingham(Ribbon);
            private static Mesh Gingham(Mesh cloth)
            {
                var checkedCloth=new Mesh(cloth);
                for(int i=0;i<cloth.Vertices.Length;i++)
                {
                    V p=cloth.Vertices[i].P;
                    float warp=Mathx.Smooth(-.45f,.45f,Mathx.Cos(11.3f*p.X));
                    float weft=Mathx.Smooth(-.45f,.45f,Mathx.Cos(9*p.Y));
                    V color=V.Mix(new V(1,.93f,.86f),new V(.61f,.47f,.49f),.5f*(warp+weft));
                    checkedCloth.Vertices[i].Tint=new V(cloth.Vertices[i].Tint.X*color.X,cloth.Vertices[i].Tint.Y*color.Y,cloth.Vertices[i].Tint.Z*color.Z);
                }
                return checkedCloth;
            }
            public static readonly Mesh Jersey=Neckband(true,false),Track=Neckband(false,false),Quilt=Neckband(false,true);
            // The collar curves up to the shoulders and tucks under the
            // chin. The ribbing and padded seams travel with the neckline.
            private static Mesh Neckband(bool knitted,bool padded)
            {
                int repeat=knitted?72:padded?18:0;
                var band=new Mesh(knitted?288:144,20,delegate(float u,float v){
                    float a=u*Mathx.Tau,b=v*Mathx.Tau,c=Mathx.Cos(a);
                    float rim=Mathx.SignedPow(Mathx.Cos(b),padded?.64f:.51f);
                    float seam=padded?.035f*Mathx.Pow(.5f+.5f*Mathx.Cos(a*repeat),9):0;
                    float f=.84f+.16f*rim-seam;
                    float rise=(1-c*c)*(padded?.35f:1.04f)-.32f*c;
                    return new V(f*Mathx.Sin(a),Mathx.SignedPow(Mathx.Sin(b),.69f)+rise,f*c*(c<0?.9f:1));
                },null);
                band.Pattern(delegate(float u,float v){
                    float a=u*Mathx.Tau,b=v*Mathx.Tau,c=Mathx.Cos(a);
                    float valley=.5f+.5f*Mathx.Cos(repeat*a);
                    float yarn=knitted?.29f*valley:padded?.33f*Mathx.Pow(valley,9):0;
                    float l=.62f+.24f*Mathx.Cos(b)+.14f*Mathx.Sin(b)-.14f*(1-c*c);
                    return Wardrobe.Cloth(padded?0x834940:0xb29b85,0xffffff,l-yarn);
                });
                return band;
            }
            public static readonly Mesh Band=new Mesh(88,18,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Tau;
                float f=.86f+.14f*Mathx.Cos(b);
                return new V(f*Mathx.Sin(a),Mathx.Sin(b)-.25f*Mathx.Cos(a),f*Mathx.Cos(a));
            },delegate(V p){
                float l=.72f+.17f*p.Y+.13f*p.Z-.1f*p.X;
                return Wardrobe.Cloth(0xb7a7a2,0xffffff,l);
            });
        }
        private void Bead(Frame f,float x,float y,float z,int color,Dye area=Dye.None)
        {
            Part(Trims.Pearl,f.Size(x,y,z),color,area);
        }
        // Use the actual draped surface to anchor centre-front fasteners.
        private static Frame Placket(Frame body,Mesh garment,float y)
        {
            float row=(y-3)*garment.Rows/88;
            int j=(int)row,stride=garment.Across+1;
            int i=j*stride+garment.Across/2;
            V a=garment.Vertices[i].P,b=garment.Vertices[i+stride].P;
            V point=V.Mix(a,b,row-j);
            return body.Move(0,point.Y,point.Z+.35f).RX((float)Math.Atan2(b.Z-a.Z,b.Y-a.Y)/Mathx.Rad);
        }
        private void SewButton(Frame pin,float radius,int color)
        {
            bool rain=s.Girl&&Skin==Outfit.Rain;
            Bead(pin,radius+.42f,radius+.42f,1.5f,rain?0x75afdd:0xc79870,Dye.Button);
            Bead(pin.Move(0,0,.8f),radius,radius,1.5f,color,Dye.Button);
            Bead(pin.Move(0,0,1.6f),radius*.74f,radius*.74f,.74f,color,Dye.Button);
            if(!rain)for(int i=-1;i<=1;i+=2)
                Dot(pin.Move(i*radius*.29f,0,2.25f),radius*.13f,radius*.16f,.21f,0x986440,Dye.Button);
        }

        private void Schoolbag(Frame body,float up)
        {
            Frame bag=body.Move(0,clothes.AtHeight(48,up)+(s.Girl?9:12.5f)*up,s.Girl?-38:-40).RY(180).RX(-12)
                .Size(1+(s.Girl?.10f:.344f)*up,1+(s.Girl?-.065f:.18f)*up,1);
            int green=clothes.Palette.Accent;
            Part(Trims.Band,bag.Move(0,23,4).RX(90).Size(9,2.3f,8),green,Dye.Bag);
            Part(Trims.Flap,bag.Size(28,25,12),0x70aa8d,Dye.Bag);
            Part(Trims.Flap,bag.Move(0,0,2).Size(28,25,12),green,Dye.Bag);
            Part(Trims.Piping,bag.Move(0,0,2.23f).Size(28,25,12),0xc2d2a1,Dye.Bag);
            Part(Trims.Flap,bag.Move(0,-6,13).Size(20,12,5),0xcb9940,Dye.Pocket);
            Part(Trims.Flap,bag.Move(0,-5,14).Size(19.6f,11.6f,5),0xffde82,Dye.Pocket);
            Part(Trims.Piping,bag.Move(0,-5,14.24f).Size(19.6f,11.6f,5),0xffe8ad,Dye.Pocket);
            Part(Trims.Flap,bag.Move(0,-3,18.7f).Size(17,.6f,.45f),0xb88d49,Dye.Pocket);
            Part(Trims.Flap,bag.Move(0,-2,18.7f).Size(17,.38f,.45f),Ivory,Dye.Pocket);
            Frame pull=bag.Move(-13,-5,19.6f).RZ(-9);
            Part(Trims.Flap,pull.Size(1.45f,3.5f,.8f),Ivory,Dye.Pocket);
            Bead(pull.Move(0,-1.9f,.78f),.66f,.81f,.32f,0xaf7f44,Dye.Pocket);
        }

        private void SoftBow(Frame knot,int color,float width,Dye area=Dye.Tie)
        {
            for(int i=-1;i<=1;i+=2)
            {
                Frame half=knot.RZ(i*8).Move(i*width,0,0).Size(i,1,i);
                Part(Skin==Outfit.Knit?Trims.CheckedLoop:Trims.Loop,half.Size(width,width*.66f,3.3f),color,area);
                Frame tail=knot.Move(i*width*.78f,-width*.93f,-.23f).RZ(i*31).RX(7);
                Part(Skin==Outfit.Knit?Trims.CheckedEnd:Trims.Ribbon,tail.Size(width*.61f,width*1.02f,2.6f),color,area);
            }
            Part(Trims.Flap,knot.Move(0,0,1.5f).Size(width*.45f,width*.53f,3),color,area);
        }

        private void PetalCollar(Frame body,int color,float up)
        {
            for(int i=-1;i<=1;i+=2)
            {
                float y=s.Girl?71:70;
                Frame wing=body.Move(i*14,clothes.AtHeight(y,up)+2.55f,clothes.Front(14,y)+2.85f).RY(i*20).RX(-18).RZ(i*14);
                Bead(wing,s.Girl?17.95f:21f,7.1f,3.18f,color,Dye.Collar);
            }
        }

        private void CollectionTop(Frame body,Mesh garment,float up)
        {
            bool girl=s.Girl;
            Outfit colors=clothes.Palette;
            int accent=colors.Accent;
            Frame knot=body.Move(0,clothes.AtHeight(64,up),clothes.Front(0,64)+2).RX(-19);
            if((girl&&(Skin==Outfit.School||Skin==Outfit.Overalls||Skin==Outfit.Knit||Skin==Outfit.Apron))
                ||!girl&&Skin==Outfit.Pajamas)
            {
                // The back of the neckline sits higher on the uncompressed
                // seated torso. Keep the front under the two collar petals.
                float rise=girl?1-up:0;
                Frame neck=body.Move(0,clothes.AtHeight(73,up)+5.25f*up+3.2f*rise,-2-2.6f*rise).RX(5.5f*rise);
                Part(Trims.Bib,neck.Size(girl?31.5f:41,6,girl?31.8f:34),Ivory,Dye.Collar);
            }
            switch(Skin)
            {
                case Outfit.School:
                    Schoolbag(body,up);
                    if(girl)
                    {
                        PetalCollar(body,Ivory,up);
                        SoftBow(knot.Move(0,2.2f,2),0xfaa875,8f);
                        SewButton(Placket(body,garment,50),1.9f,Ivory);
                    }
                    break;
                case Outfit.Puffer:
                case Outfit.Sport:
                    bool coat=Skin==Outfit.Puffer;
                    int band=coat&&!girl?colors.Light:Ivory;
                    Frame neckband=body.Move(0,clothes.AtHeight(73,up)-.5f,2.6f);
                    if(coat&&girl)
                    {
                        Part(Trims.Track,neckband.Move(0,1.2f+1.15f*up,-3).Size(41,6.8f,33),band,Dye.Collar);
                        PetalCollar(body,Ivory,up);
                    }
                    else if(coat)Part(Trims.Quilt,neckband.Size(53,8.2f,42),band,Dye.Collar);
                    else
                    {
                        Frame collar=neckband.Move(0,1.95f+1.46f*up,-1.6f);
                        float depth=girl?34.2f:36;
                        Part(Trims.Track,collar.Size(girl?40.8f:47.5f,5.65f,depth),band,Dye.Collar);
                        Frame fastener=collar.Move(0,-2.15f,depth+.23f).RX(-7);
                        Part(Trims.Flap,fastener.Size(2.7f,5.52f,1.52f),0xd6cec0,Dye.Button);
                        Part(Trims.Flap,fastener.Move(0,0,1.47f).Size(.72f,5.52f,.43f),0x89796b,Dye.Button);
                    }
                    Frame zip=Placket(body,garment,62.5f);
                    if(coat&&!girl)
                    {
                        Frame top=neckband.Move(0,-2.65f,41.9f);
                        Part(Trims.Flap,top.Size(2.66f,8.9f,1.05f),0x84442d,Dye.Button);
                        Part(Trims.Flap,top.Move(0,0,1).Size(.6f,8.9f,.5f),0xe39675,Dye.Button);
                    }
                    Part(Trims.Flap,zip.Size(2.6f,4.9f,1.65f),coat?(girl?0xd27469:0xae5436):0xa39e8e,Dye.Button);
                    Part(Trims.Flap,zip.Move(0,0,1.35f).Size(1.95f,4,.95f),coat?(girl?0xffb0a1:0xea8451):Ivory,Dye.Button);
                    Dot(zip.Move(0,-1.6f,2.3f),.93f,.99f,.32f,0x846455,Dye.Button);
                    break;
                case Outfit.Scarf:
                    Part(clothes.ScarfRoll,body.Move(0,clothes.AtHeight(71,up)-71,5.7f).Size(girl?1.15f:1.215f,1,1.1f),0xffffff);
                    for(int i=-1;i<=1;i+=2)
                    {
                        float hem=clothes.AtHeight(girl?41:36.5f,up);
                        float length=(clothes.AtHeight(69,up)-hem)/34;
                        Frame side=body.Move(i*22,hem-35*length,0).RZ(i*2.5f)
                            .Size(1.13f,length,1);
                        Part(clothes.ScarfEnd,side,0xffffff);
                        if(girl)
                            Bead(side.Move(0,33.15f,42),2.65f,3.45f,2.65f,Ivory,Dye.Stripe);
                        else for(int j=-2;j<=2;j++)
                            Bead(side.Move(3*j,34.8f,48),1.9f,2.9f,2.5f,accent,Dye.Scarf);
                    }
                    break;
                case Outfit.Overalls:
                    for(int i=-1;i<=1;i+=2)
                    {
                        float y=girl?56:58;
                        SewButton(body.Move(i*22,clothes.AtHeight(y,up),clothes.Front(22,y)+.99f).RY(i*26).RX(-16),girl?4.8f:5.7f,girl?Ivory:accent);
                    }
                    if(girl)
                    {
                        PetalCollar(body,Ivory,up);
                        SoftBow(knot.Move(0,2.55f,3.6f),Ivory,4.94f,Dye.Tie);
                        Frame flower=body.Move(0,clothes.AtHeight(51,up),37).RX(-17);
                        for(int i=-1;i<=1;i+=2)
                            Bead(flower.Move(i*3.65f,-8.2f,1).RZ(i*27),4.6f,1.6f,1.35f,0x788532,Dye.Badge);
                        for(int j=0;j<8;j++)Bead(flower.RZ(45*j).Move(0,4.8f,0),2.05f,3.55f,1.6f,Ivory,Dye.Badge);
                        Bead(flower.Move(0,0,1),2.98f,2.98f,2,0xffbc2e,Dye.Badge);
                    }
                    break;
                case Outfit.Knit:
                    if(girl)
                    {
                        PetalCollar(body,Ivory,up);
                        SoftBow(knot.Move(0,5.45f,5.9f),0xf4c7a9,8.6f);
                        SewButton(Placket(body,garment,55.4f),3.45f,Ivory);
                        SewButton(Placket(body,garment,46f),3.45f,Ivory);
                    }
                    else Part(Trims.Jersey,body.Move(0,clothes.AtHeight(73,up)+.63f+2.1f*up,0)
                        .Size(48.5f,5.25f,37),0xffdfb2,Dye.Collar);
                    break;
                case Outfit.Apron:
                    float tieY=girl?45:53;
                    SoftBow(body.Move(0,clothes.AtHeight(tieY,up),-clothes.Front(0,tieY)-1.2f).RY(180).RX(girl?-29:-13),
                        accent,girl?15.3f:12.25f);
                    if(girl)
                    {
                        PetalCollar(body,Ivory,up);
                        SoftBow(knot.Move(0,2,3.5f),Ivory,5.2f,Dye.Collar);
                    }
                    break;
                case Outfit.Marine:
                    for(int i=-1;i<=1;i+=2)
                    {
                        Frame fold=body.Move(i*18,clothes.AtHeight(69,up)+1,clothes.Front(17,69)+2.95f).RY(i*22).RX(-17).RZ(i*(girl?21:14));
                        Part(Trims.Flap,fold.Size(22.6f,5.7f,3.1f),colors.Shade,Dye.Collar);
                        Part(Trims.Flap,fold.Move(0,-2.1f,2.9f).Size(21.53f,.87f,.72f),Ivory,Dye.Collar);
                        if(!girl)Bead(knot.Move(i*7.25f,-6,4.5f).RZ(i*35),4.55f,11.4f,2.4f,accent,Dye.Tie);
                    }
                    if(girl)SoftBow(knot.Move(0,-1.1f,7.3f),accent,11.1f);
                    else Bead(knot.Move(0,2,5.4f),5f,4.75f,3.1f,accent,Dye.Tie);
                    break;
                case Outfit.Rain:
                    if(girl)Part(Trims.Bib,body.Move(0,clothes.AtHeight(73,up)+4,-3+up).RX(4*(1-up)).Size(34,6.2f,32),accent,Dye.Collar);
                    PetalCollar(body,girl?accent:Ivory,up);
                    for(int j=0;j<3;j++)SewButton(Placket(body,garment,61-j*11),3.55f,girl?accent:Ivory);
                    break;
            }
        }
    }
}
