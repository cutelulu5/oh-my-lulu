using System;

namespace Lulu
{
    internal sealed partial class Raster
    {
        // Recover the visible skin in head coordinates. The mouth, dimples
        // teeth and tongue only change the colour of a sample already on the face.
        // They can never extend the silhouette or leave a second depth layer.
        public void Mouth(Frame head,bool girl,Pose p,int smileSize=Options.DefaultSmileSize)
        {
            V xAxis=head.X*(1/V.Dot(head.X,head.X));
            V yAxis=head.Y*(1/V.Dot(head.Y,head.Y));
            V zAxis=head.Z*(1/V.Dot(head.Z,head.Z));
            float front=head.Z.Z/(float)Math.Sqrt(V.Dot(head.Z,head.Z));
            float visibility=Mathx.Smooth(.13f,.46f,front);
            if(visibility<=0)return;
            V centre=head.Point(new V(0,Sculpt.SmileY(girl),55));
            // Project the box enclosing the mouth at every expression.
            float rx=k*(23*Math.Abs(head.X.X)+14*Math.Abs(head.Y.X)+13*Math.Abs(head.Z.X));
            float ry=k*(23*Math.Abs(head.X.Y)+14*Math.Abs(head.Y.Y)+13*Math.Abs(head.Z.Y));
            float px=cx+k*centre.X,py=baseY-k*centre.Y;
            int left=Math.Max(0,(int)(px-rx)),right=Math.Min(w,(int)(px+rx+1));
            int top=Math.Max(0,(int)(py-ry)),bottom=Math.Min(h,(int)(py+ry+1));

            float f=Mathx.Sat(p.Smile),open=Mathx.Smooth(.41f,.965f,f);
            // The incisors share Lumei's dimensions, independently of mouth size.
            float scaleX=(float)Math.Sqrt(V.Dot(head.X,head.X));
            float scaleY=(float)Math.Sqrt(V.Dot(head.Y,head.Y));
            float toothX=girl?1:Model.GirlHeadScaleX/Model.BoyHeadScale;
            float toothY=girl?1:Model.GirlHeadScaleY/Model.BoyHeadScale;
            float rest=9.55f+3.6f*f;
            float width=.438f*rest*toothX;
            float length=3.02f*Mathx.Smooth(.065f,.79f,open)*toothY;

            // Blend from the resting line to a 32 x 16 laugh at 100%. Both
            // lips move away from the centre, independently of the outfit.
            float jaw=16f*smileSize/Options.DefaultSmileSize;
            float radius=Mathx.Lerp(Mathx.Lerp(rest-(girl?0:.27f),jaw,open),10.45f,p.Sad);
            float rise=(girl?3.75f:3.48f)+1.27f*f;
            float baseline=3.14f*f+open*(jaw*.53f-4.59f);
            float sob=p.Sad>0?Mathx.Sin(p.CryTime*14):0;
            float thickness=Mathx.Lerp(Mathx.Lerp(girl?1.26f:1.52f,jaw,open),9.7f+1.56f*sob,p.Sad);
            bool roundCorners=!girl&&open>0&&p.Sad<1;
            uint line=InkOver(0xff9d4913u,0xff521d16u,Math.Max(p.Sad,Mathx.Smooth(.375f,.71f,f)));
            uint lip=girl?0xfff8ab36u:0xfff99621u;
            radius+=p.Smirk*2.1f;
            thickness+=p.Chew*3.8f;
            float aaWidth=k*scaleY;

            for(int row=top;row<bottom;row++)
            for(int col=left;col<right;col++)
            {
                int id=row*w+col;
                if(Zone(id)!=Hit.Cheek || rgba[id]==0)continue;
                V delta=new V((col+.5f-px)/k,(py-row-.5f)/k,depth[id]-DepthOrigin-centre.Z);
                float signedX=V.Dot(xAxis,delta),x=Math.Abs(signedX),y=V.Dot(yAxis,delta);
                if(x>23 || Math.Abs(y)>14 || Math.Abs(V.Dot(zAxis,delta))>13)continue;
                uint colour=rgba[id];
                if(p.Surprise>.06f)
                {
                    float u=x/(3.52f+p.Surprise),v=y/(1.45f+4.53f*p.Surprise);
                    float tongue=Mathx.Smooth(.48f,.31f,Math.Abs(v+.63f)+u*u*1.4f);
                    uint inside=InkOver(0xff4c1b10u,0xffec8a66u,tongue);
                    colour=InkOver(colour,inside,.5f+(1-u*u-v*v)*aaWidth*1.64f);
                }
                else
                {
                    // A broad laugh has a shallow upper arc and a rounded jaw.
                    // The crying expression turns both corners down together.
                    float u=Mathx.Sat(x/radius),q=u*u;
                    float upper=baseline+rise*q*(.78f+.22f*q)*(1-.716f*open);
                    // Raise one corner and deliberately hold the other low.
                    // Ink stays on the surface so a sideways glance stays flush.
                    upper+=p.Smirk*(3.65f*signedX/radius+1.25f*q);
                    if(roundCorners)
                    {
                        // Roll the corners inward to meet the shallow upper lip.
                        upper+=open*(.53f*signedX/radius-1.53f*q-4.1f*(1-Mathx.Pow(1-q,.36f)));
                    }
                    else upper-=.70f*open*Mathx.Smooth(.90f,1,q);
                    upper=Mathx.Lerp(upper,5.6f-6.8f*q+.36f*sob,p.Sad);
                    // Level only the upper lip above the teeth. Keep the lower arc smooth.
                    float jawTop=upper;
                    if(length>0&&x<width*1.5f)
                        upper=Mathx.Lerp(upper,baseline,open*Mathx.Smooth(1.5f,1,x/width));
                    float dy=upper-y;
                    float dimple=.122f*Mathx.Bell((x-radius)/2.35f,(y-upper+.35f)/2.08f);
                    float crease=.076f*Mathx.Smooth(3,-.6f,x-radius)*Mathx.Bell(dy/1.95f,0);
                    colour=InkOver(colour,0xffae480fu,dimple+crease);
                    if(x<radius)
                    {
                        float above=thickness*Mathx.Pow(1-q,.30f+.18f*Math.Max(open,p.Sad))-(jawTop-y);
                        float seam=.58f*(1-q);
                        float border=Math.Min(above+seam,-above);
                        colour=InkOver(colour,lip,Mathx.Sat(.5f+border*aaWidth)*Mathx.Sat(seam*aaWidth));
                        float tongueHeight=(roundCorners?2.52f:3.86f)*Math.Max(open,p.Sad)*Mathx.Sat(1-q/.326f);
                        float tongue=Mathx.Smooth(-1.22f,1.10f,tongueHeight-above)*Mathx.Sat(tongueHeight*aaWidth);
                        uint inside=InkOver(line,0xffbd6c60u,tongue);
                        if(roundCorners)
                        {
                            float glow=Mathx.Bell(x/(radius*.66f),(y-baseline+thickness)/(thickness*.36f+1))*open;
                            inside=InkOver(line,0xff3e1718u,.68f*open);
                            inside=InkOver(inside,0xff9d3a32u,.74f*glow+.14f*tongue);
                        }
                        if(length>.01f && x<width+1)
                        {
                            // Two small round incisors touch at a warm seam.
                            // The lip clips their roots and the very same skin
                            // sample clips their sides, even in a turning head.
                            float uTooth=2*x/width-1;
                            float arc=(float)Math.Sqrt(Math.Max(0,1-uTooth*uTooth));
                            float edge=length*(.27f+.73f*arc+.19f*Mathx.Smooth(.46f,0,x/width));
                            float cover=.5f+k*Math.Min((width-x)*scaleX,(edge-dy)*scaleY);
                            uint enamel=InkOver(0xfff4d5c7u,0xfffff5e9u,Mathx.Smooth(0,1.45f*toothY,dy));
                            enamel=InkOver(enamel,0xffb6715bu,.54f*Mathx.Smooth(.51f*toothX,.025f*toothX,x));
                            inside=InkOver(inside,enamel,Mathx.Sat(cover)*Mathx.Sat(length*aaWidth));
                        }
                        colour=InkOver(colour,inside,.5f+Math.Min(dy,above)*aaWidth);
                    }
                }
                rgba[id]=InkOver(rgba[id],colour,visibility);
            }
        }
    }
}
