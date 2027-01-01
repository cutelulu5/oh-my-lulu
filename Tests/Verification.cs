using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static int count;
        private static void Check(bool value,string detail)
        {
            if(!value)throw new Exception("FAILED: "+detail);
            count++;
        }
        private static void CheckSettings()
        {
            Options o=new Options{Girl=true,IdleIndex=2,Talk=false,Height=282,Pass=true,OnTop=false,Position=new Point(-481,905)};
            string path=Path.GetFullPath("build/test.ini");
            Check(o.Save(path)&&o.Save(path),"save and overwrite");
            Options r=Options.Read(path);
            Check(r.Position==o.Position&&r.Girl&&r.Pass&&!r.OnTop&&!r.Talk&&r.Threshold==180&&r.Height==282,"prefs roundtrip");
            File.WriteAllText(path,"size=99\nidle=-23\nx=99999999\ny=1000\nbroken");
            r=Options.Read(path);
            Check(r.Position==null&&r.Height==Options.DefaultHeight&&r.Threshold==30,"invalid prefs");
            var work=new Rectangle(-1920,-50,1920,1032);
            var p=DesktopPet.LimitToArea(new Point(89,1456),work,1.5f);
            Check(p.X<=-133&&p.Y<=972,"monitor clamp");
            p=DesktopPet.LimitToArea(new Point(-2100,-420),work,1.5f);
            Check(p.X>=-1787&&p.Y>=266,"negative origins");
            CheckPanelOptions();
            Check(PanelArt.Pick(220,82)==Choice.Girl&&PanelArt.Pick(218,398,Choice.Settings)==Choice.Login,"panel controls");
            Check(PanelArt.Pick(161,26)==Choice.None&&PanelArt.Pick(290,25)==Choice.Close,"header grip and close button");
            var grip=new PointF(160,26);
            Rectangle panel=PetPanel.Placement(new Point(-870,80),work,1.5f,grip);
            Check(panel==new Rectangle(-1110,41,483,(int)Math.Round(PanelArt.H*1.5f)),"scaled panel preserves grip on left monitor");
            panel=PetPanel.Placement(new Point(-2000,-90),work,1,grip);
            Check(panel.Left==work.Left+6 && panel.Top==work.Top+6,"panel stays inside top left");
            panel=PetPanel.Placement(new Point(-1,981),work,PetPanel.FitScale(work,2,Rectangle.Empty),grip);
            Check(panel.Right==work.Right-6 && panel.Bottom==work.Bottom-6,"panel stays above taskbar");
            panel=PetPanel.Placement(new Point(-30,500),work,1.5f,null);
            Check(panel.Right==-42 && work.Contains(panel),"normal popup still opens beside the pointer");
        }
        private static void CheckBehavior()
        {
            var b=new Behavior(17);
            for(int i=0;i<10;i++)b.Tick(.05*i,0,30,150,160,0);
            Pose q=b.Tick(.51,0,30,150,160,0);
            Check(q.LookX>.55&&q.LookY>.6&&q.Nod>1.5f&&q.Yaw>3f&&q.Turn>0,"upper right gaze");
            for(int i=1;i<15;i++)q=b.Tick(.51+.05*i,0,30,-300,-120,0);
            Check(q.LookX<-.8&&q.LookY<-.32&&q.Nod<-.8f&&q.Yaw<-5&&q.Turn<0,"lower left gaze");
            var follow=new Behavior(4);
            follow.Tick(0,0,0,0,0,0);
            q=follow.Tick(.06,0,0,160,0,0);
            Check(q.LookX>.5 && q.Yaw+q.Turn<2,"eyes lead the head");
            for(int i=1;i<=60;i++)
            {
                q=follow.Tick(.06+i*.04,0,0,i<=20?6000:-6000,i<=40?0:6000,0);
                Check(Math.Abs(q.Yaw+q.Turn)<=8.51f&&Math.Abs(q.Nod)<4.5f&&Math.Abs(q.Tilt)<.4f,
                    "gentle neck movement during cursor reversal");
                Check(q.LookX*q.LookX+q.LookY*q.LookY<1.0001f,"radial eye limit");
                if(i==20||i==40)Check(Math.Abs(q.Yaw+q.Turn)>8,"large sweep still turns the head");
            }
            for(int i=1;i<=18;i++)q=follow.Tick(15+i*.08,15+i*.08,0,6000,-6000,0);
            Check(Math.Abs(q.Yaw+q.Turn)<.01f && Math.Abs(q.LookX)+Math.Abs(q.LookY)<.001f,"return to centre when resting");
            b.Tick(29.9,29.9,30,0,0,0);Check(b.Action==Act.Watch,"working");
            b.Tick(30.02,30.02,30,0,0,0);Check(b.IdleAction&&b.Action!=Act.Watch,"idle invitation");
            b.Tick(31,.1,30,0,0,0);Check(!b.IdleAction,"return to work");
            var invited=false;
            for(int seed=0;seed<40;seed++)
            {
                var c=new Behavior(seed);
                c.Tick(30,30,30,400,300,0);
                if(c.Action!=Act.Toss && c.Action!=Act.Magic) continue;
                invited=true;
                c.Tick(31,0,30,0,75,0);
                c.Touch(Hit.Orange,false,31.12);
                Check(c.Action==Act.Heart,"idle throw can be caught");
            }
            Check(invited,"tested idle toss");
            var pet=new Behavior(11);
            pet.Stroke(1,150,.03f,true);pet.Stroke(1.03,200,.03f,false);
            Check(pet.Action==Act.Watch,"cursor fly-by");
            for(int i=0;i<11;i++)pet.Stroke(2+i*.04,15,.04f,true);
            Check(pet.Action==Act.Pat,"petting the head");
            b.Tick(260,250,30,0,0,0);Check(b.IsNapping,"long idle");
            b.Tick(267,.05,30,0,0,0);Check(b.Action==Act.Wake,"wake");
            b.Tick(1000,650,0,0,0,0);Check(b.Action==Act.Watch&&!b.IdleAction,"idle off");
            Hit[] targets={Hit.Orange,Hit.Hand,Hit.Foot,Hit.Belly,Hit.Cheek};
            Act[] actions={Act.Toss,Act.Heart,Act.Hop,Act.Laugh,Act.Pat};
            for(int i=0;i<targets.Length;i++)
            {
                b.Touch(targets[i],false,1001+i);Check(b.Action==actions[i],"hit "+targets[i]);
            }
            b.Touch(Hit.Orange,false,1010);b.Touch(Hit.Orange,false,1010.81);
            Check(b.Action==Act.Heart,"midair catch");
            b.Touch(Hit.Belly,true,1012);
            Check(b.Action==Act.Dance||b.Action==Act.Spin,"double-click");
            b.StartCarry(1013);b.Tick(1013.8,0,30,0,0,0);Check(b.Action==Act.Carry,"carry");
            b.Drop(1014);Check(b.Action==Act.Hop,"drop");
            b.Perform(Act.Heart,1016);b.Tick(1016.45,0,30,0,0,0);Check(b.Fade>.98f,"bubble visible");
            b.Tick(1020,0,30,0,0,0);Check(b.Fade==0,"bubble timeout");

            b=new Behavior(31);
            Pose start=b.Tick(0,0,30,0,0,0);
            Check(start.Smile>=0 && start.Smile<.41 && start.Surprise==0,"closed smile at rest");
            Check(b.Tick(2.97,0,30,0,0,0).Blink>.5f,"lowering lids");
            Check(b.Tick(3.04,0,30,0,0,0).Blink>.98f,"blink hold");
            Check(b.Tick(3.22,0,30,0,0,0).Blink==0,"eyes reopen");
            b.Touch(Hit.Cheek,false,5);
            q=b.Tick(5.47,0,30,99,99,0);
            Check(q.Cup>.98f&&q.Nest==0&&q.Blink==0,"paws touch chin first");
            q=b.Tick(5.881,0,30,99,99,0);
            Check(q.Cup>.98f&&q.Blink>.99f&&q.Smile>.25f&&q.Smile<.41f,"closed smile during pat blink");
            q=b.Tick(6.48,0,30,99,99,0);
            Check(q.Nest>.99f&&q.Tilt<-10&&q.Blink==0,"tilt after reopening");
            q=b.Tick(7.55,0,30,99,99,0);
            Check(b.Action==Act.Watch&&q.Cup==0&&q.Nest==0&&q.Smile<.41f&&q.Surprise==0,"resume smiling and tracking");
            foreach(Act a in Enum.GetValues(typeof(Act)))
            {
                float duration=Motion.Duration(a);
                if(float.IsInfinity(duration)) continue;
                b.Play(a,10,"");
                q=b.Tick(10+duration+.05,1,30,-455,330,0);
                Check(b.Action==Act.Watch && q.Surprise==0 && q.Smile<.41f && q.Smile>=0,"smile after "+a);
            }
        }
        // A continuous silhouette catches detached fruit, cuffs and feet,
        // including hidden gaps that are easy to miss in a front view.
        private static int DetachedPixels(Raster r)
        {
            int stride=r.Width+2;
            int n=(r.Height+2)*stride;
            bool[] filled=new bool[n];
            int[] queue=new int[n];
            int total=0;
            for(int y=0;y<r.Height;y++)
            for(int x=0;x<r.Width;x++)
            {
                if(r.At(x,y)==Hit.None)continue;
                filled[(y+1)*stride+x+1]=true;total++;
            }
            int root=184*stride+119;
            int[] shift={-1,1,-stride,stride,-stride-1,stride-1,-stride+1,stride+1};
            queue[0]=root;filled[root]=false;
            int tail=1;
            for(int i=0;i<tail;i++)
            foreach(int step in shift)
            {
                int next=queue[i]+step;
                if(!filled[next])continue;
                filled[next]=false;queue[tail++]=next;
            }
            return total-tail;
        }
        private static void Turntable(Raster r,Model model,bool girl)
        {
            for(int i=0;i<48;i++)
            {
                float a=i*7.5f;
                Pose p=new Pose{Turn=a,Yaw=19*Mathx.Sin(2.4f*a*Mathx.Rad),Nod=10*Mathx.Cos(a*3*Mathx.Rad)};
                model.Render(r,p);
                int stray=DetachedPixels(r);
                Check(stray<4,"detached surface at "+a+" degrees for "+(girl?"Lumei":"Lulu")+", "+stray+" pixels");
            }
            model.Render(r,new Pose{Settle=1});
            int high=0,low=0;
            for(int y=0;y<r.Height;y++)
            for(int x=0;x<r.Width;x++)
            {
                if(r.At(x,y)==Hit.None) continue;
                if(high==0)high=y;
                low=y;
            }
            Check(Math.Abs(low-r.Floor)<=3,"feet reach the ground");
            Check(Math.Abs((low-high)-(girl?186:189))<=4,"seated proportions: span "+(low-high));
            Check(Math.Abs(model.FaceCenter.Y-(girl?145:144))<=2.5f,"eye level in resting pose: "+model.FaceCenter.Y);
        }

        // Check the actual front pixels, including antialiasing, at the
        // four Windows sizes. A downturned, missing or occluded crease fails.
        private static float Crease(Raster r,float column)
        {
            int x=(int)(r.Width*.5f+column*r.Scale);
            float weight=0,sum=0;
            for(int y=(int)(r.Floor-101*r.Scale);y<r.Floor-87*r.Scale;y++)
            {
                Color c=r.Image.GetPixel(x,y);
                if(c.A<255)continue;
                float shade=Math.Max(0,225-c.R);
                weight+=shade;
                sum+=y*shade;
            }
            Check(weight>4,"smile visible at scale "+r.Scale+" x="+column);
            return sum/weight;
        }
        private static void CheckSmile(Model model,bool girl)
        {
            foreach(int height in Options.Heights)
            {
                float scale=height/200f;
                using(var r=new Raster((int)Math.Ceiling(236*scale),(int)Math.Ceiling(288*scale),scale,273*scale,2))
                {
                    model.Render(r,new Pose());
                    float center=Crease(r,0),x=girl?6.43f:7.3f;
                    Check(center>Crease(r,-x)+.66f*scale&&center>Crease(r,x)+.66f*scale,
                        "mouth corners turned up at "+height+" for "+(girl?"Lumei":"Lulu"));
                }
            }
        }

        private static float HeadWidthAt(Mesh mesh,float y)
        {
            // A longitudinal line at 90 degrees gives the side silhouette.
            int stride=mesh.Across+1;
            for(int j=1;j<=mesh.Rows;j++)
            {
                int index=j*stride+mesh.Across/4;
                V a=mesh.Vertices[index-stride].P,b=mesh.Vertices[index].P;
                if(y>=a.Y && y<=b.Y)return 2*Mathx.Lerp(a.X,b.X,(y-a.Y)/(b.Y-a.Y));
            }
            throw new Exception("Missing head section "+y);
        }

        // Mark the visible cornea separately in this off-screen pass. The
        // z-buffer still contains the real skull and any occluding snout.
        private static float EyeFootprint(Raster r,out int area,out int width,out int height)
        {
            int left=r.Width,top=r.Height,right=0,bottom=0;
            double x1=0,y1=0,xx=0,yy=0,xy=0;
            area=0;
            for(int y=0;y<r.Height;y++)
            for(int x=0;x<r.Width;x++)
            {
                if(r.At(x,y)!=Hit.Hand)continue;
                area++;
                left=Math.Min(left,x);right=Math.Max(right,x);
                top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                x1+=x;y1+=y;xx+=x*x;yy+=y*y;xy+=x*y;
            }
            Check(area>0,"visible eyelid");
            width=right-left+1;height=bottom-top+1;
            // The principal axes of the coverage mask detect slanted
            // ellipses too, where the bounding box alone can look square.
            xx-=x1*x1/area;
            yy-=y1*y1/area;
            xy-=x1*y1/area;
            double trace=xx+yy,disc=Math.Sqrt((xx-yy)*(xx-yy)+4*xy*xy);
            return (float)Math.Sqrt((trace-disc)/(trace+disc));
        }

        private static void CheckColour(Sculpt s)
        {
            using(var r=new Raster(260,210,1.85f,105,2))
            {
                Color[] reference=new Color[2];
                foreach(int yaw in new []{0,-8,8,-29,29})
                {
                    Frame frame=Frame.I.RY(yaw);
                    r.Clear();
                    r.Draw(s.Head,frame,0xffffff);
                    r.Resolve();
                    foreach(int y in new[]{-10,22})
                    {
                        PointF p=r.Project(frame.Point(new V(0,y,Sculpt.Face(0,y))));
                        Color pixel=r.Image.GetPixel((int)p.X,(int)p.Y);
                        int i=y<0?0:1;
                        if(yaw==0)reference[i]=pixel;
                        // Preserve the new collection's muzzle and forehead
                        // colours on the older outfits of each character too.
                        int rgb=s.Girl?(y<0?0xfabc52:0xfce37f):(y<0?0xf29e47:0xfbd479);
                        Check(pixel.A==255&&Math.Abs(pixel.R-(rgb>>16))<=3&&
                              Math.Abs(pixel.G-((rgb>>8)&255))<=3&&Math.Abs(pixel.B-(rgb&255))<=3,
                            "warm material at "+yaw+" / "+y+" "+pixel);
                        Check(Math.Abs(pixel.R-reference[i].R)<=2 && Math.Abs(pixel.G-reference[i].G)<=2 &&
                              Math.Abs(pixel.B-reference[i].B)<=2,"stable colour across angles");
                    }
                    if(Math.Abs(yaw)<=8)
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=46*side;
                        PointF p=r.Project(frame.Point(new V(x,4,Sculpt.Face(x,4))));
                        Color c=r.Image.GetPixel((int)p.X,(int)p.Y);
                        Check(c.A==255&&c.R>=244&&Math.Abs(c.G-(s.Girl?209:196))<=5&&
                              Math.Abs(c.B-(s.Girl?109:103))<=5,
                            "golden cheek at "+yaw+" / "+x+" "+c);
                    }
                    r.Clear();
                    r.Draw(Sculpt.Ball,frame.Size(35),0xffce60);
                    r.Resolve();
                    foreach(int offset in new[]{-47,0,47})
                    {
                        Color c=r.Image.GetPixel(130+offset,105);
                        Check(c.R==255&&c.G==206&&c.B==96,"material colour unaffected by lighting");
                    }
                }
            }
        }

        // Recover the iris boundary from the actual resolved image. Fill
        // across the printed white dot so it cannot bias the axis estimate.
        private static float IrisShape(Raster r,out PointF offset,out int count)
        {
            int aperture=0,ax=0,ay=0;
            double sx=0,sy=0,sxx=0,syy=0,sxy=0;
            count=0;
            for(int y=0;y<r.Height;y++)
            {
                int a=r.Width,b=-1;
                for(int x=0;x<r.Width;x++)
                {
                    if(r.At(x,y)!=Hit.Hand)continue;
                    aperture++;ax+=x;ay+=y;
                    if(r.Image.GetPixel(x,y).R>=171)continue;
                    a=Math.Min(a,x);b=Math.Max(b,x);
                }
                for(int x=a;x<=b;x++)
                {
                    count++;
                    sx+=x;sy+=y;sxx+=x*x;syy+=y*y;sxy+=x*y;
                }
            }
            Check(count>0,"iris visible");
            offset=new PointF((float)(sx/count)-ax/(float)aperture,ay/(float)aperture-(float)(sy/count));
            sxx-=sx*sx/count;syy-=sy*sy/count;sxy-=sx*sy/count;
            double sum=sxx+syy,diff=Math.Sqrt((sxx-syy)*(sxx-syy)+4*sxy*sxy);
            return (float)Math.Sqrt((sum-diff)/(sum+diff));
        }
        private static void CheckGaze(Sculpt sculpt,Eyes eyes,bool girl)
        {
            float minIris=1,minLid=1,minInset=1;
            var pair=new PointF[48];
            using(var r=new Raster(168,168,4.25f,84,2))
            for(int side=-1;side<=1;side+=2)
            {
                int atRest=0;
                PointF neutral=PointF.Empty;
                for(int k=-1;k<48;k++)
                {
                    float a=k*Mathx.Tau/32,dx=k<0?0:Mathx.Cos(a),dy=k<0?0:Mathx.Sin(a);
                    Pose p;
                    if(k>=32)
                    {
                        // Follow sixteen targets across a wide desktop.
                        var b=new Behavior(9);
                        float angle=(k+.5f)*Mathx.Tau/16;
                        float ax=2800*Mathx.Cos(angle),ay=1200*Mathx.Sin(angle);
                        for(int i=0;i<30;i++)b.Tick(.04*i,0,0,ax,ay,0);
                        p=b.Tick(1.2,0,0,ax,ay,0);
                        dx=p.LookX;dy=p.LookY;
                    }
                    else p=Motion.Sample(Act.Watch,0,0,dx,dy,dx,dy,0,0);
                    Frame head=Model.HeadFrame(Frame.I.RX(3).RY(p.Turn),girl,p);
                    head.O=new V();
                    float x=side*Eyes.Spacing,y=Eyes.Level(girl);
                    V center=head.Point(new V(x,y,Sculpt.Face(x,y)));
                    head.O=new V(-center.X,-center.Y,0);
                    r.Clear();
                    r.Target=Hit.Cheek;
                    r.Draw(sculpt.Head,head,0xffffff);
                    r.Target=Hit.Hand;
                    eyes.Draw(r,head,side,p,0);
                    r.Resolve();
                    int area,width,height,n;
                    float lid=EyeFootprint(r,out area,out width,out height);
                    PointF movement;
                    float disk=IrisShape(r,out movement,out n);
                    string where=(girl?"Lumei":"Lulu")+" eye "+side+" direction "+k;
                    minIris=Math.Min(minIris,disk);minLid=Math.Min(minLid,lid);
                    Check(lid>.973f,"aperture shape "+where+" "+lid);
                    Check(disk>.968f,"iris shape "+where+" "+disk);
                    float radius=(float)Math.Sqrt(area/Math.PI);
                    float inset=1-((float)Math.Sqrt(n/Math.PI)+
                        (float)Math.Sqrt(movement.X*movement.X+movement.Y*movement.Y))/radius;
                    minInset=Math.Min(minInset,inset);
                    Check(inset>.075f,"visible margin around iris "+where+" "+inset);
                    if(k<0){atRest=n;neutral=movement;}
                    else
                    {
                        Check(Math.Abs(n-atRest)<atRest*.032f,"iris area "+where);
                        float travel=(movement.X-neutral.X)*dx+(movement.Y-neutral.Y)*dy;
                        pair[k].X+=(movement.X-neutral.X)/radius;
                        pair[k].Y+=(movement.Y-neutral.Y)/radius;
                        Check(travel>0,"each iris follows the target "+where+" "+travel);
                        if(k==0||k==16)
                            Check(travel>.055f*radius && travel<.225f*radius,"synchronised sideways glance "+where);
                        if(side==1)Check(pair[k].X*dx+pair[k].Y*dy>.16f,"binocular gaze direction "+where+" "+pair[k]);
                    }
                }
            }
            Console.WriteLine("48 targets - minimum axes: iris {0:F3}, aperture {1:F3}, minimum iris inset {2:P1} of radius",minIris,minLid,minInset);
        }

        // Compare silhouettes at the same skull centre, removing the few
        // pixels of deliberate vertical travel from breathing. Mark each
        // socket and measure its distance to the nearest transparent pixel.
        private static void CheckSilhouette(Sculpt s,Eyes eyes)
        {
            const int w=320,h=280;
            var reference=new bool[w*h];
            int width0=0,height0=0,area0=0;
            float maxWidth=0,maxHeight=0,maxChange=0,minBorder=10;
            var cursor=new Behavior(31);
            using(var r=new Raster(w,h,2.5f,h/2,2))
            for(int step=-1;step<64;step++)
            {
                float a=step*Mathx.Tau/32;
                float dx=Mathx.Cos(a),dy=Mathx.Sin(a);
                float t=.04f*(step-32);
                Pose p=step<0?new Pose():step<32?
                    Motion.Sample(Act.Watch,a,0,dx,dy,dx,dy,0,0):
                    cursor.Tick(t,0,0,step<45?-4000:4000,step<55?0:-3000,0);
                Frame head=Model.HeadFrame(Frame.I.RX(3).RY(p.Turn),s.Girl,p);
                head.O=new V();
                float kx=s.Girl?.875f:.89f,ky=s.Girl?.872f:.89f,kz=.89f;
                Check(Math.Abs(V.Dot(head.X,head.X)-kx*kx)<.00001f &&
                      Math.Abs(V.Dot(head.Z,head.Z)-kz*kz)<.00001f &&
                      Math.Abs(V.Dot(head.Y,head.Y)-ky*ky)<.00001f,"rigid head axes");
                r.Clear();
                r.Target=Hit.Cheek;
                r.Draw(s.Head,head,0xffffff);
                r.Target=Hit.Hand;
                eyes.Draw(r,head,-1,p,0);
                eyes.Draw(r,head,1,p,0);
                int area=0,diff=0,left=w,right=0,top=h,bottom=0;
                int[] sx=new int[2],sy=new int[2],n=new int[2];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    Hit hit=r.At(x,y);
                    bool inside=hit!=Hit.None;
                    if(step<0)reference[y*w+x]=inside;
                    if(reference[y*w+x]!=inside)diff++;
                    if(!inside)continue;
                    area++;
                    left=Math.Min(left,x);right=Math.Max(right,x);
                    top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                    if(hit!=Hit.Hand)continue;
                    int i=x<w/2?0:1;
                    sx[i]+=x;sy[i]+=y;n[i]++;
                }
                if(step<0){width0=right-left+1;height0=bottom-top+1;area0=area;}
                maxWidth=Math.Max(maxWidth,Math.Abs((right-left+1)/(float)width0-1));
                maxHeight=Math.Max(maxHeight,Math.Abs((bottom-top+1)/(float)height0-1));
                maxChange=Math.Max(maxChange,diff/(float)area0);
                for(int i=0;i<2;i++)
                {
                    Check(n[i]>0,"both sockets visible in skull");
                    float cx=sx[i]/(float)n[i],cy=sy[i]/(float)n[i];
                    float nearest=w*w;
                    for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++)
                    {
                        float d2=(cx-x)*(cx-x)+(cy-y)*(cy-y);
                        if(d2<nearest && r.At(x,y)==Hit.None)nearest=d2;
                    }
                    float border=(float)Math.Sqrt(nearest*Math.PI/n[i])-1;
                    minBorder=Math.Min(minBorder,border);
                }
            }
            Console.WriteLine("Tracking - max width {0:P2}, height {1:P2}, changed silhouette {2:P2}, temple clearance {3:F2} radii",
                maxWidth,maxHeight,maxChange,minBorder);
            Check(maxWidth<.015f && maxHeight<.02f,"stable head proportions");
            Check(maxChange<.03f,"stable head outline during tracking");
            Check(minBorder>1,"at least one eye radius of cheek outside the eyelid");
        }

        private static void Snapshot(Raster r,int[] dst)
        {
            r.Resolve();
#if LULU_LINUX
            Marshal.Copy(r.Image.Pixels,dst,0,dst.Length);
#else
            var bounds=new Rectangle(0,0,r.Width,r.Height);
            var data=r.Image.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(data.Scan0,dst,0,dst.Length); }
            finally { r.Image.UnlockBits(data); }
#endif
        }

        private static void CheckChange(Sculpt s)
        {
            float profile=Sculpt.Face(0,Sculpt.SmileY(s.Girl))-Sculpt.Face(0,Eyes.Level(s.Girl));
            Check(profile>1 && profile<9,"short rounded profile, advance "+profile);
            float peak=0;
            for(int y=-36;y<=26;y++)
            {
                float z=Sculpt.Face(0,y);
                peak=Math.Max(peak,z);
                Check(Sculpt.Face(0,y-1)+Sculpt.Face(0,y+1)-2*z<.01f,"convex muzzle at "+y);
            }
            Check(peak<61 && peak>56,"round cheek depth");
            Pose swap=Motion.Sample(Act.Change,0,Motion.ChangeAt,0,0,0,0,0,0);
            Check(Math.Abs(swap.Turn-180)<.01f,"switch only with the back facing forward");

            // Compare the actual skin before and after the smile is applied.
            // A mouth must never create any new coverage outside the skull.
            using(var r=new Raster(208,184,1.6f,92,2))
            {
                int[] skin=new int[r.Width*r.Height],ink=new int[skin.Length];
                r.Target=Hit.Cheek;
                for(int i=0;i<=72;i++)
                {
                    float t=i*Motion.Duration(Act.Change)/72;
                    Pose p=Motion.Sample(Act.Change,t,t,0,0,0,0,0,0);
                    Check(p.Smile>0 && p.Smile<.41f && p.Surprise==0,"closed smile during switch at "+t);
                    Frame head=Model.HeadFrame(Frame.I.RX(3).RY(p.Turn),s.Girl,p);
                    head.O=new V();
                    r.Clear();
                    r.Draw(s.Head,head,0xffffff);
                    Snapshot(r,skin);
                    r.Mouth(head,s.Girl,p);
                    Snapshot(r,ink);
                    int count=0,added=0;
                    for(int j=0;j<skin.Length;j++)
                    {
                        if((skin[j]>>24)!=(ink[j]>>24))added++;
                        if(skin[j]!=ink[j])count++;
                    }
                    Check(added==0,"mouth changed the outline at "+t);
                    float facing=head.Z.Unit().Z;
                    if(facing>.65f)Check(count>30,"smile visible during turn");
                    if(facing<.10f)Check(count==0,"no mouth at profile or on back");
                }
            }
            Console.WriteLine("Switch - mouth advance {0:F2}, 73 poses, no added silhouette pixels",profile);
        }

        private static void CheckRoundness(bool girl)
        {
            var sculpt=new Sculpt(girl);
            var eyes=new Eyes(girl);
            CheckColour(sculpt);
            CheckColour(new Sculpt(girl,true));
            CheckChange(sculpt);
            CheckGaze(sculpt,eyes,girl);
            CheckSilhouette(sculpt,eyes);
            Mesh skull=sculpt.Head;
            float width=HeadWidthAt(skull,-7.6f);
            float height=skull.Vertices[skull.Vertices.Length-1].P.Y-skull.Vertices[0].P.Y;
            Check(height/width>.86f && height/width<.91f,"rounded head proportions");
            Check(HeadWidthAt(skull,19)>.86f*width,"full temples");
            Check(HeadWidthAt(skull,-35)<.82f*width,"chin curves in from cheek");
            float front=1,turned=1;
            using(var r=new Raster(296,184,3.5f,96,2))
            {
                for(int side=-1;side<=1;side+=2)
                for(int view=-1;view<=1;view++)
                {
                    Frame head=Frame.I.RY(29*view);
                    if(girl)head=head.Size(.875f,.872f,.89f);
                    float x=side*Eyes.Spacing,y=Eyes.Level(girl);
                    V center=head.Point(new V(x,y,Sculpt.Face(x,y)));
                    head.O=new V(-center.X,-center.Y,0);
                    int previous=int.MaxValue;
                    for(int j=0;j<=(view==0?12:0);j++)
                    {
                        r.Clear();
                        r.Target=Hit.Cheek;
                        r.Draw(skull,head,0xffffff);
                        r.Target=Hit.Hand;
                        eyes.Draw(r,head,side,new Pose(),j/12f);
                        int area,w,h;
                        float ratio=EyeFootprint(r,out area,out w,out h);
                        Check(area<previous,"eyelid closes smoothly at "+j);
                        previous=area;
                        if(j!=0)continue;
                        if(view==0)
                        {
                            front=Math.Min(front,ratio);
                            Check(ratio>.97f,"round eye axes "+ratio);
                            Check(Math.Abs(w-h)<=2,"round eye boundary "+w+"x"+h);
                            float disk=area/(Mathx.Pi*.25f*w*h);
                            Check(Math.Abs(1-disk)<.045f,"unclipped lower rim "+disk);
                        }
                        else
                        {
                            turned=Math.Min(turned,ratio);
                            Check(ratio>.975f,"round side view "+ratio);
                        }
                    }
                }
            }
            Console.WriteLine("{0} - head H/W {1:F3}, visible eye axis ratios front {2:F3}, side {3:F3}",
                girl?"Lumei":"Lulu",height/width,front,turned);
        }

        private static void CheckBonnet(Model model)
        {
            using(var r=new Raster(420,600,2.5f,550,2))
            foreach(float yaw in new float[]{0,-15,15,-29,29,-50,50})
            foreach(float nod in new float[]{-10,0,10})
            {
                model.Render(r,new Pose{Yaw=yaw,Nod=nod});
                // Between the ears and chin, every horizontal slice should
                // be opaque from one edge of the hood to the other.
                bool sealedHood=true;
                for(int y=178;y<330;y++)
                {
                    int left=0,right=r.Width-1;
                    while(left<right && r.At(left,y)==Hit.None)left++;
                    while(right>left && r.At(right,y)==Hit.None)right--;
                    for(int x=left;x<=right;x++)
                        if(r.At(x,y)==Hit.None)sealedHood=false;
                }
                Check(sealedHood,"gap at hood seam at yaw "+yaw+" nod "+nod);
            }
        }

        private static int CountVisibleIris(Raster r,PointF center)
        {
            // Include everything in the finished render, including the
            // ears and cap, at the user's small 150% desktop scale.
            int count=0;
            for(int y=(int)(center.Y-21);y<=(int)(center.Y+21);y++)
            for(int x=0;x<r.Width;x++)
            {
                if(r.At(x,y)!=Hit.Cheek)continue;
                Color pixel=r.Image.GetPixel(x,y);
                if(pixel.A==255 && pixel.R<145)count++;
            }
            return count;
        }

        private static void CheckMesh(bool girl)
        {
            var model=new Model(girl);
            CheckSmile(model,girl);
            if(girl)CheckBonnet(model);
            var watch=Stopwatch.StartNew();
            int frames=0;
            using(Raster r=new Raster(236,288,1,273,2))
            {
                Turntable(r,model,girl);
                model.Render(r,new Pose());
                Check(r.At(118,143)==Hit.Cheek,"face");
                Check(r.At(118,210)==Hit.Belly,"body");
                Check(r.At(142,267)==Hit.Foot,"leg");
                Check(r.At(167,227)==Hit.Hand,"hand");
                Color hand=r.Image.GetPixel(118+(girl?47:55),231);
                Color foot=r.Image.GetPixel(118+(girl?26:33),258);
                Check(hand.R>=247 && hand.G>=183 && hand.B>=70,"warm paw "+hand);
                Check(foot.R>=248 && foot.G>=173 && foot.B>=45,"warm foot "+foot);
                if(!girl)
                {
                    Color chest=r.Image.GetPixel(118,210);
                    Check(chest.R>=245 && chest.G>=182 && chest.B>=72,"warm chest "+chest);
                }
                else
                {
                    // Sample the actual output after both fabric colour and mesh tint.
                    foreach(Point sample in new[]{new Point(134,219),new Point(158,207),new Point(156,214),
                        new Point(118,264),new Point(130,255),new Point(154,247)})
                    {
                        Color fabric=r.Image.GetPixel(sample.X,sample.Y);
                        Check(fabric.A==255&&fabric.R>=240&&fabric.G>=181&&fabric.B>=180&&fabric.R>fabric.G+20,
                            "light pink bodice, sleeves and bloomers "+sample+" "+fabric);
                    }
                    Color collar=r.Image.GetPixel(140,205);
                    Check(collar.G>=225&&collar.B>=212,"ivory collar");
                    int low=255,high=0;
                    for(int x=106;x<=130;x++)
                    {
                        int value=r.Image.GetPixel(x,240).G;
                        low=Math.Min(low,value);high=Math.Max(high,value);
                    }
                    Check(high-low>=10&&high-low<30,"soft pleats survive the brighter fabric");
                }
                Check(r.At(118,girl?106:109)==Hit.Orange,"fruit centre on the seated head");
                Check(Math.Abs((r.Floor-model.Fruit.Y)-(girl?167:164))<1.5,"hat height: "+(r.Floor-model.Fruit.Y));
                Check(r.At(118,girl?89:93)==(girl?Hit.None:Hit.Orange),"clear gap between small leaves");
                Check(r.At(118,253)==Hit.Belly,"seated waist");
                Check(r.At(118-(girl?26:33),r.Height-30)==Hit.Foot,"left sole");
                Check(r.At(118+(girl?26:33),r.Height-30)==Hit.Foot,"right sole");
                Check(r.At(10,5)==Hit.None&&r.At(118,275)==Hit.None,"transparent edges");
                foreach(Act a in Enum.GetValues(typeof(Act)))
                {
                    float duration=Math.Min(4.8f,Motion.Duration(a));
                    for(float t=0;t<duration;t+=.073f)
                    {
                        Pose p=Motion.Sample(a,t,t,.69f,.7f,.72f,.7f,0,.96f);
                        model.Render(r,p);frames++;
                        bool clipped=false;
                        for(int x=0;x<r.Width;x++)clipped|=r.At(x,0)!=Hit.None||r.At(x,r.Height-1)!=Hit.None;
                        for(int y=0;y<r.Height;y++)clipped|=r.At(0,y)!=Hit.None||r.At(r.Width-1,y)!=Hit.None;
                        Check(!clipped,"motion clipping "+a+" "+t);
                        Check(r.At(118,183)!=Hit.None,"missing center "+a+" "+t);
                        if(a==Act.Pat)
                        {
                            Check(DetachedPixels(r)<4,"connected paws at "+t);
                            Check(p.Smile<.41f&&p.Surprise==0,"soft pat smile");
                        }
                        if(a==Act.Toss)
                            Check(r.At((int)model.Fruit.X,(int)model.Fruit.Y)==Hit.Orange,"moving orange target");
                    }
                }
                model.Render(r,new Pose());
                int neutral=CountVisibleIris(r,model.FaceCenter);
                Check(neutral>130,"both eyes visible at rest");
                for(int i=0;i<16;i++)
                {
                    float v=i*Mathx.Tau/16,xx=Mathx.Sin(v),yy=Mathx.Cos(v);
                    model.Render(r,Motion.Sample(Act.Watch,0,0,xx,yy,xx,yy,0,0));
                    int ink=CountVisibleIris(r,model.FaceCenter);
                    Check(Math.Abs(ink-neutral)<.095f*neutral,"both irises visible in full costume "+i+" "+ink+" / "+neutral);
                    Check(Math.Abs(model.FaceCenter.X-r.Width*.5f)<.75f||Math.Sign(model.FaceCenter.X-r.Width*.5f)==Math.Sign(xx),"angle "+i);
                    Check(r.At((int)model.Fruit.X,(int)model.Fruit.Y)==Hit.Orange,"hat in view "+i);
                    Check(r.At((int)model.FaceCenter.X,(int)model.FaceCenter.Y)==Hit.Cheek,"face in view "+i);
                }
            }
            Console.WriteLine("{0} - {1} action frames checked, {2:F2} ms/frame (including assertions)",girl?"Lumei":"Lulu",frames,watch.Elapsed.TotalMilliseconds/frames);
        }

#if !LULU_LINUX
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd,out Rect r);
        [StructLayout(LayoutKind.Sequential)] private struct Rect {public int X,Y,Right,Bottom;}
        private static void Pump(int ms)
        {
            var watch=Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(5);}
        }
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window,int msg,IntPtr w,IntPtr l);
        private static PetPanel OpenPanel()
        {
            foreach(Form open in Application.OpenForms)
                if(open is PetPanel && open.Visible)return (PetPanel)open;
            throw new Exception("No visible test panel");
        }
        private static Point PanelPoint(PetPanel panel,int x,int y)
        {
            return new Point((int)Math.Round(x*panel.Width/(float)PanelArt.W),
                (int)Math.Round(y*panel.Height/(float)PanelArt.H));
        }
        private static void PanelMouse(PetPanel panel,int message,Point point,bool left)
        {
            // Only address the test panel's own HWND. No global mouse events.
            var pos=new IntPtr((point.Y<<16)|(point.X&0xffff));
            SendMessage(panel.Handle,message,left?new IntPtr(1):IntPtr.Zero,pos);
        }
        private static void ClickPanel(int x,int y)
        {
            PetPanel panel=OpenPanel();
            Point point=PanelPoint(panel,x,y);
            PanelMouse(panel,0x200,point,false);
            PanelMouse(panel,0x201,point,true);
            PanelMouse(panel,0x202,point,false);
            Pump(60);
        }
        private static void DragPanel(DesktopPet app,Options options)
        {
            PetPanel panel=OpenPanel();
            Point pet=app.Position,old=panel.Location,grip=PanelPoint(panel,161,26);
            Rectangle area=Screen.FromControl(panel).WorkingArea;
            Size step=new Size(old.X>area.Left+140?-60:60,old.Y>area.Top+100?-42:42);
            PanelMouse(panel,0x200,grip,false);
            Check(panel.Cursor==Cursors.SizeAll,"title drag cursor");
            PanelMouse(panel,0x201,grip,true);
            Check(Win.GetCapture()==panel.Handle,"capture during panel drag");
            PanelMouse(panel,0x200,grip+new Size(1,0),true);
            Check(panel.Location==old,"no jump on press");
            PanelMouse(panel,0x200,grip+step,true);
            Check(panel.Location==old+step,"first panel move");
            PanelMouse(panel,0x200,grip+step,true);
            Check(panel.Location==old+step+step,"continuous panel move");
            PanelMouse(panel,0x202,grip,false);
            Check(!panel.Capture && area.Contains(panel.Bounds),"panel released within work area");
            Rect bounds;
            Check(GetWindowRect(panel.Handle,out bounds) && bounds.X==panel.Left && bounds.Y==panel.Top &&
                  WindowFromPoint(panel.PointToScreen(grip))==panel.Handle,"native window tracks the panel");
            Check(app.Position==pet && app.PanelVisible && options.Girl,"only panel moved");
            Console.WriteLine("Panel moved from {0} to {1}, pet at {2}",old,panel.Location,pet);

            Point button=PanelPoint(panel,70,84);
            old=panel.Location;
            PanelMouse(panel,0x201,button,true);
            PanelMouse(panel,0x200,grip,true);
            PanelMouse(panel,0x202,grip,false);
            Check(panel.Location==old && options.Girl,"leaving a pressed control does not drag or change roles");
            Point blank=PanelPoint(panel,160,195);
            PanelMouse(panel,0x201,blank,true);
            PanelMouse(panel,0x200,panel.PointToClient(new Point(area.Left+2,area.Top+2)),true);
            PanelMouse(panel,0x202,blank,false);
            Check(panel.Left==area.Left+6 && panel.Top==area.Top+6 && area.Contains(panel.Bounds),"blank area drag and edge clamp");
            PanelMouse(panel,0x201,grip,true);
            PanelMouse(panel,0x200,grip+new Size(30,30),true);
            Win.ReleaseCapture();
            old=panel.Location;
            PanelMouse(panel,0x200,button,false);
            PanelMouse(panel,0x202,button,false);
            Check(panel.Location==old && options.Girl && app.PanelVisible,"capture loss cancels drag");
            PanelMouse(panel,0x201,grip,true);
            PanelMouse(panel,0x200,grip+new Size(30,20),true);
            PanelMouse(panel,0x202,button,false);
            Check(options.Girl && app.PanelVisible && app.Position==pet,"release over a role after dragging is not a click");
        }
        private static void Desktop()
        {
            var o=new Options();
            IntPtr before=Win.GetForegroundWindow();
            Point? simulated=null;
            using(var app=new DesktopPet(null,o,true,delegate{return simulated??Win.CursorPoint();}))
            {
                Pump(215);
                Check(Win.IsWindowVisible(app.Handle)&&Win.IsWindowVisible(app.EffectsHandle),"actual layered windows");
                Check(Win.GetForegroundWindow()==before,"no activation");
                Check((Win.GetWindowLong(app.Handle,-20)&8)!=0,"on top");
                Check((Win.GetWindowLong(app.EffectsHandle,-20)&32)!=0,"decor always passive");
                Rect win;
                GetWindowRect(app.Handle,out win);
                var img=app.Image;
                Check(win.Right-win.X==img.Width&&win.Bottom-win.Y==img.Height,"DIB dimensions");
                Point face=new Point(app.Position.X,app.Position.Y-(int)(130*img.Scale));
                Check(WindowFromPoint(face)==app.Handle,"actual shell hit");
                Check(WindowFromPoint(new Point(win.X+2,win.Y+2))!=app.Handle,"alpha click through");
                Console.WriteLine("DPI {0}, model size {1} x {2}",Win.Density(face),img.Width,img.Height);
                app.HandleMouse(0x201,face);app.HandleMouse(0x202,face);Check(app.State==Act.Pat,"click dispatch");
                Pump(530);
                Check(app.State==Act.Pat,"pat runs on actual window");
                app.HandleMouse(0x201,face);
                var newPos=new Point(face.X-42,face.Y-33);
                Point beforeDrag=app.Position;
                app.HandleMouse(0x200,newPos);app.HandleMouse(0x202,newPos);Pump(180);
                Check(app.Position.X==beforeDrag.X-42&&app.Position.Y==beforeDrag.Y-33&&app.State==Act.Hop,"drag release");
                app.Choose(Choice.Pass);Pump(100);
                Check(WindowFromPoint(newPos)!=app.Handle,"pass through");
                app.Choose(Choice.Pass);
                app.Choose(Choice.Girl);Pump(180);Check(o.Girl&&app.State==Act.Change,"switch");
                app.Choose(Choice.Home);o.Height=230;app.Choose(Choice.Size);Pump(100);Check(app.Image.Width>img.Width,"resize");
                app.Choose(Choice.Top);Check((Win.GetWindowLong(app.Handle,-20)&8)==0,"unset topmost");
                app.Choose(Choice.Hide);Check(!Win.IsWindowVisible(app.Handle),"hide");
                app.Choose(Choice.Hide);Pump(80);Check(Win.IsWindowVisible(app.Handle),"restore");
                app.Choose(Choice.Dance);Pump(120);Check(app.State==Act.Dance,"perform");
                app.ShowPanel(face);Pump(300);Check(app.PanelVisible,"panel");
                LivePanel(app,o,face);
                DragPanel(app,o);
                ClickPanel(256,218);
                ClickPanel(245,364);Check(!o.Talk&&app.PanelVisible,"toggle captions");
                ClickPanel(272,328);Check(o.Threshold==0,"disable idle");
                ClickPanel(100,261);Check(o.Height==Options.MinHeight&&app.PanelVisible,"select small");
                ClickPanel(70,84);Check(!o.Girl&&!app.PanelVisible&&app.State==Act.Change,"panel -> Lulu");
                Point currentFace=app.Position-new Size(0,(int)(130*app.Image.Scale));
                app.HandleMouse(0x204,currentFace);app.HandleMouse(0x205,currentFace);Pump(100);ClickPanel(271,157);
                Check(app.State==Act.Spin&&!app.PanelVisible,"panel -> spin");
                app.ShowPanel(face);Pump(100);
                ClickPanel(190,PanelArt.FooterY+17);Check(!Win.IsWindowVisible(app.Handle)&&!app.PanelVisible,"hide button");
                app.ShowPanel(face);Pump(80);ClickPanel(190,PanelArt.FooterY+17);
                Check(Win.IsWindowVisible(app.Handle)&&!app.PanelVisible,"show button");
                app.ShowPanel(face);Pump(80);ClickPanel(290,25);Check(!app.PanelVisible,"dismiss panel");
                PlannerInteraction(app,o,face);
                LiveExpressions(app,face,delegate(Point point){simulated=point;});
                LiveVisits(app,o,face);
                LiveCompanions(app,o);
                LivePlay(app,o,delegate(Point point){simulated=point;});
            }
        }
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if(args.Length==1&&(args[0]=="desktop"||args[0]=="rotation-desktop"))
                {
                    if(args[0]=="desktop")Desktop();
                    Point pointer=Point.Empty;
                    var options=new Options{Walk=false,Talk=false,BoySkin=Outfit.School};
                    using(var app=new DesktopPet(null,options,true,delegate{return pointer;}))
                    {
                        Pump(210);
                        LiveRotation(app,options,delegate(Point p){pointer=p;});
                    }
                }
                else if(args.Length==1&&args[0]=="studio-desktop")LiveStudio();
                else if(args.Length==1&&args[0]=="wardrobe-desktop")
                {
                    var options=new Options{Walk=false,Talk=false};
                    using(var app=new DesktopPet(null,options,true,delegate{return Point.Empty;}))
                    {
                        Pump(215);
                        app.ShowPanel(app.Position);Pump(180);
                        Check(app.PanelVisible,"open the wardrobe test panel");
                        LiveWardrobe(app,options);
                    }
                }
                else if(args.Length==1&&args[0]=="play-desktop")
                {
                    Point pointer=Point.Empty;
                    var o=new Options{Girl=true,GirlSkin=Outfit.Picnic,Height=132,Talk=false,Walk=false,IdleIndex=3};
                    using(var app=new DesktopPet(null,o,true,delegate{return pointer;}))
                        LivePlay(app,o,delegate(Point p){pointer=p;});
                }
                else if(args.Length==1&&args[0]=="face"){CheckRoundness(false);CheckRoundness(true);}
                else if(args.Length==1&&args[0]=="reminders")CheckReminders();
                else if(args.Length==1&&args[0]=="expressions")CheckExpressions();
                else if(args.Length==1&&args[0]=="planner")CheckPlannerPainting();
                else if(args.Length==1&&args[0]=="visits")CheckVisits();
                else if(args.Length==1&&args[0]=="companions")CheckCompanions();
                else if(args.Length==1&&args[0]=="studio")CheckStudio();
                else if(args.Length==1&&args[0]=="play")CheckPlay();
                else {CheckSettings();CheckVisits();CheckCompanions();CheckStudio();CheckPlay();CheckBehavior();CheckReminders();CheckExpressions();CheckPlannerPainting();CheckRoundness(false);CheckRoundness(true);CheckMesh(false);CheckMesh(true);}
                Console.WriteLine("PASS: "+count+" checks");
                return 0;
            }
            catch(Exception e) {Console.WriteLine(e);return 1;}
        }
#endif
    }
}
