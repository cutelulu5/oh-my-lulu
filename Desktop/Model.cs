using System;
using System.Drawing;

namespace Lulu
{
    internal struct Pose
    {
        public float X,Y,Turn,Lean,Stretch,Settle;
        public float Nod,Yaw,Tilt,LookX,LookY,Blink,Wink,Smile;
        public float ArmL,ArmR,ReachL,ReachR,LegL,LegR,StepL,StepR;
        public float HatY,HatX,HatTurn,Flop,Blush,Surprise,Glasses;
        public float Heart,ExtraFruit,Orbit,Cup,Nest;
        public float Sad,CryTime,CryClock;
        public float Perch,Smirk,Chew;
        public float Palm;
        public Treat Treat;
        public Climb Climb;
        public Stride Stride;
        public bool Dizzy;
    }

    internal sealed partial class Model
    {
        private readonly Sculpt s;
        private readonly Eyes eyes;
        private Wardrobe clothes;
        public int Skin
        {
            get{return clothes.Style;}
            set{if(value!=clothes.Style)clothes=new Wardrobe(s,value);}
        }
        private readonly PawRig[] paws;
        private Raster r;
        public PointF Fruit,FaceCenter,MouthCenter,Palm;
        public Model(bool girl,int skin=Outfit.Classic)
        {
            s=new Sculpt(girl);clothes=new Wardrobe(s,skin);eyes=new Eyes(girl);
            paws=new[]{new PawRig(s.Arms[0]),new PawRig(s.Arms[1])};
        }
        private void Part(Mesh m,Frame f,int tint)
        {
            r.Draw(m,f,tint);
        }
        private void Ball(Frame f,float x,float y,float z,int tint)
        {
            Part(Sculpt.Ball,f.Size(x,y,z),tint);
        }
        private void Dot(Frame f,float x,float y,float z,int tint)
        {
            Part(Sculpt.Detail,f.Size(x,y,z),tint);
        }

        // The squash and stretch of the torso only lifts the neck. All
        // head parts, including the eyes, move together as a rigid unit.
        internal static Frame HeadFrame(Frame root,bool girl,Pose p)
        {
            Frame head=root.Move(0,(girl?101.4f:104.2f)*(1+p.Stretch),0)
                .RY(p.Yaw).RZ(p.Tilt).RX(-3-p.Nod).Move(0,14,3.4f);
            return girl?head.Size(.875f,.872f,.89f):head;
        }

        internal static Frame Root(Pose p)
        {
            return Frame.I.RX(3).Move(p.X,p.Y+1.25f,0).RZ(p.Lean).RY(p.Turn);
        }
        public void Render(Raster target,Pose p)
        {
            r=target;
            r.Clear();
            p.Nod-=.65f*p.Settle;
            Frame root=Root(p);
            Frame body=root.Size(1-.32f*p.Stretch,1+p.Stretch,1-.32f*p.Stretch);
            r.Target=Hit.Belly;
            Part(clothes.Bottom(p.Climb.Active?1:p.Stride.Stand),body,clothes.Fabric);
            if(s.Girl) Blouse(body);
            else if(Skin!=Outfit.Classic)Top(body);
            else Part(s.Torso,body,s.Skin);
            Part(clothes.Waist,body,s.Girl||Skin!=Outfit.Classic?0xffffff:0xfff0db);
            Ball(body.Move(0,19,s.Girl?-41:-46),8,7.7f,8,s.Skin);
            for(int i=-1;i<=1;i+=2)
            {
                r.Target=Hit.Foot;
                Leg(root,i,i<0?p.StepL:p.StepR,i<0?p.LegL:p.LegR,p);
            }

            Frame head=HeadFrame(root,s.Girl,p);
            r.Target=Hit.Hand;
            Arm(body,head,-1,p.ArmL,p.ReachL,p);
            Arm(body,head,1,p.ArmR,p.ReachR,p);
            r.Target=Hit.Cheek;
            Part(s.Head,head,0xffffff);
            // Seat the eyes on the visible face before drawing the bonnet.
            Eye(head,-1,p);
            Eye(head,1,p);
            FaceCenter=r.Project(head.Point(new V(0,Eyes.Level(s.Girl),50)));
            if(s.Girl)
            {
                Part(clothes.Cap,head,clothes.Palette.Cap);
                Part(clothes.Lining,head,clothes.Palette.Cap);
                Part(clothes.Frill,head,0xffffff);
                Part(clothes.Piping,head,0xffeedc);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Frame ear=head.Move(i*(s.Girl?49.3f:42.2f),s.Girl?35:34.6f,s.Girl?4:-8).RZ(-i*(33+p.Flop)).RY(i*21);
                Part(s.Ear,ear.Size(s.Girl?10.7f:7.8f,s.Girl?12.4f:10.7f,6.75f),0xffffff);
            }
            if(Skin!=Outfit.Classic)Headwear(head);
            float lip=Sculpt.SmileY(s.Girl);
            V mouth=head.Point(new V(0,lip,Sculpt.Face(0,lip)));
            MouthCenter=r.Project(mouth);
            if(p.Treat.Loose==1&&p.Treat.ToMouth==0&&
                Treat.InReach(p.Treat.From.X-mouth.X,p.Treat.From.Y-mouth.Y))
                p.Smile=.98f;
            Expression(head,p);
            if(p.Glasses>0) Shades(head,p.Glasses);

            r.Target=Hit.Orange;
            Frame hat=head.Move(0,s.Girl?(clothes.Brim==null?57.6f:59.4f):55.5f,1);
            if(p.HatY!=0 || p.HatX!=0)
            {
                hat.O+=new V(p.HatX,p.HatY,0);
                hat=hat.RZ(p.HatTurn);
            }
            if(s.Girl)
            {
                float off=Math.Max(p.Treat.Loose,p.Treat.Hidden);
                if(off>.01f)r.Target=Hit.Cheek;
                if(clothes.Brim!=null)
                    Part(clothes.Brim,hat.Move(0,-.8f-5.5f*off,0).RX(4).Size(1.09f,1.08f,1.03f),0xffffff);
                r.Target=Hit.Orange;
                hat=hat.Size(1.05f,.795f,1);
            }
            if(p.Treat.Loose>0)
            {
                V targetFruit=V.Mix(p.Treat.From,new V(mouth.X,mouth.Y,94),p.Treat.ToMouth);
                hat.O=V.Mix(hat.O,targetFruit,p.Treat.Loose);
                hat=hat.RZ(-targetFruit.X*.24f*p.Treat.Loose);
            }
            if(p.Treat.Hidden<.995f)Orange(hat.Size(1-p.Treat.Hidden),p.Flop);
            Fruit=r.Project(hat.O);
            if(p.ExtraFruit>.02f)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    float phase=p.Orbit+(i<0?Mathx.Pi:0);
                    Frame f=Frame.I.Move(p.X+Mathx.Cos(phase)*82,122+Mathx.Sin(phase)*60,90).RZ(phase*65);
                    Orange(f.Size(.74f*p.ExtraFruit),0);
                }
            }
            if(p.Heart>.02f)
            {
                r.Target=Hit.Hand;
                Frame gift=Frame.I.Move(p.X,55+p.Y,84).Size(p.Heart);
                Part(Gift,gift.Size(19,18,17),0xff526d);
            }
            if(p.Sad>0)Tears.Draw(r,head,s.Girl,p);
            if(p.Perch>0)r.ClipBehindLedge();
            r.Resolve();
        }

        private void Leg(Frame root,int side,float step,float kick,Pose p)
        {
            bool girl=s.Girl;
            Climb climb=p.Climb;
            float up=p.Stride.Stand;
            Frame joint=root.Move(side*Mathx.Lerp(girl?24:30,girl?17.4f:20,up),
                (girl?18.8f:20.1f)+step*.72f,Mathx.Lerp(girl?21:23,2,up))
                .RY(5.4f*side).RX(3f-.69f*kick);
            V contact=side<0?climb.LeftFoot:climb.RightFoot;
            if(up>0)
            {
                V seat=Frame.I.RX(3).Move(0,1.25f,0).Move(side*(girl?24:30),girl?18.8f:20.1f,girl?21:23)
                    .RY(5.4f*side).RX(3).Point(new V(0,girl?-2.64f:-2.18f,33.8f));
                contact=V.Mix(seat,side<0?p.Stride.Left:p.Stride.Right,up);
                contact.Y+=7*up*(1-up);
                V leg=contact-joint.O;
                // Carry the trouser leg down from the hip. The lateral axis
                // remains well-defined even when the shin is straight down.
                V z=leg.Unit(),y=V.Cross(z,joint.X).Unit();
                joint=new Frame{O=joint.O,X=V.Cross(y,z),Y=y,Z=leg*(1/34f)};
            }
            else if(climb.Active)
            {
                V leg=contact-joint.O;
                V right=V.Cross(Frame.I.Y,leg).Unit();
                joint=new Frame{O=joint.O,X=right,Y=V.Cross(leg.Unit(),right),Z=leg*(1/34f)};
            }
            float taper=1-.23f*up;
            int fabric=clothes.Fabric;
            Part(clothes.LegFor(side),joint.Size((girl?20.5f:24.3f)*taper,(girl?16.5f:19.1f)*taper,28),fabric);
            Frame cuff=joint.Move(0,girl?-.15f:-.7f,27.3f).Size((girl?16.55f:19.8f)*taper,(girl?14.24f:15.85f)*taper,1);
            Part(clothes.Hem,cuff,fabric);
            Part(clothes.Seam,cuff,clothes.Trim);
            Frame foot=joint.Move(0,girl?-2.64f:-2.18f,33.8f).RX(-6).RZ(side*5);
            if(climb.Active)foot=Frame.I.Move(contact.X,contact.Y,contact.Z).RZ(-side*23);
            if(up>0)
            {
                float toe=side<0?p.Stride.ToeL:p.Stride.ToeR;
                foot=Frame.I.Move(contact.X,contact.Y,contact.Z).RY(p.Turn+side*5.4f)
                    .RX(toe).RZ(side*5*(1-up));
            }
            Mesh shoe=clothes.Boots==null?s.Foot:clothes.Boots[side<0?0:1];
            Part(shoe,foot.Size(Mathx.Lerp(girl?15.04f:19.38f,girl?13.6f:15.4f,up),
                Mathx.Lerp(girl?15.16f:17.25f,girl?12.4f:13.7f,up),Mathx.Lerp(11.3f,girl?18:20,up)),0xffffff);
        }
        private void Grip(V grip,int side)
        {
            // Facing the glass, the fingers fan upwards with the thumb
            // tucked towards the cheek. The palm stays level as the arm bends.
            Frame pad=Frame.I.Move(grip.X,grip.Y,grip.Z+4).RZ(-side*12);
            Dot(pad,12.5f,11.25f,7,s.Skin);
            for(int j=-1;j<=1;j++)
                Dot(pad.Move(j*6,8.8f-2*Math.Abs(j),.4f).RZ(-j*14),4.45f,6.7f,4.4f,s.Skin);
            Dot(pad.Move(-10*side,1,1).RZ(36*side),4.6f,6.1f,4.6f,s.Skin);
            Dot(pad.Move(0,.2f,5.45f),7.25f,6,1.92f,0xffad43);
        }
        private void Arm(Frame body,Frame head,int side,float raise,float reach,Pose p)
        {
            Frame arm=body.Move(side*(s.Girl?35.6f:38.3f),s.Girl?72.5f:74.8f,9)
                .RZ(side*((s.Girl?20:25)+raise)).RX(-reach-3);
            int index=side<0?0:1;
            Frame paw=arm.Move(.49f*side,-38,11.3f);
            if(p.Cup>.001f)
            {
                PawRig rig=paws[index];
                rig.Lift(arm,body,head,side,p);
                ArmSurface(rig.Surface,Frame.I,index);
                arm=rig.Sleeve;
                paw=rig.Hand;
                if(p.Climb.Active)Grip(paw.O,side);
                else
                {
                    float curl=Mathx.Smooth(.18f,.76f,p.Cup);
                    for(int j=-1;j<=1;j++)
                        Dot(paw.Move(4.42f*j,-2.45f-3.93f*curl+1.12f*Math.Abs(j),1.45f).Size(.1f+.9f*curl),
                            3.18f,4.24f,4.16f,s.Skin);
                }
            }
            else ArmSurface(s.Arms[index],arm,index);
            if(!p.Climb.Active)Dot(paw.Move(-4.7f*side,-1.4f,5.2f).RZ(17*side),3.41f,4.75f,3.2f,s.Skin);
            if(clothes.Sleeve!=null)
            {
                if(p.Perch>0)r.Target=Hit.Belly;
                if(!s.Girl)arm=arm.Size(.94f,.87f,.94f);
                if(Skin==Outfit.Christmas)arm=arm.Size(1,Mathx.Lerp(1.22f,1,p.Cup),1);
                arm=arm.Move(side*.82f*(1-p.Cup),0,0);
                Part(clothes.Sleeve,arm,0xffffff);
                Part(clothes.Cuff,arm,0xffffff);
                r.Target=Hit.Hand;
            }
            if(p.Palm*side>.2f)
            {
                Palm=r.Project(paw.O);
                r.Target=Hit.Palm;
                Grip(paw.O,side);
                r.Target=Hit.Hand;
            }
            else if(raise>40)
                for(int j=-1;j<=1;j++)
                    Dot(paw.Move(4.2f*j,-3-3*Mathx.Smooth(40,80,raise)+.9f*Math.Abs(j),.4f),3.1f,4,4.2f,s.Skin);
        }
        private void Blouse(Frame body)
        {
            Part(clothes.Shirt,body,0xffffff);
            if(clothes.HasGatheredSkirt)
            {
                DressDetails(body);
                return;
            }
            for(int i=-1;i<=1;i+=2)
            {
                Frame collar=body.Move(i*16.1f,72,29.4f).RY(i*19).RX(-12).RZ(17*i);
                Part(clothes.Collar,collar,0xffffff);
                Frame bow=body.Move(0,69,35.7f).RZ(10*i).Move(i*7,0,0).RY(i==1?0:180);
                Part(clothes.Bow,bow.Size(6.6f,4.78f,3.2f),0xffffff);
                Part(clothes.Tie,body.Move(7.4f*i,54.2f,36.6f).RZ(20*i),0xffffff);
            }
            Ball(body.Move(0,69,38),3.8f,4,2.66f,clothes.Palette.Accent);
            Dot(body.Move(0,55,34.8f),1.9f,1.9f,.8f,Skin==Outfit.Classic?0xf5a9a8:clothes.Palette.Cap);
            Dot(body.Move(0,55,35.2f),1.43f,1.43f,.84f,0xfff6e3);
            // Two tiny feet, folded wings, beak and the little embroidered crest.
            Frame bird=body.Move(-19.5f,55.3f,30.1f).RY(-29);
            if(Skin!=Outfit.Classic)
            {
                GirlDetail(body);
                if(Skin!=Outfit.Starry)Badge(bird.Move(0,1,2));
                return;
            }
            Ball(bird.Move(0,-1,1),6.15f,5.8f,1.65f,0xffad30);
            Ball(bird.Move(0,2.5f,1.41f),5.2f,4.8f,1.5f,0xffc43b);
            for(int i=-1;i<=1;i+=2)
            {
                Dot(bird.Move(i*5.1f,-1,1.8f).RZ(32*i),1.8f,3,.84f,0xf79121);
                Dot(bird.Move(2.12f*i,3.6f,2.88f),.7f,.85f,.47f,0x6c361b);
                Dot(bird.Move(2.85f*i,-6.6f,1.16f),1.73f,.77f,.6f,0xf17c2c);
            }
            Dot(bird.Move(0,2,3),1.39f,.73f,.62f,0xf16c22);
            Dot(bird.Move(-.8f,7.5f,1.35f).RZ(22),.89f,1.63f,.61f,0xff9221);
        }

        private void Orange(Frame f,float flap)
        {
            Part(s.Tangerine,f,0xffffff);
            Dot(f.Move(0,13,0).RZ(-5),1.76f,3.84f,1.52f,0x956915);
            for(int side=-1;side<=1;side+=2)
            {
                Frame leaf=f.Move(0,14.36f,.22f).RZ(side*((side<0?35:47)-flap*.37f))
                    .RY(side<0?180:0).Move(9,0,0).RX(side*11);
                Part(s.Leaf,leaf.Size(side<0?8.35f:9.42f,4.48f,2.65f),side<0?0xcbbb34:0xb2bf39);
            }
        }

        private void Expression(Frame head,Pose p)
        {
            r.Mouth(head,s.Girl,p);
            if(p.Blush>.10f)
            {
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<3;j++)
                {
                    float x=side*(32+3*j),y=3.7f-.5f*j;
                    Frame d=head.Move(x,y,Sculpt.Face(x,y)+.4f).RY(32*side).RX(-25).RZ(-21);
                    Dot(d.Size(p.Blush),.74f,1.98f,.6f,0xff9563);
                }
            }
        }

        private void Eye(Frame head,int side,Pose p)
        {
            float blink=Math.Max(p.Blink,side>0?p.Wink:0);
            if(p.Dizzy)
            {
                float y=Eyes.Level(s.Girl),x=side*Eyes.Spacing;
                Frame eye=head.Move(x,y,Sculpt.Face(x,y)-1.25f)
                    .RY(6.7f*side).RX(-11).Size(Eyes.Radius(s.Girl)/9.2f);
                Ball(eye,9.2f,9.2f,4.6f,0xfff8ef);
                for(int j=0;j<19;j++)
                {
                    float a=j*.53f,rad=5.8f-j*.28f;
                    Dot(eye.Move(rad*Mathx.Cos(a),rad*Mathx.Sin(a),4.68f),1.37f,1.37f,1.5f,0x502731);
                }
                return;
            }
            eyes.Draw(r,head,side,p,blink);
        }
        private void Shades(Frame head,float t)
        {
            Frame frame=head.Move(0,Eyes.Level(s.Girl)+.4f+(1-t)*18,62).RX(-10).RZ((1-t)*9);
            for(int i=-1;i<=1;i+=2)
            {
                Frame lens=frame.Move(i*22.1f,0,0).RY(i*12);
                Ball(lens,20,14.8f,4,0x39283b);
                Ball(lens.Move(0,.4f,1),18.8f,13.6f,4,0x282742);
                Dot(lens.Move(-6,4,4.6f).RZ(-42),1.6f,7,1,0x918fac);
                Dot(lens.Move(-1,5,4.7f).RZ(-42),.8f,4,1,0x918fac);
            }
            Dot(frame.Move(0,4,3),7,2.45f,2,0x39283b);
        }
        private static readonly Mesh Gift=Mesh.Globe(36,28,delegate(V v){
            float t=Math.Abs(v.X);
            return new V(v.X*(1+.36f*v.Y),v.Y+.47f*(float)Math.Sqrt(t)-.08f,v.Z*.58f);
        },null);
    }
}
