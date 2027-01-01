using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Lulu
{
    // The clothing is made from the same articulated surfaces as the body.
    // Pleats, rolled hems and the bonnet have geometric depth even in profile.
    internal sealed partial class Wardrobe
    {
        public readonly Mesh Pants,Waist,Leg,Hem,Seam;
        public readonly Mesh Shirt,Sleeve,Cuff,Collar,Bow,Tie,Cap,Lining,Frill,Piping,Brim;
        public const int Cotton=0xf4e4ce;
        public readonly int Style,Fabric,Trim;
        public readonly Outfit Palette;
        private const int PipingCream=0xffeadf;
        private readonly bool girl;
        private readonly float[,] hips;

        public Wardrobe(Sculpt actor,int style=Outfit.Classic)
        {
            girl=actor.Girl;
            Style=style;
            Palette=Outfit.For(girl,style);
            bool original=style==Outfit.Classic;
            bool isNew=style>=Outfit.Sailor&&style<=Outfit.Starry;
            Fabric=!girl&&original?Cotton:0xffffff;
            Trim=original?(girl?PipingCream:0xfff3d9):(isNew?0xfffcf2:0xfff8e6);
            hips=girl?new float[,]{
                {3,0,0},{4,25,23},{8,40,35},{15,48,41},{23,50,43},{30,49,43},
                {37,45.5f,41},{43,41,37},{46,38.4f,34},{46.8f,0,0}
            }:new float[,]{
                {4,0,0},{5,25,23},{10,44,39},{18,53,45},{28,57,48},
                {36,56.5f,47},{46,52,44},{55,49.3f,41.4f},{56.4f,48,40.6f},{56.6f,0,0}
            };
            Pants=Collection?CollectionBody():HasGatheredSkirt?GatheredSkirt():new Mesh(80,32,HipSurface,delegate(V p){
                float f=Mathx.Smooth(30,8,p.Y);
                float inner=Mathx.Smooth(35,3,Math.Abs(p.X))*Mathx.Smooth(30,9,p.Y);
                float legSeam=Mathx.Bell((Math.Abs(p.X)-(girl?26:32))/15,(p.Y-17)/15)*Mathx.Smooth(14,34,p.Z);
                return Sculpt.Thread(.55f*f+.58f*inner+.63f*legSeam);
            });
            float y=girl?46.4f:55;
            if(girl&&style==Outfit.Christmas)y=52.4f;
            if(girl&&style==Outfit.LaceDress)y=50;
            float w=girl?40.6f:49.6f,d=girl?36.9f:41.8f;
            Waist=Collection?null:HasGatheredSkirt?SkirtBand(y):Mesh.Lathe(new float[,] {
                {y-2,w-2,d-2},{y-1.6f,w+.52f,d+.55f},{y,w+.62f,d+.48f},
                {y+1.1f,w+.27f,d+.28f},{y+1.65f,w-.8f,d-.35f},{y+1.9f,w-3,d-3}
            },56,8,null);
            // Pant legs extend towards the camera. +Z is the direction of the foot.
            Leg=new Mesh(48,24,delegate(float u,float v) {
                float a=-u*Mathx.Tau;
                float z=Mesh.Curve(LegVolume,0,v);
                float r=Mesh.Curve(LegVolume,1,v);
                if(girl&&!Collection) r*=1+.055f*Mathx.Cos(11*a+v)*v;
                if(WearsBoots)r*=1-(style==Outfit.Puffer?.18f:.38f)*Mathx.Smooth(.51f,.75f,z);
                float py=Mathx.Cos(a)*r;
                if(py<-.69f)py=-.69f+(py+.69f)*.54f;
                return new V(Mathx.Sin(a)*r,py,z);
            },delegate(V p){return Sculpt.Thread(.52f*Mathx.Smooth(.57f,1,p.Z)+.31f*Mathx.Smooth(0,-.68f,p.Y));});
            Hem=new Mesh(72,12,delegate(float u,float v){return Ruffle(u,v,0);},null);
            Seam=new Mesh(72,6,delegate(float u,float v){return Ruffle(u,v,1);},null);

            if(!girl&&(style==Outfit.Christmas||style==Outfit.SantaCoat))
            {
                // Dress copies so changing back cannot alter the underlying model.
                Shirt=new Mesh(actor.Torso);
                if(style==Outfit.SantaCoat)
                {
                    Mesh boot=SantaBoot(actor.Foot);
                    Boots=new[]{boot,boot};
                    CoatArms=new[]{SantaSleeve(actor.Arms[0],actor.Skin),SantaSleeve(actor.Arms[1],actor.Skin)};
                    Trim=0xfff9e9;
                    SantaFabric();
                    return;
                }
                Boots=new[]{WinterBoot(actor.Foot,true),WinterBoot(actor.Foot,false)};
                CoatArms=new[]{CoatArm(actor.Arms[0],-1,actor.Skin),CoatArm(actor.Arms[1],1,actor.Skin)};
                rightLeg=new Mesh(Leg){Print=LegBand(1)};
                Leg.Print=LegBand(-1);
                Trim=Palette.Shade;
                CoatFabric();
                return;
            }
            if(!Collection&&!original&&!HasGatheredSkirt)
            {
                Pants.Print=Outfit.Weave(girl,style,false);
                Leg.Print=Outfit.Weave(girl,style,true);
            }
            if(!girl&&original)
            {
                Hem.Pattern(delegate(float u,float v){
                    return Cloth(0xe4a38c,0xffffff,.29f+.18f+.33f*Mathx.Sin(v*Mathx.Pi));
                });
                Pants.Print=CherryPrint(false);
                Leg.Print=CherryPrint(true);
                return;
            }

            if(Collection)
            {
                if(style!=Outfit.OrangeShorts)
                {
                    Sleeve=CollectionSleeve();
                    Cuff=CollectionCuff();
                    if(LongSleeve)
                        CoatArms=new[]{CoveredArm(actor.Arms[0],actor.Skin),CoveredArm(actor.Arms[1],actor.Skin)};
                }
                if(WearsBoots)
                {
                    Mesh boot=CollectionBoot();
                    Boots=new[]{boot,boot};
                    BootShaft=BootUpper();
                }
                if(style==Outfit.Scarf)
                {
                    ScarfRoll=StripedRoll();
                    ScarfEnd=StripedEnd();
                }
                CollectionFabric(actor.Skin);
                if(!girl)return;
            }
            else if(!girl&&isNew)
            {
                // New boy outfits use clean straight-cut short sleeves and collars.
                Sleeve=new Mesh(36,20,delegate(float u,float v){
                    float a=u*Mathx.Tau;
                    float r=Mesh.Curve(BoySleeveProfile,1,v);
                    return new V(r*Mathx.Sin(a),Mesh.Curve(BoySleeveProfile,0,v),r*Mathx.Cos(a)+5.2f*(1-v));
                },null);
                Cuff=new Mesh(48,10,delegate(float u,float v){
                    float a=u*Mathx.Tau,b=v*Mathx.Pi;
                    float r=9.6f+3.4f*Mathx.Sin(b);
                    return new V(r*Mathx.Sin(a),-21.5f-2.4f*Mathx.Cos(b),r*Mathx.Cos(a)+4.8f);
                },null);
                Collar=Mesh.Globe(38,18,delegate(V p){
                    return new V(p.X*15,p.Y*7.35f+1.1f*p.X*p.X,3.55f*p.Z-3.15f*p.X*p.X);
                },null);

                int cuffStripe=style==Outfit.Sailor?Outfit.SailorNavy:style==Outfit.Forest?Outfit.ForestGreen:0xfff9ea;
                int sleeveBase=style==Outfit.Starry?0x6c87be:Palette.Light;
                int sleeveShadow=style==Outfit.Starry?0x4f689e:style==Outfit.Forest?0xebd9be:0xe3ecf5;
                if(style==Outfit.Starry)
                {
                    Sleeve.Print=Outfit.BoyPajamaShirt();
                    Sleeve.Pattern(delegate(float u,float v){
                        return Cloth(0xd9e0ef,0xffffff,.55f+.35f*Mathx.Smooth(1,.1f,v));
                    });
                }
                else
                {
                    Sleeve.Pattern(delegate(float u,float v){
                        float stripeBand=Mathx.Bell((v-.14f)/.055f,0);
                        V baseCol=Cloth(sleeveShadow,sleeveBase,.45f+.48f*Mathx.Smooth(0,.8f,v));
                        return V.Mix(baseCol,V.RGB(cuffStripe)*(1/255f),.85f*stripeBand);
                    });
                }
                Cuff.Pattern(delegate(float u,float v){
                    return Cloth(cuffStripe,style==Outfit.Starry?0xfffdf6:sleeveBase,.22f+.55f*Mathx.Sin(v*Mathx.Pi));
                });
                Hem.Pattern(delegate(float u,float v){
                    int hemDark=style==Outfit.Sailor?Outfit.SailorNavy:style==Outfit.Forest?0x3d6a43:0x2b3e6b;
                    int hemLight=style==Outfit.Sailor?0xfffdf6:style==Outfit.Forest?0x66966b:0x526ba3;
                    return Cloth(hemDark,hemLight,.25f+.45f*Mathx.Sin(v*Mathx.Pi));
                });
                Waist.Pattern(delegate(float u,float v){
                    int waistDark=style==Outfit.Sailor?Outfit.SailorNavy:style==Outfit.Forest?0x3a6440:0x2b3e6b;
                    int waistLight=style==Outfit.Sailor?0x3a6aa8:style==Outfit.Forest?0x5e9164:0x4e67a0;
                    return Cloth(waistDark,waistLight,.18f+.72f*Mathx.Sin(v*Mathx.Pi));
                });
                if(style==Outfit.Starry)
                {
                    Shirt=Mesh.Lathe(new float[,]{
                        {40,45.2f,38.2f},{53,50.2f,41.6f},{59,49.6f,40.5f},{68,47.2f,35.6f},
                        {76,43.0f,31.0f},{84,34.8f,25.8f},{90,26.6f,24.4f},{91,0,0}
                    },48,25,delegate(V p){
                        float f=.6f*Mathx.Smooth(58,76,p.Y)+.5f*Mathx.Smooth(25,44,Math.Abs(p.X));
                        return Sculpt.Thread(.45f*f);
                    });
                    Shirt.Print=Outfit.BoyPajamaShirt();
                }
                return;
            }
            else
            {
                Shirt=new Mesh(64,28,delegate(float u,float v){
                    float a=u*Mathx.Tau;
                    float fold=.74f*Mathx.Sin(24*a+.43f*Mathx.Cos(6*a)+v*1.25f)*Mathx.Smooth(.60f,.1f,v);
                    return new V((Mesh.Curve(Bodice,1,v)+fold)*Mathx.Sin(a),Mesh.Curve(Bodice,0,v),
                        (Mesh.Curve(Bodice,2,v)+fold)*Mathx.Cos(a));
                },null);
                Sleeve=new Mesh(44,22,delegate(float u,float v){
                    float a=u*Mathx.Tau;
                    float r=Mesh.Curve(Puff,1,v)+1.05f*Mathx.Cos(9*a+.87f*v)*(.44f+.56f*Mathx.Cos(2.6f*v));
                    return new V(r*Mathx.Sin(a),Mesh.Curve(Puff,0,v),r*Mathx.Cos(a)+5.5f*(1-v));
                },null);
                Cuff=new Mesh(88,14,delegate(float u,float v){
                    // Turn both edges under the sleeve so the gathers stay
                    // connected even when the raised arm exposes the inside.
                    float a=u*Mathx.Tau,wave=Mathx.Sin(11*a),b=v*Mathx.Pi;
                    float r=8.1f+(5.56f+1.1f*wave)*Mathx.Sin(b);
                    return new V(r*Mathx.Sin(a),-24-2.68f*Mathx.Cos(b)+.94f*wave,r*Mathx.Cos(a)+5.45f);
                },null);
                Collar=Mesh.Globe(38,18,delegate(V p){
                    return new V(p.X*15,p.Y*7.35f+1.1f*p.X*p.X,3.55f*p.Z-3.15f*p.X*p.X);
                },null);

            }
            int band=original?0xf5a7a9:(isNew?(style==Outfit.Sailor?0x5da4e0:Palette.Shade):Palette.Accent);
            if(!Collection)
            {
                int ribbon=Palette.Accent;
                int highlight=!isNew?Palette.Light:(style==Outfit.Sailor?0xffa8b2:style==Outfit.Forest?0xff94a5:0xc2b2f5);
                int tailHighlight=isNew?highlight:Palette.Shade;
                bool silk=girl&&(style==Outfit.Rose||style==Outfit.LaceDress);
                Bow=Mesh.Globe(26,16,delegate(V p){
                    float f=.94f+.41f*p.X;
                    return new V(p.X,p.Y*f,p.Z*f-.34f*Mathx.Bell((p.X+.31f)/.46f,p.Y/.22f));
                },delegate(V p){
                    float pinch=Mathx.Bell((p.X+.55f)/.45f,p.Y/.17f);
                    float fold=Mathx.Bell((p.X-.12f)/.81f,(Math.Abs(p.Y)-.33f)/.27f);
                    float crease=.53f+.24f*fold-.42f*pinch+.18f*p.Y;
                    if(silk)return Cloth(0xf1d2be,0xfff9ed,crease*.59f);
                    return original?Cloth(0xe97683,0xffbab4,crease):Cloth(ribbon,highlight,crease*(isNew?.64f:.59f));
                });
                Tie=silk?SilkTail():new Mesh(8,14,delegate(float u,float v){
                    float x=(u-.5f)*4.8f;
                    return new V(x*(1.05f-.25f*v),v*14.5f+.21f*x,1.16f*Mathx.Cos(v*5.8f)-x*x*.121f);
                },null);

                if(HasGatheredSkirt)
                {
                    Trim=style==Outfit.LaceDress?Palette.Accent:Palette.Shade;
                    DressFabric();
                }
                else BlouseFabric(original,isNew,band,tailHighlight);
            }

            if(Collection)
            {
                Cap=GatheredCap();
                Lining=BonnetLining();
                Frill=RolledEdge();
                Brim=PaddedRing();
                return;
            }
            // A fitted cap behind the ears carries a gathered fabric border.
            Cap=new Mesh(66,36,delegate(float u,float v){
                float a=u*Mathx.Tau;
                float ru=Mesh.Curve(Bonnet,1,v),rv=Mesh.Curve(Bonnet,2,v);
                float f=1+.013f*Mathx.Cos(14*a+.23f)*Mathx.Sin(v*Mathx.Pi);
                float cy=Mathx.Cos(a);
                float side=Mathx.Sin(a);
                float z=Mesh.Curve(Bonnet,0,v)-8*side*side*v-9*Math.Max(0,-cy)*v;
                return new V(-ru*side*f,rv*cy*f*(cy>0?1:.71f),z);
            },delegate(V p){return Sculpt.Thread(.53f*Mathx.Smooth(36,-30,p.Y)+.54f*Mathx.Smooth(11,27,p.Z));});
            Lining=new Mesh(148,12,delegate(float u,float v){
                float a=(u-.5f)*BorderArc, t=v*Mathx.Tau;
                V radial=new V(Mathx.Sin(a),Mathx.Cos(a),0);
                V inside=new V(54.8f*radial.X,44*radial.Y-3.82f,8);
                V edge=Border(u,.805f,false)+new V(0,0,1.8f);
                return V.Mix(inside,edge,.5f+.5f*Mathx.Cos(t))+radial*(2.8f*Mathx.Sin(t));
            },delegate(V p){return Sculpt.Thread(.29f);});
            Frill=new Mesh(148,20,delegate(float u,float v){return Border(u,v,false);},null);
            Frill.Pattern(delegate(float u,float v) {
                float a=(u-.5f)*BorderArc;
                float wave=.5f+.5f*Mathx.Sin(16.6f*a+.41f*Mathx.Sin(a*7)+.38f);
                float edging=Mathx.Bell((v-.27f)/.235f,0);
                if(HasGatheredSkirt)return Cloth(0xc7a59d,0xfffdf7,.34f+.49f*wave+.35f*edging);
                int frillBase=original?0xdb8f77:(!isNew?Palette.Cap:(style==Outfit.Sailor?0x8cc6f2:style==Outfit.Forest?0xf59ba7:0xb5a4e8));
                int frillEdge=original?0xffefd9:0xfffdf8;
                return Cloth(frillBase,frillEdge,.11f+.34f*wave+.55f*edging);
            });
            Piping=new Mesh(148,4,delegate(float u,float v){return Border(u,v,true);},null);
            if(girl&&!isNew)Brim=Mesh.Lathe(new float[,]{
                {-2.8f,0,0},{-2.6f,25,22},{-2,29,25},{-.1f,29.6f,25.5f},
                {2,27.5f,24},{3,19,17},{3,0,0}
            },56,16,delegate(V p){
                if(HasGatheredSkirt)return Cloth(0xe9ae72,0xffefd1,Mathx.Smooth(-2.6f,1.7f,p.Y));
                if(!original)return V.RGB(p.Y<-.6f?band:0xfff6e3)*(1/255f);
                if(p.Y<-.6f)return V.RGB(0xec9f5b)*(1/255f);
                return V.RGB(0xffd591)*(1/255f);
            });
        }
        private void BlouseFabric(bool original,bool isNew,int band,int tailHighlight)
        {
            int style=Style,ribbon=Palette.Accent;
            int petal=!isNew?Palette.Shade:(style==Outfit.Sailor?0xd4e8fa:style==Outfit.Forest?0xf7c5cc:0xc5b7f0);
            int blush=Palette.Light,lace=original?0xfff1e5:(isNew?0xfffdf8:0xfffbef);
            int bottom=original?Palette.Shade:(isNew?0xeae7ee:0xe6e4e6),bright=original?blush:0xffffff;
            Sleeve.Pattern(delegate(float u,float v) {
                float fold=.5f+.5f*Mathx.Cos(9*u*Mathx.Tau+.87f*v);
                return Cloth(petal,blush,(isNew?.52f:.49f)+(isNew?.45f:.48f)*fold-(isNew?.085f:.095f)*Mathx.Smooth(.7f,1,v));
            });
            Cuff.Pattern(delegate(float u,float v) {
                return Cloth(original?0xf4a8ab:petal,lace,(isNew?.68f:.62f)+(isNew?.30f:.34f)*Mathx.Sin(11*u*Mathx.Tau));
            });
            Shirt.Pattern(delegate(float u,float v) {
                float a=u*Mathx.Tau;
                float fold=.5f+.5f*Mathx.Sin(24*a+.43f*Mathx.Cos(6*a)+v*1.25f);
                return Cloth(petal,blush,(isNew?.72f:.69f)+(isNew?.25f:.28f)*fold-(isNew?.14f:.17f)*Mathx.Smooth(.46f,1,v));
            });
            Pants.Pattern(delegate(float u,float v) {
                float a=u*Mathx.Tau;
                float seam=.5f+.5f*Mathx.Sin(24*a+v*1.4f+.43f*Mathx.Cos(6*a));
                return Cloth(bottom,bright,(isNew?.44f:.38f)+((isNew?.28f:.31f)+(isNew?.24f:.27f)*seam)*Mathx.Smooth(.17f,.64f,v));
            });
            Leg.Pattern(delegate(float u,float v) {
                float fold=.5f+.5f*Mathx.Cos(11*u*Mathx.Tau+v);
                return Cloth(bottom,bright,(isNew?.40f:.33f)+(isNew?.22f:.23f)*fold+(isNew?.22f:.23f)*Mathx.Sin(v*Mathx.Pi));
            });
            Hem.Pattern(delegate(float u,float v){
                float fold=.5f+.5f*Mathx.Sin(11*u*Mathx.Tau);
                return Cloth(original?0xf2a1a5:petal,lace,(isNew?.36f:.22f)+(isNew?.30f:.34f)*fold+(isNew?.32f:.38f)*Mathx.Sin(v*Mathx.Pi));
            });
            Collar.Pattern(delegate(float u,float v){
                int colEdge=original?0xf9c9bc:(!isNew?blush:(style==Outfit.Sailor?0x6eb2eb:style==Outfit.Forest?0xf7d6dc:0xd7ccfa));
                return Cloth(colEdge,isNew?0xfffdf8:0xfffdf1,(isNew?.32f:.28f)+(isNew?.67f:.71f)*Mathx.Sin(v*Mathx.Pi));
            });
            Tie.Pattern(delegate(float u,float v){
                return Cloth(original?0xf2818b:ribbon,original?0xffaca7:tailHighlight,(isNew?.14f:.12f)+(isNew?.48f:.49f)*Mathx.Sin(Mathx.Pi*u)+.13f*(1-v));
            });
            Waist.Pattern(delegate(float u,float v){
                return Cloth(band,original?0xffd3cd:(isNew?lace:blush),(isNew?.18f:.15f)+(isNew?.72f:.74f)*Mathx.Sin(v*Mathx.Pi));
            });
        }
        internal static V Cloth(int peach,int cream,float t)
        {
            return V.Mix(V.RGB(peach),V.RGB(cream),Mathx.Sat(t))*(1/255f);
        }
        private static readonly float[,] Bodice={
            {42,35,30},{44,39.6f,34.7f},{47,39.3f,34.5f},{56,37.8f,34.6f},
            {66,36.2f,33.5f},{73,35.7f,30},{80,31,25},{83,20,21},{84,0,0}
        };
        private static readonly float[,] Puff={{-26,10.4f},{-23,13.45f},{-18,14.4f},{-9,14.5f},
            {-1,13.4f},{5,9},{8,0}};
        private static readonly float[,] BoySleeveProfile={
            {-22,12.1f},{-18,12.3f},{-10,12.4f},{-2,12.0f},{4,9.2f},{7.5f,0}
        };
        private static readonly float[,] LegVolume={
            {-.58f,0},{-.48f,.53f},{-.16f,.90f},{.18f,1},{.54f,.99f},
            {.81f,.91f},{.96f,.80f},{1.01f,.66f},{1.02f,0}
        };
        private static readonly float[,] Bonnet={
            {-55,0,0},{-52,19,20},{-46,35,34},{-36,48,45},{-22,56,51},
            {-6,60.5f,54},{6,61.3f,54},{14,60.8f,51},{18,59,48},{20,55,44},{21,45,36},{18,0,0}
        };
        private V HipSurface(float u,float v)
        {
            float a=u*Mathx.Tau,y=Mesh.Curve(hips,0,v);
            float fold=girl?1.14f*Mathx.Sin(24*a+1.4f*v+.43f*Mathx.Cos(a*6))*Mathx.Bell((y-40)/6.4f,0)
                :.30f*Mathx.Cos(11*a+.72f*v)+.42f*Mathx.Cos(23*a)*Mathx.Bell((y-52)/3.6f,0);
            return new V((Mesh.Curve(hips,1,v)+fold)*Mathx.Sin(a),y,(Mesh.Curve(hips,2,v)+fold)*Mathx.Cos(a));
        }
        private V Ruffle(float u,float v,int seam)
        {
            float a=u*Mathx.Tau;
            float wave=Collection?0:Mathx.Sin(11*a+.23f*Mathx.Cos(5*a));
            float q=seam==0?v:.73f+.122f*v;
            float r=1+.071f*Mathx.Sin(q*Mathx.Pi)+(girl?.079f:.008f)*wave;
            float z=2.3f*Mathx.Cos(q*Mathx.Pi)+.92f*wave*(girl?1:.19f);
            if(seam==1)z+=.22f;
            return new V(r*Mathx.Sin(a),r*Mathx.Cos(a),z);
        }
        private const float BorderArc=4.34f;
        private static V Border(float u,float v,bool piping)
        {
            float a=(u-.5f)*BorderArc;
            float x=Mathx.Sin(a),y=Mathx.Cos(a);
            float wave=Mathx.Sin(16.6f*a+.41f*Mathx.Sin(a*7)+.38f);
            float angle=(piping?.116f+.031f*v:v)*Mathx.Tau;
            float fade=(float)Math.Sqrt(Mathx.Smooth(0,.051f,u)*Mathx.Smooth(1,.949f,u));
            float q=.5f-.5f*Mathx.Cos(angle)*fade;
            float side=x*x;
            float rx=54.2f+13.2f*q+wave*(1.26f+q);
            float ry=41.9f+12.1f*q+wave*(1.91f+.55f*q);
            float baseZ=37.2f+wave*3.3f-9.5f*side;
            float seamX=x*(54.2f+wave*1.26f),seamY=y*(41.9f+wave*1.91f)-3.82f;
            float sink=Sculpt.Face(seamX,seamY)-baseZ-2.4f;
            float lift=.41f*(sink+(float)Math.Sqrt(sink*sink+6.25f))*(1-q)*(1-q);
            float z=baseZ+6.3f*Mathx.Sin(angle)*fade-9.6f*q+lift;
            if(piping)z+=.33f;
            float tuck=Mathx.Smooth(-.248f,-.565f,y);
            return new V(x*rx*(1-.12f*tuck),y*ry-3.82f+1.4f*tuck,z-9.2f*tuck);
        }

        // Paint the woven cherry repeat once into an albedo atlas and wrap it
        // around the seat and both pant legs. It moves with the fabric.
        private static Print CherryPrint(bool shortLeg)
        {
            const int w=1024,h=256;
            using(var img=new Bitmap(w,h,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(img))
            {
                g.Clear(Color.White);Paint.Smooth(g);
                int count=shortLeg?6:17;
                float period=w/(float)count;
                for(int row=0;row<(shortLeg?1:5);row++)
                for(int col=-1;col<=count;col++)
                {
                    float angle=col*17.57f+row*12.1f;
                    float cx=(col+(row%2)*.51f)*period;
                    float cy=shortLeg?118+row*87:183-row*24.6f;
                    var state=g.Save();
                    g.TranslateTransform(cx,cy+Mathx.Sin(angle)*1.84f);
                    g.ScaleTransform(shortLeg?8.1f:3.08f,shortLeg?4.96f:2.58f);
                    g.RotateTransform(Mathx.Cos(angle)*15);
                    using(var pen=Paint.Stroke(Paint.C(0x563929),.62f))
                    {
                        g.DrawBezier(pen,-2,-.1f,-2,1,-.7f,1.4f,.2f,3.25f);
                        g.DrawBezier(pen,1.9f,-.58f,2,1,1,2,.3f,3.6f);
                    }
                    Paint.Oval(g,Paint.C(0xa52b20),-1.96f,-.65f,2.28f,2.19f);
                    Paint.Oval(g,Paint.C(0xc33426),2,-1.08f,2.36f,2.21f);
                    Paint.Oval(g,Paint.C(0xff9681),-2.71f,.07f,.55f,.52f);
                    Paint.Oval(g,Paint.C(0xf8966d),1.12f,-.30f,.49f,.51f);
                    g.TranslateTransform(.33f,3.05f);g.RotateTransform(-27);
                    Paint.Oval(g,Paint.C(0x4d683c),1.31f,0,1.75f,.68f);
                    g.Restore(state);
                }
                g.Flush();
                return new Print(img);
            }
        }
    }
}
