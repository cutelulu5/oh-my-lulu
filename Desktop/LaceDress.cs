using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        private Mesh lap;
        private V[] drape;
        private float lastStand=-1;

        // Let the embroidered hem settle over the knees when sitting. Only
        // the dress moves. The standing cut, feet and leg joints stay intact.
        private void FitLap()
        {
            lap=new Mesh(Pants){Print=Pants.Print};
            drape=new V[Pants.Vertices.Length];
            for(int i=0;i<drape.Length;i++)
            {
                V p=Pants.Vertices[i].P;
                float x=Math.Abs(p.X),knee=Mathx.Smooth(0,26,x);
                float front=Mathx.Smooth(0,19,p.Z)*Mathx.Smooth(53,37,x);
                float hem=Mathx.Smooth(3,12,p.Y)*Mathx.Sat((50-p.Y)/36);
                float width=Math.Sign(p.X)*5.9f*Mathx.Smooth(24,40,x);
                V sitting=p;
                if(HasGatheredSkirt)
                {
                    if(Collection)
                    {
                        // A loose skirt clears the knees as a single layer.
                        // Keep the lowest row with the pleats, including the
                        // centre of the hem between the two rain boots.
                        hem=Mathx.Smooth(50,7,p.Y);
                        float arch=Mathx.Bell((x-26)/16,0);
                        float toe=Style==Outfit.Rain?3.7f:0;
                        sitting+=new V(width,6+(12.4f+toe)*arch,6+(10+toe)*arch)*(front*hem);
                    }
                    else sitting+=new V(width,10+4.5f*knee,5+15*knee)*(front*hem);
                }
                if(Collection)
                {
                    int stride=Pants.Across+1;
                    p=StandingCut(p,(i%stride)/(float)Pants.Across,(i/stride)/(float)Pants.Rows);
                    Pants.Vertices[i].P=p;
                }
                drape[i]=sitting-p;
            }
        }

        public Mesh Bottom(float stand)
        {
            if(lap==null||stand==1)return Pants;
            if(lastStand==stand)return lap;
            lastStand=stand;
            for(int i=0;i<drape.Length;i++)
                lap.Vertices[i].P=Pants.Vertices[i].P+drape[i]*(1-stand);
            return lap;
        }

        // A flared skirt with a shorter red overskirt over a white petticoat.
        // The two stitched edges and the embroidery share the pleats' UVs.
        private static Mesh LaceSkirt()
        {
            float[,] profile={
                {3,0,0},{4,33,29},{6,48,42},{8,51,44},{11,49,43},
                {12,52,45},{14,53,46.4f},{17,52.5f,46},{25,49.8f,44},
                {34,46.2f,41},{44,42.9f,38.6f},{50,40.6f,36.5f},{50,0,0}
            };
            return new Mesh(160,36,delegate(float u,float v){
                float a=u*Mathx.Tau,y=Mesh.Curve(profile,0,v);
                float fold=1.47f*Mathx.Cos(16*a+.5f*Mathx.Sin(5*a)+v)*Mathx.Smooth(50,17,y)*Mathx.Smooth(3,8,y);
                float lace=Mathx.Cos(32*a)*(.73f*Mathx.Bell((y-13)/3.3f,0)+.48f*Mathx.Bell((y-7)/2,0));
                float width=Mesh.Curve(profile,1,v),depth=Mesh.Curve(profile,2,v);
                if(y>44)
                {
                    width=Math.Min(width,42.9f-.39f*(y-44));
                    depth=Math.Min(depth,38.6f-.35f*(y-44));
                }
                return new V((width+fold)*Mathx.Sin(a),y+lace,(depth+fold)*Mathx.Cos(a));
            },null);
        }

        private static void Fir(Graphics g,float x,float y)
        {
            Paint.Fill(g,Paint.C(0xf1b359),x-.85f,y-1,1.7f,4,.6f);
            for(int k=0;k<3;k++)
            {
                float w=6.4f-1.15f*k,b=y+3.6f*k;
                using(var brush=new SolidBrush(Paint.C(k==0?0x13553d:k==1?0x20714b:0x32905c)))
                    g.FillPolygon(brush,new[]{new PointF(x-w,b),new PointF(x,b+7),
                        new PointF(x+w,b),new PointF(x,b-.8f)});
            }
            for(int j=0;j<3;j++)
                Paint.Oval(g,Paint.C(j==1?0xffefc4:0xffc453),x+(j==1?-2:2),y+2+2.9f*j,.86f,.93f);
            var star=new PointF[10];
            for(int i=0;i<10;i++)
            {
                float r=i%2==0?3:1.4f;
                star[i]=new PointF(x+r*Mathx.Sin(i*Mathx.Pi/5),y+14.3f+r*Mathx.Cos(i*Mathx.Pi/5));
            }
            using(var gold=new SolidBrush(Paint.C(0xffd062)))g.FillPolygon(gold,star);
        }

        private static Print Embroidery(int red)
        {
            const int length=320;
            using(var cloth=new Bitmap(length*PrintScale+1,120*PrintScale+1,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(red));
                g.ScaleTransform(PrintScale,PrintScale);
                using(var lace=new SolidBrush(Paint.C(0xfff9ec)))g.FillRectangle(lace,0,0,length+1,38);
                using(var thread=Paint.Stroke(Paint.C(0xfff7e5),1.45f))
                {
                    for(int x=0;x<length;x+=10)
                    {
                        Paint.Oval(g,Paint.C(0xfff4e7),x+5,59.5f,4.9f,6.5f);
                        Paint.Oval(g,Paint.C(red),x+5,61,3.4f,5.7f);
                        Paint.Oval(g,Paint.C(0xfff6ee),x+5,59,1.25f,1.45f);
                        Paint.Oval(g,Paint.C(0xc78874),x+5,31,1.12f,1.7f);
                    }
                    g.DrawLine(thread,0,62,length,62);
                    for(int x=0;x<=length;x+=32)
                    {
                        for(int i=0;i<3;i++)
                        {
                            float a=i*Mathx.Pi/3,dx=5.3f*Mathx.Sin(a),dy=6*Mathx.Cos(a);
                            g.DrawLine(thread,x-dx,73-dy,x+dx,73+dy);
                        }
                        if(x<length)Fir(g,x+16,66.7f);
                    }
                }
                foreach(int x in new[]{36,length-36})
                {
                    Paint.Fill(g,Paint.C(0x95252a),x-9.5f,89.2f,19,5,2.1f);
                    Paint.Fill(g,Paint.C(0xfff6e8),x-9,90.5f,18,4.1f,1.8f);
                }
                g.Flush();
                return new Print(cloth);
            }
        }

        private void LaceFabric()
        {
            Pants.Print=Embroidery(Palette.Light);
            Pants.Pattern(delegate(float u,float v){
                float a=u*Mathx.Tau,fold=Mathx.Cos(16*a+.5f*Mathx.Sin(5*a)+v);
                float light=.74f+.19f*fold+.07f*Mathx.Cos(6*a)-.48f*Mathx.Bell((v-.334f)/.063f,0);
                return Cloth(0x915061,0xffffff,light-.32f*Mathx.Smooth(.83f,.92f,v));
            });
            Waist.Pattern(delegate(float u,float v){
                return Cloth(0xe2b2a0,0xfff9ee,.23f+.77f*Mathx.Sin(v*Mathx.Pi));
            });
            Leg.Pattern(delegate(float u,float v){
                return Cloth(Palette.Shade,Palette.Light,.4f+.2f*Mathx.Cos(11*u*Mathx.Tau+v));
            });
            Hem.Pattern(delegate(float u,float v){
                return Cloth(0xce988a,0xfff8ed,.55f+.24f*Mathx.Sin(v*Mathx.Pi)+.19f*Mathx.Sin(11*u*Mathx.Tau));
            });
            FitLap();
        }
    }

    internal sealed partial class Model
    {
        private void LaceDetails(Frame body)
        {
            for(int i=-1;i<=1;i+=2)
            {
                Frame collar=body.Move(i*15.2f,71.7f,30.1f).RY(i*20).RX(-12).RZ(i*14);
                Part(clothes.Collar,collar.Size(1.04f,1.16f,1),0xffffff,Dye.Collar);
                for(int j=-3;j<=3;j++)
                {
                    float a=.33f*j;
                    Dot(collar.Move(14.4f*Mathx.Sin(a),-7.73f*Mathx.Cos(a)+.11f*j*j,.54f-.26f*j*j),
                        2.86f,2.42f,1.54f,0xfff4e5);
                }
                Frame bow=body.Move(0,50,38.7f).RZ(i*9).Move(i*7.4f,0,0).RY(i==1?0:180);
                Part(clothes.Bow,bow.Size(7.36f,5.13f,3.1f),0xffffff,Dye.Tie);
                Frame tail=body.Move(i*9.3f,37.5f,46.1f).RZ(i*27).RX(-39);
                Part(clothes.Tie,tail.Size(1.57f,1,1),0xffffff,Dye.Tie);
            }
            Dot(body.Move(0,59,35),1.65f,1.65f,.81f,0xffdfac);
            Ball(body.Move(0,50.4f,41.1f),3.9f,4.3f,3.1f,0xfff6e9);
        }
    }
}
