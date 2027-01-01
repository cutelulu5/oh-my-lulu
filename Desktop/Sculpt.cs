using System;

namespace Lulu
{
    // One unit is about 1.43 pixels in the user's seated pair photograph.
    // Origin at the centre of the seat. The crown and chin span 100.25 model units.
    internal sealed class Sculpt
    {
        public readonly bool Girl;
        public readonly int Skin;
        public readonly Mesh Head, Ear, Foot, Leaf, Tangerine, Torso;
        public readonly Mesh[] Arms=new Mesh[2];
        public static readonly Mesh Ball=Mesh.Globe(22,14,null,null);
        public static readonly Mesh Detail=Mesh.Globe(12,8,null,delegate(V p){
            return Thread(.63f*Mathx.Smooth(.85f,.05f,Math.Abs(p.Z)));
        });
        public static float SmileY(bool girl){return girl?-24.1f:-25.3f;}

        // Two cubic arcs from crown to cheek and cheek to chin. They
        // share the vertical tangent at the widest point. The same section
        // fits the eye sockets, bonnet and hands to the curved surface.
        private static float Bezier(float a,float b,float c,float d,float t)
        {
            float s=1-t;
            return s*s*(s*a+3*t*b)+t*t*(3*s*c+t*d);
        }
        private static float Level(float v)
        {
            return v<.5f?Bezier(-50,-50,-35.6f,-7.6f,2*v):
                Bezier(-7.6f,20.4f,50.25f,50.25f,2*v-1);
        }
        private static void Section(float v,out float w,out float f,out float b)
        {
            if(v<.5f)
            {
                float t=v*2;
                w=Bezier(0,31.4f,57.25f,57.25f,t);
                f=Bezier(13.5f,47.5f,63,59.2f,t);
                b=Bezier(13.5f,-27.4f,-49.2f,-49.2f,t);
            }
            else
            {
                float t=v*2-1;
                w=Bezier(57.25f,57.25f,32.8f,0,t);
                f=Bezier(59.2f,55.4f,38.5f,0,t);
                b=Bezier(-49.2f,-49.2f,-31,0,t);
            }
        }
        // Give the front of the skull one continuous curve from brow to chin.
        // The orange muzzle is a coloured area of this surface.
        private static float Power(float y) {return 1-.10f*Mathx.Smooth(45,22,y)*Mathx.Smooth(-50,-20,y);}
        private static float Muzzle(float x,float y)
        {
            return Mathx.Pow(Math.Abs(x)/49.8f,2.08f)+Mathx.Pow(Math.Abs(y+18.3f)/30.5f,2.03f);
        }
        private static V HeadPoint(float u,float v)
        {
            float y=Level(v),w,f,b;
            Section(v,out w,out f,out b);
            float a=u*Mathx.Tau, power=Power(y);
            float x=w*Mathx.SignedPow(Mathx.Sin(a),power);
            float z=.5f*(f+b+(f-b)*Mathx.SignedPow(Mathx.Cos(a),power));
            return new V(x,y,z);
        }
        public static float Face(float x,float y)
        {
            float lo=0,hi=1;
            for(int i=0;i<10;i++)
            {
                float v=(lo+hi)*.5f;
                if(Level(v)>y) hi=v; else lo=v;
            }
            float low=Level(lo),high=Level(hi),w,f,b;
            hi=Mathx.Lerp(lo,hi,Mathx.Sat((y-low)/(high-low)));
            Section(hi,out w,out f,out b);
            if(w<=.0001f)return f;
            float power=Power(y);
            return .5f*(f+b+(f-b)*Mathx.Pow(Mathx.Sat(1-Mathx.Pow(Math.Abs(x)/w,2/power)),power*.5f));
        }

        private static V Tint(int c) {return V.RGB(c)*(1/255f);}
        // A small colour difference marks the hems and sewn sections.
        public static V Thread(float f)
        {
            f=Mathx.Sat(f);
            return new V(1-.085f*f,1-.194f*f,1-.212f*f);
        }

        // One face palette per character, independent of clothing and bonnet folds.
        private V FaceColor(V p)
        {
            float x=Math.Abs(p.X),y=p.Y;
            float diffuse=.26f+.69f*Mathx.Smooth(-49,49,y)+.095f*Mathx.Smooth(-54,24,p.Z)
                -.11f*Mathx.Smooth(36,57,x)-.26f*Mathx.Smooth(-31,-51,y)-.044f*p.X/57;
            V fur=V.Mix(Tint(0xe79532),Tint(Girl?0xffeb87:0xfdda80),diffuse);
            // Lumei's golden oval has a narrower transition than Lulu's.
            // A band of yellow remains visible around both sides of it.
            float d=Muzzle(x*(Girl?.99f:.92f),y-(Girl?-4.2f:1.2f));
            float snout=Mathx.Smooth(Girl?1.05f:1.16f,Girl?.915f:.76f,d)*Mathx.Smooth(9,34,p.Z);
            if(Girl)
            {
                float glow=Mathx.Bell((d-1.05f)/.32f,0)*Mathx.Smooth(17,36,p.Z)*Mathx.Smooth(-37,-10,y);
                fur=V.Mix(fur,Tint(0xffec85),.61f*glow);
            }
            float light=.15f+.61f*Mathx.Smooth(-51,13,y)+.23f*Mathx.Smooth(56,18,x)
                -.035f*p.X/57-.18f*Mathx.Smooth(-40,-51,y);
            V nose=V.Mix(Tint(Girl?0xe79b35:0xe5782c),Tint(Girl?0xffc45a:0xf6a84e),light);
            return V.Mix(fur,nose,snout);
        }

        // With a bent leg the ankle goes behind the toes. Interpolate
        // matching sections during the rise so the heel stays on the floor.
        private readonly Mesh ankle,flexed;
        private float lastRise=-1;
        public Mesh FootFor(float rise)
        {
            if(ankle==null||rise<=0)return Foot;
            if(rise>=1)return ankle;
            if(rise!=lastRise)
            {
                for(int i=0;i<Foot.Vertices.Length;i++)
                {
                    flexed.Vertices[i].P=V.Mix(Foot.Vertices[i].P,ankle.Vertices[i].P,rise);
                    flexed.Vertices[i].Tint=V.Mix(Foot.Vertices[i].Tint,ankle.Vertices[i].Tint,rise);
                }
                lastRise=rise;
            }
            return flexed;
        }
        private static Mesh RoundedFoot(bool girl,bool standing)
        {
            // Carry the instep up under the hem. The underside is level
            // only at the contact patch, with a rolled edge around it.
            return Mesh.Lathe(standing?new float[,]{
                {-.84f,0,0},{-.83f,.48f,.44f},{-.76f,.73f,.68f},{-.59f,.9f,.85f},
                {-.32f,.98f,.97f},{-.10f,1,1},{.22f,.96f,.95f},{.55f,.93f,.87f},
                {1.08f,1,.84f},{1.35f,.93f,.75f},{1.48f,0,0}
            }:new float[,]{
                {-.84f,0,0},{-.82f,.41f,.38f},{-.74f,.68f,.65f},{-.53f,.88f,.85f},
                {-.28f,.98f,.97f},{-.02f,1,1},{.23f,.96f,.96f},{.50f,.87f,.85f},
                {.75f,.69f,.65f},{.92f,.43f,.42f},{1.01f,0,0}
            },52,34,delegate(V p){
                float edge=Mathx.Smooth(.62f,1,Math.Abs(p.X));
                float ankle=Mathx.Smooth(.13f,1.15f,p.Y);
                float light=.86f-.066f*p.X-.15f*edge-.41f*ankle-.42f*Mathx.Smooth(-.47f,-.81f,p.Y);
                if(girl)light-=.17f*Mathx.Bell((Math.Abs(p.X)-.27f)/.036f,(p.Y+.7f)/.29f)*Mathx.Smooth(.4f,.9f,p.Z);
                return V.Mix(Tint(0xd8902a),Tint(0xffda73),Mathx.Sat(light));
            });
        }

        public Sculpt(bool girl,bool collection=false)
        {
            Girl=girl; Skin=collection?0xffd966:0xfdc454;
            Head=new Mesh(148,88,HeadPoint,FaceColor);
            Torso=Mesh.Lathe(new float[,]{
                {31,0,0},{42,44,37},{53,49,40.5f},{59,48.5f,39.5f},{68,46.2f,34.5f},
                {76,42,30},{84,34,25},{90,26,24},{91,0,0}
            },48,25,delegate(V p) {
                float f=1.25f*Mathx.Smooth(58,76,p.Y-.005f*p.X*p.X)+.94f*Mathx.Smooth(23,43,Math.Abs(p.X));
                return Thread(.68f*f+.23f*Mathx.Smooth(60,55,p.Y));
            });

            // Broad, forward facing feet with a subtly flattened contact patch.
            if(collection)
            {
                ankle=RoundedFoot(girl,true);
                flexed=new Mesh(ankle);
            }
            Foot=collection?RoundedFoot(girl,false):Mesh.Globe(36,23,delegate(V p){
                float y=Mathx.SignedPow(p.Y,.878f);
                return new V(p.X*(1-.105f*y),y<-.68f?-.68f+(y+.68f)*.50f:y,p.Z);
            },delegate(V p){
                float f=Mathx.Smooth(.60f,.10f,p.Z)+Mathx.Smooth(-.42f,-.82f,p.Y);
                V c=V.Mix(Tint(0xf18e14),Tint(0xe2740b),.6f*Mathx.Sat(f));
                float pad=Mathx.Bell(p.X/.84f,(p.Y-.18f)/.96f);
                return V.Mix(c,Tint(0xffb536),pad*(1-.43f*Mathx.Sat(f)));
            });

            Ear=Mesh.Globe(32,21,delegate(V p){
                return new V(p.X*(1+.14f*p.Y),p.Y,p.Z-(collection?.5f:.95f)*Mathx.Bell(p.X*1.55f,(p.Y-.06f)*1.43f)*Mathx.Smooth(0,.45f,p.Z));
            },delegate(V p){
                float d=p.X*p.X*1.82f+(p.Y-.1f)*(p.Y-.1f)*1.82f;
                float inside=Mathx.Smooth(1.04f,.53f,d)*Mathx.Smooth(-.05f,.065f,p.Z);
                return V.Mix(Tint(0xf0ac38),Tint(0xffdf76),.67f+.33f*p.Y-.38f*inside);
            });
            for(int i=0;i<2;i++) Arms[i]=Mesh.Lathe(new float[,]{
                {-46,0,0,9},{-45,4.6f,5.4f,9},{-41,8.3f,8.8f,8.6f},{-33,10.26f,10,7.4f},
                {-23,10.75f,11,5},{-11,10.95f,11.8f,2},{-3,10.4f,11.4f,.3f},
                {3,7.9f,8.7f,0},{7,0,0,0}
            },28,23,null,delegate(V p){
                float curve=(girl?1.26f:2.58f)*Mathx.Bell((p.Y+24)/12.6f,0);
                return new V(p.X+(2*i-1)*curve,p.Y,p.Z+2.83f*Mathx.Smooth(-26,-43,p.Y));
            });
            foreach(var arm in Arms)arm.Pattern(delegate(float u,float v) {
                float side=Mathx.Cos(u*Mathx.Tau);
                float band=collection?.36f+.64f*Math.Abs(side):Mathx.Smooth(.16f,1,Math.Abs(side));
                float ends=Mathx.Smooth(.32f,.04f,v)+Mathx.Smooth(.70f,.99f,v);
                return V.Mix(Tint(0xf3c996),Tint(0xfffbf8),band*(1-.36f*ends));
            });
            Tangerine=Mesh.Globe(36,22,delegate(V p){
                float h=p.Y*(1-.085f*Mathx.Pow(Math.Abs(p.Y),10));
                return new V(p.X*16.5f,h*13.5f,p.Z*16);
            },delegate(V p) {
                float peel=Mathx.Bell(p.X/15f,(p.Y-3)/12f);
                return V.Mix(Tint(0xd95807),Tint(0xfd9719),peel);
            });
            Leaf=Mesh.Globe(20,14,delegate(V p){
                return new V(p.X,p.Y*(1+.13f*p.X),p.Z+.7f*p.X*p.X);
            },delegate(V p){
                return V.Mix(Tint(0xeab374),Tint(0xffffe9),Mathx.Smooth(-1,.72f,p.X));
            });
        }
    }
}
