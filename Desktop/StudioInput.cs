using System;
using System.Drawing;

namespace Lulu
{
    internal enum Tool
    {
        None,Move,Close,Boy,Girl,Stand,Sit,Compare,Front,Side,Back,OtherSide,
        Undo,Reset,Original,Soft,Bright,Red,Green,Blue,Hex,Name,Save,Copy,Delete,
        Cancel,Confirm,SlideR,SlideG,SlideB,Turn,Track,Swatch0=40,Part0=80,Item0=160
    }

    // One set of bounds for the artwork, picking and native text fields.
    internal sealed partial class Studio
    {
        public const int Width=1032,Height=680;
        internal static readonly Rectangle Stage=new Rectangle(238,65,388,476);
        internal static readonly Rectangle ListBox=new Rectangle(12,146,194,518);
        private static readonly Rectangle Track=new Rectangle(206,146,15,518);
        private const int RowHeight=65;
        private static readonly int[] Samples={0xfff5e3,0xffe8a3,0xffb36d,0xf0a3ac,0xc3574a,
            0x9ba57e,0x91d4ae,0x9dbfe2,0x445778,0xad714b};
        private enum Prompt {None,Remove,Leave}
        private Prompt prompt;
        private Tool hover,down;
        internal Dye Pointed {get;private set;}
        private bool moved,sliding;
        private int startX,startY,startOffset;
        private float startTurn,startPitch;
        private int MaxScroll {get{return Math.Max(0,prefs.LookCount(Girl)*RowHeight-2-ListBox.Height);}}
        private Rectangle Row(int i)
        {
            return new Rectangle(ListBox.X,ListBox.Top+i*RowHeight-Offset,ListBox.Width,RowHeight-2);
        }
        private Rectangle Thumb
        {
            get
            {
                int height=Math.Max(30,Track.Height*Track.Height/(Track.Height+MaxScroll));
                int y=(int)Math.Round(Offset*(Track.Height-height)/(double)Math.Max(1,MaxScroll));
                return new Rectangle(Track.X+5,Track.Y+y,4,height);
            }
        }
        private void Scroll(int offset){Offset=Math.Min(MaxScroll,Math.Max(0,offset));}
        public static float Fit(Rectangle work,float dpi)
        {
            return Math.Min(dpi,Math.Min((work.Width-20f)/Width,(work.Height-20f)/Height));
        }
        public static Rectangle BoundsFor(Rectangle work,float dpi)
        {
            int w=(int)Math.Ceiling(Width*dpi),h=(int)Math.Ceiling(Height*dpi);
            return new Rectangle(work.X+(work.Width-w)/2,work.Y+(work.Height-h)/2,w,h);
        }
        internal Rectangle Box(Tool tool)
        {
            bool saved=Recipe.Id!=0;
            bool presets=Outfit.IsCollection(Girl,Style);
            switch(tool)
            {
                case Tool.Close:return new Rectangle(982,12,36,36);
                case Tool.Boy:return new Rectangle(20,71,87,36);
                case Tool.Girl:return new Rectangle(111,71,87,36);
                case Tool.Stand:return new Rectangle(504,19,55,31);
                case Tool.Sit:return new Rectangle(561,19,55,31);
                case Tool.Turn:return Stage;
                case Tool.Compare:return new Rectangle(507,601,108,40);
                case Tool.Front:case Tool.Side:case Tool.Back:case Tool.OtherSide:
                    return new Rectangle(249+(tool-Tool.Front)*61,601,57,40);
                case Tool.Undo:return new Rectangle(895,14,76,33);
                case Tool.Reset:return new Rectangle(930,263,78,33);
                case Tool.Red:case Tool.Green:case Tool.Blue:
                    return new Rectangle(944,311+(tool-Tool.Red)*41,62,31);
                case Tool.SlideR:case Tool.SlideG:case Tool.SlideB:
                    return new Rectangle(704,311+(tool-Tool.SlideR)*41,223,31);
                case Tool.Hex:return new Rectangle(807,263,114,33);
                case Tool.Original:return new Rectangle(668,490,presets?94:338,34);
                case Tool.Soft:case Tool.Bright:
                    return presets?new Rectangle(770+122*(tool-Tool.Soft),490,114,34):Rectangle.Empty;
                case Tool.Name:return new Rectangle(754,553,252,38);
                case Tool.Delete:return saved?new Rectangle(664,609,69,45):Rectangle.Empty;
                case Tool.Copy:return saved?new Rectangle(747,609,90,45):Rectangle.Empty;
                case Tool.Save:return saved?new Rectangle(849,609,157,45):new Rectangle(668,609,338,45);
                case Tool.Cancel:return new Rectangle(358,369,145,40);
                case Tool.Confirm:return new Rectangle(519,369,155,40);
            }
            if(tool>=Tool.Item0)return Row(tool-Tool.Item0);
            if(tool>=Tool.Part0)
            {
                int n=tool-Tool.Part0;
                return new Rectangle(668+n%3*116,62+n/3*38,106,32);
            }
            if(tool>=Tool.Swatch0)return new Rectangle(664+(tool-Tool.Swatch0)*35,437,31,32);
            return Rectangle.Empty;
        }
        public static bool IsField(Tool tool){return tool>=Tool.Red&&tool<=Tool.Name;}
        public static bool IsSlide(Tool tool){return tool>=Tool.SlideR&&tool<=Tool.SlideB;}
        public Tool At(int x,int y)
        {
            if(prompt!=Prompt.None)
            {
                if(Box(Tool.Confirm).Contains(x,y))return Tool.Confirm;
                if(Box(Tool.Cancel).Contains(x,y))return Tool.Cancel;
                return Tool.None;
            }
            if(ListBox.Contains(x,y))
            {
                int i=(y-ListBox.Y+Offset)/RowHeight;
                if(i<prefs.LookCount(Girl)&&Row(i).Contains(x,y))return Tool.Item0+i;
            }
            if(Track.Contains(x,y))return Tool.Track;
            for(Tool t=Tool.Close;t<=Tool.Turn;t++)
                if(t!=Tool.Confirm&&t!=Tool.Cancel&&Box(t).Contains(x,y))return t;
            for(int i=0;i<Palette.Parts.Count;i++)
                if(Box(Tool.Part0+i).Contains(x,y))return Tool.Part0+i;
            for(int i=0;i<Samples.Length;i++)
                if(Box(Tool.Swatch0+i).Contains(x,y))return Tool.Swatch0+i;
            return y<56?Tool.Move:Tool.None;
        }

        private void Slide(int x)
        {
            Rectangle track=Box(down);
            int value=(int)Math.Round(255.0*Math.Min(1,Math.Max(0,(x-track.X)/(float)(track.Width-1))));
            int rgb=WithChannel(ColorValue,down-Tool.SlideR,value);
            if(rgb==ColorValue)return;
            DyeSelected(rgb,!sliding);
            sliding=true;
        }
        public Tool Down(int x,int y)
        {
            if(down!=Tool.None)CancelDrag();
            Pointed=Dye.None;
            hover=down=At(x,y);
            startX=x;startY=y;
            startTurn=Turn;startPitch=Pitch;
            moved=sliding=false;
            Message=null;
            if(down==Tool.Compare){Comparing=true;Repaint();}
            if(IsSlide(down))Slide(x);
            if(down==Tool.Track&&!Thumb.Contains(Thumb.X,y))
                Scroll((y-Track.Y-Thumb.Height/2)*MaxScroll/Math.Max(1,Track.Height-Thumb.Height));
            startOffset=Offset;
            return down;
        }
        public bool Move(int x,int y)
        {
            if(down==Tool.None)
            {
                Tool next=At(x,y);
                Dye area=next==Tool.Turn?Region(x,y):Dye.None;
                if(hover==next&&area==Pointed)return false;
                Pointed=area;
                hover=next;return true;
            }
            int dx=x-startX,dy=y-startY;
            if(Math.Abs(dx)>3||Math.Abs(dy)>3)moved=true;
            if(IsSlide(down))Slide(x);
            else if(down==Tool.Turn&&moved)
            {
                Rotate(startTurn+dx*.94f,startPitch+dy*.27f,true);
                Message=null;
            }
            else if(down>=Tool.Item0&&moved)Scroll(startOffset-dy);
            else if(down==Tool.Track&&moved)
                Scroll(startOffset+dy*MaxScroll/Math.Max(1,Track.Height-Thumb.Height));
            else return false;
            return true;
        }
        public void CancelDrag()
        {
            down=hover=Tool.None;
            Pointed=Dye.None;
            if(Comparing){Comparing=false;Repaint();}
            if(picture==rotating)Render(false);
        }
        public Tool Up(int x,int y)
        {
            Tool pressed=down;
            if(x!=startX||y!=startY)Move(x,y);
            CancelDrag();
            hover=At(x,y);
            if(pressed!=hover||moved&&pressed>=Tool.Item0||pressed==Tool.None)return Tool.None;
            if(pressed==Tool.Turn&&!moved)
            {
                Dye area=Region(x,y);
                if(area!=Dye.None)SelectArea(area,false);
                else Message="点选衣服，或从右侧选择区域";
            }
            else if(IsField(pressed))return pressed;
            else Click(pressed);
            return Tool.None;
        }
        public void Wheel(int x,int y,int delta)
        {
            if(prompt!=Prompt.None||down!=Tool.None||delta==0)return;
            Tool tool=At(x,y);
            if(IsSlide(tool)||tool>=Tool.Red&&tool<=Tool.Blue)
            {
                int i=IsSlide(tool)?tool-Tool.SlideR:tool-Tool.Red;
                int value=Math.Max(0,Math.Min(255,Channel(i)+Math.Sign(delta)));
                DyeSelected(WithChannel(ColorValue,i,value));
            }
            else if(Stage.Contains(x,y))
            {
                int count=prefs.LookCount(Girl);
                SelectLook(Girl,(Index+count-Math.Sign(delta))%count);
            }
            else if(x<222)
            {
                Scroll(Offset-(int)Math.Round(delta*RowHeight/120.0));
                hover=At(x,y);
            }
        }
        public void RequestClose()
        {
            CancelDrag();
            if(prompt!=Prompt.None){prompt=Prompt.None;return;}
            if(Changed)prompt=Prompt.Leave;
            else Closed=true;
        }
        internal void Click(Tool tool)
        {
            Message=null;
            if(prompt!=Prompt.None)
            {
                if(tool==Tool.Confirm)
                {
                    if(prompt==Prompt.Leave)Closed=true;
                    else Save(false,true);
                }
                if(tool==Tool.Confirm||tool==Tool.Cancel)prompt=Prompt.None;
                return;
            }
            if(tool>=Tool.Item0)SelectLook(Girl,tool-Tool.Item0);
            else if(tool>=Tool.Part0)SelectArea(Palette.Parts[tool-Tool.Part0].Area,true);
            else if(tool>=Tool.Swatch0)DyeSelected(Samples[tool-Tool.Swatch0]);
            else if(tool>=Tool.Front&&tool<=Tool.OtherSide)Rotate((tool-Tool.Front)*90,0);
            else if(tool==Tool.Stand||tool==Tool.Sit){Standing=tool==Tool.Stand;Render(false);}
            else if(tool==Tool.Boy||tool==Tool.Girl)SelectLook(tool==Tool.Girl,last[tool==Tool.Girl?1:0]);
            else if(tool>=Tool.Original&&tool<=Tool.Bright)ApplyScheme(tool);
            else if(tool==Tool.Reset)DyeSelected(Palette[Selected].Original);
            else if(tool==Tool.Undo)Undo();
            else if(tool==Tool.Save||tool==Tool.Copy)Save(tool==Tool.Copy,false);
            else if(tool==Tool.Delete&&Recipe.Id!=0)prompt=Prompt.Remove;
            else if(tool==Tool.Close)RequestClose();
        }
        public void KeyPress(int direction,bool vertical)
        {
            if(prompt!=Prompt.None||down!=Tool.None)return;
            if(vertical)Rotate(Turn,Pitch+direction*5);
            else Rotate(Turn+direction*15,Pitch);
        }
    }
}
