using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal sealed partial class Wardrobe
    {
        public readonly Mesh[] Boots,CoatArms;
        private readonly Mesh rightLeg;
        public Mesh LegFor(int side){return side>0&&rightLeg!=null?rightLeg:Leg;}
        private const int Pine=0x36594f,RedTape=0xbe3c36,GreenTape=0x25704c,WhiteTape=0xffefe1;
        private const int PrintScale=4;

        // The front is at the wrap seam. A sine keeps the crossed ribbons
        // continuous over both sides and crosses them again at the back.
        private static void Ribbon(Graphics g,int length,float height,float rise,int color,int repeats)
        {
            var path=new PointF[97];
            for(int i=0;i<path.Length;i++)
            {
                float t=i/(float)(path.Length-1);
                path[i]=new PointF(length*t,height+rise*Mathx.Sin(Mathx.Tau*t));
            }
            using(var shadow=Paint.Stroke(Paint.C(0x141e18,110),7.9f))g.DrawLines(shadow,path);
            using(var edge=Paint.Stroke(Paint.C(color),6.7f))g.DrawLines(edge,path);
            using(var shine=Paint.Stroke(Paint.C(0xfff3d0,24),5.4f))g.DrawLines(shine,path);
            float step=length/(float)repeats;
            for(int i=0;i<repeats;i++)
            {
                float x=(i+.5f)*step,a=Mathx.Tau*x/length;
                var state=g.Save();
                g.TranslateTransform(x,height+rise*Mathx.Sin(a));
                g.RotateTransform((float)Math.Atan(rise*Mathx.Tau*Mathx.Cos(a)/length)/Mathx.Rad);
                bool star=i%2==0;
                int ink=color==WhiteTape?(star?RedTape:GreenTape):(star?0xffebac:0xffffef);
                using(var brush=new SolidBrush(Paint.C(ink)))
                {
                    if(star)
                    {
                        var points=new PointF[10];
                        for(int k=0;k<10;k++)
                        {
                            float r=k%2==0?2.94f:1.32f;
                            points[k]=new PointF(r*Mathx.Sin(k*Mathx.Pi/5),r*Mathx.Cos(k*Mathx.Pi/5));
                        }
                        g.FillPolygon(brush,points);
                    }
                    else
                    {
                        g.FillPolygon(brush,new[]{new PointF(0,2.9f),new PointF(-2.1f,-.3f),
                            new PointF(-1.25f,-.3f),new PointF(-2.8f,-2.1f),new PointF(2.8f,-2.1f),
                            new PointF(1.25f,-.3f),new PointF(2.1f,-.3f)});
                        g.FillRectangle(brush,-.48f,-2.8f,.96f,1.4f);
                    }
                }
                Paint.Oval(g,Paint.C(ink),-step*.33f,1,.68f,.68f);
                Paint.Oval(g,Paint.C(ink),step*.33f,-1,.65f,.65f);
                g.Restore(state);
            }
        }

        // Each piece has its own ring spacing. Map the print by height on the
        // resting mesh so the ribbons stay attached to it throughout the pose.
        private static void FitPrint(Mesh part,Bitmap cloth,Print flat,float bottom)
        {
            part.Print=new Print(cloth);
            for(int row=0;row<flat.Height;row++)
            {
                float v=row*part.Rows/(float)(flat.Height-1);
                int j=Math.Min(part.Rows-1,(int)v),p=j*(part.Across+1);
                float y=Mathx.Lerp(part.Vertices[p].P.Y,part.Vertices[p+part.Across+1].P.Y,v-j);
                int src=Math.Min(flat.Height-1,Math.Max(0,(int)Math.Round((y-bottom)*PrintScale)));
                Array.Copy(flat.Pixels,src*flat.Width,part.Print.Pixels,row*flat.Width,flat.Width);
            }
        }

        private void CoatFabric()
        {
            const int length=320;
            using(var cloth=new Bitmap(length*PrintScale+1,96*PrintScale+1,PixelFormat.Format32bppArgb))
            {
                using(var g=Graphics.FromImage(cloth))
                {
                    Paint.Smooth(g);
                    g.Clear(Paint.C(Pine));
                    g.ScaleTransform(PrintScale,PrintScale);
                    foreach(int y in new[]{19,41,61,73})
                    {
                        using(var seam=Paint.Stroke(Paint.C(0x122d28,130),1.5f))g.DrawLine(seam,0,y,length,y);
                        using(var rim=Paint.Stroke(Paint.C(0x88a294,125),.9f))g.DrawLine(rim,0,y+1,length,y+1);
                    }
                    for(int x=0;x<=length;x+=length)
                    {
                        Paint.Fill(g,Paint.C(0x182f2d),x-2.5f,19,5,61,1);
                        for(int y=21;y<77;y+=2)
                            Paint.Fill(g,Paint.C(0x91a093),x-1.2f,y,2.4f,.86f,.35f);
                        Paint.Outline(g,Paint.C(0xd9b278),x-1.5f,62,3,6,1.25f,1.3f);
                    }
                    Ribbon(g,length,23,0,GreenTape,24);
                    Ribbon(g,length,34,-9,RedTape,24);
                    Ribbon(g,length,34,10,GreenTape,24);
                    Ribbon(g,length,54,11,WhiteTape,24);
                    Ribbon(g,length,54,-11,RedTape,24);
                }
                var flat=new Print(cloth);
                foreach(Mesh part in new[]{Pants,Waist,Shirt})
                {
                    FitPrint(part,cloth,flat,0);
                    for(int i=0;i<part.Vertices.Length;i++)
                    {
                        V p=part.Vertices[i].P;
                        float puff=.5f+.5f*Mathx.Cos((p.Y-31)*Mathx.Tau/20);
                        float light=.66f+.33f*puff-.19f*Mathx.Smooth(31,55,Math.Abs(p.X));
                        part.Vertices[i].Tint=Cloth(0x64676d,0xffffff,light);
                    }
                }
            }
            Hem.Pattern(delegate(float u,float v){return Cloth(0x192e2c,Pine,Mathx.Sin(v*Mathx.Pi));});
        }

        private static Print LegBand(int side)
        {
            const int length=128;
            using(var cloth=new Bitmap(length*PrintScale,48*PrintScale,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(Pine));
                g.ScaleTransform(PrintScale,PrintScale);
                Ribbon(g,length,30,-2*side,side<0?WhiteTape:RedTape,10);
                g.Flush();
                return new Print(cloth);
            }
        }

        private static Mesh CoatArm(Mesh arm,int side,int skin)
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
                    using(var fabric=new SolidBrush(Paint.C(Pine)))g.FillRectangle(fabric,0,14,length+1,43);
                    using(var cuff=new SolidBrush(Paint.C(0x243f37)))g.FillRectangle(cuff,0,14,length+1,5.4f);
                    using(var rib=Paint.Stroke(Paint.C(0x425d54),1))
                        for(int x=0;x<=length;x+=3)g.DrawLine(rib,x,14.7f,x,18.6f);
                    Ribbon(g,length,28,-side,GreenTape,6);
                    Ribbon(g,length,21,side,side<0?WhiteTape:RedTape,6);
                    Ribbon(g,length,35.2f,-2.6f*side,side<0?RedTape:WhiteTape,6);
                }
                FitPrint(sleeve,cloth,new Print(cloth),-48);
            }
            for(int i=0;i<sleeve.Vertices.Length;i++)
            {
                V p=sleeve.Vertices[i].P;
                if(p.Y<-34)continue;
                float quilt=.5f+.5f*Mathx.Cos((p.Y+26)*Mathx.Tau/14);
                sleeve.Vertices[i].Tint=Cloth(0x97a9aa,0xffffff,.27f+.47f*quilt+.24f*Mathx.Smooth(-9,11,p.Z));
            }
            return sleeve;
        }

        private static Mesh WinterBoot(Mesh foot,bool left)
        {
            var boot=new Mesh(foot);
            boot.Pattern(delegate(float u,float v){
                float light=Mathx.Smooth(.14f,.54f,v)*(.76f+.22f*Mathx.Cos(u*Mathx.Tau));
                return Cloth(0x798888,0xffffff,light);
            });
            using(var cloth=new Bitmap(120*PrintScale,52*PrintScale,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0x304f47));
                g.ScaleTransform(PrintScale,PrintScale);
                using(var seam=Paint.Stroke(Paint.C(0x162e2b),1.1f))g.DrawLine(seam,0,14,120,14);
                // Each toe is split across the two edges of the texture.
                for(int x=0;x<=120;x+=120)
                {
                    var state=g.Save();
                    g.TranslateTransform(x+(left?-5:5),27);
                    if(left)
                    {
                        Paint.Oval(g,Paint.C(0xb88456),0,0,7.4f,5.7f);
                        Paint.Oval(g,Paint.C(0xeabe84),0,-1.5f,5.3f,2.9f);
                        for(int i=-1;i<=1;i+=2)Paint.Oval(g,Paint.C(0x392522),i*3.6f,1.1f,.77f,.9f);
                        Paint.Oval(g,Paint.C(RedTape),0,-.8f,1.55f,1.35f);
                        using(var b=new SolidBrush(Paint.C(RedTape)))
                            g.FillPolygon(b,new[]{new PointF(-6,4),new PointF(-1,11),new PointF(7,4)});
                        Paint.Fill(g,Paint.C(WhiteTape),-6.5f,3.2f,13,2.4f,1.2f);
                        Paint.Oval(g,Paint.C(WhiteTape),-1,10.2f,1.7f,1.6f);
                    }
                    else
                    {
                        for(int i=-1;i<=1;i+=2)Paint.Oval(g,Paint.C(0x75a36b),i*4.5f,2,4.8f,2.1f);
                        Paint.Oval(g,Paint.C(RedTape),0,0,4.5f,4.1f);
                        Paint.Oval(g,Paint.C(0xff8f74),-1.4f,1.2f,1.1f,.94f);
                    }
                    g.Restore(state);
                }
                g.Flush();
                boot.Print=new Print(cloth);
            }
            return boot;
        }
    }

    internal sealed partial class Model
    {
        private void ArmSurface(Mesh arm,Frame frame,int index)
        {
            if(clothes.CoatArms==null)
            {
                Part(arm,frame,s.Skin);
                return;
            }
            // Take positions directly from the bare arm or its articulated
            // counterpart, without writing any clothing colours into the rig.
            Mesh sleeve=clothes.CoatArms[index];
            for(int i=0;i<arm.Vertices.Length;i++)sleeve.Vertices[i].P=arm.Vertices[i].P;
            Part(sleeve,frame,0xffffff,clothes.Collection&&(Skin==Outfit.Scarf||Skin==Outfit.Puffer)?Dye.Glove:Dye.Sleeve);
        }
    }
}
