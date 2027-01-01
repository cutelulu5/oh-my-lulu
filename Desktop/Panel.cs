using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal enum Choice
    {
        None,Close,Reminders,Boy,Girl,Laugh,Cry,Heart,Magic,Dance,Spin,Size,SmileSize,
        Idle0,Idle1,Idle2,Idle3,Top,Talk,Pass,Login,AutoFade,Transparency,FadeDelay,
        Companion,Play,Skins,Settings,Skin0,Skin1,Skin2,Skin3,Skin4,Skin5,Skin6,Skin7,Skin8,
        Skin9,Skin10,Skin11,Skin12,Skin13,Skin14,Skin15,Skin16,Skin17,
        Perch,Snack,Walk,Cheer,Rate0,Rate1,Rate2,Rate3,TryPerch,TrySnack,TryWalk,TryCheer,
        Feed,HighFive,Follow,Home,Hide,Studio,Exit,Custom0
    }

    internal sealed class Portraits : IDisposable
    {
        public Bitmap Boy {get;private set;}
        public Bitmap Girl {get;private set;}
        // Keep the fitting-room smile separate from the desktop wardrobe.
        private sealed class LookCache : IDisposable
        {
            public readonly Bitmap[,] BuiltIn=new Bitmap[2,Math.Max(Options.BoySkinCount,Options.GirlSkinCount)];
            public readonly Dictionary<SkinDesign,Bitmap> Custom=new Dictionary<SkinDesign,Bitmap>();
            public void ClearCustom()
            {
                foreach(Bitmap image in Custom.Values)image.Dispose();
                Custom.Clear();
            }
            public void Clear()
            {
                ClearCustom();
                foreach(Bitmap image in BuiltIn)if(image!=null)image.Dispose();
                Array.Clear(BuiltIn,0,BuiltIn.Length);
            }
            public void Dispose(){Clear();}
        }
        private readonly LookCache wardrobe=new LookCache(),studio=new LookCache();
        private int smileSize;
        public Portraits(Model boy,Model girl)
        {
            smileSize=boy.SmileSize;
            Boy=Draw(boy,1);Girl=Draw(girl,-1);
        }
        private static Bitmap Draw(Model model,int side)
        {
            using(Raster r=new Raster(320,442,2.1f,427,2))
            {
                model.Render(r,new Pose {Yaw=7*side,Tilt=-2*side,LookX=.58f*side,Nod=-.4f,
                    Smile=Outfit.IsCollection(side<0,model.Skin)?(side<0?.28f:.92f):0});
                return r.Image.Clone(new Rectangle(1,side>0?3:23,318,302),r.Image.PixelFormat);
            }
        }
        public void Refresh(Model actor,bool female)
        {
            Bitmap updated=Draw(actor,female?-1:1);
            if(female){Girl.Dispose();Girl=updated;}
            else {Boy.Dispose();Boy=updated;}
        }
        // A newly exposed row can require three full model renders. Use
        // independent rasters and join before the UI paints their bitmaps.
        public void PrepareLooks(bool female,int scroll)
        {
            int role=female?1:0,first=-1,last=-1;
            for(int i=0;i<Options.SkinCount(female);i++)
            {
                if(wardrobe.BuiltIn[role,i]!=null||!WardrobeList.View.IntersectsWith(WardrobeList.Card(i,scroll)))continue;
                if(first<0)first=i;
                last=i;
            }
            if(first>=0)Parallel.For(first,last+1,new ParallelOptions{MaxDegreeOfParallelism=WardrobeList.Columns},
                delegate(int i){Look(female,i);});
        }

        private Bitmap RenderLook(bool female,int skin,SkinDesign design,bool fitting)
        {
            using(Raster r=new Raster(192,255,1.23f,250,2))
            {
                var model=new Model(female,skin){SmileSize=smileSize};
                if(design!=null)model.Wear(skin,design);
                Pose pose=new Pose{Smile=female?.79f:.92f,Tilt=skin%2==0?-3:3,LookX=skin%2==0?.24f:-.24f};
                if(Outfit.IsCollection(female,skin))
                {
                    pose.Tilt=0;
                    ViewRotation.Inspect(ref pose,female,0,0,1);
                    if(!female)pose.Smile=.92f;
                }
                if(fitting)pose.Smile=ViewRotation.PreviewSmile;
                model.Render(r,pose);
                return (Bitmap)r.Image.Clone();
            }
        }
        public Bitmap Look(bool female,int skin,SkinDesign design=null,bool fitting=false)
        {
            LookCache cache=fitting?studio:wardrobe;
            if(design!=null)
            {
                Bitmap image;
                if(!cache.Custom.TryGetValue(design,out image))
                    cache.Custom[design]=image=RenderLook(female,design.Style,design,fitting);
                return image;
            }
            int role=female?1:0;
            if(cache.BuiltIn[role,skin]==null)cache.BuiltIn[role,skin]=RenderLook(female,skin,null,fitting);
            return cache.BuiltIn[role,skin];
        }
        public void SetSmileSize(int value)
        {
            if(smileSize==value)return;
            smileSize=value;
            // Only wardrobe cards can show teeth. Rebuild visible ones on demand.
            wardrobe.Clear();
        }
        public void ClearCustom()
        {
            wardrobe.ClearCustom();studio.ClearCustom();
        }
        public void Dispose()
        {
            Boy.Dispose();Girl.Dispose();
            wardrobe.Dispose();studio.Dispose();
        }
    }

    internal static partial class PanelArt
    {
        public const int W=322,H=622;
        private const int Ink=0x382c25,Soft=0x75685f,Accent=0xd45b13;
        private static readonly Dictionary<Choice,Rectangle> Areas=new Dictionary<Choice,Rectangle>();
        public static readonly string[] Delays={"30 秒","1 分","3 分","关闭"};
        static PanelArt()
        {
            Areas.Add(Choice.Close,new Rectangle(276,10,32,32));
            Areas.Add(Choice.Reminders,new Rectangle(184,10,88,32));
            Areas.Add(Choice.Boy,new Rectangle(18,54,138,66));
            Areas.Add(Choice.Girl,new Rectangle(166,54,138,66));
            for(int i=0;i<6;i++)
                Areas.Add(Choice.Laugh+i,new Rectangle(18+i*48,131,46,61));
            for(int i=0;i<4;i++)
                Areas.Add(Choice.Companion+i,new Rectangle(21+i*70,201,70,34));
            for(int i=0;i<3;i++)
                Areas.Add(Choice.Feed+i,new Rectangle(18,249+i*77,286,68));
            Areas.Add(Choice.Size,new Rectangle(90,246,214,31));
            Areas.Add(Choice.SmileSize,new Rectangle(90,278,214,31));
            for(int i=0;i<4;i++)
            {
                Areas.Add(Choice.Idle0+i,new Rectangle(101+i*50,313,50,30));
                Areas.Add(Choice.Rate0+i,new Rectangle(101+i*50,506,50,30));
            }
            Areas.Add(Choice.Top,new Rectangle(18,349,132,31));
            Areas.Add(Choice.Talk,new Rectangle(171,349,132,31));
            Areas.Add(Choice.Pass,new Rectangle(18,384,132,31));
            Areas.Add(Choice.Login,new Rectangle(171,384,132,31));
            Areas.Add(Choice.AutoFade,new Rectangle(18,425,285,31));
            Areas.Add(Choice.Transparency,new Rectangle(90,456,214,31));
            Areas.Add(Choice.FadeDelay,new Rectangle(90,488,214,31));
            PlaceActivity(Choice.Walk,Choice.TryWalk,18,249);
            PlaceActivity(Choice.Perch,Choice.TryPerch,166,249);
            PlaceActivity(Choice.Cheer,Choice.TryCheer,18,375);
            PlaceActivity(Choice.Snack,Choice.TrySnack,166,375);
            Areas.Add(Choice.Studio,new Rectangle(176,544,128,27));
            Areas.Add(Choice.Home,new Rectangle(18,FooterY,101,34));
            Areas.Add(Choice.Hide,new Rectangle(126,FooterY,93,34));
            Areas.Add(Choice.Exit,new Rectangle(226,FooterY,78,34));
        }
        private static void PlaceActivity(Choice toggle,Choice preview,int x,int y)
        {
            Areas.Add(toggle,new Rectangle(x,y,138,80));
            Areas.Add(preview,new Rectangle(x+9,y+80,120,30));
        }
        internal static bool OnPage(Choice c,Choice page,bool girl,int count=0)
        {
            if(c>=Choice.Size&&c<=Choice.FadeDelay)return page==Choice.Settings;
            if(c==Choice.Studio)return page==Choice.Skins;
            if(WardrobeList.IsCard(c))return page==Choice.Skins&&WardrobeList.Index(c)<(count==0?Options.SkinCount(girl):count);
            if(c>=Choice.Perch&&c<=Choice.TryCheer)return page==Choice.Companion;
            if(c>=Choice.Feed&&c<=Choice.Follow)return page==Choice.Play;
            return true;
        }
        public static Choice Pick(float x,float y,Choice page=Choice.Companion,bool girl=false,int scroll=0,int count=0)
        {
            if(page==Choice.Skins&&WardrobeList.View.Contains((int)x,(int)y))
            {
                int row=((int)y-WardrobeList.View.Y+scroll)/WardrobeList.Pitch;
                int i=row*WardrobeList.Columns+((int)x-WardrobeList.View.X)/98;
                if(i>=0&&i<(count==0?Options.SkinCount(girl):count)&&WardrobeList.Card(i,scroll).Contains((int)x,(int)y))
                    return WardrobeList.Slot(i);
            }
            foreach(var pair in Areas)
                if(OnPage(pair.Key,page,girl)&&pair.Value.Contains((int)x,(int)y))return pair.Key;
            return Choice.None;
        }
        private static void Card(Graphics g,Choice which,string name,Bitmap image,bool selected,bool hovered)
        {
            Rectangle r=Areas[which];
            bool pink=which==Choice.Girl;
            int color=pink?0xe56980:0xf4902f;
            Paint.Fill(g,Paint.C(selected?(pink?0xffeff1:0xfff1d8):hovered?0xfff5e8:0xf8f6f2),r.X,r.Y,r.Width,r.Height,14);
            if(selected)Paint.Outline(g,Paint.C(color),r.X+.5f,r.Y+.5f,r.Width-1,r.Height-1,14,1.6f);
            GraphicsState state=g.Save();
            using(var path=new GraphicsPath())
            {
                path.AddEllipse(r.X+7,r.Y+5,56,56);
                g.SetClip(path,CombineMode.Intersect);
                g.DrawImage(image,new Rectangle(r.X+5,r.Y+5,60,57));
            }
            g.Restore(state);
            Paint.Text(g,name,r.X+68,r.Y,44,r.Height,15,Ink,true,false);
            if(selected)
            {
                Paint.Oval(g,Paint.C(color),r.Right-17,r.Y+33,8,8);
                using(var pen=Paint.Stroke(Color.White,1.85f))
                    g.DrawLines(pen,new[]{new PointF(r.Right-20,r.Y+33),new PointF(r.Right-17.8f,r.Y+35.3f),new PointF(r.Right-13.8f,r.Y+30.7f)});
            }
        }
        private static void Game(Graphics g,Choice which,string label,bool hover)
        {
            Rectangle r=Areas[which];
            int x=r.X+r.Width/2,y=r.Y+20;
            if(hover)Paint.Fill(g,Paint.C(0xfff1df),r.X,r.Y,r.Width,r.Height,12);
            switch(which)
            {
                case Choice.Laugh:
                case Choice.Cry:
                    bool crying=which==Choice.Cry;
                    Paint.Oval(g,Paint.C(0xffbe4b),x,y,13,13);
                    Paint.Oval(g,Paint.C(0xff9829),x,y+4,10,7.3f);
                    using(var pen=Paint.Stroke(Paint.C(0x60341c),1.7f))
                    {
                        for(int side=-1;side<=1;side+=2)
                        {
                            float eye=x+side*5;
                            if(crying)
                            {
                                g.DrawLine(pen,eye-side*2,y-5,eye+side*1.9f,y-2);
                                Paint.Oval(g,Paint.C(0x52bce9),eye+side*5,y+1,2.25f,3.75f);
                                Paint.Oval(g,Color.White,eye+side*5,y-.2f,.75f,.95f);
                            }
                            else g.DrawArc(pen,eye-2.2f,y-5,4.4f,5,203,134);
                        }
                        if(crying)g.DrawArc(pen,x-3.5f,y+3,7,6,196,148);
                        else
                        {
                            using(var b=new SolidBrush(Paint.C(0x6c2916)))g.FillPie(b,x-5,y-2,10,10,0,180);
                            for(int i=0;i<2;i++)Paint.Fill(g,Color.White,x-2.6f+i*2.8f,y+3,2.4f,2,1);
                        }
                    }
                    break;
                case Choice.Heart:
                    Paint.Heart(g,x,y,13,Paint.C(0xf16c7a));
                    Paint.Oval(g,Paint.C(0xffb5ba),x-5,y-5,2,1.3f);
                    break;
                case Choice.Magic:
                    Paint.Orange(g,x-4,y+3,7);
                    Paint.Orange(g,x+6,y-5,5);
                    break;
                case Choice.Dance:
                    Paint.Note(g,x-1,y,12,Paint.C(0x9374d9));
                    Paint.Star(g,x-9,y-5,3.5f,Paint.C(0xcfb6fc));
                    break;
                case Choice.Spin:
                    using(var p=Paint.Stroke(Paint.C(0x609d94),2.1f))
                        g.DrawArc(p,x-11,y-5,22,11,-21,252);
                    Paint.Star(g,x-1,y-3,7,Paint.C(0x7dbbaa));
                    Paint.Star(g,x+9,y-9,3,Paint.C(0xf7b74d));
                    break;
            }
            Paint.Text(g,label,r.X,r.Y+34,r.Width,22,12.5f,Ink,false,true);
        }
        private static void Selector(Graphics g,string title,Choice first,string[] values,int selected,Choice hover)
        {
            int top=Areas[first].Y;
            Paint.Text(g,title,20,top,80,30,13,Ink,true,false);
            Paint.Fill(g,Paint.C(0xf5f2ee),99,top-2,204,34,11);
            for(int i=0;i<4;i++)
            {
                Rectangle r=Areas[first+i];
                if(selected==i)
                {
                    Paint.Fill(g,Color.White,r.X+.7f,r.Y+.7f,r.Width-1.4f,r.Height-1.4f,9);
                    Paint.Outline(g,Paint.C(0xece4d9),r.X+.7f,r.Y+.7f,r.Width-1.4f,r.Height-1.4f,9,1);
                }
                Paint.Text(g,values[i],r.X,r.Y,r.Width,r.Height,12,selected==i||hover==first+i?Accent:Soft,selected==i,true);
            }
        }
        private static void Toggle(Graphics g,Choice which,string text,bool enabled,Choice hover)
        {
            Rectangle r=Areas[which];
            Paint.Text(g,text,r.X+2,r.Y,92,31,13,which==hover?Accent:Ink,false,false);
            Switch(g,r.Right-34,r.Y,enabled);
        }
        private static void Switch(Graphics g,int x,int y,bool enabled)
        {
            Paint.Fill(g,Paint.C(enabled?0xf69537:0xded9d3),x,y+6,34,19,10);
            Paint.Oval(g,Color.White,x+(enabled?24.5f:9.5f),y+15.5f,7.3f,7.3f);
        }
        internal const int TrackX=100,TrackWidth=136,FooterY=574;
        internal static bool IsSlider(Choice c)
        {
            return c==Choice.Size||c==Choice.SmileSize||c==Choice.Transparency||c==Choice.FadeDelay;
        }
        internal static bool SliderEnabled(Choice c,Options prefs)
        {
            return c==Choice.Size||c==Choice.SmileSize||prefs.AutoFade;
        }
        internal static int Minimum(Choice c)
        {
            return c==Choice.Size?Options.MinHeight:c==Choice.SmileSize?Options.MinSmileSize:
                c==Choice.Transparency?Options.MinTransparency:0;
        }
        internal static int Maximum(Choice c)
        {
            return c==Choice.Size?Options.MaxHeight:c==Choice.SmileSize?Options.MaxSmileSize:
                c==Choice.Transparency?Options.MaxTransparency:Options.MaxFadeDelay;
        }
        internal static int SliderValue(Choice c,float x)
        {
            float t=Mathx.Sat((x-TrackX)/TrackWidth);
            if(c!=Choice.FadeDelay)return Minimum(c)+(int)Math.Round(t*(Maximum(c)-Minimum(c)));
            // Give short waits more room. The wheel and keys still select whole seconds.
            if(t<=.4f)return (int)Math.Round(t*25);
            if(t<=.75f)return 10+(int)Math.Round((t-.4f)*50/.35f);
            return 60+5*(int)Math.Round((t-.75f)*(Options.MaxFadeDelay-60)/1.25f);
        }
        internal static float SliderPosition(Choice c,int value)
        {
            float t=c!=Choice.FadeDelay?(float)(value-Minimum(c))/(Maximum(c)-Minimum(c))
                   :value<=10?value*.04f:value<=60?.4f+(value-10)*.35f/50
                   :.75f+(value-60)*.25f/(Options.MaxFadeDelay-60);
            return TrackX+TrackWidth*t;
        }
        internal static Rectangle ValueBox(Choice c)
        {
            return new Rectangle(249,Areas[c].Top+5,54,22);
        }
        private static void Slider(Graphics g,Choice c,string title,int value,bool enabled,Choice hover)
        {
            Rectangle r=Areas[c];
            bool hot=enabled&&hover==c;
            int accent=enabled?Accent:0xa69c94;
            float x=SliderPosition(c,value),y=r.Y+r.Height/2f;
            string text=c==Choice.Size?value+"px":c!=Choice.FadeDelay?value+"%":value==0?"立即":value+" 秒";
            Paint.Text(g,title,20,r.Y,73,r.Height,12.5f,enabled?Ink:0xa69c94,false,false);
            Paint.Fill(g,Paint.C(0xeee9e4),TrackX,y-2.5f,TrackWidth,5,2.5f);
            if(x>TrackX)Paint.Fill(g,Paint.C(enabled?0xf69739:0xd9d2cc),TrackX,y-2.5f,x-TrackX,5,2.5f);
            if(c==Choice.SmileSize&&value!=Options.DefaultSmileSize)
                Paint.Oval(g,Paint.C(0xc67a3a),SliderPosition(c,Options.DefaultSmileSize),y,1.75f,1.75f);
            if(hot)Paint.Oval(g,Paint.C(0xffdfb8),x,y,11,11);
            Paint.Oval(g,Paint.C(enabled?0xf0872c:0xd5cec8),x,y,7.6f,7.6f);
            Paint.Oval(g,Color.White,x,y,5.2f,5.2f);
            Rectangle box=ValueBox(c);
            Paint.Fill(g,Paint.C(!enabled?0xf4f2ef:hot?0xffe8c8:0xfff4e6),box.X,box.Y,box.Width,box.Height,7);
            Paint.Text(g,text,box.X,box.Y,box.Width,box.Height,12,accent,enabled,true);
        }
        private static void Footer(Graphics g,Choice which,string label,Choice hover)
        {
            Rectangle r=Areas[which];
            Paint.Fill(g,Paint.C(which==hover?0xffead7:0xf7f4f0),r.X,r.Y,r.Width,r.Height,10);
            Paint.Text(g,label,r.X,r.Y,r.Width,r.Height,12.5f,which==hover?Accent:Soft,false,true);
        }
        public static void Draw(Graphics g,Options prefs,Portraits faces,bool login,bool hidden,Choice hover,
            Choice page=Choice.Companion,int scroll=0)
        {
            Paint.Smooth(g);
            Paint.Fill(g,Paint.C(0xfffefc),0,0,W,H,20);
            Paint.Outline(g,Paint.C(0xeadfd4),.6f,.6f,W-1.2f,H-1.2f,20,1);
            Paint.Orange(g,30,28,10.4f);
            Paint.Text(g,"噜噜桌宠",49,10,178,33,16,Ink,true,false);
            // A small grip in the header, outside every clickable area.
            for(int i=0;i<5;i++)
            for(int j=0;j<2;j++)
                Paint.Oval(g,Paint.C(0xc5b7aa),151+i*5,24+j*5,1.35f,1.35f);
            Paint.Fill(g,Paint.C(hover==Choice.Reminders?0xffdfb3:0xffefd9),184,11,88,30,14);
            ReminderArt.Symbol(g,ReminderKind.Schedule,200,26,8.7f);
            Paint.Text(g,"日程提醒",211,10,59,32,12.4f,0xb74a14,true,false);
            if(hover==Choice.Close)Paint.Oval(g,Paint.C(0xf4eee8),292,26,13,13);
            using(var p=Paint.Stroke(Paint.C(Soft),1.65f))
            {
                g.DrawLine(p,287,21,297,31);g.DrawLine(p,297,21,287,31);
            }
            Card(g,Choice.Boy,"噜噜",faces.Boy,!prefs.Girl,hover==Choice.Boy);
            Card(g,Choice.Girl,"噜妹",faces.Girl,prefs.Girl,hover==Choice.Girl);
            Game(g,Choice.Laugh,"大笑",hover==Choice.Laugh);
            Game(g,Choice.Cry,"哭哭",hover==Choice.Cry);
            Game(g,Choice.Heart,"比心",hover==Choice.Heart);
            Game(g,Choice.Magic,"变橘子",hover==Choice.Magic);
            Game(g,Choice.Dance,"跳舞",hover==Choice.Dance);
            Game(g,Choice.Spin,"转圈",hover==Choice.Spin);
            Tabs(g,page,hover);
            string tip=null;
            if(page==Choice.Settings)
            {
                Slider(g,Choice.Size,"桌宠大小",prefs.Height,true,hover);
                Slider(g,Choice.SmileSize,"笑容大小",prefs.SmileSize,true,hover);
                Selector(g,"空闲互动",Choice.Idle0,Delays,prefs.IdleIndex,hover);
                Toggle(g,Choice.Top,"保持置顶",prefs.OnTop,hover);
                Toggle(g,Choice.Talk,"对话气泡",prefs.Talk,hover);
                Toggle(g,Choice.Pass,"鼠标穿透",prefs.Pass,hover);
                Toggle(g,Choice.Login,"登录时启动",login,hover);
                Paint.Fill(g,Paint.C(0xf0ebe5),20,419,W-40,1,.5f);
                Toggle(g,Choice.AutoFade,"空闲时半透明",prefs.AutoFade,hover);
                Paint.Text(g,prefs.AutoFade?"悬停 2 秒显形":"始终清晰显示",120,425,131,31,11.5f,Soft,false,false);
                Slider(g,Choice.Transparency,"透明度",prefs.Transparency,prefs.AutoFade,hover);
                Slider(g,Choice.FadeDelay,"等待时间",prefs.FadeDelay,prefs.AutoFade,hover);
                tip="左键拖动换位置  ·  右键拖动转视角  ·  双击看表演";
                if(IsSlider(hover))tip=hover==Choice.Size?"拖动调节大小  ·  点数值输入 60～480px"
                    :hover==Choice.SmileSize?"只调整露齿笑  ·  点数值输入 70～130%"
                    :!prefs.AutoFade?"打开「空闲时半透明」后即可调节"
                    :hover==Choice.Transparency?"越高越透明  ·  点数值输入 0～99%":"动作结束后变淡  ·  点数值输入 0～300 秒";
            }
            else if(page==Choice.Play)tip=PlayPage(g,prefs,hover);
            else if(page==Choice.Skins)WardrobePage(g,prefs,faces,hover,scroll);
            else tip=CompanionPage(g,prefs,hover);
            if(tip!=null)
            {
                if(prefs.Pass&&hover==Choice.None)tip="点托盘头像 → 设置，可关闭鼠标穿透";
                Paint.Text(g,tip,12,544,W-24,25,11,prefs.Pass?Accent:0x856f60,false,true);
            }
            Footer(g,Choice.Home,"回到右下角",hover);
            Footer(g,Choice.Hide,hidden?"显示桌宠":"暂时隐藏",hover);
            Footer(g,Choice.Exit,"退出",hover);
        }
    }

    internal sealed partial class PetPanel
#if !LULU_LINUX
        : Form
#endif
    {
        private readonly WardrobeList wardrobe=new WardrobeList();
        internal bool PreviewingSmile
        {
            get{return page==Choice.Settings&&(down==Choice.SmileSize||hover==Choice.SmileSize);}
        }
        private int Value(Choice c)
        {
            return c==Choice.Size?prefs.Height:c==Choice.SmileSize?prefs.SmileSize:
                c==Choice.Transparency?prefs.Transparency:prefs.FadeDelay;
        }
        private void SetSlider(Choice c,int value,bool commit)
        {
            if(!PanelArt.IsSlider(c)||!PanelArt.SliderEnabled(c,prefs))return;
            value=Math.Max(PanelArt.Minimum(c),Math.Min(PanelArt.Maximum(c),value));
            if(c==Choice.Size)prefs.Height=value;
            else if(c==Choice.SmileSize)prefs.SmileSize=value;
            else if(c==Choice.Transparency)prefs.Transparency=value;
            else prefs.FadeDelay=value;
            // Live frames use the shared options. Save only when the gesture ends.
            if(commit)choose(c);
#if LULU_LINUX
            Draw();
#else
            Invalidate();
#endif
        }
        private bool InWardrobe(float x,float y)
        {
            return page==Choice.Skins&&WardrobeList.Contains(x/dpi,y/dpi);
        }
        private void RevealLook(Choice c)
        {
            if(c==Choice.Skins)wardrobe.Reveal(prefs.Girl,prefs.SelectedLook(prefs.Girl));
            else if(WardrobeList.IsCard(c))wardrobe.Reveal(prefs.Girl,WardrobeList.Index(c));
        }
#if !LULU_LINUX
        internal void Open()
        {
            Show();
            Win.SetForegroundWindow(Handle);
            Activate();
        }
        private readonly Options prefs;
        private readonly Portraits faces;
        private readonly Action<Choice> choose;
        private readonly bool hidden;
        private float dpi;
        private Choice hover,down,page=Choice.Companion;
        private bool login,moving,listening;
        private readonly IntPtr petWindow;
        private Size? grab;
        private Rectangle dragThreshold;
        protected override CreateParams CreateParams
        {
            get {var cp=base.CreateParams;cp.ClassStyle|=0x00020000;cp.ExStyle|=0x80;return cp;}
        }
        public PetPanel(Point origin,Options settings,Portraits portraits,bool isHidden,Action<Choice> callback,Rectangle pet,IntPtr petHandle)
        {
            Text="噜噜桌宠";
            prefs=settings;wardrobe.Preferences=prefs;faces=portraits;hidden=isHidden;choose=callback;petWindow=petHandle;
            login=Login.Enabled();
            KeyPreview=true;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            Place(origin,null,pet);
        }
#endif
        private static Rectangle Fit(int x,int y,int w,int h,Rectangle area)
        {
            return new Rectangle(Math.Max(area.Left+6,Math.Min(x,area.Right-w-6)),
                Math.Max(area.Top+6,Math.Min(y,area.Bottom-h-6)),w,h);
        }
        internal static float FitScale(Rectangle area,float density,Rectangle pet)
        {
            float normal=Math.Min(density,Math.Min((area.Height-14f)/PanelArt.H,(area.Width-14f)/PanelArt.W));
            if(!pet.IntersectsWith(area))return normal;
            // If there is no room on any side at the requested DPI, reduce
            // the panel just enough to fit. Keep it legible on tiny displays.
            int margin=6+(int)Math.Ceiling(12*normal);
            int beside=Math.Max(pet.Left-area.Left,area.Right-pet.Right)-margin;
            int above=Math.Max(pet.Top-area.Top,area.Bottom-pet.Bottom)-margin;
            float room=Math.Max(beside/(float)PanelArt.W,above/(float)PanelArt.H);
            return Math.Min(normal,Math.Max(.8f,room));
        }
        internal static Rectangle Placement(Point origin,Rectangle area,float scale,PointF? offset,
                                            Rectangle pet=default(Rectangle))
        {
            int w=(int)Math.Round(PanelArt.W*scale),h=(int)Math.Round(PanelArt.H*scale);
            if(offset.HasValue)
                return Fit(origin.X-(int)Math.Round(offset.Value.X*scale),
                           origin.Y-(int)Math.Round(offset.Value.Y*scale),w,h,area);
            int x=origin.X+12,y=origin.Y-h/2;
            if(x+w>area.Right-6)x=origin.X-w-12;
            Rectangle normal=Fit(x,y,w,h,area);
            int gap=(int)Math.Ceiling(12*scale);
            if(!pet.IntersectsWith(area)||!Rectangle.Inflate(pet,gap,gap).IntersectsWith(normal))
                return normal; // Opened from the notification area or on another screen.
            Rectangle[] choices={
                Fit(pet.Right+gap,y,w,h,area),Fit(pet.Left-gap-w,y,w,h,area),
                Fit(origin.X-w/2,pet.Top-gap-h,w,h,area),Fit(origin.X-w/2,pet.Bottom+gap,w,h,area)
            };
            // Prefer a side to preserve the space above the pet for bubbles.
            int best=int.MaxValue;
            foreach(Rectangle candidate in choices)
            {
                Rectangle overlap=Rectangle.Intersect(candidate,pet);
                int covered=overlap.Width*overlap.Height;
                if(covered==0)return candidate;
                if(covered<best){normal=candidate;best=covered;}
            }
            return normal;
        }
#if !LULU_LINUX
        internal void Avoid(Rectangle pet)
        {
            if(Bounds.IntersectsWith(pet)&&!grab.HasValue&&!wardrobe.Pressed&&!PanelArt.IsSlider(down))
                Place(new Point(pet.Left+pet.Width/2,pet.Top+pet.Height/2),null,pet);
        }
        private void Place(Point origin,PointF? offset,Rectangle pet=default(Rectangle))
        {
            Rectangle area=Screen.FromPoint(origin).WorkingArea;
            float scale=FitScale(area,Win.Density(origin),pet);
            Bounds=Placement(origin,area,scale,offset,pet);
            if(dpi!=scale)
            {
                dpi=scale;
                using(var path=Lulu.Paint.Box(0,0,Width,Height,20*dpi))Region=new Region(path);
                Invalidate();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.ScaleTransform(dpi,dpi);
            PanelArt.Draw(e.Graphics,prefs,faces,login,hidden,hover,page,wardrobe.Offset);
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            listening=Win.PanelMouseInput(Handle);
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            if(listening) {Win.PanelMouseInput(IntPtr.Zero);listening=false;}
            base.OnHandleDestroyed(e);
        }
        protected override void WndProc(ref Message m)
        {
            // Read only button presses. Do not capture the outside click or
            // interfere with the window that the user is trying to click.
            ushort buttons=m.Msg==0x00ff?Win.PressedButtons(m.LParam):(ushort)0;
            base.WndProc(ref m);
            if(buttons!=0&&!IsDisposed&&Visible)
                CheckOutside(Win.CursorPoint(),(buttons&4)!=0);
        }
        internal void CheckOutside(Point screen,bool rightButton)
        {
            if(Capture||!Visible||Disposing||IsDisposed)return;
            Point p=PointToClient(screen);
            if(ClientRectangle.Contains(p)&&(Region==null||Region.IsVisible(p)))return;
            // A right click directly on the pet is already a toggle on button up.
            if(rightButton&&Win.WindowFromPoint(screen)==petWindow)return;
            Close();
        }
        private TextBox number;
        private Choice editing;
        private void EditValue(Choice c)
        {
            editing=c;
            Rectangle box=PanelArt.ValueBox(c);
            var field=new TextBox {Name=c.ToString(),BorderStyle=BorderStyle.None,
                TextAlign=HorizontalAlignment.Center,MaxLength=3,BackColor=Lulu.Paint.C(0xffe8c8),
                ForeColor=Lulu.Paint.C(0xad4309),Font=Lulu.Paint.FontOf(12*dpi,true),
                Text=Value(c).ToString()};
            number=field;
            Controls.Add(field);
            field.Width=(int)Math.Round((box.Width-8)*dpi);
            field.Location=new Point((int)Math.Round((box.Left+4)*dpi),
                (int)Math.Round((box.Top+box.Height/2f)*dpi-field.Height/2f));
            field.KeyPress+=delegate(object s,KeyPressEventArgs e)
            {
                if(!char.IsControl(e.KeyChar)&&!char.IsDigit(e.KeyChar))e.Handled=true;
            };
            field.Leave+=delegate{FinishEdit(true);};
            field.Focus();
            field.SelectAll();
        }
        private void FinishEdit(bool save)
        {
            TextBox field=number;
            if(field==null)return;
            number=null;
            int value;
            if(save&&int.TryParse(field.Text,out value))SetSlider(editing,value,true);
            Font font=field.Font;
            field.Dispose();
            font.Dispose();
            Invalidate();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            FinishEdit(true);
            base.OnFormClosing(e);
        }
        private void Nudge(Choice c,int steps)
        {
            SetSlider(c,Value(c)+steps,true);
        }
        private bool NeedsTouch(Choice c)
        {
            return prefs.Pass&&(c==Choice.Feed||c==Choice.HighFive);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Choice c=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
            if(page==Choice.Skins&&down==Choice.None&&!grab.HasValue&&e.Delta!=0)
            {
                wardrobe.Wheel(prefs.Girl,e.Delta);
                hover=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
                Invalidate();
            }
            else if(number==null&&PanelArt.IsSlider(c)&&e.Delta!=0&&down==Choice.None)
                Nudge(c,Math.Sign(e.Delta)*Math.Max(1,Math.Abs(e.Delta)/120));
            else base.OnMouseWheel(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(wardrobe.Pressed)
            {
                wardrobe.Move(prefs.Girl,e.Y/dpi);
                if(wardrobe.Dragging){hover=Choice.None;Cursor=Cursors.SizeNS;Invalidate();}
                return;
            }
            if(PanelArt.IsSlider(down))
            {
                SetSlider(down,PanelArt.SliderValue(down,e.X/dpi),false);
                return;
            }
            if(grab.HasValue)
            {
                // Client coordinates change as the panel moves. Keep the
                // initial grip in screen pixels until the pointer is released.
                Point pointer=PointToScreen(e.Location);
                if(!moving && dragThreshold.Contains(pointer))return;
                moving=true;
                Location=pointer-grab.Value;
                return;
            }
            Choice c=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
            Cursor=NeedsTouch(c)?Cursors.Default:PanelArt.IsSlider(c)?(!PanelArt.SliderEnabled(c,prefs)?Cursors.Default:
                e.X/dpi>=PanelArt.ValueBox(c).Left?Cursors.IBeam:Cursors.SizeWE)
                :c==Choice.None?(InWardrobe(e.X,e.Y)?Cursors.SizeNS:Cursors.SizeAll):Cursors.Hand;
            if(c!=hover){hover=c;Invalidate();}
        }
        protected override void OnMouseLeave(EventArgs e) {hover=Choice.None;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(e.Button!=MouseButtons.Left)return;
            FinishEdit(true);
            down=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
            if(InWardrobe(e.X,e.Y))
            {
                wardrobe.Begin(prefs.Girl,e.X/dpi,e.Y/dpi);
                Capture=true;
                if(wardrobe.Dragging){hover=Choice.None;Invalidate();}
                return;
            }
            if(PanelArt.IsSlider(down))
            {
                if(!PanelArt.SliderEnabled(down,prefs)){down=Choice.None;return;}
                hover=down;
                if(e.X/dpi>=PanelArt.ValueBox(down).Left)
                {
                    down=Choice.None;
                    EditValue(hover);
                    return;
                }
                Capture=true;
                SetSlider(down,PanelArt.SliderValue(down,e.X/dpi),false);
                return;
            }
            if(down!=Choice.None)return;
            Point pointer=PointToScreen(e.Location);
            Size threshold=SystemInformation.DragSize;
            dragThreshold=new Rectangle(pointer.X-threshold.Width/2,pointer.Y-threshold.Height/2,threshold.Width,threshold.Height);
            grab=new Size(e.Location);
            Cursor=Cursors.SizeAll;
            Capture=true;
        }
        private void EndMove(Point pointer)
        {
            Size start=grab.Value;
            grab=null;
            if(!moving)return;
            moving=false;
            // Refit once at the destination, allowing smooth travel across
            // monitor edges even when the monitors use different scales.
            Place(pointer,new PointF(start.Width/dpi,start.Height/dpi));
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if(Disposing || IsDisposed || Capture)return;
            wardrobe.Release();
            Choice released=down;
            down=Choice.None;
            if(PanelArt.IsSlider(released))choose(released);
            if(grab.HasValue)EndMove(Location+grab.Value);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(e.Button!=MouseButtons.Left)return;
            if(grab.HasValue)
            {
                EndMove(PointToScreen(e.Location));
                Capture=false;
                return;
            }
            Choice c=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
            Choice pressed=down;
            down=Choice.None;
            if(wardrobe.Pressed)
            {
                wardrobe.Move(prefs.Girl,e.Y/dpi);
                bool dragged=wardrobe.Release();
                Capture=false;
                if(dragged)
                {
                    hover=PanelArt.Pick(e.X/dpi,e.Y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
                    Cursor=hover!=Choice.None?Cursors.Hand:InWardrobe(e.X,e.Y)?Cursors.SizeNS:Cursors.SizeAll;
                    Invalidate();
                    return;
                }
            }
            if(PanelArt.IsSlider(pressed))
            {
                Capture=false;
                SetSlider(pressed,PanelArt.SliderValue(pressed,e.X/dpi),true);
                return;
            }
            if(c==pressed&&c!=Choice.None)SelectItem(c);
        }
        private void SelectItem(Choice c)
        {
            if(PanelArt.IsSlider(c))return;
            if(NeedsTouch(c))return;
            RevealLook(c);
            if(c>=Choice.Companion&&c<=Choice.Settings)
            {
                page=c;hover=c;Invalidate();
                return;
            }
            bool roleInWardrobe=page==Choice.Skins&&!hidden&&(c==Choice.Girl||c==Choice.Boy);
            bool close=!roleInWardrobe&&!WardrobeList.IsCard(c)&&(c<=Choice.Spin||c>=Choice.TryPerch);
            if(close)Close();
            if(c!=Choice.Close) choose(c);
            if(roleInWardrobe)wardrobe.Clamp(prefs.Girl);
            if(!IsDisposed) {login=Login.Enabled();Invalidate();}
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(number!=null)
            {
                if(keyData==Keys.Enter||keyData==Keys.Escape||keyData==Keys.Tab)
                {
                    FinishEdit(keyData!=Keys.Escape);
                    return true;
                }
                return base.ProcessCmdKey(ref msg,keyData);
            }
            if(keyData==Keys.Escape) { Close();return true;}
            if(page==Choice.Skins&&(keyData==Keys.Up||keyData==Keys.Down||keyData==Keys.Home||keyData==Keys.End))
            {
                int step=keyData==Keys.Home?-wardrobe.Count(prefs.Girl):keyData==Keys.End?wardrobe.Count(prefs.Girl):
                    keyData==Keys.Up?-WardrobeList.Columns:WardrobeList.Columns;
                hover=wardrobe.Navigate(prefs.Girl,hover,prefs.SelectedLook(prefs.Girl),step);
                Invalidate();return true;
            }
            if(PanelArt.IsSlider(hover)&&PanelArt.SliderEnabled(hover,prefs))
            {
                if(keyData==Keys.Left||keyData==Keys.Down){Nudge(hover,-1);return true;}
                if(keyData==Keys.Right||keyData==Keys.Up){Nudge(hover,1);return true;}
                if(keyData==Keys.Home||keyData==Keys.End)
                {
                    SetSlider(hover,keyData==Keys.Home?PanelArt.Minimum(hover):PanelArt.Maximum(hover),true);
                    return true;
                }
            }
            if(keyData==Keys.Tab||keyData==(Keys.Shift|Keys.Tab)||keyData==Keys.Right||keyData==Keys.Left)
            {
                int direction=keyData==Keys.Right||keyData==Keys.Tab?1:-1;
                int count=(int)Choice.Exit+wardrobe.Count(prefs.Girl)-Options.SkinCount(prefs.Girl);
                do {hover=(Choice)(((int)hover-1+direction+count)%count+1);}
                while(!PanelArt.OnPage(hover,page,prefs.Girl,wardrobe.Count(prefs.Girl)));
                if(WardrobeList.IsCard(hover))RevealLook(hover);
                Invalidate();return true;
            }
            if((keyData==Keys.Enter||keyData==Keys.Space)&&hover!=Choice.None) {SelectItem(hover);return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if(!IsDisposed && Visible) Close();
        }
#endif
    }
}
