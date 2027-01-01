using System;
using System.Collections.Generic;

namespace Lulu
{
    internal sealed class Swatch
    {
        public readonly Dye Area;
        public readonly string Name;
        public readonly int Original,Soft,Bright;
        public Swatch(Dye area,string name,int original,int soft,int bright)
        {
            Area=area;Name=name;Original=original;
            Soft=soft<0?original:soft;
            Bright=bright<0?original:bright;
        }
    }

    // The colour picker and the renderer share the same material IDs. Two
    // pieces can start with the same RGB value without becoming linked.
    internal sealed class DyePalette
    {
        public readonly List<Swatch> Parts=new List<Swatch>();
        private readonly Swatch[] lookup=new Swatch[(int)Dye.Count];
        public Swatch this[Dye key]{get{return lookup[(int)key];}}
        private void Add(Dye key,string label,int color,int soft=-1,int bright=-1)
        {
            var item=new Swatch(key,label,color,soft,bright);
            Parts.Add(item);lookup[(int)key]=item;
        }

        // One row per cut, in the order used by the collection. The columns
        // are the lower fabric, the upper fabric and the main accent.
        private static readonly int[,] Choices={
            {0xff9861,0xffd16a,0xffbd58, 0xff8856,0xffd16a,0xffbd58},
            {0xff9c69,0xfff5df,0x94caaa, 0xff8c52,0xfff5d5,0x62c394},
            {0xa3cdef,0xfff9ef,0x6099cf, 0x87bdeb,0xfff9ec,0x3b85d0},
            {0x98b98a,0xfff5df,0xf6c880, 0x85b365,0xfff5d8,0xffc15b},
            {0x738bb3,0xf68159,0x738bb3, 0x5575a6,0xfb693e,0x5575a6},
            {0x698daf,0x94d9bf,0xfffaf1, 0x486b9c,0x59d4b4,0xfffaf1},
            {0xdfaf76,0xe46f60,0xffe3bf, 0xd99657,0xe75146,0xffe3bf},
            {0xcb8b69,0xffe3a2,0xe77962, 0xbc704b,0xffda7d,0xe9593c},
            {0x597cac,0xfffaf3,0xf4695e, 0x3c60a2,0xfffaf5,0xf9433b},
            {0xffb5ab,0xffb5ab,0xfff6e8, 0xff9a99,0xff9a99,0xfff6e8},
            {0xffb479,0xfff5e1,0x93caa9, 0xffa259,0xfff4d6,0x62c394},
            {0xa0b9d6,0xfff9ef,0xa7c9e5, 0x82a9d8,0xfff9ec,0x73b1e8},
            {0x9bbf93,0xfff5df,0xf6c880, 0x87ba72,0xfff5d8,0xffc15b},
            {0x8198ba,0xffa69e,0x8198ba, 0x627fb1,0xff8b95,0x627fb1},
            {0x7392b8,0xa8ddc5,0xfffaf1, 0x5176a7,0x70d3b1,0xfffaf1},
            {0xc68462,0xeb776a,0xffe3bf, 0xc47146,0xed5849,0xffe3bf},
            {0xffe8ac,0xffe3a2,0xea7965, 0xffdf82,0xffda7d,0xf05f47},
            {0x6382b3,0xfffaf3,0xf4695e, 0x4366a6,0xfffaf5,0xf9433b},
            {0xffef9f,0xffef9f,0x92cbf5, 0xffe36b,0xffe36b,0x61bfe9}
        };
        public DyePalette(bool girl,int style)
        {
            Outfit p=Outfit.For(girl,style);
            bool collection=Outfit.IsCollection(girl,style);
            if(collection)Collection(girl,style,p);
            else Originals(girl,style,p);
            if(girl)
            {
                Add(Dye.Cap,"帽身",p.Cap);
                Add(Dye.Ruffle,"荷叶边",collection||style>=Outfit.Christmas?0xfff7ed:p.Cap);
                if(style<Outfit.Sailor||style>Outfit.Starry)
                    Add(Dye.Brim,"头花圆沿",collection?0xffedc5:0xffd7a8);
            }
        }
        private void Collection(bool girl,int style,Outfit p)
        {
            const int cream=0xfff5e3;
            int n=style-Outfit.OrangeShorts+(girl?9:0);
            int lower=Choices[n,0],upper=Choices[n,1],accent=Choices[n,2];
            int lowerB=Choices[n,3],upperB=Choices[n,4],accentB=Choices[n,5];
            if(style!=Outfit.OrangeShorts)
                Add(Dye.Top,style==Outfit.Rain?(girl?"裙身":"连体衣"):"上衣",p.Light,upper,upperB);
            if(style!=Outfit.Rain)
                Add(Dye.Bottom,girl&&style!=Outfit.Puffer?"裙摆":"裤子",p.Shade,lower,lowerB);
            if(style==Outfit.OrangeShorts)
            {
                Add(Dye.Trim,"裤腰",p.Shade,lower,lowerB);
                return;
            }
            Add(Dye.Sleeve,"衣袖",p.Light,upper,upperB);
            if(style==Outfit.Rain&&girl)
                Add(Dye.Cuff,"袖口",p.Accent,accent,accentB);
            else if(style==Outfit.Puffer)
                Add(Dye.Cuff,"袖口",p.Light,upper,upperB);
            else Add(Dye.Cuff,"袖口",cream);
            if(!girl&&(style==Outfit.School||style==Outfit.Overalls))
                Add(Dye.Collar,"衣领",0xffebcb);
            switch(style)
            {
                case Outfit.School:
                    Add(Dye.Strap,"肩带",p.Accent,accent,accentB);
                    Add(Dye.Bag,"书包",p.Accent,accent,accentB);
                    Add(Dye.Pocket,"书包口袋",0xffde82,0xffe39a,0xffd86a);
                    if(girl)
                    {
                        Add(Dye.Collar,"衣领",cream);
                        Add(Dye.Tie,"蝴蝶结",0xfaa875,0xffb88f,0xff895b);
                        Add(Dye.Button,"纽扣",cream);
                    }
                    break;
                case Outfit.Scarf:
                    Add(Dye.Strap,"背带",p.Shade,lower,lowerB);
                    Add(Dye.Pocket,"前袋",p.Shade,lower,lowerB);
                    Add(Dye.Scarf,"围巾色条",p.Accent,accent,accentB);
                    Add(Dye.Stripe,"围巾底色",cream);
                    Add(Dye.Glove,"手套",girl?p.Accent:p.Shade,girl?accent:lower,girl?accentB:lowerB);
                    if(girl)Add(Dye.Trim,"裙边",cream);
                    break;
                case Outfit.Overalls:
                    Add(Dye.Strap,"背带",p.Shade,lower,lowerB);
                    Add(Dye.Button,"纽扣",girl?cream:p.Accent,girl?cream:accent,girl?cream:accentB);
                    if(girl)
                    {
                        Add(Dye.Collar,"衣领",cream);
                        Add(Dye.Tie,"领结",cream);
                        Add(Dye.Badge,"雏菊",cream);
                        Add(Dye.Trim,"裙边",cream);
                    }
                    else Add(Dye.Pocket,"前袋",p.Shade,lower,lowerB);
                    break;
                case Outfit.Puffer:
                case Outfit.Sport:
                    bool coat=style==Outfit.Puffer;
                    if(coat&&!girl)Add(Dye.Collar,"衣领",p.Light,upper,upperB);
                    else Add(Dye.Collar,"衣领",cream);
                    Add(Dye.Stripe,"条纹",cream);
                    Add(Dye.Button,"拉链",coat?(girl?0xe07a73:0xb15335):0xfff9ee);
                    if(coat)
                    {
                        Add(Dye.Glove,"手套",girl?p.Light:p.Shade,girl?upper:lower,girl?upperB:lowerB);
                        Add(Dye.Boot,"雪地靴",p.Shade,lower,lowerB);
                    }
                    break;
                case Outfit.Knit:
                    Add(Dye.Collar,"衣领",girl?cream:0xffdfb2);
                    if(girl)
                    {
                        Add(Dye.Tie,"蝴蝶结",0xf4c7a9);
                        Add(Dye.Button,"纽扣",cream);
                    }
                    break;
                case Outfit.Apron:
                    Add(Dye.Apron,"围裙",p.Accent,accent,accentB);
                    Add(Dye.Strap,"围裙带",p.Accent,accent,accentB);
                    Add(Dye.Tie,"背后蝴蝶结",p.Accent,accent,accentB);
                    if(girl)
                    {
                        Add(Dye.Badge,"爱心",cream);
                        Add(Dye.Collar,"领口",cream);
                    }
                    else Add(Dye.Pocket,"口袋",p.Accent,accent,accentB);
                    break;
                case Outfit.Marine:
                    Add(Dye.Collar,"海军领",p.Shade,lower,lowerB);
                    Add(Dye.Tie,girl?"蝴蝶结":"领巾",p.Accent,accent,accentB);
                    break;
                case Outfit.Rain:
                    Add(Dye.Collar,"衣领",girl?p.Accent:cream,girl?accent:cream,girl?accentB:cream);
                    Add(Dye.Button,"纽扣",girl?p.Accent:cream,girl?accent:cream,girl?accentB:cream);
                    if(girl)Add(Dye.Boot,"雨靴",p.Accent,accent,accentB);
                    break;
            }
        }
        private void Originals(bool girl,int style,Outfit p)
        {
            bool winter=!girl&&style>=Outfit.Christmas;
            if(girl||style!=Outfit.Classic)Add(Dye.Top,"上衣",p.Light);
            Add(Dye.Bottom,girl&&style>=Outfit.Christmas?"裙摆":"裤子",
                !girl&&style==Outfit.Classic?Wardrobe.Cotton:p.Shade);
            Add(Dye.Trim,"腰边",p.Shade);
            if(girl||(!winter&&style!=Outfit.Classic))
            {
                Add(Dye.Sleeve,"衣袖",p.Light);
                Add(Dye.Cuff,"袖口",0xfff6df);
                if(!girl||style!=Outfit.Christmas)Add(Dye.Collar,"衣领",0xfff2db);
                if(girl&&style!=Outfit.Christmas||!girl&&style!=Outfit.Starry)
                    Add(Dye.Tie,"领结",girl&&style>=Outfit.Rose?0xffefd9:p.Accent);
            }
            if(winter)
            {
                Add(Dye.Sleeve,"衣袖",p.Light);
                Add(Dye.Boot,"靴子",p.Shade);
                if(style==Outfit.SantaCoat)Add(Dye.Scarf,"围巾",0xbb3229);
            }
        }
    }
}
