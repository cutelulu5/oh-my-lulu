using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Lulu
{
    internal static class Animation
    {
        private const int Width=528,Height=374,Frames=408;
        private const int X=264,Floor=337;
        private const float Scale=1.055f;

        private static PointF CursorAt(float time,PointF fruit)
        {
            float u=Mathx.Smooth(0,1.93f,time);
            float x=64+404*u;
            float y=210-132*Mathx.Sin(Mathx.Pi*u)+46*u;
            float approach=Mathx.Smooth(1.94f,2.47f,time);
            x=Mathx.Lerp(x,fruit.X,approach); y=Mathx.Lerp(y,fruit.Y,approach);
            float release=Mathx.Smooth(2.53f,2.92f,time)*Mathx.Smooth(3.48f,3.02f,time);
            x+=release*92;y+=release*16;
            if(time>=3.48f)
            {
                float leave=Mathx.Smooth(3.48f,4.03f,time);
                x=Mathx.Lerp(234,425,leave);y=Mathx.Lerp(81,132,leave);
            }
            return new PointF(x,y);
        }
        private static void Cursor(Graphics g,float t,PointF pos)
        {
            float k=Mathx.Smooth(0,.25f,t)*Mathx.Smooth(4.14f,3.66f,t);
            float click=t<3.48f?t-2.48f:t-3.48f;
            Pointer(g,pos,k,click,false);
        }
        private static void Pointer(Graphics g,PointF pos,float k,float click,bool held)
        {
            if(k<.01f)return;
            float f=Mathx.Sat(click/.36f);
            GraphicsState state=g.Save();
            g.TranslateTransform(pos.X,pos.Y);
            if(held)
            {
                Paint.Oval(g,Paint.C(0xff8935,59),0,0,15,15);
                using(var ring=new Pen(Color.White,2))g.DrawEllipse(ring,-14,-14,28,28);
            }
            if(f>0 && f<1)
            {
                float r=6+f*21;
                using(var halo=new Pen(Paint.C(0xff7f32,(int)(240*(1-f))),3))
                    g.DrawEllipse(halo,-r,-r,2*r,2*r);
            }
            k*=1-.2f*Mathx.Sin(Mathx.Pi*f);g.ScaleTransform(k,k);
            PointF[] shape={new PointF(0,0),new PointF(2,23),new PointF(8,17),
                new PointF(13,26),new PointF(17,24),new PointF(12,15),new PointF(21,14)};
            using(var outline=Paint.Stroke(Color.White,3))g.DrawPolygon(outline,shape);
            using(var color=new SolidBrush(Paint.C(0x352c29)))g.FillPolygon(color,shape);
            g.Restore(state);
        }
        private static unsafe void Pixels(Bitmap image,Stream output,byte[] rgb)
        {
            int w=image.Width,h=image.Height;
            var d=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                int n=0;
                for(int y=0;y<h;y++)
                {
                    byte* pixel=(byte*)d.Scan0+d.Stride*y;
                    for(int x=0;x<w;x++,pixel+=4)
                    {
                        rgb[n++]=pixel[2];rgb[n++]=pixel[1];rgb[n++]=pixel[0];
                    }
                }
            }
            finally {image.UnlockBits(d);}
            output.Write(rgb,0,rgb.Length);
        }
        // Side-by-side detail reel. Both pets use the same face and arm
        // rig as the single character in the transparent desktop window.
        private static void Smiles(Model boy,Model girl)
        {
            const int width=720,height=416,frames=124,floor=369;
            const float scale=1.64f;
            var rgb=new byte[width*height*3];
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var r=new Raster(392,408,scale,383,2))
            using(var light=new LinearGradientBrush(new Rectangle(0,0,width,height),Paint.C(0xfff8e7),Paint.C(0xead5c3),27))
            using(var ground=new LinearGradientBrush(new Rectangle(0,253,width,163),Paint.C(0xffecd8,0),Paint.C(0xfff5e6),90))
            {
                writer.Write(width);writer.Write(height);writer.Write(frames);writer.Write(40);
                writer.Flush();
                Paint.Smooth(g);
                for(int i=0;i<frames;i++)
                {
                    float t=i*.04f;
                    g.FillRectangle(light,0,0,width,height);
                    g.FillRectangle(ground,0,253,width,163);
                    for(int j=0;j<2;j++)
                    {
                        int x=j==0?187:533;
                        float elapsed=t-(j==0?1.16f:1.28f);
                        float look=(j==0?1:-1)*Mathx.Smooth(.25f,.79f,t)*Mathx.Smooth(1.48f,1.02f,t);
                        Act act=elapsed>=0 && elapsed<Motion.Duration(Act.Pat)?Act.Pat:Act.Watch;
                        Pose p=Motion.Sample(act,t+j*.23f,Math.Max(0,elapsed),look*.45f,0,look*.67f,0,0,0);
                        (j==0?boy:girl).Render(r,p);
                        Paint.Effects(g,x,floor,scale,act,elapsed,p);
                        g.DrawImageUnscaled(r.Image,x-r.Width/2,(int)(floor-r.Floor));
                    }
                    Pixels(img,output,rgb);
                }
            }
        }
        // This close-up uses the real pointer filter. It sweeps across
        // both sides, including diagonal looks, and rests between glances.
        private static void Look(Model boy,Model girl)
        {
            const int width=720,height=392,frames=164;
            const float scale=2.24f;
            var rgb=new byte[width*height*3];
            var brains=new[]{new Behavior(18),new Behavior(3)};
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var r=new Raster(440,538,scale,513,2))
            {
                writer.Write(width);writer.Write(height);writer.Write(frames);writer.Write(40);
                writer.Flush();
                for(int i=0;i<frames;i++)
                {
                    float t=i*.04f;
                    float left=Mathx.Smooth(.26f,1.12f,t)*Mathx.Smooth(2.69f,1.88f,t);
                    float right=Mathx.Smooth(3.27f,4.11f,t)*Mathx.Smooth(5.97f,5.04f,t);
                    float pan=right-left;
                    float horizontal=130*pan/(float)Math.Sqrt(1-.974f*pan*pan);
                    float vertical=94*(Mathx.Smooth(1.30f,1.86f,t)*left-Mathx.Smooth(4.32f,4.88f,t)*right);
                    g.Clear(Paint.C(0xfff3e1));
                    for(int j=0;j<2;j++)
                    {
                        var p=brains[j].Tick(t+.16*j,0,0,horizontal,vertical,0);
                        (j==0?boy:girl).Render(r,p);
                        g.DrawImageUnscaled(r.Image,(j==0?186:534)-r.Width/2,(j==0?478:457)-(int)r.Floor);
                    }
                    Pixels(img,output,rgb);
                }
            }
        }
        // Play the actual turn forward and back at normal speed. At the
        // midpoint the character's back is facing the camera.
        private static void Switch(Model boy,Model girl)
        {
            const int width=460,height=500,frames=156,floor=461,delay=32;
            const float scale=1.96f;
            var rgb=new byte[width*height*3];
            var brain=new Behavior(23);
            bool female=false;
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var r=new Raster(464,566,scale,535,2))
            {
                writer.Write(width);writer.Write(height);writer.Write(frames);writer.Write(delay);
                writer.Flush();
                Paint.Smooth(g);
                for(int i=0;i<frames;i++)
                {
                    float t=i*delay/1000f;
                    if(i%(frames/2)==18)brain.Play(Act.Change,t,"");
                    Pose p=brain.Tick(t,0,0,0,0,0);
                    if(brain.Action==Act.Change && brain.Elapsed>=Motion.ChangeAt)
                        female=i<frames/2;
                    (female?girl:boy).Render(r,p);
                    g.Clear(Paint.C(0xfff4e1));
                    Paint.Effects(g,width/2,floor,scale,brain.Action,brain.Elapsed,p);
                    g.DrawImageUnscaled(r.Image,(width-r.Width)/2,floor-(int)r.Floor);
                    Pixels(img,output,rgb);
                }
            }
        }
        // Show the same cursor dwell, toothy smile, laughter, tears and
        // comforting click used by the native window. No desktop capture.
        private static void Expressions(Model boy)
        {
            const int width=456,height=464,frames=316,mid=228,floor=423;
            const float scale=1.88f;
            var b=new Behavior(369);
            var visibility=new PetVisibility();
            for(int i=0;i<25;i++)visibility.Update(.04*i,false,Act.Watch,0,false);
            var rgb=new byte[width*height*3];
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var r=new Raster(448,528,scale,510,2))
            using(var opacity=new ImageAttributes())
            using(var grad=new LinearGradientBrush(new Rectangle(0,0,width,height),Paint.C(0xfaf3df),Paint.C(0xe1c5ad),56))
            {
                writer.Write(width);writer.Write(height);writer.Write(frames);writer.Write(40);
                writer.Flush();Paint.Smooth(g);
                Rectangle bounds=new Rectangle(mid-r.Width/2,floor-(int)r.Floor,r.Width,r.Height);
                for(int i=0;i<frames;i++)
                {
                    float t=i*.04f;
                    bool hug=i>=208;
                    float near=hug?Mathx.Smooth(8.48f,9.14f,t)*Mathx.Smooth(9.92f,9.44f,t):
                        Mathx.Smooth(.32f,1.10f,t)*Mathx.Smooth(4.32f,3.83f,t);
                    PointF cursor=new PointF(478-226*near,338-(hug?134:40)*near);
                    Hit at=r.At((int)(cursor.X-bounds.Left),(int)(cursor.Y-bounds.Top));
                    if(i==90||i==234)
                    {
                        if(at!=(i==90?Hit.Belly:Hit.Cheek))throw new Exception("Expression target moved");
                        b.Touch(at,false,t+1);
                    }
                    if(i==163)b.Perform(Act.Cry,t+1);
                    Pose p=b.Tick(t+1,0,0,(cursor.X-mid)/scale,(floor-cursor.Y)/scale-138,0);
                    visibility.Update(t+1,at!=Hit.None,b.Action,b.Elapsed,false);
                    visibility.Greet(ref p,t+1);
                    boy.Render(r,p);
                    g.FillRectangle(grad,0,0,width,height);
                    Paint.Oval(g,Paint.C(0xfff9ec,180),230,575,517,190);
                    Paint.Effects(g,mid,floor,scale,b.Action,b.Elapsed,p);
                    opacity.SetColorMatrix(new ColorMatrix{Matrix33=visibility.Alpha/255f});
                    g.DrawImage(r.Image,bounds,0,0,r.Width,r.Height,GraphicsUnit.Pixel,opacity);
                    if(near>.01f)Cursor(g,2.48f+t-(hug?9.36f:3.6f),cursor);
                    Pixels(img,output,rgb);
                }
            }
        }
        private static void Reminder(Model girl)
        {
            const int width=464,height=548,frames=(int)(NoticeScene.Duration*25);
            var rgb=new byte[width*height*3];
            var engine=new ReminderEngine(null,24);
            DateTime at=DateTime.Today.AddHours(15);
            engine.Book.Items.Add(new Appointment{Title="和噜噜的橘子茶会",Start=at});
            Notice n=engine.Poll(at.AddMinutes(-3),0,0,true);
            n.Trick=Act.Dance;
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var scene=new NoticeScene(n,girl,true,new Point(232,570),new Rectangle(0,0,464,608),1.22f,.99f,false))
            using(var layer=new Bitmap(scene.Width,scene.Height,PixelFormat.Format32bppPArgb))
            using(var grad=new LinearGradientBrush(new Rectangle(0,0,width,height),Paint.C(0xfff0dc),Paint.C(0xf4d1c0),78))
            {
                writer.Write(width);writer.Write(height);writer.Write(frames);writer.Write(40);
                writer.Flush();Paint.Smooth(g);
                for(int i=0;i<frames;i++)
                {
                    float time=i*.04f;
                    g.FillRectangle(grad,0,0,width,height);
                    Paint.Oval(g,Paint.C(0xfff8eb,178),235,690,540,218);
                    scene.Draw(layer,time);
                    Point loc=scene.Location(time);
                    g.DrawImageUnscaled(layer,loc.X,loc.Y-58);
                    Pixels(img,output,rgb);
                }
            }
        }
        // Both panes are drawn locally. Only the pets and their animation
        // layers come from the running app's renderer, never from the screen.
        private static void Visits(Model boy,Model girl)
        {
            const int w=800,h=448,frames=186;
            var rgb=new byte[w*h*3];
            var edge=WorkEdge.Place(new IntPtr(1),new Rectangle(12,248,372,186),
                new Rectangle(0,0,400,448),new Rectangle(0,0,400,480),1.32f,230,false);
            edge.Center=new Point(204,248);
            var spot=new IconSpot(new Point(497,286),64,IntPtr.Zero,null,new Rectangle(410,70,376,366),1.18f);
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var perch=new PerchScene(boy,edge,new Options{AutoFade=false},false))
            using(var snack=new SnackScene(girl,spot,new Options{Girl=true,SizeIndex=2}))
            using(var image=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
            using(var left=new Bitmap(perch.Size.Width,perch.Size.Height,PixelFormat.Format32bppPArgb))
            using(var right=new Bitmap(snack.Size.Width,snack.Size.Height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(image))
            {
                writer.Write(w);writer.Write(h);writer.Write(frames);writer.Write(40);writer.Flush();
                Paint.Smooth(g);
                for(int i=0;i<frames;i++)
                {
                    float t=i*.04f;
                    g.Clear(Paint.C(0xfffcf7));
                    Paint.Fill(g,Paint.C(0xe3f3ee),12,12,382,424,25);
                    Paint.Fill(g,Paint.C(0xffedd9),406,12,382,424,25);
                    Paint.Text(g,"趴窗陪伴",36,27,180,40,23,0x285e54,true,false);
                    Paint.Text(g,"偷吃图标",430,27,180,40,23,0x844222,true,false);
                    bool back=t>SnackScene.PreviewReturn;
                    Paint.Fill(g,Color.White,652,32,113,31,16);
                    Paint.Oval(g,Paint.C(back?0x43ac88:0xf7b349),671,47.5f,4,4);
                    Paint.Text(g,back?"你回来啦":"暂时离开",683,32,78,31,15,0x82472a,true,false);
                    Paint.Fill(g,Paint.C(0xbedcd3,139),36,254,334,157,17);
                    Paint.Fill(g,Color.White,36,248,334,157,17);
                    Paint.Text(g,"工作笔记",55,253,150,35,16,0x436e65,true,false);
                    for(int n=0;n<3;n++)Paint.Oval(g,Paint.C(0xc2d7d2),318+12*n,270,3.3f,3.3f);
                    Paint.Fill(g,Paint.C(0xe5efed),53,290,299,1,.5f);
                    for(int n=0;n<2;n++)
                    {
                        Paint.Fill(g,Paint.C(n==0?0x67b8a5:0xf8b85b),58,316+42*n,20,20,6);
                        using(var pen=Paint.Stroke(Color.White,2))
                            g.DrawLines(pen,new[]{new Point(63,326+42*n),new Point(67,330+42*n),new Point(73,322+42*n)});
                        Paint.Text(g,n==0?"整理今天的灵感":"给自己留点休息时间",89,303+42*n,252,43,18,0x49645f,false,false);
                    }
                    float phase=Mathx.Tau*i/frames;
                    Point pointer=new Point(204+(int)(136*Mathx.Sin(phase*2)),326+(int)(45*Mathx.Cos(phase)));
                    perch.Draw(left,t+.72f,pointer);
                    g.DrawImageUnscaled(left,perch.Location);
                    Cursor(g,1,pointer);
                    snack.Draw(right,t,false);
                    if(snack.Alpha<255)
                    {
                        var state=g.Save();g.TranslateTransform(spot.Center.X,spot.Center.Y);
                        SnackScene.Folder(g,spot.Size);g.Restore(state);
                        using(var alpha=new ImageAttributes())
                        {
                            alpha.SetColorMatrix(new ColorMatrix{Matrix33=snack.Alpha/255f});
                            g.DrawImage(right,new Rectangle(snack.Location,snack.Size),0,0,right.Width,right.Height,GraphicsUnit.Pixel,alpha);
                        }
                    }
                    else g.DrawImageUnscaled(right,snack.Location);
                    if(back)Cursor(g,Math.Min(4.1f,Math.Max(0,(t-3.77f)*1.14f)),
                        new PointF(754-56*Mathx.Smooth(3.8f,4.8f,t)+29*Mathx.Smooth(5.8f,7,t),352+15*Mathx.Sin(t*2)));
                    Pixels(image,output,rgb);
                }
            }
        }
        // A loop on a sample wallpaper. The stride, foot position, turn
        // and bubble all come from the desktop code.
        private static void Walk(Model boy,Model girl)
        {
            const int w=640,h=356,floor=303;
            const float scale=1.06f;
            var rgb=new byte[w*h*3];
            var left=new Point(102,floor);
            var right=new Point(w-102,floor);
            var paths=new[]{new Stroll(left,left,right,scale),new Stroll(right,right,left,scale)};
            int sit=9+(int)Math.Ceiling(paths[0].Duration/.04f);
            int cheer=sit+7,change=cheer+107,half=change+41;
            boy.Skin=Outfit.Sailor;girl.Skin=Outfit.Picnic;
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var scene=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(scene))
            using(var r=new Raster(260,318,scale,301,2))
            using(var sky=new LinearGradientBrush(new Rectangle(0,0,w,h),Paint.C(0xe0f6f3),Paint.C(0xffefce),90f))
            {
                writer.Write(w);writer.Write(h);writer.Write(half*2);writer.Write(40);writer.Flush();
                Paint.Smooth(g);
                var brain=new Behavior(33);
                for(int i=0;i<half*2;i++)
                {
                    int role=i/half,frame=i%half;
                    float t=frame*.04f,clock=i*.04f;
                    var route=paths[role];
                    var point=route.Position(t-.36f);
                    if(frame==0)brain.Play(Act.Watch,clock,"");
                    if(frame==9)brain.Play(Act.Walk,clock,"");
                    if(frame==sit)brain.Play(Act.Watch,clock,"");
                    if(frame==cheer)brain.Play(Act.Cheer,clock,WorkCheers.Lines[role==0?0:4]);
                    if(frame==change)brain.Play(Act.Change,clock,"");
                    Pose pose=brain.Tick(clock,0,0,0,0,0);
                    bool female=(role==1)^(frame>=change&&(frame-change)*.04f>=Motion.ChangeAt);
                    route.Apply(ref pose,t-.36f,female);
                    (female?girl:boy).Render(r,pose);
                    g.FillRectangle(sky,0,0,w,h);
                    Paint.Oval(g,Paint.C(0xffdd94),w-72,66,31,31);
                    for(int k=0;k<2;k++)
                    {
                        float x=76+377*k+12*Mathx.Sin(Mathx.Tau*i/(half*2)+k),y=72+k*39;
                        Paint.Oval(g,Color.White,x,y,25,21);
                        Paint.Oval(g,Color.White,x-25,y+8,23,13);
                        Paint.Oval(g,Color.White,x+24,y+8,30,13);
                    }
                    Paint.Oval(g,Paint.C(0xc2e6cc),w-26,305,285,118);
                    Paint.Oval(g,Paint.C(0xaeDEC8),13,318,400,102);
                    Paint.Oval(g,Paint.C(0xfff2dd),w/2,384,636,120);
                    for(int k=0;k<8;k++)
                    {
                        int x=18+k*85,y=k%2==0?237:254;
                        for(int j=0;j<5;j++)Paint.Oval(g,Color.White,x+5*Mathx.Cos(j*1.257f),y+5*Mathx.Sin(j*1.257f),3.3f,3.3f);
                        Paint.Oval(g,Paint.C(0xffbe5e),x,y,3.25f,3.25f);
                    }
                    float width=67-18*pose.Stride.Stand;
                    Paint.Oval(g,Paint.C(0xb2754a,39),point.X,floor+1,width,9);
                    Paint.Effects(g,point.X,point.Y,scale,brain.Action,brain.Elapsed,pose);
                    g.DrawImageUnscaled(r.Image,point.X-r.Width/2,point.Y-(int)r.Floor);
                    if(brain.Fade>0)
                    {
                        var bubble=BubbleSpot.Place(new Rectangle(0,0,w,h),point,scale,1.18f,brain.Action);
                        Paint.Bubble(g,brain.Words,brain.Fade,bubble.X,bubble.Y,bubble.Scale,female,bubble.Tail,bubble.Below);
                    }
                    Pixels(scene,output,rgb);
                }
            }
        }
        // Exercise the same wave recognizer, palm hit map, mouth projection
        // and guided steps as the transparent desktop window.
        private static void Play(Model boy,Model girl)
        {
            const int w=640,h=360,floor=315;
            int[] lengths={99,83,99,135};
            string[] titles={"喂橘子","挥手击掌","贴贴","跟我走"};
            string[] tips={"把头顶的橘子拖到嘴边","在身旁挥挥鼠标，再点掌心","按住脸颊，松手收一颗心","左右移动鼠标，带它去散步"};
            int[] ink={0xb45612,0xbc4766,0x7b59a6,0x287968};
            int[] sky={0xffe1bd,0xffd9dd,0xe8defb,0xcfefe6};
            var area=new Rectangle(0,0,w,h);
            var rgb=new byte[w*h*3];
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var scene=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(scene))
            using(var r=new Raster(300,360,1.22f,332,2))
            {
                writer.Write(w);writer.Write(h);writer.Write(lengths[0]+lengths[1]+lengths[2]+lengths[3]);
                writer.Write(50);writer.Flush();Paint.Smooth(g);
                for(int part=0;part<4;part++)
                using(var background=new LinearGradientBrush(area,Paint.C(0xfffaf0),Paint.C(sky[part]),33))
                {
                    bool female=part%2!=0;
                    Model model=female?girl:boy;
                    model.Skin=new[]{Outfit.Classic,Outfit.Picnic,Outfit.Night,Outfit.Sailor}[part];
                    var brain=new Behavior(42);
                    var anchor=new Point(part==3?520:444,floor);
                    float scale=part==3?1:1.22f;
                    r.SetScale(scale);
                    model.Render(r,new Pose());
                    if(part==0)brain.Perform(Act.Feed,0);
                    if(part==3)brain.Play(Act.Follow,0,"");
                    Stroll path=null;
                    for(int frame=0;frame<lengths[part];frame++)
                    {
                        float t=frame*.05f;
                        float click=-1,opacity=1;
                        bool held=false;
                        PointF pointer=PointF.Empty;
                        float left=anchor.X-r.Width/2,top=floor-r.Floor;
                        if(part==0)
                        {
                            float u=Mathx.Smooth(.9f,2.04f,t);
                            float reach=Mathx.Smooth(0,.84f,t);
                            float fx=frame<18?model.Fruit.X-r.Width/2:0;
                            float fy=frame<18?r.Floor-model.Fruit.Y:174*scale;
                            float dx=Mathx.Lerp(fx,model.MouthCenter.X-r.Width/2,u)+74*Mathx.Sin(Mathx.Pi*u);
                            float dy=Mathx.Lerp(fy,r.Floor-model.MouthCenter.Y,u);
                            pointer=new PointF(anchor.X+dx+(1-reach)*105,floor-dy+(1-reach)*47);
                            if(frame>=18&&frame<=41)brain.MoveFruit(t,new V(dx/scale,dy/scale,94));
                            if(frame==41)brain.DropFruit(t,true);
                            held=frame>=18&&frame<41;click=held?t-.9f:t-2.05f;
                            opacity=Mathx.Smooth(2.52f,2.12f,t);
                        }
                        else if(part==1)
                        {
                            float wave=-114+42*Mathx.Cos(9*t);
                            brain.Wave(t,wave,8,true);
                            float reach=Mathx.Smooth(1.28f,1.95f,t);
                            pointer=new PointF(Mathx.Lerp(anchor.X+wave*scale,left+model.Palm.X,reach),
                                Mathx.Lerp(floor-136*scale,top+model.Palm.Y,reach));
                            if(frame==40)
                            {
                                Hit hit=r.At((int)model.Palm.X,(int)model.Palm.Y);
                                if(hit!=Hit.Palm)throw new Exception("Missed the raised palm.");
                                brain.Touch(hit,false,t);
                            }
                            click=t-2;opacity=Mathx.Smooth(2.4f,2.1f,t);
                        }
                        else if(part==2)
                        {
                            pointer=new PointF(anchor.X+40+88*Mathx.Smooth(.48f,0,t),floor-113*scale);
                            if(frame==21)brain.Perform(Act.Cuddle,t);
                            if(frame==49)brain.Perform(Act.Heart,t);
                            held=frame>=10&&frame<49;click=held?t-.5f:t-2.45f;
                            opacity=Mathx.Smooth(2.93f,2.5f,t);
                        }
                        else
                        {
                            pointer=new PointF(440-408*Mathx.Smooth(0,2.2f,t),204+19*Mathx.Sin(3*t));
                            if(frame==16)path=Stroll.Toward(anchor,area,scale,Point.Round(pointer));
                            if(path!=null)
                            {
                                path.Follow(t-.8f,Point.Round(pointer),false);
                                anchor=path.Position(t-.8f);
                            }
                        }
                        Pose p=brain.Tick(t,0,0,(pointer.X-anchor.X)/scale,(floor-pointer.Y)/scale-(female?128:138),0);
                        if(path!=null)path.Apply(ref p,t-.8f,female);
                        model.Render(r,p);
                        g.FillRectangle(background,area);
                        Paint.Oval(g,Paint.C(0xfff9eb,180),321,474,580,195);
                        int line=part==3?16:100;
                        Paint.Text(g,titles[part],31,line,220,54,34,ink[part],true,false);
                        Paint.Text(g,tips[part],34,line+53,255,32,18,0x623f2e,false,false);
                        for(int j=0;j<4;j++)Paint.Fill(g,Paint.C(ink[part],j==part?238:47),37+33*j,line+104,25,5,3);
                        Paint.Oval(g,Paint.C(0x9c6345,41),anchor.X,floor,scale*(61-14*p.Stride.Stand),8);
                        Paint.Effects(g,anchor.X,floor,scale,brain.Action,brain.Elapsed,p);
                        Paint.PlayCue(g,anchor.X,floor,r,model,brain.Action,brain.Elapsed,p);
                        g.DrawImageUnscaled(r.Image,anchor.X-r.Width/2,floor-(int)r.Floor);
                        Pointer(g,pointer,opacity*Mathx.Smooth(0,.14f,t),click,held);
                        Pixels(scene,output,rgb);
                    }
                }
            }
        }
        private static void Main(string[] args)
        {
            var boy=new Model(false);var girl=new Model(true);
            if(args.Length==1 && args[0]=="visits"){Visits(boy,girl);return;}
            if(args.Length==1 && args[0]=="walk"){Walk(boy,girl);return;}
            if(args.Length==1 && args[0]=="play"){Play(boy,girl);return;}
            if(args.Length==1 && args[0]=="expressions"){Expressions(boy);return;}
            if(args.Length==1 && args[0]=="reminder"){Reminder(girl);return;}
            if(args.Length==1 && args[0]=="switch"){Switch(boy,girl);return;}
            if(args.Length==1 && args[0]=="look"){Look(boy,girl);return;}
            if(args.Length==1 && args[0]=="smiles"){Smiles(boy,girl);return;}
            var b=new Behavior(42);
            byte[] rgb=new byte[Width*Height*3];
            using(var output=Console.OpenStandardOutput())
            using(var writer=new BinaryWriter(output))
            using(var img=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(img))
            using(var r=new Raster(248,304,Scale,288,2))
            using(var grad=new LinearGradientBrush(new Rectangle(0,0,Width,Height),Paint.C(0xfff6da),Paint.C(0xffe6e2),16))
            {
                writer.Write(Width);writer.Write(Height);writer.Write(Frames);writer.Write(40);
                writer.Flush();
                Paint.Smooth(g);
                PointF fruit=new PointF(X,Floor-185*Scale);
                for(int i=0;i<Frames;i++)
                {
                    float t=i*.04f;
                    if(i==62||i==87)
                    {
                        Hit target=r.At((int)(fruit.X-X+r.Width/2),(int)(fruit.Y-Floor+r.Floor));
                        if(target!=Hit.Orange)throw new Exception("Missed the fruit.");
                        b.Touch(target,false,t);
                    }
                    if(i==150)b.Play(Act.Change,t,"噜妹来啦！");
                    if(i==191)
                    {
                        Hit target=r.At(r.Width/2,(int)(r.Floor-115*Scale));
                        if(target!=Hit.Cheek)throw new Exception("Missed the cheek.");
                        b.Touch(target,false,t);
                    }
                    if(i==259)b.Perform(Act.Dance,t);
                    if(i==372)b.Play(Act.Change,t,"");
                    bool isGirl=(i-150)*.04f>=Motion.ChangeAt && (i-372)*.04f<Motion.ChangeAt;
                    Model model=isGirl?girl:boy;
                    PointF pos=CursorAt(t,fruit);
                    float strength=Mathx.Smooth(0,.4f,t)*Mathx.Smooth(4,3.5f,t);
                    float dx=strength*(pos.X-X)/Scale,dy=strength*((Floor-pos.Y)/Scale-(isGirl?128:138));
                    Pose p=b.Tick(t,0,30,dx,dy,0);
                    model.Render(r,p);
                    fruit=new PointF(X-r.Width/2+model.Fruit.X,Floor-r.Floor+model.Fruit.Y);
                    g.FillRectangle(grad,0,0,Width,Height);
                    Paint.Oval(g,Paint.C(0xffffff,116),229,530,644,229);
                    Paint.Effects(g,X,Floor,Scale,b.Action,b.Elapsed,p);
                    g.DrawImageUnscaled(r.Image,X-r.Width/2,(int)(Floor-r.Floor));
                    Paint.Bubble(g,b.Words,b.Fade,X,Floor-Scale*Paint.BubbleHeight(b.Action),1.04f,isGirl);
                    Cursor(g,t,CursorAt(t,fruit));
                    Pixels(img,output,rgb);
                }
            }
        }
    }
}
