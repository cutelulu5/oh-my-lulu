using System;
using System.Drawing;

namespace Lulu
{
    // All measurements are in panel coordinates. Drawing, hit testing and
    // both native input paths share the very same scroll offset.
    internal sealed class WardrobeList
    {
        public const int Columns=3,Pitch=100;
        public static readonly Rectangle View=new Rectangle(18,248,286,293);
        public static readonly Rectangle Track=new Rectangle(View.Right,View.Top,14,View.Height);
        public Options Preferences;
        public int Count(bool girl)
        {
            return Preferences==null?Options.SkinCount(girl):Preferences.LookCount(girl);
        }
        public static int Limit(bool girl,int count=0)
        {
            int rows=((count==0?Options.SkinCount(girl):count)+Columns-1)/Columns;
            return Math.Max(0,rows*Pitch-7-View.Height);
        }
        public static Rectangle Card(int i,int offset)
        {
            return new Rectangle(View.X+i%Columns*98,View.Y+i/Columns*Pitch-offset,90,93);
        }
        public static Rectangle Thumb(bool girl,int offset,int count=0)
        {
            int max=Limit(girl,count);
            int height=Math.Max(30,Track.Height*Track.Height/(Track.Height+max));
            int y=max==0?0:(int)Math.Round(offset*(Track.Height-height)/(double)max);
            return new Rectangle(Track.X,Track.Top+y,Track.Width,height);
        }
        public static bool Contains(float x,float y)
        {
            return x>=View.Left&&x<Track.Right&&y>=View.Top&&y<View.Bottom;
        }
        private const int Builtins=Choice.Skin17-Choice.Skin0+1;
        public static bool IsCard(Choice c){return (c>=Choice.Skin0&&c<=Choice.Skin17)||c>=Choice.Custom0;}
        public static Choice Slot(int i){return i<Builtins?Choice.Skin0+i:Choice.Custom0+(i-Builtins);}
        public static int Index(Choice c){return c<Choice.Custom0?c-Choice.Skin0:Builtins+(c-Choice.Custom0);}
        public void Clamp(bool girl){Set(girl,Offset);fraction=0;}

        public int Offset {get;private set;}
        public bool Pressed {get;private set;}
        public bool Dragging {get;private set;}
        private bool onTrack;
        private float startY,fraction;
        private int startOffset;
        private void Set(bool girl,float value)
        {
            Offset=(int)Math.Round(Math.Min(Limit(girl,Count(girl)),Math.Max(0,value)));
        }
        public void Reveal(bool girl,int i)
        {
            Rectangle card=Card(i,Offset);
            if(card.Top<View.Top)Set(girl,Offset+card.Top-View.Top);
            if(card.Bottom>View.Bottom)Set(girl,Offset+card.Bottom-View.Bottom);
            fraction=0;
        }
        public void Wheel(bool girl,int delta)
        {
            if(Pressed)return;
            // Accumulate sub-pixel deltas from high-resolution trackpads.
            float next=Offset+fraction-delta*(75f/120);
            Set(girl,next);
            fraction=next<0||next>Limit(girl,Count(girl))?0:next-Offset;
        }
        public void Begin(bool girl,float x,float y)
        {
            Pressed=true;
            fraction=0;
            Rectangle thumb=Thumb(girl,Offset,Count(girl));
            onTrack=Dragging=x>=Track.Left;
            if(onTrack&&(y<thumb.Top||y>=thumb.Bottom))
                Set(girl,(y-Track.Top-thumb.Height*.5f)*Limit(girl,Count(girl))/Math.Max(1,Track.Height-thumb.Height));
            startY=y;
            startOffset=Offset;
        }
        public void Move(bool girl,float y)
        {
            if(!Pressed)return;
            float distance=y-startY;
            if(!Dragging&&Math.Abs(distance)<5)return;
            Dragging=true;
            if(onTrack)
                distance*=-Limit(girl,Count(girl))/(float)Math.Max(1,Track.Height-Thumb(girl,Offset,Count(girl)).Height);
            Set(girl,startOffset-distance);
        }
        public bool Release()
        {
            bool dragged=Dragging;
            Pressed=Dragging=false;
            return dragged;
        }
        public Choice Navigate(bool girl,Choice current,int selected,int step)
        {
            int last=Count(girl)-1;
            int i=IsCard(current)?Index(current):selected;
            i=Math.Max(0,Math.Min(last,i+step));
            Reveal(girl,i);
            return Slot(i);
        }
    }
}
