using System;

namespace Lulu
{
    // The area buffer is separate from interaction hit targets. A coloured
    // sleeve is still a hand during play. Visibility is resolved at the same
    // subpixel as the cloth, including overlapping parts in profile.
    internal sealed partial class Raster
    {
        private byte[] fabric;
        private uint[] dyed;
        private Dye material;
        private Print areaMap;
        private float mapX,mapY;
        private SkinDesign design;
        private DyePalette palette;
        private readonly uint[][] ramps=new uint[(int)Dye.Count][];
        private readonly int[] previous=new int[(int)Dye.Count];
        public bool Picking {get;set;}
        private bool recording;

        public void Dress(DyePalette colors,SkinDesign recipe)
        {
            recording=Picking||recipe!=null;
            if(recording&&fabric==null)fabric=new byte[rgba.Length];
            if(palette!=colors)
            {
                palette=colors;
                Array.Clear(ramps,0,ramps.Length);
            }
            design=recipe;
        }
        public Dye RegionAt(int x,int y)
        {
            if(!recording||x<0||x>=Width||y<0||y>=Height)return Dye.None;
            int start=(y*aa+aa/2)*w+x*aa+aa/2;
            if(rgba[start]==0)return Dye.None;
            Dye area=(Dye)fabric[start];
            return palette[area]!=null?area:Dye.None;
        }

        private void Material(Mesh mesh,Dye region)
        {
            material=region;
            areaMap=null;
            if(!recording||texture==null)return;
            areaMap=mesh.Print.AreaMap();
            if(areaMap==null)return;
            mapX=(areaMap.Width-1f)/(texture.Width-1);
            mapY=(areaMap.Height-1f)/(texture.Height-1);
        }

        // Pin the requested RGB at the original textile's brightness. Folds
        // and stitches below and above it keep their relative shading. A
        // lookup table avoids converting the colour for every animation frame.
        private static int Lightness(uint rgb)
        {
            return (int)((((rgb>>16)&255)*54+((rgb>>8)&255)*183+(rgb&255)*19+128)>>8);
        }
        private static void Ramp(uint[] table,int original,int target)
        {
            int mid=Math.Max(28,Lightness((uint)original));
            V ink=V.RGB(target);
            for(int i=0;i<256;i++)
            {
                V c=i<=mid?ink*(.06f+.94f*i/mid):
                    V.Mix(ink,V.RGB(0xffffff),(i-mid)/(float)Math.Max(22,255-mid));
                table[i]=0xff000000u|((uint)(c.X+.5f)<<16)|((uint)(c.Y+.5f)<<8)|(uint)(c.Z+.5f);
            }
        }
        private uint[] PaintedSamples()
        {
            if(design==null)return rgba;
            bool any=false;
            foreach(Swatch part in palette.Parts)
            {
                int i=(int)part.Area,rgb=design[part.Area];
                if(rgb<0||rgb==part.Original){ramps[i]=null;continue;}
                if(ramps[i]==null||previous[i]!=rgb)
                {
                    if(ramps[i]==null)ramps[i]=new uint[256];
                    Ramp(ramps[i],part.Original,rgb);
                    previous[i]=rgb;
                }
                any=true;
            }
            if(!any)return rgba;
            if(dyed==null)dyed=new uint[rgba.Length];
            for(int i=0;i<rgba.Length;i++)
            {
                uint pixel=rgba[i];
                uint[] ramp=ramps[fabric[i]];
                dyed[i]=pixel==0||ramp==null?pixel:ramp[Lightness(pixel)];
            }
            return dyed;
        }

        // A slider edit only recomposes the pixels. No mesh or texture
        // needs to be allocated, posed or rasterized again.
        public void Recolor(SkinDesign recipe)
        {
            if(!recording)throw new InvalidOperationException();
            design=recipe;
            Resolve();
        }
    }
}
