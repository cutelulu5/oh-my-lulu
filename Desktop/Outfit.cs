using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    // Palette entries are shared by the actual garment, its embroidery
    // and the background of the corresponding fitting-room card.
    internal sealed class Outfit
    {
        // These indexes are saved per character in preferences.ini. Append new looks.
        public const int Classic=0,Picnic=1,Night=2,Sailor=3,Forest=4,Starry=5,Christmas=6;
        // The two wardrobes have independent slots after the matching sets.
        public const int SantaCoat=7;
        public const int Rose=7,LaceDress=8;
        public const int OrangeShorts=8,School=9,Scarf=10,Overalls=11,Puffer=12,
            Sport=13,Knit=14,Apron=15,Marine=16,Pajamas=17,Rain=17;
        public const int SailorNavy=0x23477a,ForestGreen=0x4d8053,NightBlue=0x3b5187;

        public static readonly Outfit[] All=new Outfit[Options.BoySkinCount]{
            new Outfit("经典原款",0xfff1da,0xb45813,0xeea0a6,0xffe0da,0xf38690,0xe8b09b),
            new Outfit("草莓野餐",0xffe8e8,0xc63f57,0xf48a94,0xffe4de,0xe84257,0xf57780),
            new Outfit("星月晚安",0xeeeaff,0x6551aa,0x8078c9,0xceceff,0x6754b0,0x8d83d0),
            new Outfit("海风小水手",0xe6f3ff,0x244b82,0x2e5b99,0xfffdf5,0xe64f4a,0x23477a),
            new Outfit("森林小探险",0xeaf5eb,0x2d603b,0x4d8053,0xfff8eb,0xf26b3a,0xd5bc91),
            new Outfit("星夜小睡衣",0xeaeffa,0x354980,0x3b5187,0x6c87be,0x2a3b69,0x3d548c),
            new Outfit("圣诞彩带装",0xe3f3eb,0x205743,0x233f39,0x426357,0xbf3a36,0x284a42),
            new Outfit("圣诞围巾装",0xffe9df,0x9c3031,0x8d1c26,0xd94436,0x246043,0xb92c2b),
            new Outfit("橘子短裤",0xfff1da,0x974820,0xdd7d48,0xf9d26e,0xffb958,0xfff6e9),
            new Outfit("青柠书包",0xebf6df,0x406945,0xdd7d48,0xfbecce,0x9cbd8e,0xfff6e9),
            new Outfit("蓝莓围巾",0xe6f3ff,0x345687,0x95b4d2,0xfffaf2,0x517faa,0xfff6e9),
            new Outfit("抹茶背带",0xeaf0dc,0x49562b,0x8b8d5a,0xffefd2,0xeab270,0xfff6e9),
            new Outfit("暖橙棉服",0xffe7de,0x943e36,0x343d60,0xd25d3b,0x343d60,0xfff6e9),
            new Outfit("薄荷运动",0xe0f5ef,0x285e52,0x304263,0x98cfb0,0xfffaf1,0xfff6e9),
            new Outfit("栗子毛衣",0xffeade,0x953933,0xb98b56,0xba4e42,0xffe3bf,0xfff6e9),
            new Outfit("烘焙围裙",0xfff1d7,0x933c21,0x995936,0xffe5a9,0xbf523b,0xfff6e9),
            new Outfit("海军领衫",0xe6edff,0x263865,0x303b67,0xfff9f3,0xe34130,0xfff6e9),
            new Outfit("蜜桃睡衣",0xfff0e5,0x985340,0xf5b2a2,0xf5b2a2,0xfff5df,0xfff6e9)
        };
        public static readonly Outfit[] GirlAll=new Outfit[Options.GirlSkinCount]{
            new Outfit("经典原款",0xfff1da,0xb45813,0xeea0a6,0xffe0da,0xf38690,0xe8b09b),
            new Outfit("草莓野餐",0xffe8e8,0xc63f57,0xf48a94,0xffe4de,0xe84257,0xf57780),
            new Outfit("星月晚安",0xeeeaff,0x6551aa,0x8078c9,0xceceff,0x6754b0,0x8d83d0),
            new Outfit("海盐水手裙",0xeaf6ff,0x296094,0x6eb2eb,0xfffdf8,0xf26d7d,0x6eb2eb),
            new Outfit("草莓甜心裙",0xffecef,0xb83b55,0xf48998,0xfff9f5,0xe64b64,0xf0687b),
            new Outfit("月光晚安裙",0xf2ecff,0x5e479e,0xa390e0,0xeae3ff,0x7c65c4,0xa390e0),
            new Outfit("圣诞背带裙",0xffe8df,0x9e2d35,0x8e242d,0xfff8e9,0xc43e3e,0xfff6ed),
            new Outfit("豆沙粉裙",0xfbeaec,0x924c56,0xc78380,0xf2bbb0,0xfff2dc,0xfff6ed),
            new Outfit("圣诞蕾丝裙",0xffe7e8,0x9a2439,0x8d1c28,0xdc463b,0xfff9ee,0xfff6ed),
            new Outfit("橙花书包",0xebf6df,0x406945,0xffb36d,0xffebd2,0x9fbe96,0xfff6e9),
            new Outfit("雪绒围巾",0xe6f3ff,0x345687,0x9daabe,0xfff6e4,0xa3c4e8,0xfff6e9),
            new Outfit("雏菊背带",0xeaf0dc,0x49562b,0x9ba57e,0xfff1da,0xfff3d9,0xfff6e9),
            new Outfit("蜜桃棉服",0xffe7de,0x943e36,0x3b435f,0xf5a398,0x3b435f,0xfff6e9),
            new Outfit("薄荷球裙",0xe0f5ef,0x285e52,0x414c70,0xaec9ae,0xfffaf1,0xfff6e9),
            new Outfit("红枫格裙",0xffeade,0x953933,0xb97448,0xc3574a,0xffe3bf,0xfff6e9),
            new Outfit("爱心围裙",0xfff1d7,0x933c21,0xffe6a5,0xffe6a9,0xc75f49,0xfff6e9),
            new Outfit("海军领裙",0xe6edff,0x263865,0x393f64,0xfff9f3,0xe34130,0xfff6e9),
            new Outfit("柠檬雨靴",0xfff7d9,0x73552e,0xffe8a3,0xffe8a3,0x9dbfe2,0xfff6e9)
        };
        public static bool IsCollection(bool girl,int style)
        {
            return style>=(girl?School:OrangeShorts);
        }
        public static Outfit For(bool girl,int style)
        {
            return (girl?GirlAll:All)[style];
        }
        public readonly string Name;
        public readonly int Paper,Ink,Shade,Light,Accent,Cap;
        private Outfit(string name,int paper,int ink,int shade,int light,int accent,int cap)
        {
            Name=name;Paper=paper;Ink=ink;Shade=shade;Light=light;Accent=accent;Cap=cap;
        }

        private static void Crescent(Graphics g,float x,float y,float r,int moonColor,int bgColor)
        {
            Paint.Oval(g,Paint.C(moonColor),x,y,r,r);
            Paint.Oval(g,Paint.C(bgColor),x+r*.38f,y+r*.28f,r*.8f,r*.8f);
        }

        private static void OriginalStitch(Graphics g,int style,int row,int col)
        {
            if(style==Picnic)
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
        public static Print Weave(bool girl,int style,bool leg)
        {
            const int width=768,height=256;
            using(var cloth=new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                Paint.Smooth(g);
                if(style==Picnic||style==Night)
                {
                    g.Clear(Paint.C(style==Picnic?0xffeee1:0x9991e6));
                    if(style==Picnic)
                    {
                        using(var yarn=new SolidBrush(Paint.C(0xf34654,103)))
                        {
                            for(int x=0;x<width;x+=leg?96:48)g.FillRectangle(yarn,x,0,leg?48:24,height);
                            for(int y=0;y<height;y+=leg?64:32)g.FillRectangle(yarn,0,y,width,leg?32:16);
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
                        OriginalStitch(g,style,row,col);
                        g.Restore(state);
                    }
                }
                else if(!girl)
                {
                    if(style==Sailor)
                    {
                        g.Clear(Paint.C(0x2c5794));
                        using(var seam=new SolidBrush(Paint.C(0x23477a,110)))
                        for(int x=0;x<width;x+=leg?64:32)
                            g.FillRectangle(seam,x,0,leg?4:2,height);
                        using(var stripe=new SolidBrush(Paint.C(0xfffdf6)))
                        {
                            int y=leg?195:205;
                            g.FillRectangle(stripe,0,y,width,leg?10:6);
                            g.FillRectangle(stripe,0,y+(leg?19:11),width,leg?10:6);
                        }
                    }
                    else if(style==Forest)
                    {
                        g.Clear(Paint.C(0x4d8053));
                        using(var rib=new SolidBrush(Paint.C(0x3d6a43,95)))
                        for(int x=0;x<width;x+=leg?36:18)
                            g.FillRectangle(rib,x,0,leg?5:3,height);
                        using(var stitch=new SolidBrush(Paint.C(0xd9c394,155)))
                        {
                            int y=leg?204:210;
                            for(int x=0;x<width;x+=leg?28:16)
                                g.FillRectangle(stitch,x,y,leg?14:8,leg?5:3);
                        }
                        if(!leg)
                        {
                            using(var pocket=new SolidBrush(Paint.C(0x3e6b44,185)))
                            {
                                foreach(int px in new[]{140,width-230})
                                {
                                    g.FillRectangle(pocket,px,108,88,68);
                                    Paint.Outline(g,Paint.C(0xd9c394,190),px,108,88,68,8,3f);
                                }
                            }
                        }
                    }
                    else
                    {
                        g.Clear(Paint.C(NightBlue));
                        int count=leg?5:10;
                        for(int row=0;row<(leg?1:3);row++)
                        for(int col=-1;col<=count;col++)
                        {
                            var state=g.Save();
                            float x=(col+.5f*(row%2))*width/count;
                            g.TranslateTransform(x,leg?124:176-40*row);
                            g.ScaleTransform(leg?2.2f:.92f,leg?1.35f:1.0f);
                            g.RotateTransform(14*Mathx.Cos(3*row+2.1f*col));
                            if((row+col)%3==0)Crescent(g,0,0,9.5f,0xffe07a,NightBlue);
                            else Paint.Star(g,0,0,(row+col)%2==0?8.5f:6.2f,Paint.C((row+col)%2==0?0xfff6cf:0xffe07a));
                            g.Restore(state);
                        }
                    }
                }
                else
                {
                    if(style==Sailor)
                    {
                        g.Clear(Paint.C(0x74b5ec));
                        using(var pleat=new SolidBrush(Paint.C(0x5a9ed9,82)))
                        for(int x=0;x<width;x+=leg?64:32)
                            g.FillRectangle(pleat,x,0,leg?22:11,height);
                        using(var stripe=new SolidBrush(Paint.C(0xfffdf8)))
                        {
                            int y=leg?196:206;
                            g.FillRectangle(stripe,0,y,width,leg?10:6);
                            g.FillRectangle(stripe,0,y+(leg?19:11),width,leg?8:5);
                        }
                        int count=leg?5:10;
                        for(int col=0;col<count;col++)
                        {
                            float x=(col+.5f)*width/count;
                            Paint.Oval(g,Paint.C(0xfffdf8,225),x,leg?126:152,leg?8.5f:4.5f,leg?5.5f:4.5f);
                        }
                    }
                    else if(style==Forest)
                    {
                        g.Clear(Paint.C(0xfff3ee));
                        using(var yarn=new SolidBrush(Paint.C(0xf58d9b,94)))
                        {
                            for(int x=0;x<width;x+=leg?64:32)g.FillRectangle(yarn,x,0,leg?32:16,height);
                            for(int y=0;y<height;y+=leg?48:24)g.FillRectangle(yarn,0,y,width,leg?24:12);
                        }
                        int count=leg?5:10;
                        for(int row=0;row<(leg?1:2);row++)
                        for(int col=0;col<count;col++)
                        {
                            var state=g.Save();
                            float x=(col+.5f*(row%2))*width/count;
                            g.TranslateTransform(x,leg?124:162-44*row);
                            g.ScaleTransform(leg?1.9f:.78f,leg?1.2f:.88f);
                            for(int i=0;i<5;i++)
                            {
                                Paint.Oval(g,Color.White,0,5.4f,3.6f,5.2f);
                                g.RotateTransform(72);
                            }
                            Paint.Oval(g,Paint.C(0xffc947),0,0,3.8f,3.8f);
                            g.Restore(state);
                        }
                    }
                    else
                    {
                        g.Clear(Paint.C(0xa390e0));
                        int count=leg?5:10;
                        for(int row=0;row<(leg?1:3);row++)
                        for(int col=-1;col<=count;col++)
                        {
                            var state=g.Save();
                            float x=(col+.5f*(row%2))*width/count;
                            g.TranslateTransform(x,leg?122:174-38*row);
                            g.ScaleTransform(leg?2.1f:.88f,leg?1.3f:.95f);
                            g.RotateTransform(11*Mathx.Cos(3.2f*row+2.4f*col));
                            if((row+col)%4==0)Crescent(g,0,0,9f,0xffe588,0xa390e0);
                            else Paint.Star(g,0,0,(row+col)%2==0?8.5f:5.8f,(row+col)%2==0?Color.White:Paint.C(0xffe588));
                            g.Restore(state);
                        }
                    }
                }
                g.Flush();
                return new Print(cloth);
            }
        }

        // Crisp vertical-striped pajama fabric for Lulu's starry night top.
        public static Print BoyPajamaShirt()
        {
            const int width=512,height=256;
            using(var cloth=new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(cloth))
            {
                g.Clear(Paint.C(0x5a75b0));
                using(var stripe=new SolidBrush(Paint.C(0x88a2d6)))
                using(var thin=new SolidBrush(Paint.C(0xfff9ea,150)))
                for(int x=0;x<width;x+=24)
                {
                    g.FillRectangle(stripe,x,0,10,height);
                    g.FillRectangle(thin,x+11,0,2,height);
                }
                g.Flush();
                return new Print(cloth);
            }
        }
    }
}
