using System;

namespace Lulu
{
    // Fade the whole layered window, never the model's vertex colours or hit map.
    // Normal breathing, blinks and cursor tracking do not count as activities.
    internal sealed class PetVisibility
    {
        public const double Dwell=2;
        private readonly Options options;
        private double entered=-1,previous=-1,restingSince=-1;
        private int lastDelay;
        public PetVisibility(Options settings=null) { options=settings??new Options(); }
        private float level=1;
        public float Greeting {get;private set;}
        public byte Alpha
        {
            get
            {
                if(!options.AutoFade)return 255;
                int rest=(255*(100-options.Transparency)+50)/100;
                return (byte)Math.Round(rest+(255-rest)*Mathx.Smooth(0,1,level));
            }
        }
        public void Reset()
        {
            entered=previous=restingSince=-1;
            level=1;Greeting=0;
        }
        public void Greet(ref Pose pose,double now)
        {
            if(Greeting>0)pose.Smile=Mathx.Lerp(pose.Smile,.80f+.033f*Mathx.Sin((float)now*3),
                Mathx.Smooth(0,1,Greeting));
        }
        public void Update(double now,bool over,Act act,float elapsed,bool pressed)
        {
            if(previous>now)Reset();
            float dt=previous<0?0:(float)Math.Min(.1,now-previous);
            previous=now;
            if(!over)entered=-1;
            else if(entered<0)entered=now;
            bool reveal=entered>=0&&now-entered>=Dwell;
            bool resting=act==Act.Watch||(act==Act.Nap&&elapsed>2);
            // A short pass over the pet does not reset the timer. A full
            // greeting, drag or action starts a new wait when it finishes.
            if(lastDelay!=options.FadeDelay)restingSince=-1;
            lastDelay=options.FadeDelay;
            if(!options.AutoFade||!resting||pressed)
            {
                restingSince=-1;
                level=1;
            }
            else if(reveal)
            {
                restingSince=-1;
                level=Mathx.Sat(level+dt/.22f);
            }
            else
            {
                if(restingSince<0)restingSince=now;
                level=now-restingSince<lastDelay?1:Mathx.Sat(level-dt/.40f);
            }
            Greeting=act==Act.Watch?Mathx.Sat(Greeting+(reveal?dt/.34f:-dt/.18f)):0;
        }
    }

    // Input is deliberately limited to elapsed time, time since last OS input,
    // relative pointer position, and explicit interactions with our own window.
    internal sealed class Behavior
    {
        private readonly Random rng;
        private double started,previous,blinkAt,quietUntil,wasIdleUntil,captionEnd;
        private float x,y,eyeX,eyeY,swing,settle;
        private bool spontaneous;
        private float affection;
        private double nextPat;
        private readonly WaveGesture wave=new WaveGesture();
        private int pawSide=1;
        private V fruit=new V(0,160,94);
        private int lastIdle=-1;
        public Act Action { get; private set; }
        public string Words { get; private set; }
        public float Fade { get; private set; }
        public float Elapsed { get; private set; }
        public bool Following { get; private set; }
        public bool IsNapping { get {return Action==Act.Nap;} }
        public bool Inviting {get{return Action==Act.Feed||Action==Act.HighFive;}}
        public bool IdleAction { get { return spontaneous; } }
        public Behavior(int seed)
        {
            rng=new Random(seed);
            blinkAt=2.9;
            Words="";
        }
        public void Play(Act action,double now,string line)
        {
            wave.Reset();
            affection=0;
            Action=action;
            started=now;
            spontaneous=false;
            Elapsed=0;
            Words=line??"";
            captionEnd=now+Math.Min(3.75,Math.Max(2.15,1.1+Words.Length*.21));
            captionEnd=Math.Min(captionEnd,now+Motion.Duration(action));
            if(action==Act.Toss) captionEnd=now+2;
            if(Inviting)captionEnd=now+4.5;
            if(action==Act.Cheer)captionEnd=now+3.94;
            quietUntil=now+6;
        }
        private string One(params string[] options) { return options[rng.Next(options.Length)]; }
        public void Touch(Hit hit,bool twice,double now)
        {
            if(hit==Hit.None) return;
            if(hit==Hit.Palm&&Action==Act.HighFive)
            {
                Play(Act.Clap,now,One("啪！配合得真好！","击掌成功！","默契满分！"));
                return;
            }
            if(hit==Hit.Orange&&Action==Act.Feed)
            {
                DropFruit(now,true);
                return;
            }
            if(Action==Act.Cry)
            {
                Play(Act.Heart,now,"抱一下，好多啦！");
                return;
            }
            if(IsNapping)
            {
                Play(Act.Wake,now,"我没睡！刚在想你。");
                return;
            }
            if(hit==Hit.Orange && (Action==Act.Magic || (Action==Act.Toss && now-started>.36 && now-started<2.1)))
            {
                Play(Act.Heart,now,"接住啦！分你一半。");
                return;
            }
            if(twice)
            {
                Play(rng.Next(2)==0?Act.Dance:Act.Spin,now,One("看我的！","三、二、一，走！"));
                return;
            }
            switch(hit)
            {
                case Hit.Orange: Play(Act.Toss,now,"点一下，接住它！"); break;
                case Hit.Palm: case Hit.Hand: Play(Act.Heart,now,One("击个掌，送颗心。","这颗心给你。","今天也喜欢你！"));break;
                case Hit.Foot: Play(Act.Hop,now,One("哎呀，有点痒！","再蹦高一点！","起飞咯！")); break;
                case Hit.Cheek: Play(Act.Pat,now,One("再摸一下嘛。","嘿嘿，暖乎乎的。","呼噜呼噜……","脸都要揉圆啦！"));break;
                default: Play(Act.Laugh,now,One("哈哈哈，好痒！","肚子里全是橘子。","被你抓到啦！"));break;
            }
        }
        public void MoveFruit(double now,V point)
        {
            fruit=point;
            if(Action!=Act.Offer)Play(Act.Offer,now,"放到嘴边，啊——");
        }
        public void DropFruit(double now,bool ate)
        {
            Play(ate?Act.Eat:Act.ReturnFruit,now,ate?One("好甜呀！","啊呜，谢谢你！","再分你一瓣。"):"");
        }
        public void Wave(double now,float dx,float dy,bool free)
        {
            if(wave.Update(now,dx,dy,free&&Action==Act.Watch))
            {
                pawSide=Math.Sign(dx);
                Play(Act.HighFive,now,"看到你啦，击个掌！");
            }
        }
        public void StartCarry(double now) { Play(Act.Carry,now,""); }
        public void Drop(double now) { Play(Act.Hop,now,""); }
        public void Perform(Act act,double now)
        {
            string line="";
            switch(act)
            {
                case Act.Feed: line="把橘子拖到我嘴边吧！";fruit=new V(0,168,94);break;
                case Act.HighFive: pawSide=rng.Next(2)==0?-1:1;line="来，点点我的掌心！";break;
                case Act.Cuddle: line=One("贴贴……","呼噜噜……","再抱一会儿嘛。");break;
                case Act.Laugh: line=One("嘿嘿，给你看我的小门牙！","哈哈哈，笑出声啦！");break;
                case Act.Cry: line=One("呜……橘子滚走了。","要摸摸才能好！","我的小纸巾呢？");break;
                case Act.Heart: line=One("给你一颗小心心。","辛苦啦，抱一下！","给今天的你比心。"); break;
                case Act.Dance: line=One("墨镜一戴，快乐加倍！","来段橘子摇！","跟我一起晃呀。"); break;
                case Act.Magic: line="点一点飞起来的橘子！"; break;
                case Act.Spin: line=One("我转得像个陀螺！","转两圈就停……","谁在转我的桌子？");break;
                case Act.Peek: line="猜猜我在哪儿？";break;
                case Act.Stretch: line=One("要一起伸个懒腰吗？","肩膀放松一下呀。");break;
                case Act.Hello: line=One("要来玩一会儿吗？","我在这儿呢。","来摸摸我的头吧。");break;
                case Act.Toss: line="点一下，接住它！";break;
            }
            Play(act,now,line);
        }
        private static readonly Act[] IdleActs={Act.Hello,Act.Stretch,Act.Peek,Act.Toss,Act.Dance,
            Act.Heart,Act.Magic,Act.Spin,Act.Feed,Act.HighFive};
        private void Idle(double now,double idle,int threshold,bool interactive)
        {
            if(threshold<=0 || idle<threshold)
            {
                if(spontaneous)
                {
                    // Give the user time to approach a clickable target.
                    if(threshold>0&&(Action==Act.Magic||Action==Act.Toss||Inviting&&interactive))
                        spontaneous=false;
                    else
                        Play(IsNapping?Act.Wake:Act.Watch,now,"");
                }
                wasIdleUntil=0;
                return;
            }
            if(Action!=Act.Watch || now<quietUntil) return;
            if(idle>=Math.Max(240,threshold+155))
            {
                Play(Act.Nap,now,"");
                spontaneous=true;
                return;
            }
            if(now<wasIdleUntil) return;
            int a;
            do {a=rng.Next(IdleActs.Length);}
            while(a==lastIdle||!interactive&&(IdleActs[a]==Act.Feed||IdleActs[a]==Act.HighFive));
            lastIdle=a;
            Perform(IdleActs[a],now);
            spontaneous=true;
            wasIdleUntil=now+42+rng.Next(39);
        }
        // Only motion over the visible head counts. A brief fly-by when
        // moving between applications should not interrupt the user.
        public void Stroke(double now,float travel,float dt,bool onHead)
        {
            if(!onHead||Action!=Act.Watch||now<nextPat||dt>.16f)
            {
                affection=0;return;
            }
            affection=Math.Max(0,affection-38*dt)+Math.Min(22,travel);
            if(affection>118)
            {
                Play(Act.Pat,now,One("呼噜呼噜，好舒服。","还要再摸摸！","我的头发呢？"));
                nextPat=now+5;
                affection=0;
            }
        }

        // Delta is in model units so that gaze sensitivity is DPI-independent.
        public Pose Tick(double now,double idle,int threshold,float dx,float dy,float dragSpeed,bool interactive=true)
        {
            float dt=(float)Math.Max(0,Math.Min(.18,now-previous));
            previous=now;
            if(now-started>=Motion.Duration(Action))
            {
                Action=Act.Watch;
                spontaneous=false;
            }
            Idle(now,idle,threshold,interactive);
            Elapsed=(float)(now-started);
            // Both eyes follow the same radial target. A nearby cursor
            // moves the pupils first, and only a wider sweep turns the neck.
            float distance2=dx*dx+dy*dy;
            float attention=1-Mathx.Smooth(12,14,(float)idle);
            float neck=attention/(float)Math.Sqrt(distance2+255*255);
            float eyes=attention/(float)Math.Sqrt(distance2+92*92);
            float targetX=dx*neck,targetY=dy*neck;
            float gain=1-(float)Math.Exp(-dt*6.2);
            float fast=1-(float)Math.Exp(-dt*17);
            x+=(targetX-x)*gain; y+=(targetY-y)*gain;
            eyeX+=(dx*eyes-eyeX)*fast;
            eyeY+=(dy*eyes-eyeY)*fast;
            swing+=(dragSpeed-swing)*(1-(float)Math.Exp(-dt*9.6));
            Following=Math.Abs(x-targetX)+Math.Abs(y-targetY)>.015f;
            if(now>blinkAt+.34) blinkAt=now+2.5+rng.NextDouble()*4.6;
            // A scripted blink takes the place of the next automatic one.
            if(Action==Act.Pat && Elapsed<1.25f && blinkAt<started+2.6) blinkAt=started+3.68;
            float b=(float)(now-blinkAt);
            float blink=Mathx.Smooth(0,.105f,b)*Mathx.Smooth(.31f,.18f,b);
            if(b>-.12f && b<.36f) Following=true;
            Fade=Words.Length==0?0:Mathx.Smooth(0,.16f,Elapsed)*Mathx.Smooth(0,.22f,(float)(captionEnd-now));
            Pose pose=Motion.Sample(Action,(float)now,Elapsed,x,y,eyeX,eyeY,blink,swing,pawSide);
            pose.Treat.From=fruit;
            float atRest=Action==Act.Watch?Mathx.Smooth(11,14,(float)idle):0;
            settle+=(atRest-settle)*gain;
            pose.Settle=settle;
            return pose;
        }
    }
}
