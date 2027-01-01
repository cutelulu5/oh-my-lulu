using System;

namespace Lulu
{
    // The fabric sits behind the ears. The gathered edge rolls forward at
    // the temples, then runs underneath the cap to the nape.
    internal sealed partial class Wardrobe
    {
        private static Mesh GatheredCap()
        {
            // Each meridian finishes inside the rolled border, including
            // the transition behind the ears. No open ends in side views.
            var cap=new Mesh(208,46,delegate(float u,float v){
                float a=(.5f-u)*Mathx.Tau,s=Mathx.Sin(a),c=Mathx.Cos(a);
                float rear=Mathx.Smooth(.12f,-.58f,c);
                float t=v*Mathx.Pi*.5f,r=Mathx.Sin(t),p=Mathx.Cos(t);
                float wave=Mathx.Cos(24*a+.6f*Mathx.Sin(5*a)+2*v);
                float pleat=.92f*wave*Mathx.Smooth(.49f,1,v);
                float fold=Scallop(a)*Mathx.Smooth(.7f,1,v);
                return new V(s*(61.25f+pleat+1.5f*fold+rear*2.5f)*r,
                    2+35.6f*p+(2.55f+3*rear+c*(38.3f+2.25f*c+1.9f*fold+pleat))*r,
                    -39*p+(9+38*c-12*c*c+1.8f*fold-pleat-rear*(11.5f-6*c*c))*r);
            },null);
            cap.Pattern(delegate(float u,float v){
                float a=(.5f-u)*Mathx.Tau;
                float side=Mathx.Sin(a),wave=Mathx.Cos(24*a+.6f*Mathx.Sin(5*a)+2*v);
                float h=2+32.8f*Mathx.Cos(v*Mathx.Pi*.5f)+(2.55f+38.3f*Mathx.Cos(a))*Mathx.Sin(v*Mathx.Pi*.5f);
                float gather=Mathx.Smooth(.36f,.99f,v);
                float shade=.34f*Mathx.Smooth(26,-30,h)+.14f*side*side*v
                    +gather*(.095f+.088f*wave+.25f*Mathx.Smooth(.82f,1,v));
                return Cloth(0xc69c86,0xffffff,1-shade);
            });
            return cap;
        }

        // One closed ribbon, running from the forehead to the nape and
        // back. The waves are smooth in depth as well as in silhouette.
        private static float Scallop(float a)
        {
            return Mathx.Cos(13*a+.36f*Mathx.Sin(5*a));
        }
        private static V BonnetRoll(float u,float v)
        {
            float a=(u-.5f)*Mathx.Tau,s=Mathx.Sin(a),c=Mathx.Cos(a);
            float fold=Scallop(a),side=s*s,t=Mathx.Tau*v;
            float across=-Mathx.Cos(t),rise=Mathx.Sin(t);
            float rear=Mathx.Smooth(.12f,-.58f,c);
            float x=s*(61.1f+rear*2.5f+5.7f*across+(2.05f+.42f*across)*fold);
            float y=4.55f+2*rear+c*(38.3f+1.35f*c+6.15f*across+3.2f*fold)-side*rise*3;
            float z=9+38*c-12*c*c-rear*(12.6f-5.2f*c*c)-4.45f*across+6.15f*rise+(3.7f-.4f*across)*fold;
            return new V(x,y,z);
        }

        private static Mesh RolledEdge()
        {
            var roll=new Mesh(264,26,BonnetRoll,null);
            roll.Pattern(delegate(float u,float v){
                float a=(u-.5f)*Mathx.Tau;
                float fold=Scallop(a),light=Mathx.Sin(v*Mathx.Tau)*Mathx.Cos(a);
                float rim=Mathx.Smooth(-.92f,.26f,-Mathx.Cos(v*Mathx.Tau));
                return Cloth(0xb98e72,0xfffcf4,.37f+.19f*fold+.38f*rim+.21f*light);
            });
            return roll;
        }

        private static Mesh BonnetLining()
        {
            return new Mesh(200,12,delegate(float u,float v){
                float a=(u-.5f)*Mathx.Tau;
                V seam=BonnetRoll(u,.8f);
                V inner=new V(54*Mathx.Sin(a),5+33*Mathx.Cos(a),-5+27*Mathx.Cos(a));
                return V.Mix(inner,seam,.5f+.5f*Mathx.Cos(v*Mathx.Tau))
                    +new V(Mathx.Sin(a),Mathx.Cos(a),0)*(2*Mathx.Sin(v*Mathx.Tau));
            },delegate(V p){return Cloth(0xdab399,0xffffff,.63f+.17f*Mathx.Sin(p.Y*.43f));});
        }

        // The cream ring has a flat padded centre, a rounded lip and a
        // shadow underneath. It is a separate solid around the orange.
        private static Mesh PaddedRing()
        {
            return Mesh.Lathe(new float[,]{
                {-4.65f,0,0},{-4.5f,23,20.8f},{-4.2f,27,24.5f},
                {-3.4f,28.45f,25.6f},{-1.45f,29.1f,26.2f},{1.1f,29.18f,26.3f},
                {2.9f,28.6f,25.7f},{4.05f,26.7f,24.15f},{4.32f,22,20},{4.4f,0,0}
            },80,24,delegate(V p){
                float light=Mathx.Smooth(-4.9f,2.45f,p.Y);
                return Cloth(0xe5ab61,0xfff8dc,.18f+.81f*light-.062f*p.X/29);
            });
        }
    }

    internal sealed partial class Model
    {
        private static class Sprout
        {
            public static readonly Mesh Fruit=Mesh.Lathe(new float[,]{
                {-12.9f,0,0},{-12.1f,14,13},{-11.2f,19,17},{-9.7f,20.4f,18},
                {-5.2f,20.7f,18},{-.25f,20.5f,18},{4,17.3f,15},{7.2f,13.4f,12.1f},
                {9,8.4f,7.8f},{9.9f,0,0}
            },64,24,delegate(V p){
                float light=.17f+.5f*Mathx.Smooth(-10,10,p.Y)+.2f*Mathx.Smooth(20,0,Math.Abs(p.X));
                return Wardrobe.Cloth(0xd96821,0xffbc55,light-.3f*Mathx.Bell((p.Y+4.9f)/1.9f,0));
            });
            public static readonly Mesh Leaf=Mesh.Globe(40,22,delegate(V p){
                float tip=1-.21f*Math.Abs(p.X);
                return new V(p.X,p.Y*tip,p.Z*tip+.31f*p.X*p.X+.13f*Math.Abs(p.Y));
            },delegate(V p){
                float vein=Mathx.Bell(p.Y/.092f,0);
                float light=.59f+.26f*p.X+.15f*p.Y-.2f*vein-.11f*p.Y*p.Y;
                return Wardrobe.Cloth(0x81952f,0xd0e569,light);
            });
            public static readonly Mesh Bud=Mesh.Globe(52,28,delegate(V p){
                return new V(16.2f*p.X,12.4f*p.Y,16.2f*p.Z);
            },delegate(V p){
                return Wardrobe.Cloth(0xe87e2e,0xffbe59,.36f+.44f*p.Y/12+.14f*Mathx.Cos(p.X/9));
            });
            public static readonly Mesh Brow=new Mesh(28,10,delegate(float u,float v){
                float x=24+9.2f*(u-.5f),a=v*Mathx.Tau;
                float y=27.7f-1.58f*Mathx.Pow(2*u-1,2)-1.1f*(u-.5f);
                float r=.52f*Mathx.Pow(Math.Max(0,Mathx.Sin(u*Mathx.Pi)),.3f);
                return new V(x,y+r*Mathx.Cos(a),Sculpt.Face(x,y)+.33f+r*Mathx.Sin(a));
            },null);
        }

        private void Crown(Frame f,float flop)
        {
            if(!s.Girl)
            {
                Part(Sprout.Bud,f,0xffffff);
                Dot(f.Move(0,13.3f,0),2.35f,3.9f,2.25f,0x799441);
                return;
            }
            Part(Sprout.Fruit,f,0xffffff);
            Dot(f.Move(0,10.46f,0),1.63f,2.65f,1.52f,0x91a640);
            for(int side=-1;side<=1;side+=2)
            {
                // Splay the leaves in depth too, so both read in profile.
                Frame leaf=f.Move(0,10.1f,side*.35f).RY(side<0?153:-10)
                    .RZ((side<0?32:37)-.3f*flop).Move(9.6f,0,0).RX(side*12);
                Part(Sprout.Leaf,leaf.Size(10.8f,4.9f,2.5f),0xffffff);
            }
        }
    }
}
