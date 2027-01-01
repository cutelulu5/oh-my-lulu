using System;
using System.Drawing;

namespace Lulu
{
    internal sealed partial class Studio
    {
        private const int Ink=0x3f3028,SoftInk=0x786b62,Line=0xeee5db,Button=0xf8f5f1,
            Accent=0x9b4015,Orange=0xc05017,SelectedBg=0xffead6,Paper=0xfffdfa;
        private static void Fill(Graphics g,Rectangle r,int color,float round)
        {
            Paint.Fill(g,Paint.C(color),r.X,r.Y,r.Width,r.Height,round);
        }
        private static void Stroke(Graphics g,Rectangle r,int color,float round,float width=1)
        {
            Paint.Outline(g,Paint.C(color),r.X+.5f,r.Y+.5f,r.Width-1,r.Height-1,round,width);
        }
        private static void Label(Graphics g,string text,Rectangle r,float size,int color,bool bold)
        {
            Paint.Text(g,text,r.X,r.Y,r.Width,r.Height,size,color,bold,true);
        }
        private static void Rule(Graphics g,int x,int y,int x2,int y2)
        {
            using(var p=new Pen(Paint.C(Line),1))g.DrawLine(p,x,y,x2,y2);
        }
        private static void Dot(Graphics g,float x,float y,float radius,int rgb)
        {
            Paint.Oval(g,Paint.C(rgb),x,y,radius,radius);
            using(var p=new Pen(Paint.C(0x473324,38),1))g.DrawEllipse(p,x-radius,y-radius,2*radius,2*radius);
        }
        private void Action(Graphics g,Tool tool,string label,bool on=false,bool primary=false)
        {
            Rectangle r=Box(tool);
            bool hit=hover==tool||down==tool;
            int color=primary?0xffffff:on?Accent:tool==Tool.Delete?0xa5453b:Ink;
            int bg=primary?(hit?0xa13f12:Orange):on?SelectedBg:hit?0xf3e9df:Button;
            if(tool==Tool.Undo&&draft.History.Count==0)color=0x95877d;
            Fill(g,r,bg,10);
            if(on||hit&&!primary)Stroke(g,r,on?0xf1b786:0xe5d0bc,10);
            Label(g,label,r,primary?15:13,color,on||primary);
        }

        public void Draw(Graphics g)
        {
            Paint.Smooth(g);
            g.Clear(Paint.C(Paper));
            using(var brush=new SolidBrush(Paint.C(0xfbf4eb)))
                g.FillRectangle(brush,220,0,422,Height);
            Rule(g,220,0,220,Height);
            Rule(g,642,0,642,Height);
            DrawLooks(g);
            DrawModel(g);
            DrawColors(g);
            if(prompt!=Prompt.None)DrawPrompt(g);
            Paint.Outline(g,Paint.C(0xe7d9cb),.5f,.5f,Width-1,Height-1,1,1);
        }
        private void DrawLooks(Graphics g)
        {
            Paint.Fill(g,Paint.C(SelectedBg),20,20,37,37,13);
            var logo=g.Save();
            g.TranslateTransform(38.5f,38.5f);g.ScaleTransform(1.42f,1.42f);
            PanelArt.PaletteMark(g,0,0);
            g.Restore(logo);
            Paint.Text(g,"配色试衣间",66,16,144,43,21,Ink,true,false);
            Action(g,Tool.Boy,"噜噜",!Girl);
            Action(g,Tool.Girl,"噜妹",Girl);
            int count=prefs.LookCount(Girl),wearing=prefs.SelectedLook(Girl);
            Paint.Text(g,"全部款式  "+count,21,113,125,30,12.5f,SoftInk,true,false);
            Paint.Text(g,(Index+1)+" / "+count,139,113,62,30,12,SoftInk,false,true);
            var crop=g.Save();
            g.SetClip((RectangleF)ListBox);
            for(int i=Offset/RowHeight;i<count;i++)
            {
                Rectangle r=Row(i);
                if(r.Top>=ListBox.Bottom)break;
                bool on=i==Index;
                bool hot=Tool.Item0+i==hover;
                if(on||hot)Fill(g,r,on?SelectedBg:Button,12);
                SkinDesign custom=prefs.Custom(Girl,i);
                Outfit outfit=Outfit.For(Girl,custom==null?i:custom.Style);
                Paint.Oval(g,Paint.C(outfit.Ink,24),r.X+31,r.Bottom-6,15,2);
                g.DrawImage(faces.Look(Girl,i,custom,fitting:true),r.X+10,r.Y+3,42,56);
                Draft pending;
                bool dirty=drafts.TryGetValue(Key(Girl,i,custom),out pending)&&pending.Changed;
                string caption=(custom!=null?"自定义":"")+(dirty?(custom!=null?" · 未保存":"未保存"):"");
                Paint.Text(g,custom==null?outfit.Name:PanelArt.ShortName(custom.Name,8),r.X+61,r.Y+(caption==""?0:-9),
                    117,r.Height,14,on?Accent:Ink,on,false);
                if(caption!="")Paint.Text(g,caption,r.X+61,r.Y+33,119,27,11.5f,dirty?Accent:SoftInk,false,false);
                if(i==wearing)
                {
                    int x=r.Right-14,y=r.Top+14;
                    Paint.Oval(g,Paint.C(Orange),x,y,7,7);
                    using(var p=Paint.Stroke(Color.White,1.6f))
                        g.DrawLines(p,new[]{new PointF(x-3,y),new PointF(x-1,y+2.3f),new PointF(x+3.3f,y-2.3f)});
                }
            }
            g.Restore(crop);
            if(MaxScroll>0)Fill(g,Thumb,down==Tool.Track?0xc18d67:0xd9cabd,2);
        }
        private void DrawModel(Graphics g)
        {
            string name=Recipe.Id==0?Outfit.For(Girl,Style).Name:Recipe.Name;
            Paint.Text(g,PanelArt.ShortName(name,12),246,12,252,45,19,Ink,true,false);
            Action(g,Tool.Stand,"站姿",Standing);
            Action(g,Tool.Sit,"坐姿",!Standing);
            float shadow=Standing?88:121;
            for(int i=0;i<10;i++)
                Paint.Oval(g,Paint.C(0x946438,6),432,Stage.Y+450,shadow+27-i*5,14-i);
            g.DrawImage(picture.Image,Stage);
            string tip=Comparing?"正在对比原色":Message??(Pointed==Dye.None?
                "拖动旋转  ·  点击衣服选区  ·  滚轮换装":"点击选择「"+Palette[Pointed].Name+"」  ·  拖动旋转");
            Paint.Text(g,tip,226,546,410,35,13,Message==null&&!Comparing?SoftInk:Accent,Message!=null,true);
            Action(g,Tool.Front,"正面",Turn==0&&Pitch==0);
            Action(g,Tool.Side,"右侧",Turn==90&&Pitch==0);
            Action(g,Tool.Back,"背面",Math.Abs(Turn)==180&&Pitch==0);
            Action(g,Tool.OtherSide,"左侧",Turn== -90&&Pitch==0);
            Action(g,Tool.Compare,Comparing?"查看原色":"按住对比",Comparing);
        }
        private void DrawColors(Graphics g)
        {
            Paint.Text(g,"选择区域",668,10,167,42,18,Ink,true,false);
            Action(g,Tool.Undo,"撤销");
            Rectangle close=Box(Tool.Close);
            if(hover==Tool.Close)Fill(g,close,Button,10);
            using(var pen=Paint.Stroke(Paint.C(SoftInk),2))
            {
                g.DrawLine(pen,994,24,1006,36);g.DrawLine(pen,1006,24,994,36);
            }
            for(int i=0;i<Palette.Parts.Count;i++)
            {
                Tool tool=Tool.Part0+i;
                Swatch part=Palette.Parts[i];
                bool on=part.Area==Selected;
                Rectangle r=Box(tool);
                bool hot=hover==tool||Pointed==part.Area;
                Fill(g,r,on?SelectedBg:hot?0xfff3e6:Button,9);
                if(on||hot)Stroke(g,r,on?0xe89656:0xe8b48b,9,on?1.35f:1);
                Dot(g,r.X+17,r.Y+16,8,ColorFor(part));
                Paint.Text(g,part.Name,r.X+31,r.Y,r.Width-32,r.Height,13,on?Accent:Ink,on,false);
            }
            Rule(g,668,252,1006,252);
            Dot(g,684,280,14,ColorValue);
            Paint.Text(g,Palette[Selected].Name,707,260,101,38,15,Ink,true,false);
            Field(g,Tool.Hex);
            Action(g,Tool.Reset,"还原此处");
            for(int i=0;i<3;i++)Slider(g,i);
            for(int i=0;i<Samples.Length;i++)
            {
                Rectangle r=Box(Tool.Swatch0+i);
                bool on=ColorValue==Samples[i];
                if(on||hover==Tool.Swatch0+i)
                    using(var p=new Pen(Paint.C(on?Accent:0xc8b09c),1.5f))g.DrawEllipse(p,r.X+1.5f,r.Y+2,28,28);
                Dot(g,r.X+15.5f,r.Y+16,11,Samples[i]);
            }
            Rule(g,668,478,1006,478);
            bool presets=Outfit.IsCollection(Girl,Style);
            Action(g,Tool.Original,presets?"整套原色":"还原整套原色",HasColors(Tool.Original));
            if(presets)
            {
                Action(g,Tool.Soft,"奶油浅彩",HasColors(Tool.Soft));
                Action(g,Tool.Bright,"晴夏果色",HasColors(Tool.Bright));
            }
            Rule(g,668,539,1006,539);
            Paint.Text(g,"皮肤名称",668,553,84,38,14,Ink,true,false);
            Field(g,Tool.Name);
            if(Recipe.Id!=0)
            {
                Action(g,Tool.Delete,"删除");
                Action(g,Tool.Copy,"另存为");
            }
            Action(g,Tool.Save,Recipe.Id==0?"保存并穿上":"更新并穿上",false,true);
        }
        private void Field(Graphics g,Tool field)
        {
            Rectangle r=Box(field);
            Fill(g,r,0xffffff,9);
            Stroke(g,r,hover==field?0xeb9856:0xe0d4c8,9);
            if(field==Tool.Name)
                Paint.Text(g,Recipe.Name,r.X+12,r.Y,r.Width-21,r.Height,14,Ink,false,false);
            else Label(g,FieldText(field),r,14,Ink,true);
        }
        private void Slider(Graphics g,int i)
        {
            Tool tool=Tool.SlideR+i;
            Rectangle r=Box(tool);
            float y=r.Top+r.Height*.5f;
            Paint.Text(g,"RGB"[i].ToString(),666,r.Top,24,r.Height,14,Ink,true,true);
            Dot(g,r.Left,y,4,WithChannel(ColorValue,i,0));
            Dot(g,r.Right-1,y,4,WithChannel(ColorValue,i,255));
            for(int n=0;n<r.Width;n+=2)
            {
                int value=n*255/(r.Width-1);
                using(var b=new SolidBrush(Paint.C(WithChannel(ColorValue,i,value))))
                    g.FillRectangle(b,r.Left+n,y-4,3,8);
            }
            Paint.Outline(g,Paint.C(Ink,36),r.Left-4,y-4,r.Width+7,8,4,1);
            float x=r.Left+(r.Width-1)*Channel(i)/255f;
            Paint.Oval(g,Paint.C(Ink,36),x,y+1,10.5f,10.5f);
            Paint.Oval(g,Color.White,x,y,9.5f,9.5f);
            Dot(g,x,y,6.6f,ColorValue);
            Field(g,Tool.Red+i);
        }
        private void DrawPrompt(Graphics g)
        {
            bool remove=prompt==Prompt.Remove;
            using(var b=new SolidBrush(Paint.C(0x321f15,86)))g.FillRectangle(b,0,0,Width,Height);
            Paint.Fill(g,Paint.C(Paper),309,239,414,196,20);
            Paint.Text(g,remove?"删除这套皮肤？":"放弃未保存的配色？",326,256,380,40,20,Ink,true,true);
            Paint.Text(g,remove?"将删除「"+draft.Start.Name+"」，保留原款。":"关闭后，所有未保存的草稿都会丢失。",
                325,300,382,50,14,SoftInk,false,true);
            Action(g,Tool.Cancel,remove?"取消":"继续编辑");
            Action(g,Tool.Confirm,remove?"确认删除":"放弃并关闭",false,true);
        }
    }
}
