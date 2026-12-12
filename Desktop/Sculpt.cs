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
        // Fixed dyes in object space. No camera, surface normal or light
        // enters these colours, even as the head turns or the cap moves.
        private V FaceColor(V p)
        {
            float x=Math.Abs(p.X),y=p.Y,front=Mathx.Smooth(13,35,p.Z);
            float d=Muzzle(Girl?1.05f*x:x,y);
            float snout=Mathx.Smooth(Girl?1.13f:1.07f,Girl?.66f:.81f,d)*front;
            // Honey yellow on the forehead, deeper gold around the cheeks.
            float cap=Mathx.Bell(x/51,(y-24)/44);
            V fur=V.Mix(Tint(Girl?0xf7ac33:0xf9af34),Tint(Girl?0xffc655:0xffcc60),cap);
            float sides=Mathx.Smooth(28,55,x)*Mathx.Smooth(-36,-4,y);
            fur=V.Mix(fur,Tint(Girl?0xffc85a:0xffce64),.72f*sides);
            float high=Math.Max(0,y);
            float edge=Mathx.Smooth(.63f,1.06f,x*x/(57*57)+high*high/(50*50));
            fur=V.Mix(fur,Tint(0xe89c2a),.32f*edge);
            float brow=Mathx.Bell((x-Eyes.Spacing)/12,(y-Eyes.Level(Girl)-6)/9);
            fur=V.Mix(fur,Tint(0xd68221),.26f*front*brow);
            float chin=Mathx.Smooth(-19,-50,y);
            fur=V.Mix(fur,Tint(0xe48819),.63f*chin);
            // The boy has a distinct tangerine muzzle. Lumei's is softer
            // and blends farther into the peach-coloured cheeks.
            float orange=Mathx.Bell(x/51,(y-2)/40);
            V nose=V.Mix(Tint(Girl?0xf79521:0xf27b16),Tint(Girl?0xffac2d:0xfd9615),orange);
            float hem=Mathx.Smooth(-39,-51,y);
            nose=V.Mix(nose,Tint(Girl?0xed8a1d:0xe67412),.26f*chin+.18f*hem);
            nose=V.Mix(nose,Tint(Girl?0xffb345:0xffa638),.11f*Mathx.Bell(x/18,(y+25)/10));
            V c=V.Mix(fur,nose,snout);
            if(Girl)c=V.Mix(c,Tint(0xff934b),.42f*front*Mathx.Bell((x-34)/12,(y+11)/12));
            return c;
        }

        // A small colour difference marks the hems and sewn sections.
        public static V Thread(float f)
        {
            f=Mathx.Sat(f);
            return new V(1-.085f*f,1-.194f*f,1-.212f*f);
        }

        public Sculpt(bool girl)
        {
            Girl=girl; Skin=girl?0xfbc052:0xfdc454;
            Head=new Mesh(124,76,HeadPoint,FaceColor);
            Torso=Mesh.Lathe(new float[,]{
                {31,0,0},{42,44,37},{53,49,40.5f},{59,48.5f,39.5f},{68,46.2f,34.5f},
                {76,42,30},{84,34,25},{90,26,24},{91,0,0}
            },48,25,delegate(V p) {
                float f=1.25f*Mathx.Smooth(58,76,p.Y-.005f*p.X*p.X)+.94f*Mathx.Smooth(23,43,Math.Abs(p.X));
                return Thread(.68f*f+.23f*Mathx.Smooth(60,55,p.Y));
            });

            // Broad, forward facing feet with a subtly flattened contact patch.
            Foot=Mesh.Globe(36,23,delegate(V p){
                float y=Mathx.SignedPow(p.Y,.878f);
                return new V(p.X*(1-.105f*y),y<-.68f?-.68f+(y+.68f)*.50f:y,p.Z);
            },delegate(V p){
                float f=Mathx.Smooth(.60f,.10f,p.Z)+Mathx.Smooth(-.42f,-.82f,p.Y);
                V c=V.Mix(Tint(girl?0xf29920:0xf18e14),Tint(0xe2740b),.6f*Mathx.Sat(f));
                float pad=Mathx.Bell(p.X/.84f,(p.Y-.18f)/.96f);
                return V.Mix(c,Tint(girl?0xfec049:0xffb536),pad*(1-.43f*Mathx.Sat(f)));
            });

            Ear=Mesh.Globe(32,21,delegate(V p){
                return new V(p.X*(1+.14f*p.Y),p.Y,p.Z-.95f*Mathx.Bell(p.X*1.55f,(p.Y-.06f)*1.43f)*Mathx.Smooth(0,.45f,p.Z));
            },delegate(V p){
                float d=p.X*p.X*1.82f+(p.Y-.1f)*(p.Y-.1f)*1.82f;
                float inside=Mathx.Smooth(1.04f,.53f,d)*Mathx.Smooth(-.05f,.065f,p.Z);
                V rim=V.Mix(Tint(0xf6aa29),Tint(0xffce65),Mathx.Smooth(-.5f,.9f,p.Y));
                V center=V.Mix(Tint(0xd96d10),Tint(0xfea829),Mathx.Sat(d));
                return V.Mix(rim,center,inside);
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
                float band=Mathx.Smooth(.16f,1,Math.Abs(side));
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
