using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Lulu
{
    internal enum Repeat { Once, Daily, Weekdays, Weekly }
    internal enum ReminderKind { Schedule, Break, Lunch, Finish }

    // Wall times are local calendar times. An occurrence is identified by
    // its start, including the date, even when the alert falls the day before.
    internal sealed class Appointment
    {
        public string Title;
        public DateTime Start,Notified;
        public Repeat Pattern;
        public Appointment Copy(){return (Appointment)MemberwiseClone();}
        public DateTime? Next(DateTime now)
        {
            if(Pattern==Repeat.Once)return Start>now?(DateTime?)Start:null;
            DateTime candidate=Start;
            if(candidate<=now)
            {
                candidate=now.Date+Start.TimeOfDay;
                if(candidate<=now)candidate=candidate.AddDays(1);
                if(Pattern==Repeat.Weekly)
                    candidate=candidate.AddDays(((int)Start.DayOfWeek-(int)candidate.DayOfWeek+7)%7);
            }
            if(Pattern==Repeat.Weekdays)
                while(ReminderBook.Weekend(candidate))candidate=candidate.AddDays(1);
            return candidate;
        }
    }

    internal sealed class ReminderBook
    {
        public const int LeadMinutes=3,RestMinutes=5,TitleLimit=40;
        public static readonly string[] Patterns={"仅一次","每天","工作日","每周"};
        public bool BreakOn=true,LunchOn=true,FinishOn=true,WeekdaysOnly;
        public int WorkMinutes=60,LunchAt=11*60+30,FinishAt=18*60;
        public DateTime LastLunch,LastFinish;
        public List<Appointment> Items=new List<Appointment>();
        public static string FilePath {get{return Path.Combine(Options.DirectoryPath,"reminders.xml");}}
        public static bool Weekend(DateTime dt)
        {
            return dt.DayOfWeek==DayOfWeek.Saturday||dt.DayOfWeek==DayOfWeek.Sunday;
        }
        public ReminderBook Copy()
        {
            var b=(ReminderBook)MemberwiseClone();
            b.Items=Items.ConvertAll(delegate(Appointment a){return a.Copy();});
            return b;
        }

        private const string Format="yyyy-MM-dd'T'HH:mm";
        private static string Stamp(DateTime time){return time.ToString(Format,CultureInfo.InvariantCulture);}
        private static DateTime ParseStamp(string text)
        {
            return DateTime.ParseExact(text,Format,CultureInfo.InvariantCulture,DateTimeStyles.None);
        }
        private static int Number(XmlElement e,string key,int min,int max)
        {
            int value;
            if(!int.TryParse(e.GetAttribute(key),NumberStyles.None,CultureInfo.InvariantCulture,out value)
                || value<min || value>max)throw new InvalidDataException("Invalid reminder field "+key);
            return value;
        }
        public static ReminderBook Load(string path)
        {
            var b=new ReminderBook();
            if(path==null||!File.Exists(path))return b;
            var doc=new XmlDocument {XmlResolver=null};
            var settings=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4194304};
            using(var reader=XmlReader.Create(path,settings))doc.Load(reader);
            XmlElement root=doc.DocumentElement;
            if(root==null||root.Name!="reminders"||root.GetAttribute("version")!="1")
                throw new InvalidDataException("Unknown reminders file.");
            b.BreakOn=Number(root,"breakOn",0,1)==1;
            b.WorkMinutes=Number(root,"work",1,480);
            b.LunchOn=Number(root,"lunchOn",0,1)==1;
            b.FinishOn=Number(root,"finishOn",0,1)==1;
            b.WeekdaysOnly=Number(root,"weekdays",0,1)==1;
            b.LunchAt=Number(root,"lunch",0,1439);
            b.FinishAt=Number(root,"finish",0,1439);
            b.LastLunch=ParseStamp(root.GetAttribute("lastLunch"));
            b.LastFinish=ParseStamp(root.GetAttribute("lastFinish"));
            foreach(XmlElement e in root.SelectNodes("item"))
            {
                string title=e.InnerText.Trim();
                if(title.Length==0||title.Length>TitleLimit)throw new InvalidDataException("Invalid title.");
                DateTime start=ParseStamp(e.GetAttribute("start"));
                if(start.Year<1753||start.Year>9998)throw new InvalidDataException("Invalid start date.");
                b.Items.Add(new Appointment {Title=title,Start=start,
                    Pattern=(Repeat)Number(e,"repeat",0,3),Notified=ParseStamp(e.GetAttribute("notified"))});
            }
            return b;
        }
        public void Save(string path)
        {
            if(path==null)return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var settings=new XmlWriterSettings {Encoding=new UTF8Encoding(false),Indent=true};
            string temp=path+".tmp";
            using(XmlWriter writer=XmlWriter.Create(temp,settings))
            {
                writer.WriteStartElement("reminders");
                writer.WriteAttributeString("version","1");
                writer.WriteAttributeString("breakOn",BreakOn?"1":"0");
                writer.WriteAttributeString("work",WorkMinutes.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("lunchOn",LunchOn?"1":"0");
                writer.WriteAttributeString("finishOn",FinishOn?"1":"0");
                writer.WriteAttributeString("weekdays",WeekdaysOnly?"1":"0");
                writer.WriteAttributeString("lunch",LunchAt.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("finish",FinishAt.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("lastLunch",Stamp(LastLunch));
                writer.WriteAttributeString("lastFinish",Stamp(LastFinish));
                foreach(Appointment a in Items)
                {
                    writer.WriteStartElement("item");
                    writer.WriteAttributeString("start",Stamp(a.Start));
                    writer.WriteAttributeString("repeat",((int)a.Pattern).ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("notified",Stamp(a.Notified));
                    writer.WriteString(a.Title);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
    }

    // The clock measures activity, not which application is in use. No key
    // values, document data or pointer positions enter the timer.
    internal sealed class WorkSession
    {
        private const int Pause=60*ReminderBook.RestMinutes;
        private double began=-1,previous=-1,lastInput=-1,reminded;
        private DateTime wall;
        public int Minutes {get;private set;}
        public void Reset()
        {
            began=previous=lastInput=-1;
            Minutes=0;reminded=0;
        }
        public void Observe(DateTime local,double elapsed,double idle)
        {
            double input=elapsed-idle;
            if(idle>=Pause || (previous>=0 && (elapsed<previous || elapsed-previous>=Pause ||
                (local-wall).TotalSeconds>=Pause || (lastInput>=0 && input-lastInput>=Pause))))
                Reset();
            previous=elapsed;wall=local;
            if(idle>=Pause)return;
            if(began<0)
            {
                if(idle>2 && input<0)return;
                began=Math.Max(0,input);
            }
            lastInput=Math.Max(lastInput,input);
            Minutes=(int)((elapsed-began)/60);
        }
        public bool TakeBreak(int interval,double idle)
        {
            if(began<0 || idle>=60 || Minutes<reminded+interval)return false;
            reminded=Minutes;
            return true;
        }
    }

    internal sealed class Notice
    {
        public ReminderKind Kind;
        public string Label,Title,Line;
        public Act Trick;
        public bool Sample;
    }

    internal sealed class ReminderEngine
    {
        private readonly string path;
        private readonly Random random;
        private readonly WorkSession work=new WorkSession();
        private Act previous=Act.Watch;
        private DateTime pendingLunch,pendingFinish;
        public ReminderBook Book {get;private set;}
        public int WorkMinutes {get{return work.Minutes;}}
        public string Warning {get;private set;}
        public bool ReadOnly {get;private set;}

        public ReminderEngine(string file,int seed)
        {
            path=file;random=new Random(seed);
            try { Book=ReminderBook.Load(path); }
            catch(Exception e)
            {
                if(!FileError(e))throw;
                // Never overwrite a file we failed to understand.
                Book=new ReminderBook();
                ReadOnly=true;
                Warning="无法读取提醒文件，原文件已保留。请检查 reminders.xml。";
            }
        }
        private static bool FileError(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException
                || e is XmlException || e is FormatException || e is InvalidDataException || e is ArgumentException;
        }
        public bool Commit(ReminderBook next)
        {
            if(ReadOnly)return false;
            try {next.Save(path);}
            catch(Exception e)
            {
                if(!FileError(e))throw;
                Warning="暂时无法保存提醒，请检查文件权限或磁盘空间。";
                return false;
            }
            if(Book.BreakOn!=next.BreakOn)work.Reset();
            if(Book.LunchAt!=next.LunchAt||!next.LunchOn)pendingLunch=DateTime.MinValue;
            if(Book.FinishAt!=next.FinishAt||!next.FinishOn)pendingFinish=DateTime.MinValue;
            Book=next;
            Warning=null;
            return true;
        }
        // A clock reminder becomes pending only in its assigned minute.
        // Allow a short queue behind other notices without replaying stale
        // alarms after sleep, a time change, or restarting the application.
        private static DateTime Pending(DateTime now,bool enabled,bool weekdays,int minute,DateTime last,DateTime pending)
        {
            if(!enabled)return DateTime.MinValue;
            DateTime at=now.Date.AddMinutes(minute);
            if(now>=at&&now<at.AddMinutes(1)&&at!=last&&(!weekdays||!ReminderBook.Weekend(at)))return at;
            if(pending!=DateTime.MinValue&&pending!=last&&now>=pending&&now<pending.AddMinutes(5)
                &&(!weekdays||!ReminderBook.Weekend(pending)))return pending;
            return DateTime.MinValue;
        }
        // Do not consume a reminder until the presentation layer is free.
        // A later poll picks up any other items due at the same time.
        public Notice Poll(DateTime now,double elapsed,double idle,bool available)
        {
            if(Book.BreakOn)work.Observe(now,elapsed,idle);
            if(ReadOnly)return null;
            pendingLunch=Pending(now,Book.LunchOn,Book.WeekdaysOnly,Book.LunchAt,Book.LastLunch,pendingLunch);
            pendingFinish=Pending(now,Book.FinishOn,Book.WeekdaysOnly,Book.FinishAt,Book.LastFinish,pendingFinish);
            if(!available)return null;
            Appointment due=null;
            DateTime start=DateTime.MaxValue;
            foreach(Appointment a in Book.Items)
            {
                DateTime? next=a.Next(now);
                if(next.HasValue && next.Value<start && next.Value>a.Notified &&
                    (next.Value-now).TotalMinutes<=ReminderBook.LeadMinutes)
                {
                    due=a;start=next.Value;
                }
            }
            if(due!=null)
            {
                due.Notified=start;
                Commit(Book);
                return Make(ReminderKind.Schedule,now,start,due.Title,0);
            }
            if(pendingLunch!=DateTime.MinValue)
            {
                Book.LastLunch=pendingLunch;pendingLunch=DateTime.MinValue;
                Commit(Book);
                return Make(ReminderKind.Lunch,now,Book.LastLunch,null,0);
            }
            if(pendingFinish!=DateTime.MinValue)
            {
                Book.LastFinish=pendingFinish;pendingFinish=DateTime.MinValue;
                Commit(Book);
                return Make(ReminderKind.Finish,now,Book.LastFinish,null,0);
            }
            if(Book.BreakOn && work.TakeBreak(Book.WorkMinutes,idle))
                return Make(ReminderKind.Break,now,now,null,work.Minutes);
            return null;
        }
        private string One(params string[] lines){return lines[random.Next(lines.Length)];}
        private Act Pick(params Act[] choices)
        {
            Act action;
            do {action=choices[random.Next(choices.Length)];}while(action==previous);
            previous=action;return action;
        }
        public static string Duration(int minutes)
        {
            if(minutes<60)return minutes+" 分钟";
            int rest=minutes%60;
            return (minutes/60)+" 小时"+(rest==0?"":" "+rest+" 分钟");
        }
        public Notice Example(ReminderKind kind,DateTime now)
        {
            DateTime at=kind==ReminderKind.Schedule?now.AddMinutes(3):
                kind==ReminderKind.Break?now:now.Date.AddMinutes(kind==ReminderKind.Lunch?Book.LunchAt:Book.FinishAt);
            Notice n=Make(kind,now,at,"和噜噜的橘子茶会",Book.WorkMinutes);
            n.Sample=true;return n;
        }
        private Notice Make(ReminderKind kind,DateTime now,DateTime at,string title,int minutes)
        {
            var n=new Notice{Kind=kind};
            string time=at.ToString("HH:mm",CultureInfo.InvariantCulture);
            switch(kind)
            {
                case ReminderKind.Schedule:
                    int left=Math.Max(1,(int)Math.Ceiling((at-now).TotalMinutes));
                    n.Label="日程提醒   ·   "+(at.Date>now.Date?"明天 ":"")+time+" 开始";
                    n.Title=title;
                    n.Line=(at-now).TotalSeconds<60?"嗨，马上开始啦！我来给你打气。":
                        One("嗨！还有 "+left+" 分钟，准备好了吗？","嘿，提前 "+left+" 分钟来叫你啦！","叮咚！再过 "+left+" 分钟就开始啦。");
                    n.Trick=Pick(Act.Heart,Act.Dance,Act.Hop,Act.Magic);
                    break;
                case ReminderKind.Break:
                    n.Label="休息提醒   ·   "+time;
                    n.Title="已连续工作 "+Duration(minutes);
                    n.Line=One("来，跟我一起伸个懒腰吧！","放松一下肩膀，去接杯水吧。","先歇一歇，我替你看着桌面！");
                    n.Trick=Pick(Act.Stretch,Act.Dance,Act.Peek,Act.Spin,Act.Hop);
                    break;
                case ReminderKind.Lunch:
                    n.Label="午饭提醒   ·   "+time;
                    n.Title=One("开饭啦！","午饭时间到！","肚子咕噜噜了！");
                    n.Line=One("今天吃点什么好呢？带上我！","先放下鼠标，一起去吃饭吧。","橘子留给我，你去吃顿热乎的！");
                    n.Trick=Pick(Act.Hop,Act.Magic,Act.Dance,Act.Peek);
                    break;
                default:
                    n.Label="下班提醒   ·   "+time;
                    n.Title=One("下班时间到！","今天辛苦啦！","打卡，收工！");
                    n.Trick=Pick(Act.Dance,Act.Spin,Act.Heart,Act.Hop);
                    n.Line=n.Trick==Act.Dance?"收好今天的辛苦，奖励你一支舞！":
                        One("记得保存进度，去享受今晚吧！","工作先收个尾，快乐接班啦！","给今天的自己点个赞，回家啦！");
                    break;
            }
            return n;
        }
    }
}
