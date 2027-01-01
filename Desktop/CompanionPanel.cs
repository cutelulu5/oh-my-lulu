using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Lulu
{
    internal static partial class PanelArt
    {
        private static readonly string[] pages={"陪伴","玩耍","换肤","设置"};
        private static readonly string[] rates=Array.ConvertAll(Options.CheerMinutes,delegate(int n){return n+" 分";});
        private static void Tabs(Graphics g,Choice page,Choice hover)
        {
            Paint.Fill(g,Paint.C(0xf5f1eb),18,199,286,38,12);
            for(int i=0;i<pages.Length;i++)
            {
                Choice tab=Choice.Companion+i;
                Rectangle r=Areas[tab];
                bool on=tab==page;
                if(on)
                {
                    Paint.Fill(g,Color.White,r.X,r.Y,r.Width,r.Height,10);
                    Paint.Outline(g,Paint.C(0xeadfd4),r.X+.5f,r.Y+.5f,r.Width-1,r.Height-1,10,1);
                }
                int color=on||hover==tab?0xc45410:Soft;
                float x=r.X+17,y=r.Y+17;
                using(var pen=Paint.Stroke(Paint.C(color),1.5f))
                {
                    if(tab==Choice.Companion)
                    {
                        Paint.Oval(g,pen.Color,x,y+2.6f,5.3f,4.3f);
                        for(int j=-1;j<=1;j++)
                            Paint.Oval(g,pen.Color,x+5.2f*j,y-5.5f+j*j*1.8f,1.9f,2.4f);
                    }
                    else if(tab==Choice.Play)
                    {
                        g.DrawEllipse(pen,x-7,y-7,14,14);
                        g.DrawBezier(pen,x-6,y-3,x-1,y-3,x+1,y+1,x-1,y+6.5f);
                        g.DrawBezier(pen,x+6,y+3,x+1,y+3,x-1,y-1,x+1,y-6.5f);
                    }
                    else if(tab==Choice.Skins)
                    {
                        var state=g.Save();
                        g.TranslateTransform(x,y);
                        g.DrawLines(pen,new[]{new PointF(-3,-6),new PointF(-8,-3),new PointF(-6,1),
                            new PointF(-4.5f,0),new PointF(-4.5f,6.5f),new PointF(4.5f,6.5f),
                            new PointF(4.5f,0),new PointF(6,1),new PointF(8,-3),new PointF(3,-6)});
                        g.DrawArc(pen,-3,-9,6,6,0,180);
                        g.Restore(state);
                    }
                    else for(int j=-1;j<=1;j++)
                    {
                        float knob=x+(j==0?3:-3);
                        g.DrawLine(pen,x-7,y+5*j,x+7,y+5*j);
                        Paint.Oval(g,on?Color.White:Paint.C(0xf5f1eb),knob,y+5*j,1.9f,1.9f);
                        g.DrawEllipse(pen,knob-1.8f,y+5*j-1.8f,3.6f,3.6f);
                    }
                }
                Paint.Text(g,pages[i],r.X+26,r.Y,36,r.Height,13,color,on,true);
            }
        }
        private static void PlayRow(Graphics g,Choice choice,Choice hover,int paper,int ink,
            string title,string detail,bool enabled)
        {
            Rectangle r=Areas[choice];
            bool hot=enabled&&choice==hover;
            if(!enabled){paper=0xf5f2ee;ink=Soft;}
            Paint.Fill(g,Paint.C(paper),r.X,r.Y,r.Width,r.Height,15);
            if(hot)Paint.Outline(g,Paint.C(ink,140),r.X+.6f,r.Y+.6f,r.Width-1.2f,r.Height-1.2f,15,1.2f);
            float x=r.X+34,y=r.Y+34;
            Paint.Oval(g,Color.White,x,y,22,22);
            if(choice==Choice.Feed)
            {
                Paint.Orange(g,x-1,y+2,12.3f);
                Paint.Star(g,x+10,y-9,4.3f,Paint.C(0xffb732));
            }
            else if(choice==Choice.HighFive)
            {
                Paint.Oval(g,Paint.C(0xf88d96),x,y+5,9,7.5f);
                for(int j=-1;j<=1;j++)Paint.Oval(g,Paint.C(0xee748b),x+8*j,y-7+j*j*3,3.2f,4.2f);
                Paint.Heart(g,x,y+4.5f,5.3f,Color.White);
            }
            else
            {
                var state=g.Save();g.TranslateTransform(x,y);Stamp(g,Choice.Walk);g.Restore(state);
            }
            Paint.Text(g,title,r.X+67,r.Y+9,174,26,15,enabled?ink:Soft,true,false);
            Paint.Text(g,detail,r.X+67,r.Y+34,185,23,12,Soft,false,false);
            if(!enabled)return;
            x=r.Right-24;
            Paint.Oval(g,hot?Paint.C(ink):Color.White,x,y,12,12);
            using(var p=Paint.Stroke(hot?Color.White:Paint.C(ink),1.9f))
                g.DrawLines(p,new[]{new PointF(x-1.6f,y-4),new PointF(x+2.4f,y),new PointF(x-1.6f,y+4)});
        }
        private static string PlayPage(Graphics g,Options prefs,Choice hover)
        {
            PlayRow(g,Choice.Feed,hover,0xffefd9,0xaf4d0c,"喂橘子","把头顶的橘子拖到嘴边",!prefs.Pass);
            PlayRow(g,Choice.HighFive,hover,0xffe9ed,0xbf405c,"击个掌","等它举起爪爪，点一下掌心",!prefs.Pass);
            PlayRow(g,Choice.Follow,hover,0xe1f5ee,0x1b7368,"跟我走","左右移动鼠标，带它走 15 秒",true);
            Paint.Heart(g,35,500,8,Paint.C(0xf37989));
            Paint.Text(g,"按住脸颊贴贴，松手收一颗心",50,487,250,25,12,Ink,false,false);
            Paint.Star(g,35,525,8,Paint.C(0xf4a034));
            Paint.Text(g,"在它身旁来回挥动鼠标，邀请它击掌",50,512,250,25,12,Ink,false,false);
            if(prefs.Pass)return "在「设置」关闭鼠标穿透，就能喂食和击掌";
            if(hover==Choice.Follow)return "它会留在当前屏幕  ·  点它就能停下";
            if(hover==Choice.Feed)return "橘子发光时，轻点一下也能喂给它";
            return "点一项开始玩  ·  右键打开面板即可结束";
        }
        private static void Stamp(Graphics g,Choice toggle)
        {
            if(toggle==Choice.Walk)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    var s=g.Save();g.TranslateTransform(6.7f*i,-3*i);g.RotateTransform(17*i);
                    Color c=Paint.C(i<0?0xffad52:0xe87932);
                    Paint.Oval(g,c,0,3,5.3f,5.3f);
                    for(int j=-1;j<=1;j++)Paint.Oval(g,c,j*4.48f,-4.3f+j*j*1.48f,1.82f,2.49f);
                    g.Restore(s);
                }
            }
            else if(toggle==Choice.Perch)
            {
                Paint.Fill(g,Paint.C(0x55aa99),-13,-10,26,21,4);
                Paint.Fill(g,Paint.C(0xf8fffa),-10,-5,20,13,2);
                Paint.Orange(g,0,1.5f,7);
                for(int j=-1;j<=1;j+=2)Paint.Oval(g,Paint.C(0xffbf60),j*5.7f,8,2.55f,2.55f);
            }
            else if(toggle==Choice.Snack)SnackScene.Folder(g,28);
            else
            {
                Paint.Fill(g,Paint.C(0xee748b),-12,-10,24,19,7);
                using(var b=new SolidBrush(Paint.C(0xee748b)))
                    g.FillPolygon(b,new[]{new PointF(-6,7),new PointF(-7,13),new PointF(1,7)});
                Paint.Heart(g,0,0,6.5f,Color.White);
            }
        }

        private static void Activity(Graphics g,Choice toggle,Choice preview,bool enabled,Choice hover,
            int paper,int ink,string name,string detail,string action)
        {
            Rectangle r=Areas[toggle],b=Areas[preview];
            bool hot=hover==preview;
            Paint.Fill(g,Paint.C(paper),r.X,r.Y,r.Width,117,14);
            var state=g.Save();g.TranslateTransform(r.X+24,r.Y+21);Stamp(g,toggle);g.Restore(state);
            Switch(g,r.Right-46,r.Y+6,enabled);
            Paint.Text(g,name,r.X+11,r.Y+35,r.Width-18,23,13.5f,hover==toggle?ink:Ink,true,false);
            Paint.Text(g,detail,r.X+11,r.Y+55,r.Width-13,21,11,Soft,false,false);
            Paint.Fill(g,hot?Paint.C(ink):Color.White,b.X,b.Y,b.Width,b.Height,9);
            using(var brush=new SolidBrush(hot?Color.White:Paint.C(ink)))
            {
                float x=b.X+36,y=b.Y+15;
                g.FillPolygon(brush,new[]{new PointF(x-2.6f,y-4.7f),new PointF(x+4.5f,y),new PointF(x-2.6f,y+4.7f)});
            }
            Paint.Text(g,action,b.X+43,b.Y,46,30,12,hot?0xffffff:ink,true,true);
        }
        private static string CompanionPage(Graphics g,Options prefs,Choice hover)
        {
            Activity(g,Choice.Walk,Choice.TryWalk,prefs.Walk,hover,0xffefd9,0xaf4d0c,
                "随机散步","走到哪儿就坐在哪儿","走一走");
            Activity(g,Choice.Perch,Choice.TryPerch,prefs.Perch,hover,0xe1f5ee,0x1b7368,
                "趴窗陪伴","趴上窗沿看你工作","试一试");
            Activity(g,Choice.Cheer,Choice.TryCheer,prefs.Cheer,hover,0xffe9ed,0xbf405c,
                "工作鼓励",prefs.Talk?"给认真的你一句夸夸":"对话气泡已关闭","夸夸我");
            Activity(g,Choice.Snack,Choice.TrySnack,prefs.Snack,hover,0xeeeaff,0x6752a4,
#if LULU_LINUX
                "偷吃图标",prefs.Threshold>0?"叼走一枚爱心文件夹":"空闲互动已关闭","试一试");
#else
                "偷吃图标",prefs.Threshold>0?"等你回来就还给你":"空闲互动已关闭","试一试");
#endif
            Selector(g,"鼓励间隔",Choice.Rate0,rates,prefs.CheerIndex,hover);
            if(hover==Choice.Walk||hover==Choice.TryWalk)return "在当前屏幕散步  ·  点一下就停在原地";
            if(hover==Choice.Perch)return "在同一扇窗口工作约 10 秒，就有机会探头";
            if(hover==Choice.Snack)return prefs.Threshold==0?"在「设置」开启空闲互动，即可自动偷吃":
#if LULU_LINUX
                "用画出来的文件夹表演，鼠标一动就还你";
#else
                "只对可见的桌面图标做动画，不改动文件";
#endif
            if(hover==Choice.TryPerch)return "先看它爬窗，再动动鼠标逗它";
            if(hover==Choice.TrySnack)return "用小爱心文件夹演示，稍等就会还回来";
            if(hover==Choice.TryCheer)return "现在看一句，不会改变开关设置";
            if(hover==Choice.Cheer||hover>=Choice.Rate0&&hover<=Choice.Rate3)
                return !prefs.Talk?"在「设置」开启对话气泡，即可看到自动鼓励":
                    "工作约 1 分钟后第一次鼓励，之后按间隔出现";
            return prefs.Walk&&prefs.Perch?"散步和趴窗随机切换  ·  点按钮立即体验":"点开关设置自动互动  ·  点按钮立即体验";
        }
        // Fit both wardrobes above the hint and footer. Drawing and picking
        // use the same bounds, including the gaps between rows.
        private static void WardrobePage(Graphics g,Options prefs,Portraits faces,Choice hover,int offset)
        {
            bool girl=prefs.Girl;
            int count=prefs.LookCount(girl),selected=prefs.SelectedLook(girl);
            faces.PrepareLooks(girl,offset);
            Rectangle view=WardrobeList.View;
            var state=g.Save();
            g.SetClip((RectangleF)view);
            for(int i=0;i<count;i++)
            {
                Rectangle r=WardrobeList.Card(i,offset);
                if(!view.IntersectsWith(r))continue;
                Choice slot=WardrobeList.Slot(i);
                SkinDesign custom=prefs.Custom(girl,i);
                Outfit outfit=Outfit.For(girl,custom==null?i:custom.Style);
                bool on=selected==i;
                Paint.Fill(g,Paint.C(outfit.Paper),r.X,r.Y,r.Width,r.Height,13);
                if(on||slot==hover)Paint.Outline(g,Paint.C(outfit.Ink,on?228:120),
                    r.X+1,r.Y+1,r.Width-2,r.Height-2,12,on?1.7f:1.2f);
                int x=r.X+r.Width/2;
                Paint.Oval(g,Paint.C(outfit.Ink,28),x,r.Bottom-24,19,2.5f);
                g.DrawImage(faces.Look(girl,i,custom),new Rectangle(x-26,r.Y+2,52,69));
                if(on)
                {
                    int cx=r.Right-13,cy=r.Top+13;
                    Paint.Oval(g,Paint.C(outfit.Ink),cx,cy,7.5f,7.5f);
                    using(var p=Paint.Stroke(Color.White,1.7f))
                        g.DrawLines(p,new[]{new PointF(cx-3.2f,cy),new PointF(cx-.8f,cy+2.5f),new PointF(cx+3.4f,cy-2.4f)});
                }
                if(custom!=null)PaletteMark(g,r.Left+13,r.Top+13);
                Paint.Text(g,custom==null?outfit.Name:ShortName(custom.Name,7),r.Left+2,r.Bottom-23,r.Width-4,21,11.5f,outfit.Ink,true,true);
            }
            g.Restore(state);
            Rectangle bar=WardrobeList.Thumb(girl,offset,count);
            if(bar.Height<view.Height)
            {
                Paint.Fill(g,Paint.C(0xf3eee7),bar.X+4,view.Y,5,view.Height,2.5f);
                Paint.Fill(g,Paint.C(0xd59b68),bar.X+4,bar.Y,5,bar.Height,2.5f);
            }
            SkinDesign worn=prefs.Worn(girl);
            Paint.Text(g,"已穿 · "+(worn==null?Outfit.For(girl,prefs.Skin).Name:ShortName(worn.Name,9)),
                19,545,155,25,11.5f,Ink,true,false);
            Rectangle button=Areas[Choice.Studio];
            Paint.Fill(g,Paint.C(hover==Choice.Studio?0xffdebb:0xffedd7),button.X,button.Y,button.Width,button.Height,11);
            PaletteMark(g,button.X+23,button.Y+14);
            Paint.Text(g,"配色试衣间",button.X+32,button.Y,82,button.Height,13,0x934324,true,true);
        }
        internal static string ShortName(string name,int length)
        {
            if(name.Length<=length)return name;
            int cut=length-1;
            if(Char.IsHighSurrogate(name[cut-1]))cut--;
            return name.Substring(0,cut)+"…";
        }
        internal static void PaletteMark(Graphics g,int x,int y)
        {
            Paint.Oval(g,Color.White,x,y,9,9);
            Paint.Oval(g,Paint.C(0xea8659),x,y-3.5f,3.2f,3.2f);
            Paint.Oval(g,Paint.C(0x68ac99),x-3.5f,y+2,3.2f,3.2f);
            Paint.Oval(g,Paint.C(0xffc054),x+3.5f,y+2,3.2f,3.2f);
        }
    }
}
