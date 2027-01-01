using System;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        public bool Collection { get { return Outfit.IsCollection(girl,Style); } }
        private bool WearsBoots { get { return Style==Outfit.Puffer||(girl&&Style==Outfit.Rain); } }
        private bool LongSleeve { get { return Style==Outfit.Puffer||Style==Outfit.Scarf||
            Style==Outfit.Knit||(!girl&&Style==Outfit.Pajamas); } }
        // Material shadows are multiplied into the print. Keep the hue of
        // the cloth in the folds, especially at the hem and under the chin.
        private int FabricShadow
        {
            get
            {
                if(girl&&Style==Outfit.Rain)return 0xf1d292;
                if(Style==Outfit.Marine||Style==Outfit.Scarf||Style==Outfit.Sport)return 0xa6b4d4;
                if(Style==Outfit.Overalls)return 0xafbeb0;
                return 0xd7a895;
            }
        }
        private const int Cream=0xfff5e3;
        public readonly Mesh ScarfRoll,ScarfEnd,BootShaft;

        // One continuous cut from seat to shoulders. The front is at u=.5,
        // and v is proportional to height, even when the lap lifts to sit.
        // Each pair gives the width and depth radii at 5.5 unit intervals.
        private static readonly float[,] ShortsProfile={
            {0,0},{39,33},{50,42},{54,46},{56,47.5f},{56,48},{55.4f,47},{54,45.5f},
            {52,43.5f},{50,42},{49,40},{47,37.8f},{45.5f,34},{42,31},{38,28},{32,24},{0,0}
        };
        private static readonly float[,] DressProfile={
            {0,0},{49,43},{53.5f,47},{51.1f,45},{49.3f,44},{47,42},{44.8f,40},{42.6f,38.5f},
            {40,36},{39,35.5f},{38,34.5f},{37,33.5f},{36,32},{34,29},{30,25},{22,20},{0,0}
        };
        private static readonly float[,] CoatProfile={
            {0,0},{25,24},{38,32},{38,33},{38,34},{39,35},{46,40},{46,40},
            {44,37},{42,36},{41,35},{39,34},{37,32},{34,29},{30,25},{22,20},{0,0}
        };
        private float[,] CutProfile {get{return girl?(Style==Outfit.Puffer?CoatProfile:DressProfile):ShortsProfile;}}
        private float Belt
        {
            get
            {
                if(Style==Outfit.Puffer)return 33;
                if(girl&&Style==Outfit.Knit)return 39;
                if(Style==Outfit.OrangeShorts)return 49;
                if(Style==Outfit.Apron)return girl?44:42;
                return girl?43:42;
            }
        }
        private float Pleat(float angle,float y)
        {
            float amount=Mathx.Smooth(46,29,y)*Mathx.Smooth(6,12,y);
            if(Style==Outfit.Apron)amount*=.32f;
            if(Style==Outfit.Rain)amount*=.22f;
            float a=angle*(Style==Outfit.Marine||Style==Outfit.School?20:24)+.35f*Mathx.Sin(5*angle)+.01f*y;
            return amount*(.8f*Mathx.Cos(a)-.22f*Mathx.Cos(2*a+.45f));
        }
        // The seated body makes room for folded legs. As the pet stands,
        // lengthen the shirt and settle the waistband and hem together.
        internal float StandingY(float y)
        {
            if(girl&&Style!=Outfit.Puffer)
            {
                if(Style==Outfit.Rain)return y<42?Mathx.Lerp(5,31,(y-6)/36):31+(y-42)*1.26f;
                return y<42?Mathx.Lerp(1,30,(y-6)/36):30+(y-42)*1.26f;
            }
            if(Style==Outfit.Puffer&&girl)return y<33?Mathx.Lerp(9,18,(y-3)/30):18+(y-33)*1.2f;
            float waist=Style==Outfit.Overalls||Style==Outfit.Scarf?28:18;
            return y<42?Mathx.Lerp(-3,waist,(y-3)/39):waist+(y-42)*(65-waist)/31;
        }
        internal float AtHeight(float y,float up){return Mathx.Lerp(y,StandingY(y),up);}
        // The lower edge follows two leg openings. At the waist both
        // arcs have blended back into the single ellipse of the torso.
        private V StandingCut(V p,float u,float v)
        {
            p.Y=StandingY(p.Y);
            float h=3+88*v;
            // The neck curves under the chin instead of cutting into the
            // back of the head when the upper body stretches to standing.
            float neck=Mathx.Smooth(63,83,h);
            p.Z*=1-neck*(p.Z<0?.28f:.08f);
            p.X*=1-.16f*neck;
            if(girl)return p;
            p.Z*=.865f+.135f*Mathx.Smooth(18,54,h);
            if(h>=37)return p;
            float a=Mathx.Tau*(u-.5f),q=Mathx.Cos(2*a);
            float fold=Mathx.Smooth(6,3,h);
            float side=Math.Sign(a);
            if(u==0||u==1)side=0;
            float width=(Style==Outfit.Puffer?19.6f:20.92f+2.5f*Mathx.Smooth(4,26,h))-2.32f*Mathx.Smooth(11,4,h);
            float end=Style==Outfit.Pajamas||Style==Outfit.Scarf?-9.7f:
                Style==Outfit.Overalls||Style==Outfit.Knit?-8.8f:-6.7f;
            float y=Mathx.Lerp(end,StandingY(37),Mathx.Sat((h-6)/31));
            y+=(4.2f*Mathx.Smooth(.42f,1,q)+1.65f*Mathx.Smooth(-.58f,-1,q)+fold*2.85f)*Mathx.Smooth(20,7,h);
            float x=side*(22.9f-(width-fold*5.1f)*q)/.87f;
            float z=3.4f+(26.2f-fold*7)*Mathx.Sin(2*Math.Abs(a));
            float blend=Mathx.Smooth(37,6,h);
            return new V(Mathx.Lerp(p.X,x,blend),Mathx.Lerp(p.Y,y,blend),
                Mathx.Lerp(p.Z,z,blend*(.77f+.23f*fold)));
        }
        private static float Underfold(float angle)
        {
            return Mathx.Cos(24*angle+.75f*Mathx.Sin(5*angle));
        }
        private static float ApronFold(float angle,float y)
        {
            return Mathx.Cos(36*angle+.76f*Mathx.Sin(7*angle)+.045f*(y-22));
        }
        private Mesh CollectionBody()
        {
            float[,] profile=CutProfile;
            float belt=Belt;
            bool apron=girl&&Style==Outfit.Apron;
            bool flounce=apron||(girl&&(Style==Outfit.Overalls||Style==Outfit.Scarf));
            var body=new Mesh(flounce?216:144,flounce?80:56,delegate(float u,float v){
                float a=(u-.5f)*Mathx.Tau,y=3+88*v;
                float ease=0;
                if(HasGatheredSkirt)ease=1.24f*Pleat(a,y);
                if(Style==Outfit.Puffer)
                {
                    ease=2.4f*Mathx.Smooth(29,35,y)*Mathx.Smooth(85,72,y)
                        *(1+.36f*Mathx.Cos((y-39)*Mathx.Tau/13));
                    if(!girl)ease-=5.5f*Mathx.Smooth(33,26,y);
                }
                else if(Style!=Outfit.Rain&&Style!=Outfit.Apron)
                    ease+=1.05f*Mathx.Bell((y-belt-1.8f)/2.1f,0);
                // The underskirt and apron ribbon both follow the lap as
                // the knees rise. Gather them at different frequencies.
                float ripple=0;
                if(flounce)
                {
                    float lace=Underfold(a)*Mathx.Smooth(17,9,y)*Mathx.Smooth(4,8,y);
                    ripple=(Style==Outfit.Scarf?.58f:1.28f)*lace;
                    ease+=1.3f*lace;
                    if(apron)
                    {
                        float fold=ApronFold(a,y);
                        ease+=Mathx.Bell((y-22)/4.7f,0)*(2.04f+1.34f*fold);
                        ripple+=.77f*fold*Mathx.Bell((y-18)/5,0);
                    }
                }
                if(HasGatheredSkirt)y=6+(y-6)*Mathx.Smooth(6,10,y)+ripple;
                else y=3+(y-3)*Mathx.Smooth(3,11,y);
                return new V((Mesh.Curve(profile,0,v)+ease)*Mathx.Sin(a),y,
                    (Mesh.Curve(profile,1,v)+ease)*Mathx.Cos(a));
            },null);
            body.Pattern(delegate(float u,float v){
                float a=(u-.5f)*Mathx.Tau,y=3+88*v;
                float side=Mathx.Sin(a),front=Mathx.Cos(a);
                float shadow=.37f*side*side+.077f*side+.24f*Mathx.Smooth(25,4,y)
                    +.62f*Mathx.Smooth(61,75,y)+.27f*Mathx.Bell((y-49)/19,(Math.Abs(side)-.86f)/.16f);
                if(Style==Outfit.School&&front<0)
                    shadow+=.45f*Mathx.Bell((Math.Abs(side)-.61f)/.15f,(y-48)/21);
                if(Style==Outfit.Knit||Style==Outfit.Sport||Style==Outfit.Puffer)
                    shadow+=.24f*Mathx.Bell((y-66)/3,0);
                if(!girl)
                    shadow+=.24f*Mathx.Bell(side/.19f,(y-12)/12)+.24f*Mathx.Smooth(11,5,y);
                if(Style!=Outfit.Rain&&Style!=Outfit.Apron)
                    shadow+=.17f*Mathx.Bell((y-belt+1)/1.8f,0);
                if(HasGatheredSkirt)
                    shadow+=.16f*(1-Pleat(a,y))*Mathx.Smooth(46,32,y);
                if(apron)shadow+=Mathx.Bell((y-17)/1.6f,0)*.45f+
                    Mathx.Bell((y-22)/4.4f,0)*(.18f-.41f*ApronFold(a+.014f,y));
                if(Style==Outfit.Puffer&&y>32)
                    shadow+=.23f*(1-Mathx.Cos((y-39)*Mathx.Tau/13));
                if(front>0)
                {
                    shadow+=.31f*Mathx.Bell((Math.Abs(side)-.54f)/.29f,(y-19)/11);
                    if(Style==Outfit.Scarf)shadow+=.30f*Mathx.Bell((Math.Abs(side)-.45f)/.27f,(y-55)/17);
                }
                V fabric=Cloth(FabricShadow,0xffffff,1-shadow);
                if(!flounce||y>=19)return fabric;
                // The cream petticoat catches softer light than the wool
                // or corduroy above. Avoid tinting the lace grey or green.
                float fold=Underfold(a+.016f)*Mathx.Smooth(5,10,y);
                float light=.82f-.14f*side*side-.06f*side+.20f*fold-.29f*Mathx.Bell((y-16)/2,0);
                return V.Mix(fabric,Cloth(0xc2987b,0xffffff,light),Mathx.Smooth(19,14,y));
            });
            return body;
        }

        public int PawColor(int skin)
        {
            if(Style==Outfit.Scarf)return girl?Palette.Accent:Palette.Shade;
            if(Style==Outfit.Puffer)return girl?Palette.Light:Palette.Shade;
            return skin;
        }

        private Mesh CoveredArm(Mesh arm,int skin)
        {
            Mesh copy=new Mesh(arm);
            for(int i=0;i<copy.Vertices.Length;i++)
            {
                V p=copy.Vertices[i].P;
                float a=Mathx.Tau*(i%(arm.Across+1))/arm.Across;
                float shade=.65f+.27f*Math.Abs(Mathx.Cos(a))+.07f*Mathx.Sin(a)-.23f*Mathx.Smooth(-38,-46,p.Y);
                int cuff=Style==Outfit.Puffer?Palette.Light:Cream;
                V baseColor=V.Mix(V.RGB(PawColor(skin)),V.RGB(cuff),Mathx.Smooth(-34,-31,p.Y));
                baseColor=V.Mix(baseColor,V.RGB(Palette.Light),Mathx.Smooth(-30,-27,p.Y));
                copy.Vertices[i].Tint=baseColor*((.77f+.23f*shade)/255);
            }
            return copy;
        }

        private float SleeveLength {get{return LongSleeve?28:Style==Outfit.Sport?25:20;}}
        private bool PuffSleeve {get{return girl&&!LongSleeve&&Style!=Outfit.Sport;}}
        private Mesh CollectionSleeve()
        {
            float length=SleeveLength;
            var sleeve=new Mesh(48,24,delegate(float u,float v){
                float a=u*Mathx.Tau;
                float volume=PuffSleeve?2f:Style==Outfit.Puffer?2:1;
                float r=(girl?12.9f:12.5f)+volume*Mathx.Sin(v*Mathx.Pi);
                if(PuffSleeve)r+=.85f*Mathx.Cos(9*a+.6f*v)*Mathx.Smooth(.78f,0,v)*Mathx.Smooth(0,.17f,v);
                if(Style==Outfit.Puffer)r+=.72f*Mathx.Cos(5*Mathx.Pi*v);
                float cap=Mathx.Sat((v-.5f)/.5f);
                r*=(float)Math.Sqrt(1-cap*cap);
                float y=-length+(length+11)*v;
                return new V(r*Mathx.Sin(a),y,r*Mathx.Cos(a)+.23f*Math.Max(0,-y));
            },null);
            sleeve.Pattern(delegate(float u,float v){
                float side=Mathx.Sin(u*Mathx.Tau);
                float shadow=.54f*side*side+.24f*Mathx.Smooth(.23f,0,v)+.46f*Mathx.Smooth(.61f,1,v);
                if(PuffSleeve)shadow+=.11f*Mathx.Cos(9*u*Mathx.Tau+.6f*v);
                if(Style==Outfit.Puffer)shadow+=.16f*(1-Mathx.Cos(5*Mathx.Pi*v));
                return Cloth(FabricShadow,0xffffff,1-shadow);
            });
            sleeve.Print=SleevePrint();
            sleeve.Print.MakeAreas=delegate{return Marked(SleevePrint);};
            return sleeve;
        }

        private Mesh CollectionCuff()
        {
            int color=Style==Outfit.Rain&&girl?Palette.Accent:Style==Outfit.Puffer?Palette.Light:Cream;
            float length=SleeveLength;
            var cuff=new Mesh(72,10,delegate(float u,float v){
                float a=u*Mathx.Tau,b=v*Mathx.Pi;
                float fold=PuffSleeve&&Style!=Outfit.Rain?.58f*Mathx.Sin(11*a):0;
                float r=9+((girl?5.32f:4.36f)+fold)*Mathx.Sin(b);
                return new V(r*Mathx.Sin(a),-length-2.35f*Mathx.Cos(b)+fold,r*Mathx.Cos(a)+length*.23f);
            },null);
            cuff.Pattern(delegate(float u,float v){
                float side=Mathx.Sin(u*Mathx.Tau);
                float light=.63f+.32f*Mathx.Sin(v*Mathx.Pi)-.31f*side*side+.055f*Mathx.Cos(30*u*Mathx.Tau);
                return V.RGB(color)*((.73f+.27f*light)/255);
            });
            return cuff;
        }

        private Mesh CollectionBoot()
        {
            bool rain=Style==Outfit.Rain;
            int shoe=rain?Palette.Accent:Palette.Shade;
            float[,] shape={
                {-.84f,0,0,0},{-.83f,.74f,.69f,0},{-.78f,.94f,.91f,.015f},
                {-.69f,1,.99f,.02f},{-.48f,1.01f,1,.03f},{-.41f,.985f,.97f,.03f},
                {-.35f,.981f,.97f,.03f},{-.06f,.99f,.96f,.02f},{.35f,.94f,.88f,-.04f},
                {.66f,.88f,.72f,-.12f},{.93f,.81f,.68f,-.13f},{1,0,0,0}
            };
            return Mesh.Lathe(shape,60,44,delegate(V p){
                float y=p.Y,sole=y<-.42f?1:0;
                float light=.3f+.4f*Math.Abs(p.Z)+.17f*y-.09f*p.X;
                light-=.41f*Mathx.Bell((y+.39f)/.048f,0)+.21f*Mathx.Smooth(-.7f,-.84f,y);
                int rim=rain?0x86b7e4:girl?0xffeedb:0x364366;
                V tone=V.Mix(V.RGB(shoe),V.RGB(rim),sole);
                float gloss=Mathx.Bell((p.X+.58f)/.26f,(y+.03f)/.35f);
                return V.Mix(tone*(.73f+.27f*light),V.RGB(0xfffaf3),(rain?.26f:.055f)*gloss)*(1/255f);
            });
        }

        // The ankle bends independently of the toe. Roll the opening back
        // into the shin so that the rim stays closed during kicks and climbs.
        private Mesh BootUpper()
        {
            bool rain=Style==Outfit.Rain;
            float top=rain?18f:15.45f;
            var shaft=new Mesh(56,28,delegate(float u,float v){
                float a=-Mathx.Tau*u;
                float r=1.022f-.093f*v+.064f*Mathx.Bell((v-.22f)/.127f,0);
                if(v<.16f)r*=.56f+.44f*Mathx.Smooth(0,.16f,v);
                if(v>.61f)r*=1-.45f*Mathx.Smooth(.61f,1,v);
                return new V(r*Mathx.Sin(a),r*Mathx.Cos(a),Mathx.Lerp(top,35,v));
            },null);
            shaft.Pattern(delegate(float u,float v){
                float facing=Mathx.Cos(u*Mathx.Tau);
                float l=.51f+.31f*facing+.13f*Mathx.Sin(2*Mathx.Tau*v);
                l-=.39f*Mathx.Bell((v-.34f)/.052f,0);
                int dye=rain?Palette.Accent:girl&&v<.44f?Cream:Palette.Shade;
                if(rain&&Math.Abs(v-.21f)<.033f)dye=0xabcef0;
                return V.RGB(dye)*((.77f+.23f*l)/255);
            });
            return shaft;
        }

        private void CollectionFabric(int skin)
        {
            Pants.Print=BodyPrint();
            Pants.Print.MakeAreas=delegate{return Marked(BodyPrint);};
            int legColor=HasGatheredSkirt?skin:Palette.Shade;
            Leg.Pattern(delegate(float u,float v){
                float facing=Mathx.Cos(u*Mathx.Tau);
                float shade=.37f+.23f*facing*facing+.21f*Mathx.Sin(v*Mathx.Pi);
                if(HasGatheredSkirt)return V.Mix(V.RGB(0xe2a337),V.RGB(skin),.28f+.60f*shade)*(1/255f);
                return V.RGB(legColor)*((.76f+.24f*shade)/255);
            });
            if(!girl&&(Style==Outfit.Overalls||Style==Outfit.Knit))Leg.Print=RibbedLeg();
            Hem.Pattern(delegate(float u,float v){
                float side=Mathx.Sin(u*Mathx.Tau);
                float shade=.54f+.25f*Mathx.Sin(v*Mathx.Pi)-.34f*side*side-.18f*Mathx.Cos(v*Mathx.Pi);
                int edging=Style==Outfit.Pajamas?Cream:Style==Outfit.Scarf?0xc5dbeb:legColor;
                return V.RGB(edging)*((.74f+.26f*shade)/255);
            });
            FitLap();
        }
    }
}
