using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    // The pattern is laid out in model units, with the centre front at
    // x=0 and the back seam at +/-160. Paint only when changing clothes.
    internal sealed partial class Wardrobe
    {
        // Tag the actual cutting pattern, including straps and patch pockets.
        // A second, lazy pass uses the same drawing commands and coordinates.
        // Untagged stitches remain on the material they were sewn into.
        private bool marking;
        private static int Tag(Dye region,int color)
        {
            return (color&0xffffff)|((int)region<<24);
        }
        private Color Ink(int value,int alpha=255)
        {
            if(!marking)return Paint.C(value,alpha);
            int id=value>>24;
            return id==0?Paint.C(0,0):Paint.C(id);
        }
        private Print Marked(Func<Print> draw)
        {
            marking=true;
            try{return draw();}
            finally{marking=false;}
        }
        private const int ThreadShadow=0x744741,ThreadLight=0xfff9dd;

        private void Strip(Graphics g,int color,float x,float y,float width,float height,int alpha=255)
        {
            using(var brush=new SolidBrush(Ink(color,alpha)))g.FillRectangle(brush,x,y,width,height);
        }
        private void Stitch(Graphics g,float x,float y,float end,float dy,int color,int alpha,float width)
        {
            using(var pen=Paint.Stroke(Ink(color,alpha),width))g.DrawLine(pen,x,y,end,dy);
        }
        private void Welt(Graphics g,float y,int color,float height)
        {
            Strip(g,ThreadShadow,-161,y-1.4f,322,height+1.4f,47);
            Strip(g,color,-161,y,322,height);
            Strip(g,ThreadLight,-161,y+.85f,322,.68f,94);
            Strip(g,ThreadShadow,-161,y+height-.62f,322,.68f,76);
        }

        private void Pocket(Graphics g,float x,float y,float w,float h,int color)
        {
            // Rounded bottom corners, folded lip and two rows of stitching.
            color=Tag(Dye.Pocket,color);
            x-=w/2;
            Paint.Fill(g,Ink(ThreadShadow,58),x-1,y-1.7f,w+2,h+2,8);
            Paint.Fill(g,Ink(color),x,y,w,h,7);
            Strip(g,color,x,y+h-7,w,7);
            Paint.Outline(g,Ink(ThreadLight,119),x+1.2f,y+1.3f,w-2.4f,h-3.1f,6,.7f);
            Strip(g,color,x,y+h-6,w,6);
            Strip(g,ThreadShadow,x,y+h-3,w,.8f,84);
            Strip(g,ThreadLight,x,y+h-2,w,.67f,96);
            for(int i=1;i<w-1;i+=3)Strip(g,ThreadLight,x+i,y+h-4.2f,1.4f,.52f,120);
        }

        private void Webbing(Graphics g,float x,float y,float end,float top,int color,float width)
        {
            Stitch(g,x+.5f,y-1,end+.5f,top,ThreadShadow,68,width+2.5f);
            Stitch(g,x,y,end,top,color,255,width);
            foreach(int i in new[]{-1,1})
            {
                float d=i*(width*.5f-1.1f);
                Stitch(g,x+d,y,end+d,top,ThreadLight,114,.68f);
                Stitch(g,x+d+.72f,y,end+d+.72f,top,ThreadShadow,41,.5f);
            }
        }

        private void Straps(Graphics g)
        {
            bool school=Style==Outfit.School,apron=Style==Outfit.Apron;
            int strap=Tag(Dye.Strap,school||apron?Palette.Accent:Palette.Shade);
            float top=school?Belt+(girl?8:12):girl?57:59;
            foreach(int side in new[]{-1,1})
            {
                if(school)
                {
                    using(var shade=Paint.Stroke(Ink(ThreadShadow,54),16))
                    using(var tape=Paint.Stroke(Ink(strap),13))
                    using(var edge=Paint.Stroke(Ink(ThreadLight,104),.84f))
                    {
                        foreach(var pen in new[]{shade,tape})
                            g.DrawBezier(pen,side*39,83,side*33,69,side*28,56,side*54,top);
                        foreach(int i in new[]{-5,5})
                            g.DrawBezier(edge,side*39+i,83,side*33+i,69,side*28+i,56,side*54+i,top);
                    }
                    Webbing(g,side*60,top,side*133,54,strap,9);
                    Webbing(g,side*124,55,side*121,83,strap,12);
                }
                else
                {
                    float shoulder=girl?36:39;
                    float baseX=apron?31:girl?32:29;
                    Webbing(g,side*baseX,top-4,side*shoulder,82,strap,apron?11:13);
                    if(apron&&!girl)continue;
                    float to=!girl&&Style==Outfit.Scarf?187:123;
                    Webbing(g,side*132,apron?46:49,side*to,81,strap,apron?13:12);
                    if(to>160)Webbing(g,side*(-188),49,side*(to-320),81,strap,10);
                }
            }
            if(school)return;
            if(!apron)
            {
                foreach(int side in new[]{-1,1})Strip(g,strap,side<0?-161:93,36,68,15);
                for(int sign=-1;sign<=1;sign+=2)
                    using(var b=new SolidBrush(Ink(strap)))
                        g.FillPolygon(b,new[]{new PointF(93*sign,51),new PointF(56*sign,Belt+2),new PointF(93*sign,39)});
                Strip(g,ThreadLight,-161,49,68,.8f,68);
                Strip(g,ThreadLight,93,49,68,.8f,68);
                Paint.Fill(g,Ink(ThreadShadow,58),-35,34,70,top-32,5);
                Paint.Fill(g,Ink(strap),-34,34,68,top-34,4);
                Strip(g,ThreadLight,-31,top-1.8f,62,.65f,105);
                if(Style==Outfit.Overalls)
                    for(int x=-159;x<160;x+=2)
                    {
                        float y=Math.Abs(x)<34?top-2:Math.Abs(x)>94?49:Belt;
                        float start=girl?17:3;
                        Strip(g,ThreadShadow,x,start,.63f,y-start,33);
                        Strip(g,ThreadLight,x+.83f,start,.45f,y-start,32);
                    }
                if(!girl||Style==Outfit.Scarf)Pocket(g,0,girl?27:25,girl?33:37,girl?24:28,strap);
            }
        }

        private void ApronPanel(Graphics g)
        {
            int red=Tag(Dye.Apron,Palette.Accent);
            Straps(g);
            if(girl)
            {
                Strip(g,red,-161,19,322,28);
                for(int x=-160;x<160;x+=6)
                {
                    Stitch(g,x,26,x+(float)Math.Sin(x*.5),42,ThreadShadow,20,1.1f);
                    Stitch(g,x+.9f,26,x+.6f,42,ThreadLight,30,.9f);
                }
            }
            Welt(g,girl?41:49.5f,Tag(Dye.Strap,red),girl?7:8);
            using(var b=new SolidBrush(Ink(red)))
            {
                g.FillPolygon(b,new[]{new PointF(-39,62),new PointF(39,62),new PointF(78,18),new PointF(-78,18)});
            }
            Strip(g,ThreadShadow,-37,59,74,.7f,60);
            Strip(g,ThreadLight,-37,60,74,.7f,108);
            if(!girl)
            {
                Strip(g,ThreadShadow,-60,20,120,1.4f,79);
                Strip(g,ThreadLight,-58,22,116,.76f,81);
                Pocket(g,0,27,57,27,red);
                return;
            }
            for(int x=-35;x<=35;x+=5)
            {
                Paint.Oval(g,Ink(red),x,62,3.8f,3.2f);
                Stitch(g,x-.7f,60,x+.16f,64,ThreadShadow,72,.98f);
                Stitch(g,x+.32f,60,x+1.18f,64,ThreadLight,68,.74f);
            }
            // Gathered ribbon under the heart. The folds are in the
            // skirt mesh so the fluted edge also shows in profile.
            Strip(g,red,-161,18,322,8);
            Strip(g,ThreadShadow,-161,25.5f,322,1.36f,70);
            Strip(g,ThreadLight,-161,26.9f,322,.72f,101);
            Strip(g,ThreadShadow,-161,17.3f,322,.85f,71);
            var state=g.Save();
            g.TranslateTransform(0,44.5f);
            g.ScaleTransform(1.55f,-.92f);
            Paint.Heart(g,0,1.2f,17.8f,Ink(0x833420));
            Paint.Heart(g,0,0,17.5f,Ink(Tag(Dye.Badge,Cream)));
            Paint.Heart(g,0,0,15.7f,Ink(0xe8b58d));
            Paint.Heart(g,0,0,14.8f,Ink(Tag(Dye.Badge,Cream)));
            g.Restore(state);
        }

        // Interleave the two strands over a ribbed ground. The narrow
        // highlights run alongside the yarn rather than through the knots.
        private void Cable(Graphics g,float x,float y,float end,float size=1)
        {
            if(marking)return;
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(size,1);
            using(var shadow=Paint.Stroke(Ink(0x6d261f,108),5.9f))
            using(var baseYarn=Paint.Stroke(Ink(0x903026,187),5.1f))
            using(var yarn=Paint.Stroke(Ink(Palette.Light),4.7f))
            using(var nap=Paint.Stroke(Ink(0xffb690,70),1.75f))
            using(var thread=Paint.Stroke(Ink(0xffc095,57),.45f))
            {
                Pen[] strokes={shadow,baseYarn,yarn,nap,thread};
                float[] lift={-.98f,-.55f,0,.9f,1.94f};
                int sign=1;
                for(float h=-2;h<end-y;h+=3.56f,sign=-sign)
                for(int i=0;i<strokes.Length;i++)
                {
                    float t=h+lift[i];
                    g.DrawBezier(strokes[i],-sign*1.4f,t,sign*1.1f,t+3.36f,sign*5.5f,t+3.46f,sign*4.56f,t+8.85f);
                }
            }
            g.Restore(state);
        }

        private void Jumper(Graphics g)
        {
            if(girl)
            {
                for(int x=-160;x<=160;x+=20)
                {
                    Strip(g,0xe7b483,x-4,3,8,40,156);
                    Strip(g,0x8c5244,x-5,3,.85f,40,165);
                    Strip(g,0xffebbb,x+5,3,.8f,40,189);
                }
                for(int y=13;y<43;y+=14)
                {
                    Strip(g,0xffe2bc,-160,y,320,4.6f,142);
                    Strip(g,0xffefc9,-160,y-2,320,.85f,195);
                    Strip(g,0x8c5244,-160,y+5,320,.9f,192);
                }
            }
            else
            {
                for(int x=-160;x<160;x+=3)Strip(g,ThreadLight,x,4,.7f,37,38);
            }
            for(int x=-160;x<160;x+=2)
            {
                Strip(g,0x792c22,x,44,.72f,38,77);
                Strip(g,0xffbb9c,x+.72f,44,.56f,38,48);
            }
            if(girl)
                for(int x=-148;x<=160;x+=24)Cable(g,x,47,80,.97f);
            else
                for(int x=-160;x<=160;x+=32)Cable(g,x,47,80,x%160==0?1.48f:1.08f);
            if(girl)
            {
                Strip(g,Palette.Light,-6,42,12,36);
                Strip(g,ThreadShadow,-6,42,.82f,36,85);
                Strip(g,ThreadLight,5,42,.82f,36,96);
            }
            Welt(g,Belt,girl?Cream:Palette.Light,5);
            for(int x=-160;x<160;x+=2)Strip(g,ThreadShadow,x,Belt+.4f,.7f,4,53);
        }

        private void Jacket(Graphics g)
        {
            bool coat=Style==Outfit.Puffer;
            int zip=coat?(girl?0xe07a73:0xb15335):0xfff9ee;
            if(coat)
            {
                if(girl)
                {
                    var state=g.Save();
                    g.SetClip(new RectangleF(-160,33,320,46));
                    for(int x=-216;x<216;x+=16)
                    {
                        Stitch(g,x,30,x+52,82,ThreadShadow,39,.95f);
                        Stitch(g,x,30,x-52,82,ThreadShadow,39,.95f);
                        Stitch(g,x,31,x+52,83,ThreadLight,61,.68f);
                        Stitch(g,x,31,x-52,83,ThreadLight,61,.68f);
                    }
                    g.Restore(state);
                }
                else for(int y=46;y<=72;y+=13)Welt(g,y,Palette.Light,1.1f);
                Welt(g,girl?56:59,Tag(Dye.Stripe,Cream),girl?10.4f:8.2f);
            }
            else if(girl)Welt(g,18,Tag(Dye.Stripe,0xfffaf4),3.7f);
            Welt(g,Belt,coat||girl?Palette.Light:Cream,4.3f);
            if(girl||coat)
                for(int x=-160;x<160;x+=2)Strip(g,ThreadShadow,x,Belt+.4f,.6f,3.6f,41);
            for(int side=-1;side<=1;side+=2)
            {
                if(coat==girl)continue;
                float y=coat?39:49;
                Stitch(g,side*32,y,side*21,y+9,ThreadShadow,65,4.8f);
                Stitch(g,side*32,y+.8f,side*21,y+9.8f,coat?Palette.Light:Cream,255,3.2f);
            }
            Strip(g,ThreadShadow,-3.6f,Belt,7.2f,42,119);
            Strip(g,Tag(Dye.Button,zip),-2.7f,Belt,5.4f,42);
            Strip(g,ThreadShadow,-1.1f,Belt,2.2f,42,130);
            for(float y=Belt+1;y<74;y+=1.7f)
                Strip(g,ThreadLight,-1.15f,y,2.3f,.85f,184);
        }
        private void SailorCollar(Graphics g)
        {
            foreach(int side in new[]{-1,1})
            {
                var state=g.Save();
                g.TranslateTransform(160*side,0);
                Paint.Fill(g,Ink(ThreadShadow,88),-51,60,102,30,4);
                Paint.Fill(g,Ink(Tag(Dye.Collar,Palette.Shade)),-50,61,100,30,4);
                Paint.Outline(g,Ink(Cream),-45,64.5f,90,30,2,1.8f);
                g.Restore(state);
                using(var cloth=new SolidBrush(Ink(Tag(Dye.Collar,Palette.Shade))))
                    g.FillPolygon(cloth,new[]{new PointF(0,64),new PointF(side*58,77),
                        new PointF(side*58,85),new PointF(0,85)});
                Stitch(g,side*8,64,side*52,74,ThreadShadow,60,2);
            }
            Welt(g,Belt,Palette.Light,2);
        }

        private void PleatSeams(Graphics g)
        {
            // Flat faces with a stitched crease at the fold, as seen in
            // the school and sailor outfits.
            var state=g.Save();
            g.SetClip(new RectangleF(-161,4,322,Belt-4));
            for(int x=-160;x<=160;x+=16)
            {
                float lip=x+.75f;
                Stitch(g,x,4,x+.7f,Belt,ThreadShadow,49,1.25f);
                Stitch(g,lip,4,lip+.7f,Belt,ThreadLight,44,.75f);
                Strip(g,ThreadShadow,x-2,5,1.8f,Belt-5,17);
            }
            g.Restore(state);
        }

        private Print BodyPrint()
        {
            // Four pattern samples per model unit, independent of polygon count.
            using(var cloth=new Bitmap(320*PrintScale+1,88*PrintScale+1,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                if(!marking)Paint.Smooth(g);
                g.Clear(Ink(Tag(Style==Outfit.OrangeShorts?Dye.None:Dye.Top,Palette.Light)));
                g.ScaleTransform(PrintScale,PrintScale);
                g.TranslateTransform(160,-3);
                Strip(g,Tag(Style==Outfit.Rain?Dye.Top:Dye.Bottom,Palette.Shade),-161,2,322,Belt-2);
                if(!girl&&(Style==Outfit.School||Style==Outfit.Overalls))
                {
                    // Follow the round neckline of the undershirt from seam to seam.
                    using(var seam=Paint.Stroke(Ink(ThreadShadow,83),5))
                    using(var rib=Paint.Stroke(Ink(Tag(Dye.Collar,0xffebcb)),4.6f))
                    {
                        g.DrawBezier(seam,-35,78,-18,66,18,66,35,78);
                        g.DrawBezier(rib,-35,78.7f,-18,66.7f,18,66.7f,35,78.7f);
                    }
                }
                if(girl&&(Style==Outfit.Scarf||Style==Outfit.Overalls))
                {
                    Strip(g,Tag(Dye.Trim,Cream),-161,2,322,12);
                    for(int x=-160;x<=160;x+=8)Paint.Oval(g,Ink(Tag(Dye.Trim,Cream)),x,14,5,3);
                }
                if(girl&&(Style==Outfit.School||Style==Outfit.Sport||Style==Outfit.Marine))PleatSeams(g);
                switch(Style)
                {
                    case Outfit.OrangeShorts:
                        Strip(g,Tag(Dye.Trim,Palette.Shade),-161,Belt-1.6f,322,2.2f);
                        break;
                    case Outfit.School:
                        Straps(g);
                        Welt(g,Belt,Palette.Light,3);
                        if(girl)
                        {
                            Strip(g,ThreadShadow,-5,46,.7f,24,61);
                            Strip(g,ThreadLight,-4,46,1,24,173);
                            Paint.Oval(g,Ink(0xe08a39),-21,55,5,1.5f);
                            Paint.Oval(g,Ink(0xffbc3d),-21,58,3.6f,3.2f);
                            Paint.Oval(g,Ink(0xe66333),-21,61,1.8f,1.55f);
                        }
                        break;
                    case Outfit.Scarf:
                    case Outfit.Overalls:
                        Welt(g,Belt-2,Palette.Shade,4);
                        Straps(g);
                        break;
                    case Outfit.Puffer:
                    case Outfit.Sport:
                        Jacket(g);
                        break;
                    case Outfit.Knit:
                        Jumper(g);
                        break;
                    case Outfit.Apron:
                        ApronPanel(g);
                        break;
                    case Outfit.Marine:
                        SailorCollar(g);
                        break;
                    case Outfit.Rain:
                        Strip(g,girl?0xdb962a:ThreadShadow,-.65f,12,1.3f,62,62);
                        Strip(g,ThreadLight,.65f,12,.75f,62,143);
                        if(girl)
                        {
                            Strip(g,0xe3a03c,-161,12,322,.87f,91);
                            Strip(g,ThreadLight,-161,13,322,.78f,183);
                        }
                        break;
                }
                g.Flush();
                return new Print(cloth,true);
            }
        }
        private Print RibbedLeg()
        {
            using(var cloth=new Bitmap(481,129,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                g.Clear(Color.White);
                int pitch=Style==Outfit.Overalls?8:12;
                for(int x=0;x<480;x+=pitch)
                {
                    Strip(g,ThreadShadow,x,0,2,129,52);
                    Strip(g,ThreadShadow,x+2,0,2,129,21);
                }
                g.Flush();
                return new Print(cloth,true);
            }
        }

        private Print SleevePrint()
        {
            using(var cloth=new Bitmap(80*PrintScale+1,40*PrintScale+1,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                if(!marking)Paint.Smooth(g);
                g.Clear(Ink(Tag(Dye.Sleeve,Palette.Light)));
                g.ScaleTransform(PrintScale,PrintScale);
                if(Style==Outfit.Puffer&&!girl)Welt(g,11,Tag(Dye.Stripe,Cream),9);
                if(Style==Outfit.Sport)
                    foreach(int x in new[]{13,67})
                    {
                        Strip(g,Tag(Dye.Stripe,Cream),x-3,0,girl?2:5,35);
                        if(girl)Strip(g,Tag(Dye.Stripe,Cream),x+1,0,2,35);
                    }
                if(Style==Outfit.Knit)
                    for(int x=10;x<80;x+=20)Cable(g,x,0,35,.89f);
                if(Style==Outfit.Scarf||Style==Outfit.Knit)
                    for(int x=0;x<80;x+=2)Strip(g,ThreadShadow,x,0,.5f,39,24);
                Strip(g,ThreadShadow,0,2,81,.65f,45);
                g.Flush();
                return new Print(cloth,true);
            }
        }
    }
}
