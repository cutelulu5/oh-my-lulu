using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lulu
{
    internal enum Hit : byte { None, Belly, Foot, Cheek, Orange, Hand, Palm }

    internal sealed class Print
    {
        public readonly int Width,Height;
        public readonly int[] Pixels;
        public readonly bool Filtered;
        private Print smaller;
        private Print areas;
        public Func<Print> MakeAreas;
        public Print AreaMap()
        {
            if(areas==null&&MakeAreas!=null)areas=MakeAreas();
            return areas;
        }
        public Print(Bitmap atlas,bool filtered=false)
        {
            Filtered=filtered;
            Width=atlas.Width;Height=atlas.Height;Pixels=new int[Width*Height];
#if LULU_LINUX
            System.Runtime.InteropServices.Marshal.Copy(atlas.Pixels,Pixels,0,Pixels.Length);
#else
            var data=atlas.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try { System.Runtime.InteropServices.Marshal.Copy(data.Scan0,Pixels,0,Pixels.Length); }
            finally {atlas.UnlockBits(data);}
#endif
        }

        // Filter around the same UV centres at every level. The one extra
        // row and column of the cloth atlas represent its two end points.
        private Print(Print source)
        {
            Filtered=true;
            Width=(source.Width+1)/2;Height=(source.Height+1)/2;
            Pixels=new int[Width*Height];
            for(int y=0;y<Height;y++)
            for(int x=0;x<Width;x++)
            {
                int i=2*(y*source.Width+x);
                int top=y==0?i:i-source.Width,bottom=y==Height-1?i:i+source.Width;
                int left=x==0?0:1,right=x==Width-1?0:1;
                Pixels[y*Width+x]=Blend(Blend(source.Row(top,left,right),source.Row(bottom,left,right),128),
                    source.Row(i,left,right),128);
            }
        }
        private int Row(int i,int left,int right)
        {
            return Blend(Blend(Pixels[i-left],Pixels[i+right],128),Pixels[i],128);
        }
        public Print ForScale(float samplesPerUnit)
        {
            // The new fabrics use roughly four texels per model unit. Cache
            // the smaller sizes only when the pet is displayed at that scale.
            Print level=this;
            while(level.Filtered&&samplesPerUnit<2.4f&&level.Height>8&&level.Width>8)
            {
                if(level.smaller==null)level.smaller=new Print(level);
                level=level.smaller;
                samplesPerUnit*=2;
            }
            return level;
        }

        // The outer silhouette is supersampled by the rasterizer. Filtering
        // within a fabric also smooths fine seams that cross a texel boundary.
        private static int Blend(int a,int b,int t)
        {
            const int rb=0xff00ff,green=0xff00;
            int pair=unchecked((a&rb)*(256-t)+(b&rb)*t);
            return ((pair>>8)&rb)|((((a&green)*(256-t)+(b&green)*t)>>8)&green);
        }
        public int Sample(float u,float v)
        {
            u=Math.Max(0,Math.Min(Width-1,u));
            v=Math.Max(0,Math.Min(Height-1,v));
            int x=(int)u,y=(int)v;
            int i=y*Width+x,j=i+(x+1<Width?1:0),next=y+1<Height?Width:0;
            int fx=(int)((u-x)*256),fy=(int)((v-y)*256);
            return Blend(Blend(Pixels[i],Pixels[j],fx),Blend(Pixels[i+next],Pixels[j+next],fx),fy);
        }
    }

    // Orthographic z-buffer with unlit vertex and texture colours. Meshes and
    // working arrays are reused. No web view, window capture or 3D driver needed.
    internal sealed partial class Raster : IDisposable
    {
        private const float DepthOrigin=350;
        private struct ScreenVertex { public float X,Y,Z,R,G,B,U,V; }
        private ScreenVertex[] vertices=new ScreenVertex[9800];
        private Print texture;
        private readonly float[] depth;
        private readonly uint[] rgba;
        // Pack the bonnet mask alongside the hit target, including on the
        // desktop where the fitting room's fabric buffer is normally off.
        private const byte BonnetMask=0x80;
        private readonly byte[] zones;
        private Hit Zone(int i){return (Hit)(zones[i]&~BonnetMask);}
        private readonly int w,h,aa;
        private float k;
        private readonly float cx,baseY;
        private readonly Bitmap image;
        public readonly int Width,Height;
        public readonly float Floor;
        public float Scale {get;private set;}
        public Bitmap Image { get { return image; } }
        public Hit Target=Hit.Belly;

        private readonly bool ownsImage;
        public Raster(int width,int height,float scale,float floor,int samples,Bitmap canvas=null)
        {
            Width=width; Height=height; Floor=floor;
            aa=samples; w=width*aa; h=height*aa;
            SetScale(scale); cx=w*.5f; baseY=floor*aa;
            depth=new float[w*h]; rgba=new uint[w*h]; zones=new byte[w*h];
            ownsImage=canvas==null;
            image=canvas??new Bitmap(width,height,PixelFormat.Format32bppPArgb);
        }
        public void SetScale(float scale) { Scale=scale;k=scale*aa; }
        public void Dispose() { if(ownsImage) image.Dispose(); }
        public void Clear()
        {
            Array.Clear(depth,0,depth.Length);
            Array.Clear(rgba,0,rgba.Length);
        }
        public Hit At(int x,int y)
        {
            if (x<0 || y<0 || x>=Width || y>=Height) return Hit.None;
            int i=(y*aa)*w+x*aa;
            for(int j=0;j<aa;j++)
            for(int t=0;t<aa;t++)
            {
                int sample=i+j*w+t;
                if(rgba[sample]!=0) return Zone(sample);
            }
            return Hit.None;
        }
        public PointF Project(V p) { return new PointF(Width*.5f+p.X*Scale, Floor-p.Y*Scale); }

        private static float Limit(float f) { return f>255?255:f<0?0:f; }

        public void Draw(Mesh mesh,Frame pose,int color,Dye region=Dye.None)
        {
            V albedo=V.RGB(color);
            texture=mesh.Print;
            if(texture!=null&&texture.Filtered)texture=texture.ForScale(k);
            Material(mesh,region);
            Vertex[] src=mesh.Vertices;
            if (src.Length>vertices.Length) vertices=new ScreenVertex[src.Length];
            for(int i=0;i<src.Length;i++)
            {
                V p=src[i].P;
                V t=src[i].Tint;
                ScreenVertex q;
                q.X=cx+(pose.O.X+pose.X.X*p.X+pose.Y.X*p.Y+pose.Z.X*p.Z)*k;
                q.Y=baseY-(pose.O.Y+pose.X.Y*p.X+pose.Y.Y*p.Y+pose.Z.Y*p.Z)*k;
                q.Z=DepthOrigin+pose.O.Z+pose.X.Z*p.X+pose.Y.Z*p.Y+pose.Z.Z*p.Z;
                q.R=Limit(t.X*albedo.X);
                q.G=Limit(t.Y*albedo.Y);
                q.B=Limit(t.Z*albedo.Z);
                q.U=q.V=0;
                if(texture!=null)
                {
                    q.U=(i%(mesh.Across+1))*(texture.Width-1f)/mesh.Across;
                    q.V=(i/(mesh.Across+1))*(texture.Height-1f)/mesh.Rows;
                }
                vertices[i]=q;
            }
            byte zone=(byte)Target;
            if(region==Dye.Cap||region==Dye.Ruffle||region==Dye.Brim)zone|=BonnetMask;
            int stride=mesh.Across+1;
            for (int j=0;j<mesh.Rows;j++)
            for (int a=j*stride,b=a+stride;a<(j+1)*stride-1;a++,b++)
            {
                Triangle(ref vertices[a],ref vertices[a+1],ref vertices[b],zone);
                Triangle(ref vertices[a+1],ref vertices[b+1],ref vertices[b],zone);
            }
        }

        private void Triangle(ref ScreenVertex a,ref ScreenVertex b,ref ScreenVertex c,byte zone)
        {
            float x1=b.X-a.X, y1=b.Y-a.Y, x2=c.X-a.X, y2=c.Y-a.Y;
            float det=x1*y2-y1*x2;
            if(det>=-.00001f) return;
            float ax=a.X,ay=a.Y,bx=b.X,by=b.Y,cx1=c.X,cy=c.Y,swap;
            if(ay>by) {swap=ax;ax=bx;bx=swap;swap=ay;ay=by;by=swap;}
            if(by>cy) {swap=bx;bx=cx1;cx1=swap;swap=by;by=cy;cy=swap;}
            if(ay>by) {swap=ax;ax=bx;bx=swap;swap=ay;ay=by;by=swap;}
            int top=Math.Max(0,(int)Math.Ceiling(ay-.5f)),bottom=Math.Min(h,(int)Math.Ceiling(cy-.5f));
            if(top>=bottom) return;
            float inv=1/det;
            float du=y2*inv,dv=-y1*inv;
            float dz=(b.Z-a.Z)*du+(c.Z-a.Z)*dv;
            float dr=(b.R-a.R)*du+(c.R-a.R)*dv;
            float dg=(b.G-a.G)*du+(c.G-a.G)*dv;
            float db=(b.B-a.B)*du+(c.B-a.B)*dv;
            float left=(cx1-ax)/(cy-ay);
            float right1=by==ay?0:(bx-ax)/(by-ay);
            float right2=cy==by?0:(cx1-bx)/(cy-by);
            float ds=(b.U-a.U)*du+(c.U-a.U)*dv;
            float dt=(b.V-a.V)*du+(c.V-a.V)*dv;
            for(int y=top;y<bottom;y++)
            {
                float py=y+.5f;
                float lo=ax+(py-ay)*left;
                float hi=py<by?ax+(py-ay)*right1:bx+(py-by)*right2;
                if(lo>hi) {swap=lo;lo=hi;hi=swap;}
                int start=Math.Max(0,(int)Math.Ceiling(lo-.5f));
                int end=Math.Min(w,(int)Math.Ceiling(hi-.5f));
                float px=start+.5f-a.X;
                float u=(px*y2-(py-a.Y)*x2)*inv;
                float v=((py-a.Y)*x1-px*y1)*inv;
                float z=a.Z+(b.Z-a.Z)*u+(c.Z-a.Z)*v;
                float r=a.R+(b.R-a.R)*u+(c.R-a.R)*v;
                float g=a.G+(b.G-a.G)*u+(c.G-a.G)*v;
                float blue=a.B+(b.B-a.B)*u+(c.B-a.B)*v;
                float tu=a.U+(b.U-a.U)*u+(c.U-a.U)*v;
                float tv=a.V+(b.V-a.V)*u+(c.V-a.V)*v;
                for(int i=y*w+start,stop=y*w+end;i<stop;i++)
                {
                    if(z>depth[i])
                    {
                        depth[i]=z;
                        if(texture==null)
                            rgba[i]=0xff000000u|((uint)r<<16)|((uint)g<<8)|(uint)blue;
                        else
                        {
                            int dye;
                            if(texture.Filtered)dye=texture.Sample(tu,tv);
                            else
                            {
                                int tx=Math.Min(texture.Width-1,Math.Max(0,(int)(tu+.5f)));
                                int ty=Math.Min(texture.Height-1,Math.Max(0,(int)(tv+.5f)));
                                dye=texture.Pixels[ty*texture.Width+tx];
                            }
                            rgba[i]=0xff000000u|((uint)(r*((dye>>16)&255)/255)<<16)|
                                ((uint)(g*((dye>>8)&255)/255)<<8)|(uint)(blue*(dye&255)/255);
                        }
                        zones[i]=zone;
                        if(recording)
                        {
                            if(areaMap==null)fabric[i]=(byte)material;
                            else
                            {
                                int x0=Math.Max(0,Math.Min(areaMap.Width-1,(int)(tu*mapX+.5f)));
                                int y0=Math.Max(0,Math.Min(areaMap.Height-1,(int)(tv*mapY+.5f)));
                                int region=areaMap.Pixels[y0*areaMap.Width+x0]&255;
                                fabric[i]=region<(int)Dye.Count?(byte)region:(byte)0;
                            }
                        }
                    }
                    z+=dz; r+=dr; g+=dg; blue+=db;tu+=ds;tv+=dt;
                }
            }
        }

        // Soft occlusion where separate layers meet. Opposing samples
        // cancel on a continuous slope, preserving the dye on flat fabric.
        private float Shelter(int i,int offset,float z,float scale)
        {
            float a=depth[i-offset],b=depth[i+offset];
            if(a==0||b==0)return 0;
            float delta=a+b-2*z;
            if(delta<=0)return 0;
            // Folds shade each other, but do not cast a band across the
            // forehead and cheeks. Keep other contacts such as raised paws.
            if(zones[i]==(byte)Hit.Cheek&&((zones[i-offset]|zones[i+offset])&BonnetMask)!=0)return 0;
            // Widely separated parts overlap only in projection.
            return Mathx.Sat(delta*scale-.18f)*Mathx.Sat(1.25f-.017f*delta);
        }
        private float[] contact,smoothed;
        public void Contacts()
        {
            // Compute and soften on a model-unit grid, so the penumbra
            // stays the same width at different zoom and display scales.
            int step=Math.Max(1,(int)(k*.93f+.5f)),cols=(w-1)/step+2,rows=(h-1)/step+2;
            int count=cols*rows;
            if(contact==null||contact.Length<count)
            {
                contact=new float[count];
                smoothed=new float[count];
            }
            Array.Clear(contact,0,count);
            Array.Clear(smoothed,0,count);
            int d=3*step,v=step*w,far=d*w;
            float near=k/(3.5f*step),wide=k/(4.5f*d);
            for(int y=d;y<h-d;y+=step)
            for(int x=d;x<w-d;x+=step)
            {
                int i=y*w+x;
                float z=depth[i];
                if(z==0)continue;
                contact[(y/step)*cols+x/step]=Shelter(i,v,z,near)+Shelter(i,step,z,near)
                    +Shelter(i,v-step,z,near*.73f)+Shelter(i,v+step,z,near*.73f)
                    +.76f*(Shelter(i,far,z,wide)+Shelter(i,d,z,wide)
                    +Shelter(i,far-d,z,wide*.73f)+Shelter(i,far+d,z,wide*.73f));
            }
            for(int i=cols+1;i<count-cols-1;i++)
                smoothed[i]=(contact[i]*4+(contact[i-1]+contact[i+1]+contact[i-cols]+contact[i+cols])*2+
                    contact[i-cols-1]+contact[i-cols+1]+contact[i+cols-1]+contact[i+cols+1])*.68f;
            // Bilinear reconstruction avoids blocks at high DPI. Only write
            // occupied samples, before recolouring or resolving the edges.
            for(int y=0;y<h;y++)
            {
                float t=(y%step)/(float)step;
                int j=y/step*cols;
                float left=0;
                for(int x=0;x<w;x+=step)
                {
                    j++;
                    float right=Mathx.Lerp(smoothed[j],smoothed[j+cols],t);
                    if(left>.5f||right>.5f)
                    {
                        float slope=(right-left)/step;
                        int start=y*w+x,end=start+Math.Min(step,w-x);
                        for(int i=start;i<end;i++)
                        {
                            uint rgb=rgba[i];
                            if(rgb==0)continue;
                            uint dim=(uint)(left+(i-start)*slope+.5f);
                            uint r=(((rgb>>16)&255)*(256-dim)+128)>>8;
                            uint g=(((rgb>>8)&255)*(256-dim*5/4)+128)>>8;
                            uint b=((rgb&255)*(256-dim*3/2)+128)>>8;
                            rgba[i]=0xff000000u|(r<<16)|(g<<8)|b;
                        }
                    }
                    left=right;
                }
            }
        }

        public const float Ledge=72;
        public void ClipBehindLedge()
        {
            // The window lip hides the torso and sleeves below it. Only
            // the chin and the paws in front of it can hang over the edge.
            int start=Math.Max(0,(int)Math.Round(baseY-Ledge*k))*w;
            for(int i=start;i<rgba.Length;i++)
                if(Zone(i)!=Hit.Cheek &&
                  (Zone(i)!=Hit.Hand||depth[i]<DepthOrigin+43))rgba[i]=0;
        }

        // Average in premultiplied space so that light and dark backgrounds both
        // get clean antialiased silhouettes. Output has top-down BGRA row order.
        public unsafe void Resolve()
        {
#if LULU_LINUX
            byte* first=(byte*)image.Pixels;
            int stride=Width*4;
#else
            BitmapData d=image.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            byte* first=(byte*)d.Scan0;
            int stride=d.Stride;
            try
            {
#endif
                fixed(uint* src=PaintedSamples())
                {
                    for(int y=0;y<Height;y++)
                    {
                        uint* dst=(uint*)(first+y*stride);
                        uint* s=src+y*aa*w;
                        if(aa==1)
                        {
                            for(int x=0;x<Width;x++) dst[x]=s[x];
                            continue;
                        }
                        const uint mask=0xff00ff;
                        for(int x=0;x<Width;x++,s+=2)
                        {
                            uint a=s[0],b=s[1],c=s[w],e=s[w+1];
                            if ((a|b|c|e)==0) {dst[x]=0; continue;}
                            uint rb=(a&mask)+(b&mask)+(c&mask)+(e&mask);
                            uint ag=((a>>8)&mask)+((b>>8)&mask)+((c>>8)&mask)+((e>>8)&mask);
                            dst[x]=((rb>>2)&mask)|(((ag>>2)&mask)<<8);
                        }
                    }
                }
#if !LULU_LINUX
            }
            finally { image.UnlockBits(d); }
#endif
        }
    }
}
