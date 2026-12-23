using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Lulu
{
    // Dimensions and anchors in physical pixels. The centre may move
    // inboard near a screen edge; the tail still points towards the pet.
    internal struct BubbleSpot
    {
        public float X,Y,Scale,Tail;
        public bool Below;
        public static BubbleSpot Place(Rectangle area,Point foot,float size,float dpi,Act action)
        {
            float height=Paint.BubbleHeight(action)*size;
            float s=Math.Min(dpi,Math.Min(area.Width/222f,area.Height/296f));
            float above=foot.Y-area.Top-height,below=area.Bottom-foot.Y;
            bool flip=above<48*s&&below>above;
            s=Math.Min(s,(flip?below:above)/48);
            if(s<=0)return new BubbleSpot();
            float margin=110*s;
            float x=Math.Max(area.Left+margin,Math.Min(foot.X,area.Right-margin));
            return new BubbleSpot{X=x,Y=flip?foot.Y:foot.Y-height,Scale=s,Tail=(foot.X-x)/s,Below=flip};
        }
    }

    internal static class Paint
    {
        public static Color C(int rgb,int a=255) {return Color.FromArgb(a,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
        public static void Smooth(Graphics g)
        {
#if LULU_LINUX
            g.Antialias();
#else
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
#endif
        }
        public static Font FontOf(float size,bool bold)
        {
#if LULU_LINUX
            return new Font(size,bold);
#else
            return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
#endif
        }
        public static GraphicsPath Box(float x,float y,float width,float height,float r)
        {
            float d=Math.Min(Math.Min(width,height),r*2);
            GraphicsPath path=new GraphicsPath();
            path.AddArc(x,y,d,d,180,90); path.AddArc(x+width-d,y,d,d,270,90);
            path.AddArc(x+width-d,y+height-d,d,d,0,90); path.AddArc(x,y+height-d,d,d,90,90);
            path.CloseFigure();
            return path;
        }
        public static void Fill(Graphics g,Color c,float x,float y,float w,float h,float round)
        {
            using(var b=new SolidBrush(c))
            using(var path=Box(x,y,w,h,round)) g.FillPath(b,path);
        }
        public static void Outline(Graphics g,Color c,float x,float y,float w,float h,float round,float stroke)
        {
            using(var pen=new Pen(c,stroke))
            using(var path=Box(x,y,w,h,round)) g.DrawPath(pen,path);
        }
        public static void Oval(Graphics g,Color c,float x,float y,float rx,float ry)
        {
            using(var b=new SolidBrush(c)) g.FillEllipse(b,x-rx,y-ry,rx*2,ry*2);
        }
        private static StringFormat LabelFormat(bool center)
        {
#if LULU_LINUX
            return new StringFormat(center);
#else
            return new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,
                LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
#endif
        }
        public static void Text(Graphics g,string text,float x,float y,float w,float h,float size,int color,bool bold,bool center)
        {
            using(Font font=FontOf(size,bold))
            using(var brush=new SolidBrush(C(color)))
            using(var fmt=LabelFormat(center))
                g.DrawString(text,font,brush,new RectangleF(x,y,w,h),fmt);
        }
        public static Pen Stroke(Color c,float width)
        {
#if LULU_LINUX
            return new Pen(c,width);
#else
            return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
#endif
        }
        public static void Heart(Graphics g,float x,float y,float r,Color c)
        {
            using(var path=new GraphicsPath())
            using(var b=new SolidBrush(c))
            {
                path.AddBezier(x,y-.49f*r,x-.65f*r,y-1.16f*r,x-1.46f*r,y-.22f*r,x,y+.91f*r);
                path.AddBezier(x,y+.91f*r,x+1.46f*r,y-.22f*r,x+.65f*r,y-1.16f*r,x,y-.49f*r);
                path.CloseFigure();g.FillPath(b,path);
            }
        }
        public static void Star(Graphics g,float x,float y,float r,Color c)
        {
            using(var path=new GraphicsPath())
            using(var b=new SolidBrush(c))
            {
                float a=.19f*r;
                path.AddBezier(x-r,y,x-a,y-a,x-a,y-a,x,y-r*1.16f);
                path.AddBezier(x,y-r*1.16f,x+a,y-a,x+a,y-a,x+r,y);
                path.AddBezier(x+r,y,x+a,y+a,x+a,y+a,x,y+r*1.16f);
                path.AddBezier(x,y+r*1.16f,x-a,y+a,x-a,y+a,x-r,y);
                g.FillPath(b,path);
            }
        }
        public static void Note(Graphics g,float x,float y,float r,Color c)
        {
            using(Pen p=Stroke(c,r*.265f))
            {
                g.DrawLine(p,x,y+r*.41f,x,y-r*.9f);
                g.DrawBezier(p,x,y-r*.9f,x+r*.12f,y-r*.51f,x+r*.8f,y-r*.41f,x+r*.6f,y);
            }
            Oval(g,c,x-.31f*r,y+.49f*r,r*.5f,r*.39f);
        }
        public static void Orange(Graphics g,float x,float y,float r)
        {
            Oval(g,C(0xff992b),x,y,r,r*.88f);
            Oval(g,C(0xffc250),x-.4f*r,y-.28f*r,r*.21f,r*.13f);
            GraphicsState state=g.Save();
            g.TranslateTransform(x,y-r*.85f);g.RotateTransform(-24);
            Oval(g,C(0x75a45d),r*.29f,0,r*.46f,r*.21f);
            g.Restore(state);
        }
        public static void Effects(Graphics g,float x,float y,float scale,Act action,float t,Pose pose)
        {
            if(action==Act.Watch||action==Act.Walk||action==Act.Follow||action==Act.Carry||action==Act.Wake||
               action==Act.Cry||action==Act.HighFive||action==Act.Feed||action==Act.Offer||action==Act.ReturnFruit)return;
            GraphicsState state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            if(action==Act.Nap)
            {
                for(int i=0;i<3;i++)
                {
                    float f=(t*.37f+i/3f)%1;
                    using(var font=FontOf(11+f*10,true))
                    using(var brush=new SolidBrush(C(0x779ec9,(int)(242*Mathx.Sin(f*Mathx.Pi)))))
                        g.DrawString("z",font,brush,40+26*f,-139-49*f);
                }
            }
            else
            {
                float fade=Mathx.Smooth(0,.4f,t)*Mathx.Smooth(0,.52f,Motion.Duration(action)-t);
                for(int i=0;i<6;i++)
                {
                    float f=(t*.77f+i*.3819f)%1;
                    float u=fade*Mathx.Sin(f*Mathx.Pi);
                    if(u<.06f) continue;
                    float cx=(i%2==0?-1:1)*(70+(i%3)*12+6*Mathx.Sin(6*f+i));
                    float cy=-80-f*109-pose.Y*.36f;
                    int opacity=(int)(u*255);
                    if(action==Act.Pat||action==Act.Heart||action==Act.Laugh||action==Act.Cheer||
                        action==Act.Cuddle||action==Act.Eat)
                        Heart(g,cx,cy,(9+3*(i%2))*u,C(i%3==0?0xff6d82:0xff93a1,opacity));
                    else if(action==Act.Dance)
                        Note(g,cx,cy,12*u,C(i%3==0?0x9773ed:0xff9057,opacity));
                    else
                        Star(g,cx,cy,10*u,C(i%3==0?0xff993d:0xffca42,opacity));
                }
            }
            g.Restore(state);
        }
        // These hints are painted behind the live model on the click-through
        // effects layer. They follow the projected target, even with bubbles off.
        public static void PlayCue(Graphics g,float x,float y,Raster raster,Model model,Act action,float t,Pose pose)
        {
            float size=raster.Scale;
            if(action==Act.Offer&&Treat.InReach((model.Fruit.X-model.MouthCenter.X)/size,
                (model.Fruit.Y-model.MouthCenter.Y)/size))
            {
                for(int i=-1;i<=1;i+=2)
                    Heart(g,x+i*72*size,y-(121+4*Mathx.Sin(8*t+i))*size,10*size,C(0xff7087));
                return;
            }
            bool feeding=action==Act.Feed,clap=action==Act.Clap;
            if(!feeding&&!clap&&action!=Act.HighFive)return;
            if(!feeding&&Math.Abs(pose.Palm)<.25f)return;
            float amount=clap?Mathx.Smooth(.56f,0,t):
                Mathx.Smooth(.15f,.43f,t)*Mathx.Smooth(0,.4f,Motion.Duration(action)-t);
            if(amount<.01f)return;
            PointF target=feeding?model.Fruit:model.Palm;
            var state=g.Save();
            g.TranslateTransform(x+target.X-raster.Width*.5f,y+target.Y-raster.Floor);
            g.ScaleTransform(size,size);
            float phase=clap?t/.56f:(t*.9f)%1;
            float ring=(feeding?21:16)+phase*(clap?30:9);
            int ink=feeding?0xff9721:0xff617b;
            int a=(int)(220*amount*(1-phase));
            using(var white=Stroke(C(0xfff8e9,a),4))
            using(var pen=Stroke(C(ink,a),1.9f))
            {
                g.DrawEllipse(white,-ring,-ring,2*ring,2*ring);
                g.DrawEllipse(pen,-ring,-ring,2*ring,2*ring);
            }
            if(feeding)
            {
                float length=(model.MouthCenter.Y-target.Y)/size;
                for(int i=0;i<9;i++)
                {
                    float u=(i+phase)/9;
                    float dx=Mathx.Lerp(25,68,u)+30*Mathx.Sin(Mathx.Pi*u);
                    float dy=-3+(length-2)*u*u;
                    Oval(g,C(0xfff9e5,(int)(235*amount)),dx,dy,3,3);
                    Oval(g,C(ink,(int)(240*amount)),dx,dy,2,2);
                }
                using(var b=new SolidBrush(C(ink,(int)(255*amount))))
                    g.FillPolygon(b,new[]{new PointF(60,length+4),new PointF(72,length),new PointF(63,length-8)});
            }
            else
            {
                int count=clap?8:3;
                for(int j=0;j<count;j++)
                {
                    float angle=clap?j*Mathx.Tau/8:(j-1)*.85f;
                    float d=clap?ring:23+2*Mathx.Sin(t*6+2*j);
                    Star(g,Math.Sign(pose.Palm)*Mathx.Cos(angle)*d,Mathx.Sin(angle)*d,
                        (clap?8:4)*amount,C(j%2==0?0xffb838:ink,(int)(255*amount)));
                }
            }
            g.Restore(state);
        }
        public static void Bubble(Graphics g,string text,float alpha,float x,float bottom,float dpi,bool girl,float tail=0,bool below=false)
        {
            if(alpha<=.015f||String.IsNullOrEmpty(text))return;
            GraphicsState state=g.Save();
            g.TranslateTransform(x,bottom+(below?-1:1)*(1-alpha)*4*dpi);
            g.ScaleTransform(dpi,below?-dpi:dpi);
            using(var font=FontOf(13,true))
            using(var fmt=LabelFormat(true))
            {
                int a=(int)(alpha*255);
                float width=(float)Math.Ceiling(g.MeasureString(text,font,300,fmt).Width)+22;
                float left=-width*.5f;
                for(int i=5;i>=1;i--) Fill(g,C(0x442911,(int)(alpha*(6-i)*2.1f)),left-i,-39-i,width+2*i,32+2*i,16+i);
                Fill(g,C(0xfffdf7,a),left,-42,width,33,16.5f);
                Outline(g,C(girl?0xffd3d9:0xffddab,a),left,-42,width,33,16.5f,1.12f);
                using(var b=new SolidBrush(C(0xfffdf7,a)))
                    {
                    tail=Math.Max(left+16,Math.Min(-left-16,tail));
                    g.FillPolygon(b,new[]{new PointF(tail-6,-11),new PointF(tail+5,-11),new PointF(tail-1,-3)});
                }
                if(below)g.ScaleTransform(1,-1);
                using(var brush=new SolidBrush(C(0x633924,a)))
                    g.DrawString(text,font,brush,new RectangleF(left,below?9:-43,width,34),fmt);
            }
            g.Restore(state);
        }
        public static float BubbleHeight(Act a)
        {
            switch(a)
            {
                case Act.Toss:return 273;
                case Act.Follow:return 240;
                case Act.Hop:case Act.Peek:case Act.Spin:case Act.Change:return 252;
                case Act.Clap:return 238;
                case Act.Feed:case Act.Stretch:case Act.Dance:return 226;
                default:return 210;
            }
        }
    }
}
