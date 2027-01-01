using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Lulu
{
    // Keep drafts out of Options until the user explicitly saves. A draft
    // follows its design ID even when another custom card is removed.
    internal sealed partial class Studio : IDisposable
    {
        private sealed class Draft
        {
            public SkinDesign Start,Current;
            public Dye Selected;
            public readonly List<SkinDesign> History=new List<SkinDesign>();
            public bool Changed {get{return !Current.Matches(Start);}}
            public void Remember()
            {
                if(History.Count==32)History.RemoveAt(0);
                History.Add(Current.Copy());
            }
        }

        private readonly Options prefs;
        private readonly Portraits faces;
        private readonly Func<SkinDesign,bool,bool> commit;
        private readonly Dictionary<int,Draft> drafts=new Dictionary<int,Draft>();
        private readonly int[] last=new int[2];
        private Draft draft;
        private Model model;
        private readonly Raster scene;
        private readonly Raster rotating;
        private Raster picture;
        internal SkinDesign Recipe {get{return draft.Current;}}
        internal bool Girl {get{return Recipe.Girl;}}
        internal int Style {get{return Recipe.Style;}}
        internal int Index {get{return last[Girl?1:0];}}
        internal Dye Selected {get{return draft.Selected;}}
        internal DyePalette Palette {get{return model.Palette;}}
        internal int ColorValue {get{return ColorFor(Palette[Selected]);}}
        internal int Offset {get;private set;}
        internal float Turn {get;private set;}
        internal float Pitch {get;private set;}
        internal bool Standing {get;private set;}
        internal bool Comparing {get;private set;}
        internal string Message {get;private set;}
        internal bool Closed {get;private set;}
        private bool Changed
        {
            get
            {
                foreach(Draft d in drafts.Values)if(d.Changed)return true;
                return false;
            }
        }

        public Studio(Options options,Portraits portraits,Func<SkinDesign,bool,bool> save,float dpi)
        {
            prefs=options;faces=portraits;commit=save;
            // Supersample stationary views. Keep drag rendering at logical
            // resolution and redraw at full density on release.
            float density=Math.Max(1,Math.Min(1.75f,dpi));
            scene=NewView(density,2);
            rotating=NewView(1,1);
            last[0]=prefs.SelectedLook(false);last[1]=prefs.SelectedLook(true);
            Standing=true;
            SelectLook(prefs.Girl,prefs.SelectedLook(prefs.Girl));
        }
        private static Raster NewView(float density,int samples)
        {
            return new Raster((int)(Stage.Width*density),(int)(Stage.Height*density),
                2.16f*density,450*density,samples){Picking=true};
        }
        public void Dispose(){scene.Dispose();rotating.Dispose();}

        private static int Key(bool girl,int index,SkinDesign saved)
        {
            return saved==null?-(index*2+(girl?2:1)):saved.Id;
        }
        private string NewName(bool girl,string original)
        {
            int divider=original.LastIndexOf(" · ",StringComparison.Ordinal),number;
            if(divider>0&&int.TryParse(original.Substring(divider+3),out number))
                original=original.Substring(0,divider);
            var existing=new HashSet<string>();
            int count=prefs.LookCount(girl);
            for(int i=Options.SkinCount(girl);i<count;i++)existing.Add(prefs.Custom(girl,i).Name);
            for(int n=1;;n++)
            {
                string ending=" · "+n;
                int cut=Math.Min(original.Length,SkinDesign.NameLength-ending.Length);
                if(cut>0&&Char.IsHighSurrogate(original[cut-1]))cut--;
                string name=original.Substring(0,cut).TrimEnd()+ending;
                if(!existing.Contains(name))return name;
            }
        }
        internal void SelectLook(bool girl,int index)
        {
            if(index<0||index>=prefs.LookCount(girl))return;
            SkinDesign saved=prefs.Custom(girl,index);
            int style=saved==null?index:saved.Style;
            if(model==null||Girl!=girl)model=new Model(girl,style);
            else model.Skin=style;
            int key=Key(girl,index,saved);
            if(!drafts.TryGetValue(key,out draft))
            {
                var basis=saved==null?new SkinDesign(girl,style){Name=NewName(girl,Outfit.For(girl,style).Name)}:saved.Copy();
                drafts[key]=draft=new Draft{Start=basis,Current=basis.Copy(),Selected=Palette.Parts[0].Area};
            }
            last[girl?1:0]=index;
            Offset=Math.Min(MaxScroll,Offset);
            Rectangle row=Row(index);
            if(row.Top<ListBox.Top)Offset+=row.Top-ListBox.Top;
            if(row.Bottom>ListBox.Bottom)Offset+=row.Bottom-ListBox.Bottom;
            Message=null;
            Comparing=false;
            Render(false);
        }
        private void Render(bool dragging)
        {
            Pointed=Dye.None;
            Pose pose=new Pose();
            ViewRotation.Inspect(ref pose,Girl,Turn,Pitch,Standing?1:0);
            model.Wear(Style,Comparing?null:Recipe);
            picture=dragging?rotating:scene;
            model.Render(picture,pose);
        }
        internal void Rotate(float turn,float pitch,bool dragging=false)
        {
            Turn=turn%360;
            if(Turn>180)Turn-=360;
            if(Turn< -180)Turn+=360;
            Pitch=Math.Min(ViewRotation.MaxPitch,Math.Max(ViewRotation.MinPitch,pitch));
            Render(dragging);
        }
        private void Repaint(){picture.Recolor(Comparing?null:Recipe);}
        internal Dye Region(int x,int y)
        {
            if(!Stage.Contains(x,y))return Dye.None;
            return picture.RegionAt((int)((x-Stage.X+.5f)*picture.Width/Stage.Width),
                (int)((y-Stage.Y+.5f)*picture.Height/Stage.Height));
        }
        internal void SelectArea(Dye area,bool reveal)
        {
            if(Palette[area]==null)return;
            draft.Selected=area;
            if(!reveal)return;
            bool back=area==Dye.Bag||area==Dye.Pocket&&Style==Outfit.School||
                area==Dye.Tie&&Style==Outfit.Apron;
            bool front=area==Dye.Button||area==Dye.Pocket||area==Dye.Badge||area==Dye.Tie||area==Dye.Apron;
            if(back&&Math.Abs(Turn)<125)Rotate(180,0);
            else if(!back&&front&&Math.Abs(Turn)>65)Rotate(0,0);
        }
        private int ColorFor(Swatch part)
        {
            int rgb=Recipe[part.Area];
            return rgb<0?part.Original:rgb;
        }
        private int Channel(int i){return (ColorValue>>((2-i)*8))&255;}
        private static int WithChannel(int rgb,int i,int value)
        {
            int shift=(2-i)*8;
            return (rgb&~(255<<shift))|(value<<shift);
        }
        internal void DyeSelected(int rgb,bool remember=true)
        {
            if(rgb==ColorValue||rgb<0||rgb>0xffffff)return;
            if(remember)draft.Remember();
            Recipe[Selected]=rgb==Palette[Selected].Original?-1:rgb;
            Message=null;
            Repaint();
        }
        private static int PresetColor(Swatch part,Tool option)
        {
            return option==Tool.Soft?part.Soft:option==Tool.Bright?part.Bright:part.Original;
        }
        private bool HasColors(Tool option)
        {
            foreach(Swatch part in Palette.Parts)
                if(ColorFor(part)!=PresetColor(part,option))return false;
            return true;
        }
        private void ApplyScheme(Tool option)
        {
            if(HasColors(option))return;
            draft.Remember();
            foreach(Swatch part in Palette.Parts)
            {
                int rgb=PresetColor(part,option);
                Recipe[part.Area]=rgb==part.Original?-1:rgb;
            }
            Repaint();
        }
        internal void Undo()
        {
            int n=draft.History.Count;
            if(n==0)return;
            draft.Current=draft.History[n-1];
            draft.History.RemoveAt(n-1);
            Repaint();
            Message=null;
        }
        internal string FieldText(Tool field)
        {
            if(field==Tool.Name)return Recipe.Name;
            if(field==Tool.Hex)return "#"+ColorValue.ToString("X6");
            return Channel(field-Tool.Red).ToString(CultureInfo.InvariantCulture);
        }
        internal bool Edit(Tool field,string value)
        {
            value=(value??"").Trim();
            Message=null;
            if(field==Tool.Name)
            {
                string name=SkinDesign.CleanName(value);
                if(name.Length==0){Message="请输入皮肤名称";return false;}
                if(name!=Recipe.Name){draft.Remember();Recipe.Name=name;}
                return true;
            }
            int color;
            if(field==Tool.Hex)
            {
                if(value.StartsWith("#",StringComparison.Ordinal))value=value.Substring(1);
                if(value.Length!=6||!int.TryParse(value,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out color))
                {Message="请使用 6 位色值，如 #FFE8A3";return false;}
            }
            else
            {
                int n;
                if(field<Tool.Red||field>Tool.Blue||
                    !int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out n)||n>255)
                {Message="RGB 分量应在 0 到 255 之间";return false;}
                color=WithChannel(ColorValue,field-Tool.Red,n);
            }
            DyeSelected(color);
            return true;
        }
        internal bool Save(bool copy,bool remove)
        {
            SkinDesign item=Recipe.Copy();
            if(copy)
            {
                item.Id=0;
                if(item.Name==draft.Start.Name)item.Name=NewName(Girl,item.Name);
            }
            if(!commit(item,remove))
            {
                Message=remove?"删除失败，已保留皮肤":"保存失败，请检查设置文件是否可写";
                return false;
            }
            Dye area=Selected;
            // After saving a new card, selecting the base cut again should
            // show its original colours. Never mutate the saved recipe.
            drafts.Remove(Key(Girl,Index,Recipe.Id==0?null:Recipe));
            SelectLook(item.Girl,remove?item.Style:prefs.SelectedLook(item.Girl));
            SelectArea(area,false);
            Message=remove?"已删除自定义皮肤":"已保存并穿上「"+Recipe.Name+"」";
            return true;
        }
    }
}
