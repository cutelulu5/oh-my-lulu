using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    // Palette entries are shared by the actual garment, its embroidery
    // and the background of the corresponding fitting-room card.
    internal sealed class Outfit
    {
        public const int Classic=0,Sailor=1,Picnic=2,Night=3;
        public const int SailorNavy=0x2f5790;
        public static readonly Outfit[] All={
            new Outfit("经典原款",0xfff1da,0xb45813,0xeea0a6,0xffe0da,0xf38690,0xe8b09b),
            new Outfit("晴空水手",0xe6f3ff,0x29558e,0x91bcec,0xfffef9,0xe95450,0x6da3df),
            new Outfit("草莓野餐",0xffe8e8,0xc63f57,0xf48a94,0xffe4de,0xe84257,0xf57780),
            new Outfit("星月晚安",0xeeeaff,0x6551aa,0x8078c9,0xceceff,0x6754b0,0x8d83d0)
        };
        public readonly string Name;
        public readonly int Paper,Ink,Shade,Light,Accent,Cap;
        private Outfit(string name,int paper,int ink,int shade,int light,int accent,int cap)
        {
            Name=name;Paper=paper;Ink=ink;Shade=shade;Light=light;Accent=accent;Cap=cap;
        }

        private static void Stitch(Graphics g,int style,int row,int col)
        {
            if(style==Sailor)
            {
                using(var pen=Paint.Stroke(Paint.C(0xfffdf4),3.1f))
                {
                    g.DrawEllipse(pen,-3.5f,5,7,7);
                    g.DrawLine(pen,0,6,0,-10);
                    g.DrawLine(pen,-6,1,6,1);
                    g.DrawArc(pen,-10,-10,20,14,187,166);
                }
            }
            else if(style==Picnic)
            {
                for(int i=0;i<5;i++)
                {
                    Paint.Oval(g,Color.White,0,6,4.3f,6);
                    g.RotateTransform(72);
                }
                Paint.Oval(g,Paint.C(0xffbe3a),0,0,4.5f,4.5f);
            }
            else if((row+col)%3==0)
            {
                Paint.Oval(g,Paint.C(0xffe18a),0,0,10,10);
                Paint.Oval(g,Paint.C(0x9991e6),4,3,8,8);
            }
            else Paint.Star(g,0,0,10,(row+col)%2==0?Color.White:Paint.C(0xffe99f));
        }

        // Sew the same repeat into the curved seat and both trouser legs.
        // The leg panel is cut across the grain and has a different UV scale.
        public static Print Weave(int style,bool leg)
        {
            const int width=768,height=256;
            using(var cloth=new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(style==Sailor?0x599ce2:style==Picnic?0xffeee1:0x9991e6));
                if(style==Picnic)
                {
                    using(var yarn=new SolidBrush(Paint.C(0xf34654,103)))
                    {
                        for(int x=0;x<width;x+=leg?96:48)g.FillRectangle(yarn,x,0,leg?48:24,height);
                        for(int y=0;y<height;y+=leg?64:32)g.FillRectangle(yarn,0,y,width,leg?32:16);
                    }
                }
                if(style==Sailor)
                {
                    using(var yarn=new SolidBrush(Color.White))
                    {
                        int y=leg?199:206;
                        g.FillRectangle(yarn,0,y,width,leg?11:6);
                        g.FillRectangle(yarn,0,y+(leg?20:11),width,leg?11:6);
                    }
                }
                int count=leg?6:12;
                for(int row=0;row<(leg?1:3);row++)
                for(int col=-1;col<=count;col++)
                {
                    var state=g.Save();
                    float x=(col+.5f*(row%2))*width/count;
                    g.TranslateTransform(x,leg?121:178-39*row);
                    g.ScaleTransform(leg?2.48f:.94f,leg?1.54f:1.08f);
                    g.RotateTransform(13*Mathx.Cos(4*row+2.43f*col));
                    Stitch(g,style,row,col);
                    g.Restore(state);
                }
                g.Flush();
                return new Print(cloth);
            }
        }
    }
}
