using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckStudio()
        {
            CheckSavedLooks();
            CheckMaterials();
            CheckStudioSmile();
            Options o=new Options{Girl=true,GirlSkin=Outfit.Rain};
            bool permit=true;
            using(var faces=new Portraits(new Model(false),new Model(true,o.Skin)))
            using(var room=new Studio(o,faces,(d,remove)=>permit&&o.CommitDesign(d,remove,null),1))
            {
                Check(room.Selected==Dye.Top&&room.Style==Outfit.Rain&&room.Standing,"editor uses the worn cut");
                Check(room.Edit(Tool.Red,"23")&&room.Edit(Tool.Green,"0")&&room.Edit(Tool.Blue,"255")&&
                    room.ColorValue==0x1700ff&&room.FieldText(Tool.Hex)=="#1700FF","independent RGB fields");
                Check(!room.Edit(Tool.Hex,"#12xyz9")&&!room.Edit(Tool.Green,"-2")&&
                    !room.Edit(Tool.Blue,"256")&&!room.Edit(Tool.Name,"   ")&&room.ColorValue==0x1700ff,
                    "invalid inputs keep the draft intact");
                room.Click(Tool.Original);
                Check(room.Recipe[Dye.Top]==-1,"original is the untouched fabric");
                room.Click(Tool.Soft);
                int soft=room.ColorValue;
                room.Click(Tool.Bright);
                Check(soft!=room.ColorValue&&o.Worn(true)==null,"trial schemes apply to drafts only");
                room.Click(Tool.Original);
                Point boot=FindPart(room,Dye.Boot);
                room.Move(boot.X,boot.Y);
                Check(room.Pointed==Dye.Boot&&room.Selected==Dye.Top,"indicate the fabric without changing selection");
                room.Move(0,0);
                Check(room.Pointed==Dye.None,"clear the fabric hint away from the model");
                room.Down(boot.X,boot.Y);room.Up(boot.X,boot.Y);
                Check(room.Selected==Dye.Boot,"visible garment picks the boots");
                int original=room.ColorValue;
                Rectangle slide=room.Box(Tool.SlideR);
                room.Down(slide.X,slide.Y+8);room.Move(slide.Right-1,slide.Y+8);room.Up(slide.Right-1,slide.Y+8);
                Check(room.ColorValue>>16==255,"full range slider");
                room.Undo();
                Check(room.ColorValue==original,"a slider drag undoes in one step");
                Check(room.Edit(Tool.Hex,"#4567AB")&&room.Edit(Tool.Name,"蓝莓雨靴"),"edit name and colour");
                room.Down(417,175);room.Move(610,173);room.Up(610,173);
                Check(Math.Abs(room.Turn)>160&&room.Selected==Dye.Boot,"drag rotates without picking");
                room.Click(Tool.Boy);
                room.Click(Tool.Girl);
                Check(room.Recipe.Name=="蓝莓雨靴"&&room.ColorValue==0x4567ab,"switching roles keeps draft");
                permit=false;
                Check(!room.Save(false,false)&&room.Recipe.Id==0&&o.Worn(true)==null,"failed save stays editable");
                permit=true;
                Check(room.Save(false,false)&&room.Recipe.Id>0&&o.Worn(true)[Dye.Boot]==0x4567ab,
                    "save and equip");
                int key=room.Recipe.Id;
                room.Edit(Tool.Hex,"#001234");
                Check(o.Worn(true)[Dye.Boot]==0x4567ab,"editing a copy leaves the live recipe alone");
                room.Click(Tool.Copy);
                Check(o.LookCount(true)==20&&room.Recipe.Id!=key&&o.Custom(true,18).Name!=room.Recipe.Name,
                    "save as a separate design");
                room.Edit(Tool.Name,"湖水蓝");
                room.Click(Tool.Save);
                Check(o.LookCount(true)==20&&o.Worn(true).Name=="湖水蓝","update does not duplicate");
                room.Click(Tool.Delete);room.Click(Tool.Cancel);
                Check(o.LookCount(true)==20,"cancel deletion");
                room.Click(Tool.Delete);room.Click(Tool.Confirm);
                Check(o.LookCount(true)==19&&o.Worn(true)==null&&room.Style==Outfit.Rain,"remove only one custom");
                room.SelectLook(true,Outfit.School);
                room.Rotate(0,0);room.SelectArea(Dye.Pocket,true);
                Point pocket=FindPart(room,Dye.Pocket);
                Check(room.Turn==180&&room.Region(pocket.X,pocket.Y)==Dye.Pocket,"rear pocket is revealed");
                room.Click(Tool.Sit);
                room.SelectArea(Dye.Button,true);
                Check(room.Turn==0&&!room.Standing,"front buttons turn to front without changing pose");
                room.DyeSelected(0x257854);
                room.Click(Tool.Boy);room.RequestClose();
                Check(!room.Closed,"protect pending edits on the other role");
                room.Click(Tool.Confirm);
                Check(room.Closed,"explicit confirmation discards unsaved changes");
            }
        }

        private static void CheckStudioSmile()
        {
            var options=new Options{BoySkin=Outfit.Pajamas};
            using(var faces=new Portraits(new Model(false,Outfit.Pajamas),new Model(true)))
            using(var room=new Studio(options,faces,(d,remove)=>options.CommitDesign(d,remove,null),1))
            using(var image=new Bitmap(Studio.Width,Studio.Height))
            {
                foreach(int style in new[]{Outfit.Pajamas,Outfit.Classic})
                {
                    room.SelectLook(false,style);
                    foreach(Tool pose in new[]{Tool.Stand,Tool.Sit})
                    {
                        room.Click(pose);
                        using(var g=Graphics.FromImage(image))room.Draw(g);
                        int middle=Studio.Stage.Left+Studio.Stage.Width/2;
                        int y0=room.Standing?268:290;
                        CheckClosedSmile(image,middle,y0,42);
                    }
                }
                var custom=new SkinDesign(false,Outfit.Pajamas);
                custom[Dye.Top]=0x78bbd0;
                foreach(var design in new SkinDesign[]{null,custom})
                {
                    Bitmap desktop=faces.Look(false,Outfit.Pajamas,design);
                    Bitmap studio=faces.Look(false,Outfit.Pajamas,design,true);
                    CheckClosedSmile(studio,studio.Width/2,107,32);
                    Check(desktop.GetPixel(desktop.Width/2,125).R<130,"studio does not replace wardrobe expression");
                    faces.SetSmileSize(130);
                    Check(!ReferenceEquals(desktop,faces.Look(false,Outfit.Pajamas,design))&&
                        ReferenceEquals(studio,faces.Look(false,Outfit.Pajamas,design,true)),
                        "only wardrobe thumbnails are rebuilt when smile size changes");
                    faces.SetSmileSize(100);
                }
            }
        }
        private static void CheckClosedSmile(Bitmap image,int x,int y0,int height,int maxLine=5)
        {
            int lip=0;
            bool tooth=false;
            for(int y=y0;y<y0+height;y++)
            {
                Color c=image.GetPixel(x,y);
                if(c.R<210)lip++;
                if(c.B>155)tooth=true;
            }
            Check(!tooth&&lip>=1&&lip<=maxLine,"single closed smile, lip pixels="+lip+" teeth="+tooth);
        }

        private static Point FindPart(Studio room,Dye part)
        {
            Rectangle r=Studio.Stage;
            for(int y=r.Top+1;y<r.Bottom-1;y++)
            for(int x=r.Left+1;x<r.Right-1;x++)
                if(room.Region(x,y)==part&&room.Region(x-1,y)==part&&room.Region(x+1,y)==part&&
                    room.Region(x,y-1)==part&&room.Region(x,y+1)==part)return new Point(x,y);
            throw new InvalidOperationException("Not visible "+part);
        }
        private static void CheckSavedLooks()
        {
            string path=Path.GetFullPath("build/test-dye.ini");
            var o=new Options{Girl=true,BoySkin=Outfit.Marine};
            var girl=new SkinDesign(true,Outfit.School){Name="春天 | 背包"};
            girl[Dye.Strap]=0x002244;girl[Dye.Bag]=0xffffff;girl[Dye.Pocket]=0;
            Check(o.CommitDesign(girl,false,path),"write a saved design");
            var boy=new SkinDesign(false,Outfit.OrangeShorts){Name="海边"};
            boy[Dye.Bottom]=0x012345;
            Check(o.CommitDesign(boy,false,path),"save the other character");
            o=Options.Read(path);
            Check(!o.Girl&&o.Skin==Outfit.OrangeShorts&&o.SelectedLook(true)==18&&
                o.Worn(true).Matches(girl)&&o.Worn(false).Matches(boy),"restore roles, names and RGB after restart");
            int id=o.Worn(false).Id;
            Check(!o.CommitDesign(girl,false,Path.Combine(path,"bad.ini"))&&o.Worn(false).Id==id&&
                !o.Girl&&o.LookCount(true)==19,"atomic save rolls back selection and list on failure");
            o.Wear(Outfit.OrangeShorts);
            Check(o.Worn(false)==null&&o.SelectedLook(true)==18,"base card with same cut removes dye for one role");
            o.Girl=true;
            for(int i=0;i<16;i++)
            {
                girl.Name="第二套 "+i;
                Check(o.CommitDesign(girl,false,null),"append custom "+i);
            }
            var list=new WardrobeList{Preferences=o};
            int last=o.LookCount(true)-1;
            Choice c=list.Navigate(true,Choice.Skin0,0,last);
            Rectangle card=WardrobeList.Card(last,list.Offset);
            Check(WardrobeList.IsCard(c)&&WardrobeList.Index(c)==last&&WardrobeList.View.Contains(card)&&
                PanelArt.Pick(card.Left+40,card.Top+40,Choice.Skins,true,list.Offset,last+1)==c&&
                WardrobeList.Thumb(true,list.Offset,last+1).Bottom==WardrobeList.View.Bottom,
                "custom cards scroll, pick and navigate like built-in looks");
            int finalId=o.Worn(true).Id;
            Check(o.CommitDesign(o.Custom(true,18),true,null)&&o.SelectedLook(true)==last-1&&
                o.Worn(true).Id==finalId,"deleting an earlier card never shifts the selected design");
            list.Clamp(false);
            Check(list.Offset==WardrobeList.Limit(false,19),"switching to a shorter list clamps scroll");
            Check(PanelArt.Pick(234,557,Choice.Skins,true)==Choice.Studio&&
                PanelArt.Pick(234,557,Choice.Play,true)!=Choice.Studio,"studio only appears in wardrobe");
            File.AppendAllText(path,"\ndesign=1|1|9|%%%bad\ndesign=2|1|9|AA==\ngirlDesign=40210\n");
            o=Options.Read(path);
            Check(o.LookCount(true)==19&&o.Worn(true)==null&&o.Worn(false).Matches(boy),"ignore corrupt and orphaned designs");
        }

        private static void CheckMaterials()
        {
            using(var r=new Raster(308,410,1.85f,395,2){Picking=true})
            foreach(bool girl in new[]{false,true})
            {
                var actor=new Model(girl);
                for(int i=0;i<Options.SkinCount(girl);i++)
                {
                    actor.Skin=i;
                    var pixels=new int[(int)Dye.Count];
                    foreach(int turn in new[]{0,90,180,270})
                    {
                        Pose p=new Pose();ViewRotation.Inspect(ref p,girl,turn,0,1);
                        actor.Render(r,p);
                        for(int y=0;y<r.Height;y++)
                        for(int x=0;x<r.Width;x++)pixels[(int)r.RegionAt(x,y)]++;
                        if(turn==0&&i==Outfit.School)
                            Check(pixels[(int)Dye.Pocket]==0,"the backpack pocket cannot be picked through the chest");
                        if(girl&&Outfit.IsCollection(true,i))
                        {
                            CheckBonnetLayers(r,turn);
                            if(turn==0)
                            {
                                CheckBonnetLight(r,actor.FaceCenter);
                                if(i==Outfit.Overalls)CheckDaisyShoulders(r,actor.MouthCenter);
                            }
                        }
                        if(i==Outfit.Scarf)
                        {
                            if(turn==0)Check(pixels[(int)Dye.Pocket]>450,"pocket accessible between the scarf ends");
                            if(turn==90||turn==270)CheckScarfProfile(r);
                        }
                        if(turn==0&&girl&&i==Outfit.Rain)CheckRecolor(r,i);
                    }
                    Check(actor.Palette.Parts.Count>0&&actor.Palette.Parts.Count<=15,"visible swatch grid "+i);
                    var distinct=new HashSet<Dye>();
                    foreach(Swatch part in actor.Palette.Parts)
                        Check(distinct.Add(part.Area)&&pixels[(int)part.Area]>9,
                            "reachable material "+girl+" "+i+" "+part.Area);
                    if(girl&&i==Outfit.Overalls)
                    {
                        actor.Render(r,new Pose{Smile=ViewRotation.PreviewSmile});
                        CheckBonnetLight(r,actor.FaceCenter);
                        CheckDaisyShoulders(r,actor.MouthCenter);
                    }
                }
            }
        }
        // From the side, the sleeve cap should sit underneath the scarf.
        private static void CheckScarfProfile(Raster r)
        {
            for(int x=r.Width/2-32;x<=r.Width/2+32;x+=4)
            {
                int height=0;
                for(int y=0;y<r.Height;y++)
                {
                    Dye part=r.RegionAt(x,y);
                    if(part==Dye.Scarf||part==Dye.Stripe)height++;
                }
                Check(height>=8,"knitted roll continues over the shoulder");
            }
        }
        private static void CheckDaisyShoulders(Raster r,PointF mouth)
        {
            // The sleeve slopes out below the cheek, leaving both the cuff
            // and hand accessible on each side of the seated or standing dress.
            int cx=(int)mouth.X,y=(int)(mouth.Y+25*r.Scale);
            foreach(int side in new[]{-1,1})
            {
                int cheek=0,shoulder=0,sleeve=0;
                for(int offset=0;offset<r.Width/2;offset++)
                {
                    int x=cx+side*offset;
                    if(r.At(x,(int)mouth.Y)==Hit.Cheek)cheek=offset;
                    if(r.At(x,y)!=Hit.None)shoulder=offset;
                    if(r.RegionAt(x,y)==Dye.Sleeve)sleeve++;
                }
                Check(shoulder<cheek&&sleeve>12*r.Scale,"rounded puff sleeve inside the cheek silhouette");
                bool cuff=false;
                for(int row=y;row<mouth.Y+50*r.Scale;row++)
                    if(r.RegionAt(cx+side*(int)(39*r.Scale),row)==Dye.Cuff)cuff=true;
                Check(cuff,"scalloped cuff stays visible above the hand");
                Check(r.At(cx+side*(int)(44*r.Scale),(int)(mouth.Y+50*r.Scale))==Hit.Hand,
                    "hand rests clear of the skirt");
            }
        }
        private static void CheckBonnetLight(Raster r,PointF eyes)
        {
            // Sample just inside each fold, clearing the antialiased edge.
            // Both the forehead and temples keep their golden skin colour.
            int center=(int)eyes.X,y=(int)eyes.Y-6;
            foreach(int side in new[]{-1,1})
            {
                int x=center;
                while(x>=0&&x<r.Width&&r.RegionAt(x,y)!=Dye.Ruffle)x+=side;
                Check(r.At(x,y)==Hit.Cheek,"touching the bonnet still pats the head");
                Color temple=r.Image.GetPixel(x-2*side,y);
                Check(temple.R>242&&temple.G>204&&temple.B>96,"no bonnet shadow at temple "+side);
            }
            while(y>0&&r.RegionAt(center,y)!=Dye.Ruffle)y--;
            Color brow=r.Image.GetPixel(center,y+2);
            Check(y>0&&brow.R>250&&brow.G>229&&brow.B>121,"no bonnet shadow across forehead");
        }

        // A single orange disc cannot pass this check. From each angle
        // the cream rim must split the visible orange into two layers,
        // with the leaves above and the fabric cap below.
        private static void CheckBonnetLayers(Raster r,int turn)
        {
            int x=r.Width/2,leaf=0,top=0,lip=0,baseLayer=0,cap=0,ruffle=0;
            for(int y=0;y<r.Height/3;y++)
            {
                Dye cloth=r.RegionAt(x,y);
                if(cloth==Dye.Brim){lip++;continue;}
                if(cloth==Dye.Cap&&baseLayer>0){cap++;continue;}
                if(cloth==Dye.Ruffle&&cap>0){ruffle++;continue;}
                if(r.At(x,y)!=Hit.Orange)continue;
                Color c=r.Image.GetPixel(x,y);
                if(c.G>c.R&&top==0)leaf++;
                if(c.R>c.G+20&&c.G>c.B+10)
                {
                    if(lip==0)top++;
                    else baseLayer++;
                }
            }
            Check(leaf>=3&&top>=4&&lip>=6&&baseLayer>=3&&cap>0&&(turn!=0||ruffle>8),
                "layered sprout, orange, cream brim, orange base and fabric at "+turn);
        }

        private static void CheckRecolor(Raster r,int style)
        {
            var before=new Dictionary<Dye,Color>();
            var points=new Dictionary<Dye,Point>();
            foreach(Dye area in new[]{Dye.None,Dye.Collar,Dye.Boot,Dye.Button,Dye.Top})
                for(int y=4;y<r.Height-4&&!points.ContainsKey(area);y++)
                for(int x=4;x<r.Width-4;x++)
                {
                    if(area==Dye.None&&r.At(x,y)!=Hit.Cheek)continue;
                    if(r.RegionAt(x,y)!=area||r.RegionAt(x+2,y)!=area||r.RegionAt(x-2,y)!=area||
                        r.RegionAt(x,y+2)!=area||r.RegionAt(x,y-2)!=area)continue;
                    points[area]=new Point(x,y);
                    before[area]=r.Image.GetPixel(x,y);break;
                }
            var design=new SkinDesign(true,style);
            design[Dye.Boot]=0xeb3712;
            r.Recolor(design);
            Check(points.Count==5,"face and four regions are visible");
            foreach(var pair in points)
            {
                Dye area=pair.Key;
                Point p=pair.Value;
                Color c=r.Image.GetPixel(p.X,p.Y);
                Check(area==Dye.Boot?c.R>c.B+80:c.ToArgb()==before[area].ToArgb(),
                    "same-blue pieces remain independent "+area);
                Check(r.RegionAt(p.X,p.Y)==area,"dye does not change picking");
            }
            r.Recolor(null);
            Point boot=points[Dye.Boot];
            Check(r.Image.GetPixel(boot.X,boot.Y).ToArgb()==before[Dye.Boot].ToArgb(),"compare exactly restores source");
        }
#if !LULU_LINUX
        private static void LiveStudio()
        {
            var options=new Options{Girl=true,GirlSkin=Outfit.Rain,Talk=false,Walk=false,IdleIndex=3};
            using(var app=new DesktopPet(null,options,true,delegate{return Point.Empty;}))
            {
                Pump(165);
                app.ShowPanel(app.Position);Pump(150);
                ClickPanel(191,217);
                ClickPanel(230,557);
                StudioWindow window=app.FittingRoom;
                Check(window!=null&&window.Visible&&!app.PanelVisible,"open fitting room from wardrobe");
                Studio room=window.Room;
                Action<int,int,int> send=delegate(int msg,int x,int y)
                {
                    // Aim at the centre of each logical pixel, including at 125% and 150% DPI.
                    x=(int)((x+.5)*window.Density);y=(int)((y+.5)*window.Density);
                    SendMessage(window.Handle,msg,(IntPtr)(msg==0x202?0:1),(IntPtr)((y<<16)|(x&65535)));
                };
                Action<int,int> click=delegate(int x,int y){send(0x201,x,y);send(0x202,x,y);Pump(40);};
                Action<Tool> use=delegate(Tool t)
                {
                    Rectangle r=room.Box(t);
                    click(r.X+r.Width/2,r.Y+r.Height/2);
                };
                Action<Tool,string> edit=delegate(Tool field,string text)
                {
                    use(field);
                    Check(window.Controls.Count==1&&window.Controls[0] is TextBox,"native text editor "+field);
                    ((TextBox)window.Controls[0]).Text=text;
                    var key=Message.Create(window.Handle,0x100,(IntPtr)Keys.Return,IntPtr.Zero);
                    Check(window.PreProcessMessage(ref key),"confirm field "+field);
                };
                Point boot=FindPart(room,Dye.Boot);
                click(boot.X,boot.Y);
                Check(room.Selected==Dye.Boot,"pick visible boot on the rendered model");
                edit(Tool.Red,"218");edit(Tool.Green,"59");edit(Tool.Blue,"122");
                Check(room.ColorValue==0xda3b7a,"live RGB channel edits");
                Rectangle slider=room.Box(Tool.SlideG);
                send(0x201,slider.X,slider.Y+12);
                send(0x200,slider.Right-1,slider.Y+12);
                send(0x202,slider.Right-1,slider.Y+12);Pump(75);
                Check(room.ColorValue==0xdaff7a,"drag native slider");
                use(Tool.Undo);
                Check(room.ColorValue==0xda3b7a,"native undo");
                edit(Tool.Hex,"#CE5171");
                edit(Tool.Name,"小莓雨靴");
                send(0x201,405,230);send(0x200,594,231);send(0x202,594,231);Pump(65);
                Check(Math.Abs(room.Turn)>165&&room.Selected==Dye.Boot,"live rotation keeps region selected");
                Rectangle compare=room.Box(Tool.Compare);
                send(0x201,compare.X+5,compare.Y+5);Pump(40);
                Check(room.Comparing,"hold for comparison");
                send(0x202,compare.X+5,compare.Y+5);
                Check(!room.Comparing&&room.ColorValue==0xce5171,"release restores the draft");
                use(Tool.Save);
                Check(options.Worn(true)!=null&&options.Worn(true).Name=="小莓雨靴"&&
                    options.Worn(true)[Dye.Boot]==0xce5171&&options.SelectedLook(true)==18,"save and wear a card");
                bool worn=false;
                for(int y=0;y<app.Image.Height;y++)
                for(int x=0;x<app.Image.Width;x++)
                    if(app.Image.RegionAt(x,y)==Dye.Boot&&app.Image.Image.GetPixel(x,y).R>160)worn=true;
                Check(worn,"desktop pet wears the actual custom boot");
                use(Tool.Close);
                Check(window.IsDisposed&&app.FittingRoom==null,"close after save and release the editor");
                app.ShowPanel(app.Position);Pump(120);
                ClickPanel(191,217);
                ClickPanel(255,387);
                Check(options.GirlSkin==Outfit.Rain&&options.Worn(true)==null,"revert to the built-in raincoat");
                ClickPanel(61,490);
                Check(app.PanelVisible&&options.Worn(true)!=null,"custom card stays in the scrolling list");
                ClickPanel(230,557);
                window=app.FittingRoom;room=window.Room;
                Check(room.Recipe.Name=="小莓雨靴","reopen the saved card");
                use(Tool.Boy);use(Tool.Girl);
                use(Tool.Copy);
                Check(options.LookCount(true)==20,"save as from the application");
                use(Tool.Delete);use(Tool.Confirm);
                Check(options.LookCount(true)==19,"delete copy keeps first card");
                use(Tool.Bright);
                use(Tool.Close);
                Check(window.Visible,"dirty close prompts");
                use(Tool.Cancel);use(Tool.Close);use(Tool.Confirm);
                Check(window.IsDisposed&&app.FittingRoom==null,"discard confirmed and release the editor");
            }
        }
#endif
    }
}
