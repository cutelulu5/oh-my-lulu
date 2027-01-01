using System;
using System.Drawing;
using System.IO;
using System.Text;
#if !LULU_LINUX
using System.Windows.Forms;
using Microsoft.Win32;
#endif

namespace Lulu
{
    internal sealed partial class Options
    {
        public bool Girl,Pass;
        public bool OnTop=true,Talk=true,AutoFade=true,Perch=true,Snack=true,Walk=true,Cheer=true;
        public const int BoySkinCount=18,GirlSkinCount=18;
        public static int SkinCount(bool girl) {return girl?GirlSkinCount:BoySkinCount;}
        public int BoySkin,GirlSkin,CheerIndex=2;
        public static readonly int[] CheerMinutes={1,3,5,10};
        public int Skin
        {
            get{return Girl?GirlSkin:BoySkin;}
            set{if(Girl){GirlSkin=value;girlDesign=0;}else{BoySkin=value;boyDesign=0;}}
        }
        public const int MinTransparency=0,MaxTransparency=99,MaxFadeDelay=300;
        public int Transparency=50,FadeDelay;
        public const int MinSmileSize=70,DefaultSmileSize=100,MaxSmileSize=130;
        public int SmileSize=DefaultSmileSize;
        public const int MinHeight=60,MaxHeight=480,DefaultHeight=180;
        public static readonly int[] Heights={132,180,230,282};
        public static readonly int[] Intervals={30,60,180,0};
        public int Height=DefaultHeight,IdleIndex=0;
        public Point? Position;
        public int Threshold { get {return Intervals[IdleIndex];} }
        public static string DirectoryPath
        {
#if LULU_LINUX
            get {return Path.Combine(Login.ConfigHome,"oh-my-lulu");}
#else
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LuluDesk");}
#endif
        }
        public static string FilePath { get {return Path.Combine(DirectoryPath,"preferences.ini");} }
        public static Options Read(string path)
        {
            Options o=new Options();
            int? x=null,y=null;
            try
            {
                if(!File.Exists(path))return o;
                foreach(string s in File.ReadAllLines(path,Encoding.UTF8))
                {
                    if(s.StartsWith("design=",StringComparison.Ordinal)){o.ReadDesign(s.Substring(7));continue;}
                    string[] pair=s.Split('=');
                    int n;
                    if(pair.Length!=2 || !int.TryParse(pair[1],out n)) continue;
                    switch(pair[0])
                    {
                        case "girl": o.Girl=n==1;break;
                        case "top": o.OnTop=n!=0;break;
                        case "talk": o.Talk=n!=0;break;
                        case "pass":o.Pass=n==1;break;
                        case "fade":o.AutoFade=n!=0;break;
                        case "perch":o.Perch=n!=0;break;
                        case "snack":o.Snack=n!=0;break;
                        case "walk":o.Walk=n!=0;break;
                        case "cheer":o.Cheer=n!=0;break;
                        case "cheerRate":if(n>=0&&n<CheerMinutes.Length)o.CheerIndex=n;break;
                        case "boyDesign":o.boyDesign=n;break;
                        case "girlDesign":o.girlDesign=n;break;
                        case "boySkin":if(n>=0&&n<BoySkinCount)o.BoySkin=n;break;
                        case "girlSkin":if(n>=0&&n<GirlSkinCount)o.GirlSkin=n;break;
                        case "transparency":if(n>=MinTransparency&&n<=MaxTransparency)o.Transparency=n;break;
                        case "fadeDelay":if(n>=0&&n<=MaxFadeDelay)o.FadeDelay=n;break;
                        case "smileSize":if(n>=MinSmileSize&&n<=MaxSmileSize)o.SmileSize=n;break;
                        case "height": if(n>=MinHeight&&n<=MaxHeight)o.Height=n;break;
                        case "size": if(n>=0&&n<Heights.Length)o.Height=Heights[n];break;
                        case "idle": if(n>=0&&n<Intervals.Length)o.IdleIndex=n;break;
                        case "x":if(n>=-100000&&n<=100000)x=n;break;
                        case "y":if(n>=-100000&&n<=100000)y=n;break;
                    }
                }
                o.CheckDesigns();
                if(x.HasValue&&y.HasValue)o.Position=new Point(x.Value,y.Value);
            }
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            return o;
        }
        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string data="girl="+(Girl?1:0)+"\r\ntop="+(OnTop?1:0)+"\r\ntalk="+(Talk?1:0)
                    +"\r\npass="+(Pass?1:0)+"\r\nfade="+(AutoFade?1:0)
                    +"\r\nperch="+(Perch?1:0)+"\r\nsnack="+(Snack?1:0)
                    +"\r\nwalk="+(Walk?1:0)+"\r\ncheer="+(Cheer?1:0)+"\r\ncheerRate="+CheerIndex
                    +"\r\nboySkin="+BoySkin+"\r\ngirlSkin="+GirlSkin
                    +"\r\ntransparency="+Transparency+"\r\nfadeDelay="+FadeDelay+"\r\nsmileSize="+SmileSize
                    +"\r\nheight="+Height+"\r\nidle="+IdleIndex+"\r\n";
                data+=WriteDesigns();
                if(Position.HasValue) data+="x="+Position.Value.X+"\r\ny="+Position.Value.Y+"\r\n";
                File.WriteAllText(path+".tmp",data,new UTF8Encoding(false));
                if(File.Exists(path))File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
                return true;
            }
            catch(IOException) {return false;}
            catch(UnauthorizedAccessException) {return false;}
        }
    }

#if !LULU_LINUX
    internal static class Login
    {
        private const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name="LuluDeskPet";
        private static string Command { get { return "\""+Application.ExecutablePath+"\""; } }
        public static bool Enabled()
        {
            try
            {
                using(RegistryKey k=Registry.CurrentUser.OpenSubKey(Key,false))
                    return Enabled(k);
            }
            catch(System.Security.SecurityException) {return false;}
            catch(UnauthorizedAccessException) {return false;}
            catch(IOException) {return false;}
        }
        internal static bool Enabled(RegistryKey key)
        {
            return key!=null&&String.Equals(key.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
        }
        // Called only in response to an explicit toggle in the settings panel.
        public static void Set(bool enable)
        {
            using(RegistryKey k=Registry.CurrentUser.CreateSubKey(Key))Set(k,enable);
        }
        internal static void Set(RegistryKey key,bool enable)
        {
            if(enable)key.SetValue(Name,Command,RegistryValueKind.String);
            else if(Enabled(key))key.DeleteValue(Name,false);
        }
    }
#endif
}
