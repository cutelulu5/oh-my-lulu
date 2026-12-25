using System;
using System.Drawing;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckPlay()
        {
            Check(PanelArt.Pick(126,218)==Choice.Play,"play tab");
            foreach(Choice item in new[]{Choice.Feed,Choice.HighFive,Choice.Follow})
            {
                int y=283+(item-Choice.Feed)*77;
                Check(PanelArt.Pick(61,y,Choice.Play)==item&&PanelArt.Pick(276,y,Choice.Play)==item,
                    "whole row is actionable "+item);
                foreach(Choice page in new[]{Choice.Settings,Choice.Skins,Choice.Companion})
                    Check(PanelArt.Pick(90,y,page)!=item,"hidden games cannot be selected");
            }
            CheckGuidedWalk();
            Check(Treat.InReach(0,22)&&Treat.InReach(-27,0)&&!Treat.InReach(21,19)&&!Treat.InReach(0,-40),
                "the drop zone covers the mouth, not the eyes");
            int feeding=0,highFives=0;
            for(int seed=0;seed<100;seed++)
            {
                var passive=new Behavior(seed);
                passive.Tick(30,30,30,50,0,0,false);
                Check(!passive.Inviting,"no invitations through a passive window");
                var idle=new Behavior(seed);
                idle.Tick(30,30,0,50,0,0);
                Check(idle.Action==Act.Watch,"no invitations with idle off");
                idle.Tick(31,31,30,50,0,0);
                if(!idle.Inviting)continue;
                if(idle.Action==Act.Feed)feeding++;else highFives++;
                idle.Tick(32,.1,30,0,0,0);
                Check(idle.Inviting&&!idle.IdleAction,"moving to the target preserves the invitation");
                idle.Touch(idle.Action==Act.Feed?Hit.Orange:Hit.Palm,false,32.4);
                Check(idle.Action==Act.Eat||idle.Action==Act.Clap,"respond to idle invitation");
            }
            Check(feeding>0&&highFives>0,"both idle invitations occur");
            foreach(int sign in new[]{-1,1})
            {
                var b=new Behavior(38);
                for(int i=0;i<13;i++)b.Wave(i*.06,sign*(70+12*i),0,true);
                Check(b.Action==Act.Watch,"a pass by a cheek is not a wave");
                for(int i=0;i<9;i++)b.Wave(1+i*.1,sign*(90+i%2*55),0,false);
                Check(b.Action==Act.Watch,"wave disabled over panel, capture or click-through");
                for(int i=0;i<9;i++)b.Wave(2+i*.1,sign*(90+i%2*55),110,true);
                Check(b.Action==Act.Watch,"work below the pet is ignored");
                for(int i=0;i<4;i++)b.Wave(3+i*.1,sign*(90+i%2*55),5,true);
                Pose invite=b.Tick(3.8,0,30,0,0,0);
                Check(b.Action==Act.HighFive&&invite.Palm==sign,"offer the paw nearest the wave");
                b.Touch(Hit.Palm,false,4);
                Check(b.Action==Act.Clap&&b.Tick(4.45,0,30,0,0,0).Y>14,"palm contact produces a hop");
                b.Tick(6.5,0,30,0,0,0);
                for(int i=0;i<8;i++)b.Wave(7+i*.1,sign*(90+i%2*55),0,true);
                Check(b.Action==Act.Watch,"no back-to-back invitations");
                b.Perform(Act.HighFive,9);b.Touch(Hit.Hand,false,10);
                Check(b.Action==Act.Heart,"ordinary hand keeps its original response");
                b.Perform(Act.Feed,11);b.Touch(Hit.Orange,false,12);
                Check(b.Action==Act.Eat,"tap to feed from the explicit invitation");
                b.MoveFruit(15,new V(12,94,94));
                Pose held=b.Tick(25,0,30,0,0,0);
                Check(b.Action==Act.Offer&&held.Treat.Loose==1&&held.Treat.From.X==12,"fruit waits for release");
                b.DropFruit(26,false);
                Check(b.Action==Act.ReturnFruit&&b.Tick(26.52,0,30,0,0,0).Treat.Loose==0,"miss returns fruit");
                b.Perform(Act.Cuddle,30);
                Pose hug=b.Tick(40,38,30,0,0,0);
                Check(b.Action==Act.Cuddle&&hug.Cup==1&&hug.Blink==1&&hug.Blush==1,"hug waits for release");
            }
            foreach(bool girl in new[]{false,true})
            {
                var actor=new Model(girl);
                foreach(float scale in new[]{.66f,.9f,1.41f})
                using(var r=new Raster(2*(int)Math.Ceiling(118*scale),(int)Math.Ceiling(288*scale),
                    scale,(int)Math.Round(273*scale),2))
                for(int skin=0;skin<Options.SkinCount(girl);skin++)
                {
                    actor.Skin=skin;
                    foreach(int sign in new[]{-1,1})
                    foreach(float t in new[]{.41f,1.75f,4.25f,5.53f})
                    {
                        var p=Motion.Sample(Act.HighFive,t,t,0,0,0,0,0,0,sign);
                        actor.Render(r,p);
                        int x=(int)actor.Palm.X,y=(int)actor.Palm.Y;
                        Check(r.At(x,y)==Hit.Palm&&r.At(x-3,y)==Hit.Palm&&r.At(x+3,y)==Hit.Palm,
                            "visible palm on either side "+girl+" "+skin+" "+scale);
                    }
                    actor.Render(r,Motion.Sample(Act.Feed,.32f,.32f,0,0,0,0,0,0));
                    // The front of a cap can cover the lower half of the fruit.
                    Check(r.At((int)actor.Fruit.X,(int)(actor.Fruit.Y-8*scale))==Hit.Orange,"grab fruit during invitation");
                    var held=Motion.Sample(Act.Offer,.4f,.4f,0,0,0,0,0,0);
                    held.Treat.From=new V(-42,99,94);
                    actor.Render(r,held);
                    Check(r.At((int)(r.Width/2-42*scale),(int)(r.Floor-99*scale))==Hit.Orange,
                        "dragged fruit is in front of the snout");
                    actor.Render(r,Motion.Sample(Act.Eat,.3f,.3f,0,0,0,0,0,0));
                    Check(Math.Abs(actor.Fruit.X-actor.MouthCenter.X)<.001f&&
                        Math.Abs(actor.Fruit.Y-actor.MouthCenter.Y)<.001f,"the bite follows the animated jaw");
                    actor.Render(r,Motion.Sample(Act.Eat,.93f,.93f,0,0,0,0,0,0));
                    Check(r.At((int)actor.Fruit.X,(int)actor.Fruit.Y)!=Hit.Orange,"nothing to grab while chewing");
                    actor.Render(r,Motion.Sample(Act.Eat,2.5f,2.5f,0,0,0,0,0,0));
                    Check(r.At((int)actor.Fruit.X,(int)(actor.Fruit.Y-8*scale))==Hit.Orange,
                        "orange returns to hat "+girl+" "+skin+" "+scale+" "+actor.Fruit);
                }
            }
        }

        private static void CheckGuidedWalk()
        {
            Rectangle area=new Rectangle(-1920,-180,1920,1040);
            var start=new Point(-960,625);
            Check(Stroll.Toward(start,area,1,new Point(-910,518))==null&&
                Stroll.Toward(start,area,1,new Point(30,518))==null,"nearby pointer or another monitor");
            foreach(int sign in new[]{-1,1})
            foreach(float scale in new[]{.66f,.9f,1,1.41f,2.1f})
            {
                Point cursor=start+new Size(sign*680,-129);
                var path=Stroll.Toward(start,area,scale,cursor);
                for(float t=0;t<=path.Duration;t+=.04f)path.Follow(t,cursor,false);
                float gap=sign*(cursor.X-path.End.X)/scale;
                Check(gap>=90&&gap<=135&&path.End.Y==start.Y,"stop beside cursor, gap "+gap);
                var reverse=Stroll.Toward(path.End,area,scale,start);
                float at=Stroll.Rise+1.42f*Stroll.Beat;
                var before=new Pose();var after=new Pose();
                reverse.Apply(ref before,at,false);
                Point step=reverse.Position(at);
                reverse.Follow(at,cursor,false);
                reverse.Apply(ref after,at,false);
                Point stopped=reverse.Position(at);
                Check(reverse.Steps==3&&Math.Abs(step.X-stopped.X)<=1&&
                    Math.Abs(step.X+before.Stride.Left.X*scale-stopped.X-after.Stride.Left.X*scale)<.002f,
                    "finish the current swing without slipping when the cursor reverses");
                foreach(bool girl in new[]{false,true})
                {
                    var p=new Pose();
                    path.Apply(ref p,Stroll.Rise+Stroll.Beat*2,girl);
                    Check(p.Stride.Stand==1&&Math.Abs(p.Y-(girl?24:26))<.001f,"lower hips during walk");
                }
            }
        }
#if !LULU_LINUX
        private static Point TargetPixel(DesktopPet app,Hit target)
        {
            Raster r=app.Image;
            int xSum=0,ySum=0,count=0;
            for(int y=0;y<r.Height;y++)
            for(int x=0;x<r.Width;x++)
                if(r.At(x,y)==target){xSum+=x;ySum+=y;count++;}
            Check(count>0&&r.At(xSum/count,ySum/count)==target,"visible target "+target);
            return new Point(app.PetBounds.Left+xSum/count,app.PetBounds.Top+ySum/count);
        }
        private static void LivePlay(DesktopPet app,Options prefs,Action<Point> move)
        {
            Point origin=app.Position;
            var face=origin-new Size(0,(int)(130*app.Image.Scale));
            var mouth=origin-new Size(0,(int)(98*app.Image.Scale));
            move(face);
            app.ShowPanel(face);Pump(110);ClickPanel(129,218);ClickPanel(153,282);Pump(440);
            Check(app.State==Act.Feed&&!app.PanelVisible&&app.Opacity==255,"feed invitation from panel");
            Point hat=TargetPixel(app,Hit.Orange);
            app.HandleMouse(0x201,hat);app.HandleMouse(0x200,mouth);move(mouth);Pump(135);
            Check(app.State==Act.Offer&&app.Position==origin&&Win.GetCapture()==app.Handle,
                "dragging the orange does not relocate the pet");
            app.HandleMouse(0x202,mouth);Pump(640);
            Check(app.State==Act.Eat&&app.Position==origin&&Win.GetCapture()!=app.Handle,"release near mouth eats");
            Pump(2350);
            hat=TargetPixel(app,Hit.Orange);
            Point outside=origin+new Size(540,-600);
            app.HandleMouse(0x201,hat);app.HandleMouse(0x200,outside);Pump(110);
            app.HandleMouse(0x202,outside);
            Check(app.State==Act.ReturnFruit&&app.Position==origin,"missed drag returns the orange");
            Pump(780);
            hat=TargetPixel(app,Hit.Orange);
            app.HandleMouse(0x201,hat);app.HandleMouse(0x200,mouth);Pump(120);
            Win.ReleaseCapture();Pump(75);
            Check(app.State==Act.ReturnFruit,"capture loss never takes a bite");
            Pump(780);
            hat=TargetPixel(app,Hit.Orange);
            app.HandleMouse(0x201,hat);app.HandleMouse(0x202,hat);
            Check(app.State==Act.Toss,"normal hat tap still tosses");
            app.ShowPanel(face);Pump(90);ClickPanel(129,218);ClickPanel(153,359);Pump(620);
            Point palm=TargetPixel(app,Hit.Palm);
            app.HandleMouse(0x201,palm);app.HandleMouse(0x202,palm);
            Check(app.State==Act.Clap&&app.Position==origin,"high five on the raised palm");
            Pump(2100);
            app.HandleMouse(0x201,face);Pump(730);
            Check(app.State==Act.Cuddle&&app.Opacity==255,"hold cheek for cuddle");
            app.HandleMouse(0x202,face);
            Check(app.State==Act.Heart&&app.Position==origin,"release cuddle gives a heart");
            app.HandleMouse(0x201,face);Pump(700);
            app.HandleMouse(0x200,face+new Size(18,0));Pump(100);
            Check(app.State==Act.Carry,"can drag after a long press");
            app.HandleMouse(0x200,face);app.HandleMouse(0x202,face);
            Check(app.State==Act.Hop&&app.Position==origin,"drag does not trigger a second click");
            app.Choose(Choice.Pass);app.Choose(Choice.HighFive);
            Check(prefs.Pass&&app.State!=Act.HighFive,"do not invite taps through a passive window");
            app.ShowPanel(face);Pump(90);ClickPanel(129,218);ClickPanel(153,282);
            Check(prefs.Pass&&app.PanelVisible&&app.State!=Act.Feed,"feed button disabled with click-through");
            ClickPanel(290,25);
            app.Choose(Choice.Pass);
            Rectangle area=Screen.FromPoint(origin).WorkingArea;
            int sign=origin.X<area.Left+area.Width/2?1:-1;
            Point destination=new Point(sign>0?area.Right-3:area.Left+3,face.Y);
            app.ShowPanel(face);Pump(90);ClickPanel(129,218);ClickPanel(153,434);
            move(destination);Pump(1940);
            Check(app.State==Act.Follow&&sign*(app.Position.X-origin.X)>0,"move with the pointer");
            Point middle=app.Position;
            app.ShowPanel(face);Pump(140);
            Check(app.PanelVisible&&app.State==Act.Watch&&app.Position==middle&&prefs.Position==middle,
                "a panel ends guided walking at the current seat");
            ClickPanel(290,25);
            for(int i=0;i<5;i++)
            {
                move(new Point(middle.X+sign*(int)((85+i%2*60)*app.Image.Scale),face.Y));
                Pump(118);
            }
            Check(app.State==Act.HighFive,"wave from beside the seated pet");
            var book=app.Reminders.Book.Copy();
            book.Items.Add(new Appointment{Start=DateTime.Now.AddMinutes(2),Title="玩耍中的提醒"});
            Check(app.Reminders.Commit(book),"queue test alarm during an invitation");
            Pump(710);
            Check(app.ReminderHandle!=IntPtr.Zero&&app.State!=Act.HighFive,"alarm takes priority over invitation");
            SendMessage(app.ReminderHandle,0x202,IntPtr.Zero,IntPtr.Zero);Pump(145);
            app.Choose(Choice.Follow);move(destination);Pump(4330);
            Point outward=app.Position;
            Check(sign*(outward.X-middle.X)>0,"first stretch of guided walk");
            move(new Point(sign<0?area.Right-3:area.Left+3,face.Y));Pump(5030);
            Check(app.State==Act.Follow&&sign*(app.Position.X-outward.X)<0,"turn and follow the other way");
            Pump(6020);
            Check(app.State==Act.Watch&&app.Position==prefs.Position&&app.Position.Y==outward.Y,
                "guided walk times out and keeps the last seat");
        }
#endif
    }
}
