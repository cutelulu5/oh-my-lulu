using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Lulu
{
    // All preview frames are generated with the desktop's models and renderer.
    internal static class Preview
    {
        private static readonly Model boy=new Model(false),girl=new Model(true);
        private static void Icon(Portraits avatars)
        {
            int[] sizes={16,24,32,48,64,96,128,256};
            using(var icon=new BinaryWriter(File.Create("build/Lulu.ico")))
            using(var payload=new MemoryStream())
            {
                icon.Write((ushort)0);icon.Write((ushort)1);icon.Write((ushort)sizes.Length);
                foreach(int size in sizes)
                {
                    int start=(int)payload.Position;
                    using(var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb))
                    using(var g=Graphics.FromImage(bmp))
                    {
                        Paint.Smooth(g);
                        g.DrawImage(avatars.Boy,new Rectangle(0,size/40,size,(int)(size*.95)));
                        bmp.Save(payload,ImageFormat.Png);
                    }
                    icon.Write((byte)(size%256));icon.Write((byte)(size%256));icon.Write((ushort)0);
                    icon.Write((ushort)1);icon.Write((ushort)32);
                    icon.Write((int)payload.Position-start);icon.Write(6+16*sizes.Length+start);
                }
                icon.Write(payload.ToArray());
            }
        }
        private static void DrawAnimal(Graphics g,Model model,float x,float floor,float scale,Act a,float t,Pose p)
        {
            using(Raster r=new Raster((int)Math.Ceiling(236*scale),(int)Math.Ceiling(288*scale),scale,273*scale,2))
            {
                model.Render(r,p);
                Paint.Effects(g,x,floor,scale,a,t,p);
                g.DrawImageUnscaled(r.Image,(int)Math.Round(x-r.Width*.5f),(int)Math.Round(floor-r.Floor));
            }
        }
        private static void Panel(Portraits faces)
        {
            string[] names={"Panel","Play","Skins","Settings"};
            for(int page=0;page<names.Length;page++)
            {
                Choice tab=Choice.Companion+page;
                if(tab==Choice.Skins)continue;
                using(var image=new Bitmap(PanelArt.W*2,PanelArt.H*2))
                using(var g=Graphics.FromImage(image))
                {
                    g.ScaleTransform(2,2);
                    PanelArt.Draw(g,new Options(),faces,false,false,Choice.None,tab);
                    image.Save("Preview/"+names[page]+".png",ImageFormat.Png);
                }
            }
            var prefs=new Options{BoySkin=Outfit.Scarf,GirlSkin=Outfit.Overalls};
            using(var dressed=new Portraits(new Model(false,prefs.BoySkin),new Model(true,prefs.GirlSkin)))
            using(var image=new Bitmap((PanelArt.W*2+12)*2,PanelArt.H*2))
            using(var g=Graphics.FromImage(image))
            {
                g.ScaleTransform(2,2);
                PanelArt.Draw(g,prefs,dressed,false,false,Choice.None,Choice.Skins,WardrobeList.Limit(prefs.Girl));
                g.TranslateTransform(PanelArt.W+12,0);
                prefs.Girl=true;
                PanelArt.Draw(g,prefs,dressed,false,false,Choice.None,Choice.Skins,WardrobeList.Limit(prefs.Girl));
                image.Save("Preview/Skins.png",ImageFormat.Png);
            }
        }
        private static void Outfits()
        {
            const int w=236,h=363;
            int columns=9;
            using(var image=new Bitmap(w*columns,h*4))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                foreach(bool girl in new[]{false,true})
                {
                    int count=Options.SkinCount(girl);
                    for(int style=0;style<count;style++)
                    {
                        int top=(2*(style/columns)+(girl?1:0))*h;
                        int x=w*(style%columns)+w/2,y=top+344;
                        Outfit outfit=Outfit.For(girl,style);
                        Paint.Fill(g,Paint.C(outfit.Paper),x-w/2+5,top+4,w-10,h-8,26);
                        Paint.Text(g,outfit.Name,x-w/2,top+14,w,38,20,outfit.Ink,true,true);
                        float side=girl?-1:1;
                        var model=new Model(girl,style);
                        var pose=new Pose{Yaw=5*side,LookX=.35f*side,Tilt=(style%2==0?-2:3)*side,
                            Smile=style==0?.15f:style%2==1?.65f:.86f};
                        if(Outfit.IsCollection(girl,style))pose.Smile=girl?.28f:.92f;
                        Paint.Oval(g,Paint.C(outfit.Ink,29),x,y,78,10);
                        DrawAnimal(g,model,x,y,1.26f,Act.Watch,0,pose);
                    }
                }
                image.Save("Preview/Outfits.png",ImageFormat.Png);
            }
        }
        private static void FittingRoom()
        {
            const float scale=1.5f;
            var prefs=new Options{Girl=true,GirlSkin=Outfit.Rain};
            using(var heads=new Portraits(boy,new Model(true,prefs.Skin)))
            using(var room=new Studio(prefs,heads,(d,remove)=>false,scale))
            using(var image=new Bitmap((int)(Studio.Width*scale),(int)(Studio.Height*scale)))
            using(var g=Graphics.FromImage(image))
            {
                g.ScaleTransform(scale,scale);
                room.SelectArea(Dye.Boot,false);
                room.Draw(g);
                image.Save("Preview/Studio.png",ImageFormat.Png);
            }
        }
        private static void PaletteReview()
        {
            const int w=282,h=478;
            using(var image=new Bitmap(w*3,h))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfffbf5));
                var actor=new Model(true,Outfit.Rain);
                var pose=new Pose();
                ViewRotation.Inspect(ref pose,true,0,0,1);
                string[] names={"整套原色","奶油浅彩","晴夏果色"};
                for(int i=0;i<names.Length;i++)
                {
                    int x=i*w+w/2;
                    var recipe=new SkinDesign(true,Outfit.Rain);
                    foreach(Swatch part in actor.Palette.Parts)
                        recipe[part.Area]=i==0?part.Original:i==1?part.Soft:part.Bright;
                    actor.Wear(Outfit.Rain,recipe);
                    Paint.Text(g,names[i],x-w/2,12,w,39,19,0x6a442b,true,true);
                    for(int j=0;j<10;j++)Paint.Oval(g,Paint.C(0x935b36,5),x,404,47+j*7,4+j);
                    DrawAnimal(g,actor,x,404,1.78f,Act.Watch,0,pose);
                    foreach(Dye area in new[]{Dye.Top,Dye.Boot})
                    {
                        int left=x+(area==Dye.Top?-111:6),rgb=recipe[area];
                        Paint.Oval(g,Paint.C(0x6d5141,55),left+9,443,10,10);
                        Paint.Oval(g,Paint.C(rgb),left+9,443,9,9);
                        Paint.Text(g,"#"+rgb.ToString("X6"),left+25,425,87,36,15,0x624d41,false,false);
                    }
                }
                image.Save("Preview/Colors.png",ImageFormat.Png);
            }
        }
        private static void Collection()
        {
            // Front views for comparing the cuts and colours. Each of
            // the eight matching sets occupies a neighbouring pair.
            const int w=286,h=415;
            using(var image=new Bitmap(4*w,5*h))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfbf5ee));
                Paint.Text(g,"噜噜和噜妹",12,124,w-24,52,32,0x74472d,true,true);
                Paint.Text(g,"19 套新装",12,179,w-24,44,22,0x975334,true,true);
                for(int k=0;k<5;k++)
                {
                    int style=new[]{Outfit.Apron,Outfit.School,Outfit.Rain,Outfit.Scarf,Outfit.Overalls}[k];
                    Outfit item=Outfit.For(true,style);
                    Paint.Oval(g,Paint.C(k==0||k==3?item.Accent:item.Shade),w/2+(k-2)*28,257,10,10);
                }
                for(int i=1;i<20;i++)
                {
                    bool female=i==3||i>=4&&i%2==1;
                    int style=i==1?Outfit.OrangeShorts:i<=3?Outfit.Rain:Outfit.School+(i-4)/2;
                    int x=i%4*w+w/2,y=i/4*h+356;
                    Outfit item=Outfit.For(female,style);
                    for(int j=0;j<10;j++)Paint.Oval(g,Paint.C(0x935b36,5),x,y,47+j*7,4+j);
                    var pose=new Pose();
                    ViewRotation.Inspect(ref pose,female,0,0,1);
                    if(!female)pose.Smile=.92f;
                    DrawAnimal(g,new Model(female,style),x,y,1.73f,Act.Watch,0,pose);
                    Paint.Text(g,(female?"噜妹":"噜噜")+"  ·  "+item.Name,x-w/2,y+8,w,34,17,0x714e38,true,true);
                }
                image.Save("Preview/Collection.png",ImageFormat.Png);
            }
        }
        private static void Rotation()
        {
            const int width=262,height=350;
            int[] angles={0,40,90,180};
            using(var image=new Bitmap(width*4,height*2))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfffbf6));
                foreach(bool girl in new[]{false,true})
                {
                    var model=new Model(girl,girl?Outfit.School:Outfit.Apron);
                    int floor=(girl?2:1)*height-22;
                    for(int i=0;i<4;i++)
                    {
                        var pose=new Pose();
                        ViewRotation.Inspect(ref pose,girl,angles[i],i==1?12:0,1);
                        int x=width*i+width/2;
                        for(int j=0;j<7;j++)Paint.Oval(g,Paint.C(0x925731,6),x,floor+1,44+j*5,4+j);
                        DrawAnimal(g,model,x,floor,1.49f,Act.Watch,0,pose);
                    }
                }
                image.Save("Preview/Rotation.png",ImageFormat.Png);
            }
        }
        private static void SetupBanner()
        {
            // Render from the same meshes as the app. No source screenshots
            // or downloaded assets are needed to build the installer.
            const int width=1100,height=304;
            using(var image=new Bitmap(width,height,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(image))
            using(var background=new LinearGradientBrush(new Rectangle(0,0,width,height),
                Paint.C(0xfff6e6),Paint.C(0xffdfc9),26))
            {
                Paint.Smooth(g);
                g.FillRectangle(background,0,0,width,height);
                Paint.Oval(g,Paint.C(0xfffbf4,190),832,378,740,132);
                Paint.Orange(g,93,66,28);
                Paint.Text(g,"Oh My Lulu",56,98,510,89,70,0x54301e,true,false);
                Paint.Text(g,"会陪你工作，也会提醒你休息",58,196,510,57,33,0x875138,false,false);
                Paint.Star(g,518,99,16,Paint.C(0xffb53b));
                Paint.Heart(g,821,89,21,Paint.C(0xf17480));
                DrawAnimal(g,boy,681,277,1.25f,Act.Watch,0,
                    new Pose{Smile=.83f,Tilt=5,Yaw=7,LookX=.4f,ArmL=87,ReachL=12});
                DrawAnimal(g,girl,949,277,1.25f,Act.Watch,0,
                    new Pose{Smile=.81f,Tilt=-6,Yaw=-5,LookX=-.37f,Heart=1,ArmL=-73,ArmR=-73,ReachL=52,ReachR=52});
                image.Save("build/SetupBanner.bmp",ImageFormat.Bmp);
            }
        }
        private static void Hero()
        {
            // A resting portrait. Same poses, fabric colours and
            // transparent character layers as the running app.
            const int w=1000,h=622;
            using(var image=new Bitmap(w,h))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                using(var bg=new LinearGradientBrush(new Rectangle(0,0,w,h),Paint.C(0xfff4dc),Paint.C(0xe1c6ae),22))
                {
                    bg.InterpolationColors=new ColorBlend{
                        Colors=new[]{Paint.C(0xfff8e8),Paint.C(0xf4e6d5),Paint.C(0xdbc0ac)},
                        Positions=new[]{0f,.45f,1f}
                    };
                    g.FillRectangle(bg,0,0,w,h);
                }
                using(var ground=new LinearGradientBrush(new Rectangle(0,400,w,222),Paint.C(0xf5e6d5,0),Paint.C(0xfff6e7),90))
                    g.FillRectangle(ground,0,400,w,222);
                DrawAnimal(g,boy,291,549,2.45f,Act.Watch,0,new Pose{Settle=1});
                DrawAnimal(g,girl,727,549,2.45f,Act.Watch,0,new Pose{Settle=1});
                image.Save("Preview/Lulu.png",ImageFormat.Png);
            }
        }
        private static void Samples()
        {
            using(var image=new Bitmap(1350,1050))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0x263043));
                Act[] acts={Act.Hello,Act.Dance,Act.Heart,Act.Magic,Act.Toss,Act.Peek,Act.Change,Act.Stretch,Act.Hop,Act.Nap,Act.Spin,Act.Pat};
                float[] times={1,.97f,1.21f,1.64f,1,1.9f,.53f,1.27f,.47f,2.26f,2.1f,1.47f};
                for(int i=0;i<12;i++)
                {
                    float t=times[i];
                    Act a=acts[i];bool isGirl=(i+i/4)%2!=0;
                    var b=new Behavior(i);
                    b.Perform(a,0);
                    Pose p=b.Tick(t,0,30,0,0,0);
                    float x=165+(i%4)*337,floor=330+i/4*350;
                    DrawAnimal(g,isGirl?girl:boy,x,floor,1,a,t,p);
                    Paint.Bubble(g,b.Words,b.Fade,x,floor-Paint.BubbleHeight(a),1,isGirl);
                }
                image.Save("build/samples.png",ImageFormat.Png);
            }
        }
        private static void HeadStudy()
        {
            const int width=1200,rowHeight=405;
            using(var image=new Bitmap(width,2*rowHeight))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                for(int row=0;row<2;row++)
                {
                    var crop=new Rectangle(0,row*rowHeight,width,rowHeight);
                    GraphicsState saved=g.Save();
                    g.SetClip(crop);
                    using(var light=new LinearGradientBrush(crop,Paint.C(row==0?0xfff6e1:0xfff3ee),
                        Paint.C(row==0?0xecd7bb:0xf1d6ce),20))g.FillRectangle(light,crop);
                    for(int side=-1;side<=1;side++)
                    {
                        Pose p=Motion.Sample(Act.Watch,0,0,side,0,side,0,0,0);
                        DrawAnimal(g,row==0?boy:girl,600+side*390,row*rowHeight+(row==0?524:502),2.455f,Act.Watch,0,p);
                    }
                    g.Restore(saved);
                }
                image.Save("Preview/Angles.png",ImageFormat.Png);
            }
        }

        private static void Sizes()
        {
            using(var image=new Bitmap(936,636))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfff5e2));
                using(var dark=new SolidBrush(Paint.C(0x263043)))g.FillRectangle(dark,0,318,936,318);
                for(int i=0;i<8;i++)
                {
                    float scale=Options.Heights[i%4]/200f;
                    DrawAnimal(g,i<4?boy:girl,117+i%4*234,298+i/4*318,scale,Act.Watch,0,new Pose{Settle=1});
                }
                image.Save("build/smiles-sizes.png",ImageFormat.Png);
            }
        }

        private static void Expressions()
        {
            float[] times={0,.21f,.44f,.78f,.88f,1.08f,1.23f,1.49f,2.07f,2.23f,2.36f,2.51f};
            using(var image=new Bitmap(1392,1280))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xf1ebdf));
                for(int i=0;i<times.Length*2;i++)
                {
                    float t=times[i/2];
                    Pose p=Motion.Sample(Act.Pat,t,t,0,0,0,0,0,0);
                    DrawAnimal(g,i%2==0?boy:girl,116+i%6*232,308+i/6*320,1.47f,Act.Watch,t,p);
                }
                image.Save("build/expressions.png",ImageFormat.Png);
            }
        }
        private static void Directions()
        {
            using(var image=new Bitmap(1360,824))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xf1ebdf));
                for(int i=0;i<32;i++)
                {
                    float u=i*Mathx.Tau/16;
                    float x=Mathx.Sin(u),y=Mathx.Cos(u);
                    Pose p=Motion.Sample(Act.Watch,0,0,x,y,x,y,0,0);
                    DrawAnimal(g,i<16?boy:girl,85+i%8*170,203+i/8*206,.97f,Act.Watch,0,p);
                }
                image.Save("build/directions.png",ImageFormat.Png);
            }
        }
        // Both directions through the quarter-turns, including the frame
        // before and the frame after the costume changes.
        private static void SwitchStudy()
        {
            float[] times={.07f,.25f,.31f,.35f,.40f,.46f,.58f,.61f,.73f,.79f,.84f,.88f,.94f,1.12f};
            using(var image=new Bitmap(7*218,4*300))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfff4e1));
                for(int j=0;j<2;j++)
                for(int i=0;i<times.Length;i++)
                {
                    float t=times[i];
                    Pose p=Motion.Sample(Act.Change,t,t,0,0,0,0,0,0);
                    bool female=(j==1)^(t>=Motion.ChangeAt);
                    DrawAnimal(g,female?girl:boy,109+218*(i%7),284+300*(j*2+i/7),1.20f,Act.Change,t,p);
                }
                image.Save("build/switch.png",ImageFormat.Png);
            }
            int[] views={0,30,50,67,80,90};
            using(var image=new Bitmap(6*276,2*328))
            using(var g=Graphics.FromImage(image))
            {
                Paint.Smooth(g);
                g.Clear(Paint.C(0xfff4e1));
                for(int j=0;j<2;j++)
                {
                    var clip=g.Save();
                    g.SetClip(new Rectangle(0,j*328,image.Width,328));
                    for(int i=0;i<views.Length;i++)
                    {
                        var p=new Pose{Turn=views[i],Smile=.10f};
                        DrawAnimal(g,j==1?girl:boy,128+i*276,399+j*328,1.87f,Act.Watch,0,p);
                    }
                    g.Restore(clip);
                }
                image.Save("build/profile.png",ImageFormat.Png);
            }
        }
        private static void ExpressionStudy()
        {
            const int width=1280,height=854;
            using(var image=new Bitmap(width,height))
            using(var g=Graphics.FromImage(image))
            using(var light=new LinearGradientBrush(new Rectangle(0,0,width,height),Paint.C(0xfff6e0),Paint.C(0xf3ddca),24))
            {
                Paint.Smooth(g);
                g.FillRectangle(light,0,0,width,height);
                for(int j=0;j<2;j++)
                for(int i=0;i<3;i++)
                {
                    Act act=i==0?Act.Watch:i==1?Act.Laugh:Act.Cry;
                    float t=i==0?0:i==1?.97f:1.47f;
                    Pose p=Motion.Sample(act,t,t,0,0,0,0,0,0);
                    DrawAnimal(g,j==0?boy:girl,218+416*i,389+418*j,1.76f,act,t,p);
                }
                image.Save("Preview/Expressions.png",ImageFormat.Png);
            }
            using(var image=new Bitmap(1190,400))
            using(var g=Graphics.FromImage(image))
            using(var r=new Raster(238,200,6.45f,104,2))
            {
                g.Clear(Paint.C(0xfffaea));
                for(int j=0;j<2;j++)
                for(int i=0;i<5;i++)
                {
                    bool female=j==1;
                    Pose p=new Pose{Smile=new[]{0,.63f,.80f,1,1}[i]};
                    if(i==4)p.Tilt=13.8f;
                    Frame f=Frame.I.RZ(p.Tilt);
                    if(female)f=f.Size(.875f,.872f,.89f);
                    f.O=f.Direction(new V(0,-Sculpt.SmileY(female),0));
                    var skull=new Sculpt(female);
                    r.Clear();r.Target=Hit.Cheek;
                    r.Draw(skull.Head,f,0xffffff);
                    r.Mouth(f,female,p);r.Resolve();
                    g.DrawImageUnscaled(r.Image,238*i,200*j);
                }
                image.Save("build/teeth.png",ImageFormat.Png);
            }
        }
        private static void Planner(Portraits portraits)
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            var engine=new ReminderEngine(null,24);
            var tomorrow=DateTime.Today.AddDays(1);
            engine.Book.Items.Add(new Appointment{Title="上午的项目沟通",Start=tomorrow.AddHours(10),Pattern=Repeat.Weekdays});
            engine.Book.Items.Add(new Appointment{Title="整理读书笔记",Start=tomorrow.AddHours(16)});
            engine.Book.Items.Add(new Appointment{Title="去公园散步",Start=tomorrow.AddHours(19),Pattern=Repeat.Daily});
            using(var planner=new PlannerForm(engine,portraits,true,Point.Empty,delegate{}))
            {
                var handle=planner.Handle;
                foreach(System.Windows.Forms.Control control in planner.Controls)
                {
                    handle=control.Handle;
                    foreach(System.Windows.Forms.Control part in control.Controls)handle=part.Handle;
                    control.PerformLayout();
                }
                planner.PerformLayout();
                planner.Controls["title"].Text="和噜噜的橘子茶会";
                ((System.Windows.Forms.DateTimePicker)planner.Controls["date"]).Value=tomorrow;
                ((System.Windows.Forms.DateTimePicker)planner.Controls["start"]).Value=tomorrow.AddHours(15);
                using(var bmp=new Bitmap(planner.Width,planner.Height))
                {
                    planner.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                    Rectangle client=new Rectangle(planner.PointToScreen(Point.Empty)-new Size(planner.Location),planner.ClientSize);
                    using(var shot=bmp.Clone(client,bmp.PixelFormat))
                    {
                        // With a hidden parent, Windows paints the combobox
                        // frame but omits its selected text from WM_PRINT.
                        var repeat=(System.Windows.Forms.ComboBox)planner.Controls["repeat"];
                        using(var g=Graphics.FromImage(shot))
                            System.Windows.Forms.TextRenderer.DrawText(g,repeat.GetItemText(repeat.SelectedItem),
                                repeat.Font,repeat.Bounds,repeat.ForeColor,
                                System.Windows.Forms.TextFormatFlags.Left|System.Windows.Forms.TextFormatFlags.VerticalCenter);
                        shot.Save("Preview/Planner.png",ImageFormat.Png);
                    }
                }
            }
            for(int i=0;i<4;i++)
            {
                bool female=i%2==0;
                var n=engine.Example((ReminderKind)i,DateTime.Today.AddHours(14).AddMinutes(57));
                if(i==0){n.Title="和噜噜的橘子茶会";n.Trick=Act.Dance;}
                using(var scene=new NoticeScene(n,female?girl:boy,female,new Point(300,718),
                    new Rectangle(0,0,705,780),1.5f,1.27f,false))
                using(var canvas=new Bitmap(scene.Width,scene.Height,PixelFormat.Format32bppPArgb))
                {
                    scene.Draw(canvas,i==0?3.47f:.95f);
                    canvas.Save("build/reminder"+i+".png",ImageFormat.Png);
                }
            }
        }
        [STAThread]
        private static void Main(string[] args)
        {
            Directory.CreateDirectory("build");
            if(args.Length>0 && args[0]=="setup"){SetupBanner();return;}
            if(args.Length>0 && args[0]=="faces"){HeadStudy();return;}
            if(args.Length>0 && args[0]=="switch"){SwitchStudy();return;}
            using(var faces=new Portraits(boy,girl))
            {
                Icon(faces);
                if(args.Length>0&&args[0]=="icon")return;
                Directory.CreateDirectory("Preview");
                Panel(faces);
                if(args.Length>0&&args[0]=="panel")return;
                Outfits();
                Rotation();
                FittingRoom();
                PaletteReview();
                Collection();
                if(args.Length>0&&args[0]=="outfits")return;
                ExpressionStudy();
                if(args.Length>0&&args[0]=="expressions")return;
                Planner(faces);
                if(args.Length>0&&args[0]=="reminders")return;
                Hero();HeadStudy();Samples();Directions();Expressions();Sizes();
            }
        }
    }
}
