using System;
using System.Drawing;

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckExpressions()
        {
            var opacity=new PetVisibility();
            for(int i=0;i<25;i++)opacity.Update(i*.04,false,Act.Watch,0,false);
            Check(opacity.Alpha==128,"idle is half transparent");
            for(int i=25;i<74;i++)opacity.Update(i*.04,true,Act.Watch,0,false);
            Check(opacity.Alpha==128,"just passing for 1.92 s");
            opacity.Update(2.96,false,Act.Watch,0,false);
            for(int i=75;i<125;i++)opacity.Update(i*.04,true,Act.Watch,0,false);
            Check(opacity.Alpha==128,"two short visits do not add up");
            byte old=opacity.Alpha;
            for(int i=125;i<=135;i++)
            {
                opacity.Update(i*.04,true,Act.Watch,0,false);
                Check(opacity.Alpha>=old,"smooth reveal");
                old=opacity.Alpha;
            }
            var pose=new Pose();
            opacity.Greet(ref pose,5.4);
            Check(opacity.Alpha==255&&pose.Smile>.7f,"dwell reveals smile and opaque pet");
            for(int i=136;i<=150;i++)
            {
                opacity.Update(i*.04,false,Act.Watch,0,false);
                Check(opacity.Alpha<=old,"smooth fade out");
                old=opacity.Alpha;
            }
            Check(opacity.Alpha==128&&opacity.Greeting==0,"back to idle");
            opacity.Update(6.08,false,Act.Watch,0,true);
            Check(opacity.Alpha==255,"press bypasses hover delay");
            foreach(Act action in Enum.GetValues(typeof(Act)))
            {
                if(action==Act.Watch)continue;
                opacity.Update(7,false,action,.5f,false);
                Check(opacity.Alpha==255,"visible during "+action);
            }
            var b=new Behavior(52);
            b.Perform(Act.Cry,0);
            var p=b.Tick(1,0,0,0,0,0);
            Check(p.Sad>.99f&&p.Smile<.01f&&p.Blink>.98f,"crying pose");
            b.Touch(Hit.Cheek,false,1.4);
            Check(b.Action==Act.Heart&&b.Tick(1.7,0,0,0,0,0).Sad==0,"comforting click");
            b.Perform(Act.Laugh,4);
            Check(b.Tick(4.78,0,0,0,0,0).Smile>=.79f,"toothy laugh");
            Check(PanelArt.Pick(42,156)==Choice.Laugh&&PanelArt.Pick(89,156)==Choice.Cry,"expression buttons");
            foreach(bool female in new[]{false,true})CheckExpressionArt(female);
            CheckIncisorSize();
            CheckSmileSizes();
        }
        private static Size SmileBounds(Raster r,PointF centre)
        {
            int cx=(int)centre.X,cy=(int)centre.Y;
            int dx=(int)(22*r.Scale),dy=(int)(13*r.Scale);
            int left=r.Width,right=0,top=r.Height,bottom=0;
            for(int y=cy-dy;y<=cy+dy;y++)
            for(int x=cx-dx;x<=cx+dx;x++)
            {
                Color c=r.Image.GetPixel(x,y);
                if(c.R>=205||c.A<200)continue;
                left=Math.Min(left,x);right=Math.Max(right,x);
                top=Math.Min(top,y);bottom=Math.Max(bottom,y);
            }
            Check(left<cx&&right>cx&&bottom>=top,"smile remains on the muzzle");
            return new Size(right-left+1,bottom-top+1);
        }
        private static void CheckSmileSizes()
        {
            using(var r=new Raster(236,310,5,670,2))
            foreach(bool girl in new[]{false,true})
            {
                var older=new Model(girl,Outfit.Classic);
                var newer=new Model(girl,Outfit.School);
                foreach(float stand in new[]{0f,1f})
                {
                    Pose p=new Pose();
                    ViewRotation.Inspect(ref p,girl,0,0,stand);
                    Size previous=Size.Empty,teeth=Size.Empty;
                    foreach(int percent in new[]{70,100,130})
                    {
                        Size reference=Size.Empty;
                        foreach(var actor in new[]{older,newer})
                        {
                            actor.SmileSize=percent;
                            p.Smile=ViewRotation.PreviewSmile;
                            actor.Render(r,p);
                            CheckClosedSmile(r.Image,(int)actor.MouthCenter.X,(int)actor.MouthCenter.Y-28,55,(int)(2*r.Scale));
                            p.Smile=1;
                            actor.Render(r,p);
                            Size bounds=SmileBounds(r,actor.MouthCenter);
                            if(reference.IsEmpty)reference=bounds;
                            else Check(Math.Abs(bounds.Width-reference.Width)<=1&&Math.Abs(bounds.Height-reference.Height)<=1,
                                "matching jaw across outfits at "+percent+"%: "+bounds+" vs "+reference);
                        }
                        Check(reference.Width>previous.Width&&reference.Height>previous.Height,"both smile axes grow");
                        previous=reference;
                        Size current=MeasureIncisors(r,newer,girl,stand,1);
                        if(teeth.IsEmpty)teeth=current;
                        Check(Math.Abs(current.Width-teeth.Width)<=1&&Math.Abs(current.Height-teeth.Height)<=1,
                            "smile size leaves incisors alone "+girl+" "+stand+" "+percent+" "+current+" vs "+teeth);
                    }
                }
            }
        }
        private static void CheckIncisorSize()
        {
            // Render through both head transforms, seated and standing.
            var lumei=new Model(true,Outfit.Overalls);
            var luluLooks=new[]{new Model(false,Outfit.Pajamas),new Model(false,Outfit.Classic)};
            using(var r=new Raster(180,320,6,810,2))
            foreach(float stand in new[]{0f,1f})
            foreach(float smile in new[]{.81f,1f})
            {
                Size reference=MeasureIncisors(r,lumei,true,stand,smile);
                foreach(Model boy in luluLooks)
                {
                    Size pair=MeasureIncisors(r,boy,false,stand,smile);
                    Check(Math.Abs(pair.Width-reference.Width)<=1&&Math.Abs(pair.Height-reference.Height)<=1,
                        "matching front teeth at stand="+stand+" smile="+smile+" skin="+boy.Skin);
                }
            }
        }
        private static Size MeasureIncisors(Raster r,Model actor,bool girl,float stand,float smile)
        {
            Pose p=new Pose();
            ViewRotation.Inspect(ref p,girl,0,0,stand);
            p.Smile=smile;
            actor.Render(r,p);
            int cx=(int)actor.MouthCenter.X,cy=(int)actor.MouthCenter.Y;
            int left=r.Width,right=0,top=r.Height,bottom=0;
            for(int y=cy-80;y<cy+12;y++)
            for(int x=cx-75;x<cx+75;x++)
            {
                Color c=r.Image.GetPixel(x,y);
                if(c.R<220||c.G<185||c.B<161)continue;
                left=Math.Min(left,x);right=Math.Max(right,x);
                top=Math.Min(top,y);bottom=Math.Max(bottom,y);
            }
            Check(left<cx-5&&right>cx+5&&bottom>top+3,"two visible incisors");
            int middle=(top+bottom)/2;
            Color seam=r.Image.GetPixel(cx,middle);
            Check(seam.G>130&&seam.G<218&&r.Image.GetPixel(cx,bottom-1).R<130,
                "soft seam and small gap between rounded tips");
            foreach(int side in new[]{-1,1})
                Check(r.Image.GetPixel(cx+5*side,middle).G>225,"ivory beside the narrow seam");
            return new Size(right-left+1,bottom-top+1);
        }
        private static void CheckExpressionArt(bool female)
        {
            var skull=new Sculpt(female);
            var model=new Model(female);
            Frame head=Frame.I.Move(0,-Sculpt.SmileY(female),0);
            using(var r=new Raster(294,184,7,92,2))
            {
                r.Clear();r.Target=Hit.Cheek;
                r.Draw(skull.Head,head,0xffffff);
                r.Mouth(head,female,new Pose{Smile=1});
                r.Resolve();
                foreach(int sign in new[]{-1,1})
                {
                    Color tooth=r.Image.GetPixel(147+sign*18,54);
                    Color edge=r.Image.GetPixel(147+sign*47,54);
                    Color below=r.Image.GetPixel(147+sign*18,90);
                    Check(tooth.R>237&&tooth.G>209&&tooth.B>189,"ivory tooth "+sign+" "+tooth);
                    Check(edge.R<130&&below.R<130,"tooth contained in open mouth");
                }
                Check(r.Image.GetPixel(147,54).G<218,"visible incisor seam");
                Color muzzle=r.Image.GetPixel(248,114);
                Check(muzzle.G>=123&&muzzle.B>=17,"unified orange around lips "+muzzle);
                r.Clear();r.Draw(skull.Head,head,0xffffff);
                r.Mouth(head,female,new Pose{Sad=1,CryTime=1});r.Resolve();
                Check(r.Image.GetPixel(165,69).R<150,"teeth retract when crying");
            }
            foreach(int height in Options.Heights)
            {
                float scale=height/200f;
                using(var r=new Raster((int)(236*scale),(int)(288*scale),scale,273*scale,2))
                {
                    var p=new Pose{Smile=.81f};
                    model.Render(r,p);
                    V pt=Model.HeadFrame(Model.Root(p),female,p).Point(new V(0,Sculpt.SmileY(female)+3,55));
                    PointF pixel=r.Project(pt);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        int bright=0;
                        for(int x=0;x<scale*6;x++)
                        for(int y=-3;y<=3;y++)
                        {
                            Color c=r.Image.GetPixel((int)pixel.X+sign*x,(int)pixel.Y+y);
                            if(c.R>219&&c.G>182&&c.B>145)bright++;
                        }
                        Check(bright>0,"tooth readable at "+height+" for "+(female?"Lumei":"Lulu"));
                    }
                }
            }
            using(var r=new Raster(354,432,1.5f,409,2))
            {
                foreach(float t in new[]{0f,.84f,1.56f,2.24f,3.81f})
                {
                    model.Render(r,Motion.Sample(Act.Cry,t,t,0,0,0,0,0,0));
                    int left=0,right=0;
                    for(int y=130;y<325;y++)
                    for(int x=0;x<r.Width;x++)
                    {
                        if(Math.Abs(x-177)<90)continue;
                        Color c=r.Image.GetPixel(x,y);
                        if(c.B<200||c.B-c.R<60||c.G<144)continue;
                        if(x<177)left++;else right++;
                    }
                    bool visible=t>.1f&&t<3.75f;
                    Check(visible?left>15&&right>15:left+right==0,"tear paths at "+t+" ("+left+","+right+")");
                }
            }
        }
#if !LULU_LINUX
        private static void LiveExpressions(DesktopPet app,Point face,Action<Point> move)
        {
            Point away=app.Position+new Size(400,400);
            Point over=new Point(app.Position.X,app.Position.Y-(int)(122*app.Image.Scale));
            move(away);Pump(3060);
            Check(app.State==Act.Watch&&app.Opacity==128,"native half-transparent idle");
            move(over);Pump(910);
            Check(app.Opacity==128,"quick hover stays dim");
            move(away);Pump(220);move(over);Pump(1650);
            Check(app.Opacity==128,"leaving resets real timer");
            Pump(910);
            Check(app.Opacity==255&&app.State==Act.Watch,"two seconds reveal native window without an action");
            move(away);Pump(640);
            Check(app.Opacity==128,"fade after pointer leaves");
            app.ShowPanel(face);Pump(95);
            ClickPanel(256,218);
            ClickPanel(270,470);
            PetPanel panel=OpenPanel();
            panel.Controls["Transparency"].Text="70";
            ClickPanel(270,503);
            panel.Controls["FadeDelay"].Text="1";
            panel.CheckOutside(new Point(panel.Left-20,panel.Top),false);
            Pump(535);
            Check(!app.PanelVisible&&app.Opacity==255,"native delay after editing");
            Pump(1150);
            Check(app.Opacity==77,"native custom opacity after delay");
            app.ShowPanel(face);Pump(90);
            ClickPanel(256,218);
            ClickPanel(280,440);
            Check(app.Opacity==255,"disabling fade restores a dimmed native layer");
            ClickPanel(280,440);
            ClickPanel(100,503);ClickPanel(168,470);
            Pump(580);
            Check(app.Opacity==128,"slider changes apply without restart");
            ClickPanel(41,155);
            Check(app.State==Act.Laugh&&app.Opacity==255&&!app.PanelVisible,"laugh from panel");
            app.ShowPanel(face);Pump(95);ClickPanel(90,155);
            Check(app.State==Act.Cry&&app.Opacity==255&&!app.PanelVisible,"cry from panel");
            Pump(640);
            app.HandleMouse(0x201,over);app.HandleMouse(0x202,over);
            Check(app.State==Act.Heart,"comfort crying pet on desktop");
        }
#endif
    }
}
