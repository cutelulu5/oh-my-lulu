using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Lulu
{
    internal static partial class PanelArt
    {
        private static readonly string[] pages={"陪伴","换肤","设置"};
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
                float x=r.X+27,y=r.Y+17;
                using(var pen=Paint.Stroke(Paint.C(color),1.5f))
                {
                    if(tab==Choice.Companion)
                    {
                        Paint.Oval(g,pen.Color,x,y+2.6f,5.3f,4.3f);
                        for(int j=-1;j<=1;j++)
                            Paint.Oval(g,pen.Color,x+5.2f*j,y-5.5f+j*j*1.8f,1.9f,2.4f);
                    }
                    else if(tab==Choice.Skins)
                    {
                        var state=g.Save();
                        g.TranslateTransform(x,y);pen.LineJoin=LineJoin.Round;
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
                Paint.Text(g,pages[i],r.X+37,r.Y,38,r.Height,13,color,on,true);
            }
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
                "偷吃图标",prefs.Threshold>0?"等你回来就还给你":"空闲互动已关闭","试一试");
            Selector(g,"鼓励间隔",Choice.Rate0,rates,prefs.CheerIndex,hover);
            if(hover==Choice.Walk||hover==Choice.TryWalk)return "在当前屏幕散步  ·  点一下就停在原地";
            if(hover==Choice.Perch)return "在同一扇窗口工作约 10 秒，就有机会探头";
            if(hover==Choice.Snack)return prefs.Threshold==0?"在「设置」开启空闲互动，即可自动偷吃":
                "只对可见的桌面图标做动画，不改动文件";
            if(hover==Choice.TryPerch)return "先看它爬窗，再动动鼠标逗它";
            if(hover==Choice.TrySnack)return "用小爱心文件夹演示，稍等就会还回来";
            if(hover==Choice.TryCheer)return "现在看一句，不会改变开关设置";
            if(hover==Choice.Cheer||hover>=Choice.Rate0&&hover<=Choice.Rate3)
                return !prefs.Talk?"在「设置」开启对话气泡，即可看到自动鼓励":
                    "工作约 1 分钟后第一次鼓励，之后按间隔出现";
            return prefs.Walk&&prefs.Perch?"散步和趴窗随机切换  ·  点按钮立即体验":"点开关设置自动互动  ·  点按钮立即体验";
        }
        private static string WardrobePage(Graphics g,Options prefs,Portraits faces,Choice hover)
        {
            for(int i=0;i<Options.SkinCount;i++)
            {
                Choice slot=Choice.Skin0+i;
                Rectangle r=Areas[slot];
                Outfit outfit=Outfit.All[i];
                bool on=prefs.Skin==i;
                Paint.Fill(g,Paint.C(outfit.Paper),r.X,r.Y,r.Width,r.Height,15);
                if(on||slot==hover)Paint.Outline(g,Paint.C(outfit.Ink,on?228:120),
                    r.X+1,r.Y+1,r.Width-2,r.Height-2,14,on?1.8f:1.2f);
                int x=r.X+r.Width/2;
                Paint.Oval(g,Paint.C(outfit.Ink,28),x,r.Y+108,31,4);
                g.DrawImage(faces.Look(prefs.Girl,i),new Rectangle(x-39,r.Y+6,78,104));
                if(on)
                {
                    int cx=r.Right-17,cy=r.Top+17;
                    Paint.Oval(g,Paint.C(outfit.Ink),cx,cy,9,9);
                    using(var p=Paint.Stroke(Color.White,1.9f))
                        g.DrawLines(p,new[]{new PointF(cx-4,cy),new PointF(cx-1,cy+3),new PointF(cx+4,cy-3)});
                }
                Paint.Text(g,outfit.Name,r.Left,r.Y+111,r.Width,25,12.7f,outfit.Ink,true,true);
            }
            return (prefs.Girl?"噜妹":"噜噜")+"的衣橱  ·  点选换装，两位角色各自保存";
        }
    }
}
