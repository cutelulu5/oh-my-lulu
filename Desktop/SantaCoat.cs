using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        // Work in the resting fabric's height coordinates, as for the ribbon
        // coat. The irregular edges repeat at the front seam of each piece.
        private static void Fleece(Graphics g,int length,float bottom,float height)
        {
            using(var b=new SolidBrush(Paint.C(0x73212a,96)))g.FillRectangle(b,-2,bottom-.72f,length+4,height+1.48f);
            using(var b=new SolidBrush(Paint.C(0xf4ddcf)))g.FillRectangle(b,-2,bottom,length+4,height);
            int loops=length/4;
            for(int i=0;i<=loops;i++)
            {
                float x=i*length/(float)loops,y=bottom+height*.52f;
                float wave=Mathx.Cos(i*Mathx.Tau*5/loops);
                Paint.Oval(g,Paint.C(0xfff7ea),x,y+.27f*wave,3.4f,height*.54f+.31f*wave);
                Paint.Oval(g,Paint.C(0xfffefa,135),x,y+.8f,2.5f,height*.37f);
            }
        }

        private void SantaFabric()
        {
            const int length=320;
            using(var cloth=new Bitmap(length*PrintScale+1,96*PrintScale+1,PixelFormat.Format32bppArgb))
            {
                using(var g=Graphics.FromImage(cloth))
                {
                    Paint.Smooth(g);
                    g.Clear(Paint.C(Palette.Light));
                    g.ScaleTransform(PrintScale,PrintScale);
                    for(int x=0;x<=length;x+=length)
                    {
                        Paint.Fill(g,Paint.C(Palette.Shade,112),x-5,32,1,39,.5f);
                        Paint.Fill(g,Paint.C(0xff9976,80),x-4,32,1,39,.5f);
                    }
                    Fleece(g,length,28.5f,8.6f);
                    // Continue the satchel strap over the far shoulder and back.
                    var path=new PointF[129];
                    for(int i=0;i<path.Length;i++)
                    {
                        float u=i/(float)(path.Length-1);
                        path[i]=new PointF(u*length,63+29*Mathx.Sin(u*Mathx.Tau));
                    }
                    using(var p=Paint.Stroke(Paint.C(0x73181d,155),6.6f))g.DrawLines(p,path);
                    using(var p=Paint.Stroke(Paint.C(0xbf7134),5.6f))g.DrawLines(p,path);
                    using(var p=Paint.Stroke(Paint.C(0xffc366),4.1f))g.DrawLines(p,path);
                }
                var flat=new Print(cloth);
                foreach(Mesh piece in new[]{Pants,Waist,Shirt})
                {
                    FitPrint(piece,cloth,flat,0);
                    for(int i=0;i<piece.Vertices.Length;i++)
                    {
                        V p=piece.Vertices[i].P;
                        float light=.94f-.48f*Mathx.Smooth(37,14,p.Y)-.47f*Mathx.Smooth(51,67,p.Y);
                        light-=.31f*Mathx.Smooth(29,57,Math.Abs(p.X));
                        light-=.39f*Mathx.Bell((p.X+34)/14,(p.Y-44)/14)*Mathx.Smooth(0,27,p.Z);
                        piece.Vertices[i].Tint=Cloth(0x8c6573,0xffffff,light);
                    }
                }
            }
            using(var cloth=new Bitmap(128*PrintScale,48*PrintScale,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xc03632));
                g.ScaleTransform(PrintScale,PrintScale);
                using(var cuff=new SolidBrush(Paint.C(0xfff8ee)))g.FillRectangle(cuff,0,30,128,18);
                Fleece(g,128,28,7);
                g.Flush();
                Leg.Print=new Print(cloth);
            }
            Leg.Pattern(delegate(float u,float v){
                float light=.68f+.29f*Mathx.Cos(u*Mathx.Tau)+.07f*Mathx.Cos(16*u*Mathx.Tau);
                return Cloth(0xbe9291,0xffffff,light);
            });
            Hem.Pattern(delegate(float u,float v){
                return Cloth(0xd7ac9a,0xfffcf4,.38f+.5f*Mathx.Sin(v*Mathx.Pi)+.12f*Mathx.Cos(18*u*Mathx.Tau));
            });
        }

        private Mesh SantaSleeve(Mesh arm,int skin)
        {
            var sleeve=new Mesh(arm);
            const int length=72;
            using(var cloth=new Bitmap(length*PrintScale+1,56*PrintScale+1,PixelFormat.Format32bppArgb))
            {
                using(var g=Graphics.FromImage(cloth))
                {
                    Paint.Smooth(g);
                    g.Clear(Paint.C(skin));
                    g.ScaleTransform(PrintScale,PrintScale);
                    using(var b=new SolidBrush(Paint.C(Palette.Light)))g.FillRectangle(b,0,15,length+1,42);
                    Fleece(g,length,14.7f,8.1f);
                }
                FitPrint(sleeve,cloth,new Print(cloth),-48);
            }
            for(int i=0;i<sleeve.Vertices.Length;i++)
            {
                V p=sleeve.Vertices[i].P;
                if(p.Y<-34)continue;
                float light=.25f+.71f*Mathx.Smooth(-9,11,p.Z)+.07f*Mathx.Cos(p.Y*.64f);
                sleeve.Vertices[i].Tint=Cloth(0xa97270,0xffffff,light);
            }
            return sleeve;
        }

        private static Mesh SantaBoot(Mesh foot)
        {
            var boot=new Mesh(foot);
            using(var cloth=new Bitmap(240,208,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0x73352f));
                using(var sole=new SolidBrush(Paint.C(0xffefd8)))g.FillRectangle(sole,0,0,240,75);
                using(var welt=Paint.Stroke(Paint.C(0x471f1f),6))g.DrawLine(welt,0,78,240,78);
                g.Flush();
                boot.Print=new Print(cloth);
            }
            for(int i=0;i<boot.Vertices.Length;i++)
            {
                V p=boot.Vertices[i].P;
                float light=.74f*p.Z+.29f*p.Y+.32f*Mathx.Smooth(-.37f,-.58f,p.Y);
                V shine=new V(.32f,.51f,.49f)*Mathx.Bell((p.X+.28f)/.42f,(p.Y-.28f)/.22f);
                boot.Vertices[i].Tint=Cloth(0x98787a,0xffffff,light)+shine*Mathx.Smooth(.4f,.9f,p.Z);
            }
            return boot;
        }
    }
}
