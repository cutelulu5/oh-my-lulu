using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Lulu
{
    // These names, not the order of swatches in the editor, are the file format.
    internal enum Dye : byte
    {
        None, Top, Bottom, Sleeve, Cuff, Collar, Tie, Button, Strap, Bag,
        Pocket, Scarf, Stripe, Apron, Trim, Boot, Glove, Cap, Ruffle, Brim, Badge, Count
    }

    internal sealed class SkinDesign
    {
        public const int NameLength=12;
        public readonly bool Girl;
        public readonly int Style;
        public int Id;
        public string Name;
        // An unset dye lets the original material show through, including
        // multi-coloured embroidery and any future improvements to the mesh.
        private readonly int[] colors=new int[(int)Dye.Count];
        public SkinDesign(bool girl,int style)
        {
            Girl=girl;Style=style;
            for(int i=0;i<colors.Length;i++)colors[i]=-1;
        }
        public int this[Dye area]
        {
            get{return colors[(int)area];}
            set{colors[(int)area]=value;}
        }
        public SkinDesign Copy()
        {
            var copy=new SkinDesign(Girl,Style){Name=Name,Id=Id};
            Array.Copy(colors,copy.colors,colors.Length);
            return copy;
        }
        public bool Matches(SkinDesign other)
        {
            if(other==null||other.Girl!=Girl||other.Style!=Style||other.Name!=Name)return false;
            for(int i=1;i<colors.Length;i++)if(colors[i]!=other.colors[i])return false;
            return true;
        }
        public static string CleanName(string name)
        {
            var s=new StringBuilder();
            foreach(char ch in (name??"").Trim())
                if(!Char.IsControl(ch)&&s.Length<NameLength)s.Append(ch);
            if(s.Length>0&&Char.IsHighSurrogate(s[s.Length-1]))s.Length--;
            return s.ToString().Trim();
        }
        public string Encode()
        {
            var data=new StringBuilder();
            data.Append(Id).Append('|').Append(Girl?'1':'0').Append('|').Append(Style).Append('|')
                .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(Name)));
            for(int i=1;i<colors.Length;i++)if(colors[i]>=0)
                data.Append('|').Append((Dye)i).Append(':').Append(colors[i].ToString("X6"));
            return data.ToString();
        }
        public static SkinDesign Decode(string line)
        {
            if(line.Length>1024)return null;
            string[] fields=line.Split('|');
            int id,style;
            if(fields.Length<4||!int.TryParse(fields[0],out id)||id<=0||
                (fields[1]!="0"&&fields[1]!="1")||!int.TryParse(fields[2],out style))return null;
            bool girl=fields[1]=="1";
            if(style<0||style>=Options.SkinCount(girl))return null;
            string name;
            try{name=CleanName(new UTF8Encoding(false,true).GetString(Convert.FromBase64String(fields[3])));}
            catch(FormatException){return null;}
            catch(DecoderFallbackException){return null;}
            if(name.Length==0)return null;
            var result=new SkinDesign(girl,style){Id=id,Name=name};
            for(int i=4;i<fields.Length;i++)
            {
                string[] item=fields[i].Split(':');
                Dye part;
                int rgb;
                if(item.Length!=2||item[1].Length!=6||
                    !int.TryParse(item[1],NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb))return null;
                if(Enum.TryParse(item[0],out part)&&part>Dye.None&&part<Dye.Count&&part.ToString()==item[0])
                    result[part]=rgb;
            }
            return result;
        }
    }

    internal sealed partial class Options
    {
        // Design IDs remain stable when earlier cards are removed. Skin still
        // holds the base cut, so older versions can always load preferences.
        private List<SkinDesign> designs=new List<SkinDesign>();
        private int boyDesign,girlDesign;
        public int LookCount(bool girl)
        {
            int count=SkinCount(girl);
            foreach(SkinDesign d in designs)if(d.Girl==girl)count++;
            return count;
        }
        public SkinDesign Custom(bool girl,int index)
        {
            int n=index-SkinCount(girl);
            if(n>=0)foreach(SkinDesign d in designs)if(d.Girl==girl&&n--==0)return d;
            return null;
        }
        public int SelectedLook(bool girl)
        {
            int id=girl?girlDesign:boyDesign;
            if(id!=0)
            {
                int slot=SkinCount(girl);
                foreach(SkinDesign d in designs)if(d.Girl==girl)
                {
                    if(d.Id==id)return slot;
                    slot++;
                }
            }
            return girl?GirlSkin:BoySkin;
        }
        public SkinDesign Worn(bool girl)
        {
            return Custom(girl,SelectedLook(girl));
        }
        public void Wear(int index)
        {
            SkinDesign d=Custom(Girl,index);
            if(d!=null)
            {
                Skin=d.Style;
                if(Girl)girlDesign=d.Id;else boyDesign=d.Id;
            }
            else if(index>=0&&index<SkinCount(Girl))Skin=index;
        }

        private void ReadDesign(string line)
        {
            SkinDesign item=SkinDesign.Decode(line);
            if(item!=null&&!designs.Exists(d=>d.Id==item.Id))designs.Add(item);
        }
        private void CheckDesigns()
        {
            SkinDesign boy=Worn(false),girl=Worn(true);
            if(boy==null)boyDesign=0;else BoySkin=boy.Style;
            if(girl==null)girlDesign=0;else GirlSkin=girl.Style;
        }
        private string WriteDesigns()
        {
            if(designs.Count==0)return "";
            var text=new StringBuilder();
            text.Append("boyDesign=").Append(boyDesign).Append("\r\ngirlDesign=").Append(girlDesign).Append("\r\n");
            foreach(SkinDesign d in designs)text.Append("design=").Append(d.Encode()).Append("\r\n");
            return text.ToString();
        }

        // Persist selection and recipe together, before updating the live pet.
        // A missing path is used by isolated UI tests only.
        public bool CommitDesign(SkinDesign draft,bool remove,string path)
        {
            if(draft==null||draft.Style<0||draft.Style>=SkinCount(draft.Girl))return false;
            var next=(Options)MemberwiseClone();
            next.designs=new List<SkinDesign>(designs);
            SkinDesign saved=draft.Copy();
            saved.Name=SkinDesign.CleanName(saved.Name);
            int at=designs.FindIndex(d=>d.Id==draft.Id&&d.Girl==draft.Girl&&d.Style==draft.Style);
            if(draft.Id!=0&&at<0)return false;
            if(remove)
            {
                if(at<0)return false;
                next.designs.RemoveAt(at);
                if(next.girlDesign==draft.Id)next.girlDesign=0;
                if(next.boyDesign==draft.Id)next.boyDesign=0;
            }
            else
            {
                if(saved.Name.Length==0)return false;
                if(at>=0)next.designs[at]=saved;
                else
                {
                    saved.Id=1;
                    foreach(SkinDesign existing in designs)
                        if(existing.Id>=saved.Id&&existing.Id<int.MaxValue)saved.Id=existing.Id+1;
                    if(designs.Exists(d=>d.Id==saved.Id))return false;
                    next.designs.Add(saved);
                }
                next.Girl=draft.Girl;
                next.Skin=draft.Style;
                if(next.Girl)next.girlDesign=saved.Id;else next.boyDesign=saved.Id;
            }
            if(path!=null&&!next.Save(path))return false;
            designs=next.designs;
            Girl=next.Girl;BoySkin=next.BoySkin;GirlSkin=next.GirlSkin;
            boyDesign=next.boyDesign;girlDesign=next.girlDesign;
            return true;
        }
    }
}
