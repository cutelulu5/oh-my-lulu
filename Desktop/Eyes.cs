using System;

namespace Lulu
{
    // The sockets have fixed anchors inside the 3D skull. Their aperture
    // and iris are evaluated together in a circular cross-section normal
    // to the view. A side glance cannot shear the pupils into the snout.
    internal sealed class Eyes
    {
        public const float Spacing=24.2f;
        public static float Radius(bool girl){return girl?9.40f:8.44f;}
        public static float Level(bool girl){return girl?12.05f:17.75f;}
        private readonly bool girl,collection;
        private readonly float radius,level,eyeDepth,irisRadius,templeSlope;
        private readonly int[] iris=new int[256*256];

        public Eyes(bool girl,bool collection=false)
        {
            this.girl=girl;this.collection=collection;
            radius=Radius(girl);
            level=Level(girl)+(collection?(girl?1.25f:4.1f):0);
            eyeDepth=Sculpt.Face(Spacing,level)-radius*.81f;
            templeSlope=Sculpt.Face(Spacing-.5f,level)-Sculpt.Face(Spacing+.5f,level);
            irisRadius=girl?.706f:.726f;
            PaintIris();
        }

        private void PaintIris()
        {
            // The small white dot is part of the printed eye, not a lamp.
            for(int row=0;row<256;row++)
            for(int col=0;col<256;col++)
            {
                float x=(col-127.5f)/126,y=(row-127.5f)/126;
                float q=x*x+y*y;
                V ring=girl?V.RGB(0x4b2b1c):V.RGB(0x758296);
                V c=V.Mix(ring,V.RGB(girl?0x27150e:0x42404b),Mathx.Smooth(.70f,1,q));
                c=V.Mix(c,V.RGB(girl?0x1b0d0a:0x110d11),Mathx.Smooth(.64f,.40f,q));
                if(collection)
                {
                    V rim=V.RGB(girl?0x48423b:0x969fdf);
                    c=V.Mix(V.RGB(0x181619),rim,Mathx.Smooth(.54f,.82f,q));
                    c=V.Mix(c,V.RGB(0xe2e7ee),.19f*Mathx.Bell((x+.44f)/.28f,(y-.21f)/.62f));
                }
                float spark=(x-.30f)*(x-.30f)+(y-.43f)*(y-.43f);
                c=V.Mix(c,V.RGB(0xfffcf4),Mathx.Smooth(.046f,.019f,spark));
                iris[row*256+col]=((int)c.X<<16)|((int)c.Y<<8)|(int)c.Z;
            }
        }

        public void Draw(Raster r,Frame head,int side,Pose p,float blink)
        {
            // Preserve the front-facing sockets for all pointer tracking.
            // Beyond 30 degrees use the temple's actual curve so the nearer
            // eye stays visible while the other turns behind the cheek.
            float turn=Mathx.Smooth(.50f,.93f,Math.Abs(head.X.Unit().Z));
            float lateral=Mathx.Lerp(.12f,templeSlope,turn);
            V normal=head.Direction(new V(lateral*side,.15f,1)).Unit();
            if(normal.Z<=.02f)return;
            V anchor=head.Point(new V(Spacing*side,level,eyeDepth));
            V right=new V(head.X.X+head.Y.Y,head.X.Y-head.Y.X,0).Unit();
            float size=radius*(float)Math.Sqrt(.5f*(V.Dot(head.X,head.X)+V.Dot(head.Y,head.Y)));
            // Scripted and manual turns can both take the sockets into profile.
            float profile=Mathx.Smooth(.02f,.67f,normal.Z);

            // Use one travel limit for both eyes, based on the more
            // displaced iris. Neither one stalls while the other slides.
            float focus=Mathx.Smooth(0,1,(float)Math.Sqrt(p.LookX*p.LookX+p.LookY*p.LookY));
            float inward=Mathx.Lerp(collection&&!girl?.217f:girl?.105f:.092f,.036f,focus);
            float shift=.14f*p.LookX;
            float x=shift-side*inward;
            float y=.14f*p.LookY-Mathx.Lerp(.076f,.041f,focus);
            float reach=1-irisRadius-(collection&&!girl?.041f:.10f);
            float far=Math.Abs(shift)+inward;
            float d2=far*far+y*y;
            if(d2>reach*reach)
            {
                float limit=reach/(float)Math.Sqrt(d2);
                x*=limit;y*=limit;
            }
            blink=Math.Max(blink,p.Smirk*(side<0?.38f:.58f));
            bool happy=p.Wink>.80f||p.Smile>.58f||p.Smirk>.3f;
            r.Cornea(anchor,right,size,profile,Mathx.Sat(blink),happy,p.Sad>.47f,iris,irisRadius,x,y,side,collection&&side>0);
        }
    }

    internal sealed partial class Raster
    {
        // Subpixel coverage is averaged with the colour underneath it.
        private static uint InkOver(uint paper,uint ink,float coverage)
        {
            if(coverage>=1)return ink;
            if(coverage<=0)return paper;
            uint t=(uint)(coverage*256),s=256-t;
            const uint rb=0xff00ff,g=0xff00;
            return 0xff000000u|((((paper&rb)*s+(ink&rb)*t)>>8)&rb)|
                ((((paper&g)*s+(ink&g)*t)>>8)&g);
        }

        // The depth buffer supplies the exact curved surface under each
        // eye sample. Only visible face fragments can receive a cornea.
        // Foreground folds, hands, glasses and fruit retain normal occlusion.
        public void Cornea(V center,V axis,float size,float profile,float blink,
            bool happy,bool sad,int[] iris,float irisRadius,float lookX,float lookY,int side,bool mirror)
        {
            float radius=k*size,px=cx+center.X*k,py=baseY-center.Y*k;
            if(profile*radius<.35f || profile<.09f)return;
            float open=1-blink;
            float invX=1/(radius*profile),invY=1/radius;
            float invIris=1/irisRadius;
            int x0=Math.Max(0,(int)Math.Floor(px-radius*1.2f-1));
            int x1=Math.Min(w,(int)Math.Ceiling(px+radius*1.2f+1));
            int y0=Math.Max(0,(int)Math.Floor(py-radius*1.2f-1));
            int y1=Math.Min(h,(int)Math.Ceiling(py+radius*1.2f+1));
            float closed=Mathx.Smooth(.85f,.976f,blink);
            float lid=open+.032f*blink;
            float edgeScale=Math.Max(.7f,.40f*radius*lid);
            float irisScale=.38f*radius*irisRadius;
            for(int row=y0;row<y1;row++)
            for(int col=x0;col<x1;col++)
            {
                int id=row*w+col;
                if(Zone(id)!=Hit.Cheek || rgba[id]==0)continue;
                float dx=col+.5f-px,dy=py-row-.5f;
                float x=(dx*axis.X+dy*axis.Y)*invX;
                if(Math.Abs(x)>1.18f)continue;
                float y=(dy*axis.X-dx*axis.Y)*invY;
                float arc=sad?-.14f+.30f*side*x+.075f*x*x:happy?.12f-.40f*x*x:-.23f+.055f*x*x;
                float mid=blink*arc;
                float ey=(y-mid)/lid;
                float q=x*x+ey*ey;
                uint ink;
                float coverage;
                if(closed>.88f && Math.Abs(x)<=1)
                {
                    float stroke=(sad?.127f:happy?.103f:.076f)*(1-.40f*x*x);
                    float gap=Math.Abs(y-mid);
                    if(sad&&side*x>-.68f)gap=Math.Min(gap,Math.Abs(y+.49f+.27f*side*x)+.03f);
                    coverage=.5f+(stroke-gap)*radius;
                    if(coverage<=0)continue;
                    ink=happy||sad?0xff652f13u:0xff98451bu;
                }
                else
                {
                    if(q>1.26f || closed>.88f)continue;
                    // Only the upper lid has a fine warm seam. The lower
                    // edge of the white melts into the plush cheek.
                    float rim=Mathx.Smooth(1.26f,.98f,q)*Mathx.Smooth(.05f,.88f,ey)*.34f*open;
                    rgba[id]=InkOver(rgba[id],0xffa9571eu,rim);
                    coverage=.5f+(1-q)*edgeScale;
                    if(coverage<=0)continue;
                    float u=(x-lookX)*invIris,v=(y-lookY)*invIris;
                    float d=u*u+v*v;
                    ink=InkOver(0xfffbefdfu,0xffefcda8u,Mathx.Smooth(.52f,1.15f,q));
                    float lower=Mathx.Smooth(.39f,1,-ey-.21f*side*x);
                    ink=InkOver(ink,rgba[id],lower*(.71f+.29f*Mathx.Smooth(.68f,1,q)));
                    float amount=.5f+(1-d)*irisScale;
                    if(amount>0)
                    {
                        int ix=Math.Max(0,Math.Min(255,(int)(128+(mirror?-126:126)*u)));
                        int iy=Math.Max(0,Math.Min(255,(int)(128+126*v)));
                        ink=InkOver(ink,0xff000000u|(uint)iris[iy*256+ix],amount);
                    }
                    ink=InkOver(ink,happy?0xff652f13u:0xff98451bu,closed);
                }
                rgba[id]=InkOver(rgba[id],ink,coverage);
                if(coverage<.5f)continue;
                // Keep the exact skin depth, including when a paw passes in front.
                zones[id]=(byte)Target;
            }
        }
    }
}
