using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Art=Lulu.Paint;

namespace Lulu
{
    internal static class PlannerSurface
    {
        public static GraphicsState Begin(Graphics g,Control control)
        {
            var state=g.Save();
            // ButtonBase can reuse the previous control's paint buffer. Cover
            // the entire dirty area, including pixels outside the rounded shape.
            using(var paper=new SolidBrush(control.BackColor))
                g.FillRectangle(paper,control.ClientRectangle);
            Art.Smooth(g);
            return state;
        }
    }

    // Keep native keyboard navigation, focus cues and accessible names even
    // though buttons and switches match the desktop pet panel.
    internal sealed class PlannerButton : Button
    {
        public bool Primary,Play;
        private bool hover;
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            GraphicsState state=PlannerSurface.Begin(g,this);
            float d=Height/(Primary?34f:28f);
            g.ScaleTransform(d,d);
            float w=Width/d,h=Height/d;
            int ink=Enabled?(Primary?0xffffff:0xae4918):0xa39b92;
            int bg=Enabled?(Primary?(hover?0xbf4d10:0xd95c16):(hover?0xffe3be:0xfff0df)):0xf6f2ed;
            if(Enabled&&hover&&Capture)bg=Primary?0xac430d:0xffd4a1;
            float radius=Play?h*.5f:10;
            Art.Fill(g,Art.C(bg),0,0,w,h,radius);
            if(Play)
                using(var b=new SolidBrush(Art.C(ink)))g.FillPolygon(b,
                    new[]{new PointF(13,9),new PointF(13,19),new PointF(20.5f,14)});
            float inset=Play?17:0;
            Art.Text(g,Text,inset,0,w-inset,h,Primary?14:12.5f,ink,true,true);
            if(Focused&&ShowFocusCues)Art.Outline(g,Art.C(ink),3,3,w-6,h-6,radius-3,1);
            g.Restore(state);
        }
    }

    internal sealed class PlannerSwitch : CheckBox
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            GraphicsState state=PlannerSurface.Begin(g,this);
            g.ScaleTransform(Width/44f,Height/28f);
            Art.Fill(g,Art.C(Checked?0xe97128:0xcec6bd),3,3,38,22,11);
            Art.Oval(g,Color.White,Checked?30:14,14,8.5f,8.5f);
            if(Focused&&ShowFocusCues)Art.Outline(g,Art.C(0x984822),1,1,42,26,13,1);
            g.Restore(state);
        }
    }

    internal sealed class PlannerForm : Form
    {
        private const int W=760,H=550,Ink=0x3f3026,Soft=0x816e60,Orange=0xc95114;
        private const int PreviewWidth=68,SwitchLeft=678;
        private readonly ReminderEngine engine;
        private readonly Portraits portraits;
        private readonly bool girl;
        private readonly float d;
        private readonly Action<ReminderKind> preview;
        private readonly TextBox title;
        private readonly DateTimePicker date,start,lunch,finish;
        private readonly ComboBox repeat;
        private readonly NumericUpDown interval;
        private readonly CheckBox breaks,meals,closing,weekdays;
        private readonly PlannerButton add,cancel,delete,undo;
        private readonly ListBox list;
        private readonly Timer clock=new Timer();
        private readonly Font body;
        private int editing=-1;
        private bool filling,error;
        private Appointment removed;
        private string status="";
        private DateTime refreshed;
        private sealed class Row
        {
            public int Index;
            public string Name,Time,Detail;
            public DateTime? Next;
            public override string ToString(){return Time+" "+Name+" "+Detail;}
        }

        public PlannerForm(ReminderEngine reminders,Portraits faces,bool female,Point origin,Action<ReminderKind> callback)
        {
            engine=reminders;portraits=faces;girl=female;preview=callback;
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            StartPosition=FormStartPosition.Manual;
            MaximizeBox=false;DoubleBuffered=true;
            Text="日程与提醒 · 噜噜桌宠";
            BackColor=Art.C(0xfff8ef);ForeColor=Art.C(Ink);
            Rectangle screen=Screen.FromPoint(origin).WorkingArea;
            d=Math.Min(Win.Density(origin),Math.Min((screen.Width-42f)/W,(screen.Height-78f)/H));
            body=Art.FontOf(13.5f*d,false);Font=body;
            ClientSize=new Size(Px(W),Px(H));
            Location=new Point(screen.Left+(screen.Width-Width)/2,screen.Top+(screen.Height-Height)/2);
            SuspendLayout();
            title=Place(new TextBox{BorderStyle=BorderStyle.None,MaxLength=ReminderBook.TitleLimit},
                "title","日程名称",44,155,358,24);
            title.GotFocus+=delegate{Invalidate();};
            title.LostFocus+=delegate{Invalidate();};
            date=Picker("date","开始日期",36,211,145,false);
            start=Picker("start","开始时间",189,211,94,true);
            repeat=Place(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},"repeat","重复方式",291,211,119,29);
            repeat.Items.AddRange(ReminderBook.Patterns);
            add=ButtonAt("save","添加日程",298,252,112,SaveAppointment,true);
            cancel=ButtonAt("new","取消编辑",36,255,84,ClearEditor);
            delete=ButtonAt("delete","删除日程",128,255,84,DeleteAppointment);
            PreviewButton("schedulePreview",ReminderKind.Schedule,92);
            list=Place(new ListBox{IntegralHeight=false,BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,
                ItemHeight=Px(50),BackColor=Color.White},"list","日程列表",34,341,378,152);
            list.DrawItem+=DrawRow;
            list.SelectedIndexChanged+=delegate{if(!filling)SelectAppointment();};
            title.KeyDown+=delegate(object sender,KeyEventArgs e)
            {
                if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SaveAppointment();}
            };

            ReminderBook b=engine.Book;
            breaks=Switch("breaks","休息提醒",134,b.BreakOn);
            interval=Place(new NumericUpDown{Minimum=1,Maximum=480,Value=b.WorkMinutes,TextAlign=HorizontalAlignment.Center},
                "interval","提醒间隔，单位为分钟",490,177,82,29);
            PreviewButton("breakPreview",ReminderKind.Break,134);
            meals=Switch("meals","午饭提醒",256,b.LunchOn);
            lunch=Picker("lunch","午饭时间",611,296,108,true);
            lunch.Value=DateTime.Today.AddMinutes(b.LunchAt);
            PreviewButton("lunchPreview",ReminderKind.Lunch,256);
            closing=Switch("closing","下班提醒",350,b.FinishOn);
            finish=Picker("finish","下班时间",611,390,108,true);
            finish.Value=DateTime.Today.AddMinutes(b.FinishAt);
            PreviewButton("finishPreview",ReminderKind.Finish,350);
            weekdays=Place(new CheckBox{Text="午饭和下班仅周一至周五提醒",BackColor=Color.White,Checked=b.WeekdaysOnly,
                Cursor=Cursors.Hand},"weekdays","午饭和下班仅周一至周五提醒",460,455,267,32);
            foreach(var toggle in new[]{breaks,meals,closing,weekdays})toggle.CheckedChanged+=DailyChanged;
            interval.ValueChanged+=DailyChanged;lunch.ValueChanged+=DailyChanged;finish.ValueChanged+=DailyChanged;
            undo=ButtonAt("undo","撤销删除",650,515,89,RestoreAppointment);
            undo.Visible=false;undo.BackColor=BackColor;
            ClearEditor();
            SetEnabled();
            clock.Interval=1000;
            clock.Tick+=delegate
            {
                DateTime now=DateTime.Now;
                if(refreshed.Date!=now.Date||refreshed.Hour!=now.Hour||refreshed.Minute!=now.Minute)
                    UpdateList();
                Invalidate(new Rectangle(Px(450),0,Px(310),Px(76)));
            };
            clock.Start();
            ResumeLayout(false);
        }

        private int Px(float pixels){return (int)Math.Round(pixels*d);}
        private T Place<T>(T control,string name,string label,int x,int y,int w,int h) where T:Control
        {
            control.Name=name;
            control.AccessibleName=label;
            control.Font=body;
            control.ForeColor=ForeColor;
            control.TabIndex=Controls.Count;
            control.Bounds=new Rectangle(Px(x),Px(y),Px(w),Px(h));
            Controls.Add(control);
            return control;
        }
        private PlannerButton ButtonAt(string name,string caption,int x,int y,int w,Action click,bool primary=false)
        {
            var btn=Place(new PlannerButton{Text=caption,Primary=primary,BackColor=Color.White,
                Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat},name,caption,x,y,w,primary?34:28);
            btn.Click+=delegate{click();};
            return btn;
        }
        private void PreviewButton(string name,ReminderKind kind,int y)
        {
            int right=kind==ReminderKind.Schedule?410:SwitchLeft-12;
            PlannerButton button=ButtonAt(name,"预览",right-PreviewWidth,y,PreviewWidth,delegate{preview(kind);});
            button.AccessibleName="预览"+new[]{"日程","休息","午饭","下班"}[(int)kind]+"提醒";
            button.Play=true;
        }
        private PlannerSwitch Switch(string name,string label,int y,bool value)
        {
            return Place(new PlannerSwitch{Checked=value,BackColor=Color.White,Cursor=Cursors.Hand,AutoSize=false},
                name,label,SwitchLeft,y,44,28);
        }
        private DateTimePicker Picker(string name,string label,int x,int y,int w,bool time)
        {
            return Place(new DateTimePicker{Format=DateTimePickerFormat.Custom,
                CustomFormat=time?"HH:mm":"yyyy-MM-dd",ShowUpDown=time},name,label,x,y,w,29);
        }
        private void SetEnabled()
        {
            interval.Enabled=breaks.Checked;
            lunch.Enabled=meals.Checked;
            finish.Enabled=closing.Checked;
            weekdays.Enabled=meals.Checked||closing.Checked;
        }
        private static int Minute(DateTimePicker field){return field.Value.Hour*60+field.Value.Minute;}
        private void DailyChanged(object sender,EventArgs args)
        {
            SetEnabled();
            var n=engine.Book.Copy();
            n.BreakOn=breaks.Checked;n.LunchOn=meals.Checked;n.FinishOn=closing.Checked;
            n.WorkMinutes=(int)interval.Value;n.WeekdaysOnly=weekdays.Checked;
            n.LunchAt=Minute(lunch);n.FinishAt=Minute(finish);
            if(engine.Commit(n))Message("日常提醒已保存。",false);
            else Message(engine.Warning,true);
        }
        private void Message(string value,bool failed)
        {
            status=value;error=failed;
            Invalidate();
        }
        private void ClearEditor()
        {
            editing=-1;title.Clear();
            DateTime now=DateTime.Now.AddMinutes(10);
            date.Value=now.Date;start.Value=now;
            repeat.SelectedIndex=0;
            add.Text=add.AccessibleName="添加日程";
            cancel.Visible=delete.Visible=false;
            UpdateList();
            Message("",false);
            title.Focus();
        }
        private void SelectAppointment()
        {
            Row row=list.SelectedItem as Row;
            if(row==null)return;
            editing=row.Index;
            var item=engine.Book.Items[editing];
            title.Text=item.Title;
            date.Value=item.Start.Date;
            start.Value=item.Start;
            repeat.SelectedIndex=(int)item.Pattern;
            add.Text=add.AccessibleName="保存修改";
            cancel.Visible=delete.Visible=true;
            Message("正在编辑「"+item.Title+"」",false);
        }
        private void SaveAppointment()
        {
            string name=title.Text.Trim();
            if(name.Length==0){Message("请先填写日程名称。",true);title.Focus();return;}
            DateTime at=date.Value.Date.AddMinutes(Minute(start));
            DateTime now=DateTime.Now;
            Repeat rule=(Repeat)repeat.SelectedIndex;
            if(rule==Repeat.Once&&at<=now){Message("开始时间已经过去了，请选一个未来的时间。",true);return;}
            var next=engine.Book.Copy();
            Appointment item=new Appointment{Title=name,Start=at,Pattern=rule};
            for(int i=0;i<next.Items.Count;i++)
            {
                Appointment a=next.Items[i];
                if(i!=editing&&a.Title==name&&a.Start==at&&a.Pattern==rule)
                {Message("这条日程已经添加过了。",true);return;}
            }
            if(editing>=0)
            {
                Appointment old=next.Items[editing];
                if(old.Start==at&&old.Pattern==rule)item.Notified=old.Notified;
                next.Items[editing]=item;
            }
            else next.Items.Add(item);
            if(!engine.Commit(next)){Message(engine.Warning,true);return;}
            ClearEditor();
            DateTime first=item.Next(now).Value;
            if(first==item.Notified)Message("修改已保存，这次日程已提醒过。",false);
            else if(first.AddMinutes(-ReminderBook.LeadMinutes)<=now)
                Message("日程已保存，距离开始不足 3 分钟，马上提醒。",false);
            else Message("日程已保存，将于 "+first.AddMinutes(-ReminderBook.LeadMinutes).ToString("MM 月 dd 日 HH:mm")+" 提醒。",false);
        }
        private void DeleteAppointment()
        {
            if(editing<0)return;
            var b=engine.Book.Copy();
            Appointment item=b.Items[editing];
            b.Items.RemoveAt(editing);
            if(!engine.Commit(b)){Message(engine.Warning,true);return;}
            removed=item;undo.Visible=true;
            ClearEditor();Message("已删除「"+item.Title+"」",false);
        }
        private void RestoreAppointment()
        {
            if(removed==null)return;
            var b=engine.Book.Copy();
            if(!b.Items.Exists(delegate(Appointment a)
                {return a.Title==removed.Title&&a.Start==removed.Start&&a.Pattern==removed.Pattern;}))
                b.Items.Add(removed);
            if(!engine.Commit(b)){Message(engine.Warning,true);return;}
            removed=null;undo.Visible=false;UpdateList();
            Message("日程已恢复。",false);
        }
        private void UpdateList()
        {
            refreshed=DateTime.Now;
            List<Row> rows=new List<Row>();
            for(int i=0;i<engine.Book.Items.Count;i++)
            {
                var item=engine.Book.Items[i];
                var next=item.Next(refreshed);
                DateTime occurrence=next??item.Start;
                string day=occurrence.Date==refreshed.Date?"今天":
                    occurrence.Date==refreshed.Date.AddDays(1)?"明天":occurrence.ToString(
                        occurrence.Year==refreshed.Year?"MM 月 dd 日":"yyyy-MM-dd",CultureInfo.InvariantCulture);
                rows.Add(new Row{Index=i,Name=item.Title,Next=next,Time=occurrence.ToString("HH:mm",CultureInfo.InvariantCulture),
                    Detail=day+"  ·  "+(next.HasValue?ReminderBook.Patterns[(int)item.Pattern]:"已结束")+
                    (next.HasValue&&item.Notified==occurrence?"  ·  已提醒":"")});
            }
            rows.Sort(delegate(Row a,Row b)
            {
                int order=DateTime.Compare(a.Next??DateTime.MaxValue,b.Next??DateTime.MaxValue);
                return order!=0?order:a.Index.CompareTo(b.Index);
            });
            filling=true;
            int scroll=list.TopIndex;
            list.BeginUpdate();
            list.Items.Clear();
            foreach(var row in rows)
            {
                int j=list.Items.Add(row);
                if(editing==row.Index)list.SelectedIndex=j;
            }
            if(scroll>0&&scroll<list.Items.Count)list.TopIndex=scroll;
            list.EndUpdate();
            filling=false;
            list.Visible=rows.Count!=0;
            Invalidate();
        }
        private static void ShortText(Graphics g,string text,int x,int y,int w,int h,float size,int ink,bool bold)
        {
            using(var font=Art.FontOf(size,bold))
            using(var brush=new SolidBrush(Art.C(ink)))
            using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,
                FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center})
                g.DrawString(text,font,brush,new RectangleF(x,y,w,h),fmt);
        }
        private void DrawRow(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0||e.Index>=list.Items.Count)return;
            Graphics g=e.Graphics;
            var state=g.Save();
            Art.Smooth(g);
            g.TranslateTransform(e.Bounds.Left,e.Bounds.Top);g.ScaleTransform(d,d);
            var row=(Row)list.Items[e.Index];
            bool selected=(e.State&DrawItemState.Selected)!=0;
            int w=(int)(e.Bounds.Width/d);
            g.FillRectangle(Brushes.White,0,0,w+1,51);
            Art.Fill(g,Art.C(selected?0xffefdc:0xfaf8f5),0,1,w,47,11);
            Art.Text(g,row.Time,5,0,70,48,15,row.Next.HasValue?Orange:Soft,true,true);
            Art.Fill(g,Art.C(selected?0xeda974:0xe6dbd1),77,10,2,29,1);
            ShortText(g,row.Name,90,2,w-96,25,14,row.Next.HasValue?Ink:Soft,true);
            Art.Text(g,row.Detail,90,24,w-96,21,11.5f,Soft,false,false);
            g.Restore(state);
        }
        private void DrawSetting(Graphics g,ReminderKind kind,string name,int y)
        {
            Art.Oval(g,Art.C(ReminderArt.Tint(kind)),477,y+14,17,17);
            ReminderArt.Symbol(g,kind,477,y+14,11.5f);
            Art.Text(g,name,501,y-1,91,30,15,Ink,true,false);
        }
        private void Face(Graphics g,Bitmap portrait,float x,float y,float radius,int background)
        {
            Art.Oval(g,Color.White,x,y,radius+2,radius+2);
            Art.Oval(g,Art.C(background),x,y,radius,radius);
            GraphicsState saved=g.Save();
            using(var path=new GraphicsPath())
            {
                path.AddEllipse(x-radius,y-radius,radius*2,radius*2);
                g.SetClip(path,CombineMode.Intersect);
                g.DrawImage(portrait,x-radius*1.1f,y-radius*.96f,radius*2.2f,radius*2.1f);
            }
            g.Restore(saved);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if(title==null)return;
            Graphics g=e.Graphics;
            Art.Smooth(g);g.ScaleTransform(d,d);
            Face(g,girl?portraits.Boy:portraits.Girl,46,39,24,girl?0xffebbe:0xffe0df);
            Face(g,girl?portraits.Girl:portraits.Boy,81,40,26,girl?0xffe0df:0xffebbe);
            Art.Text(g,"日程与提醒",120,10,272,34,21,Ink,true,false);
            Art.Text(g,"日程开始前 3 分钟，桌宠会放大并向你招手。",120,40,352,25,12.5f,Soft,false,false);
            bool on=engine.Book.BreakOn;
            Art.Fill(g,Art.C(on?0xe5f3e9:0xf2eae0),523,20,216,37,18);
            Art.Oval(g,Art.C(on?0x389579:0xb5a89b),544,38.5f,4,4);
            Art.Text(g,on?"已连续工作 "+ReminderEngine.Duration(engine.WorkMinutes):"休息提醒已关闭",
                554,20,178,37,13,on?0x256657:Soft,true,false);
            Art.Fill(g,Color.White,20,78,406,430,18);
            Art.Fill(g,Color.White,440,78,300,430,18);
            Art.Outline(g,Art.C(0xf0e2d5),20,78,406,430,18,1);
            Art.Outline(g,Art.C(0xf0e2d5),440,78,300,430,18,1);
            Art.Text(g,"我的日程",35,90,142,30,17,Ink,true,false);
            Art.Text(g,"日程名称",35,122,197,24,12,Soft,false,false);
            Art.Outline(g,Art.C(title.Focused?0xed924a:0xd7c8bb),36,147,374,34,8,1.15f);
            Art.Text(g,"开始日期",35,185,141,23,12,Soft,false,false);
            Art.Text(g,"开始时间",188,185,96,23,12,Soft,false,false);
            Art.Text(g,"重复",290,185,112,23,12,Soft,false,false);
            if(editing<0)Art.Text(g,"仅保存在这台电脑上",35,251,238,34,12,Soft,false,false);
            Art.Fill(g,Art.C(0xf3ebe1),36,298,374,1,.5f);
            Art.Text(g,"日程列表  ·  "+list.Items.Count,35,304,197,33,14.5f,Ink,true,false);
            if(list.Items.Count>0)Art.Text(g,"点击日程可编辑或删除",277,305,141,31,11.5f,Soft,false,false);
            else
            {
                Art.Oval(g,Art.C(0xfff3de),223,385,25,25);
                ReminderArt.Symbol(g,ReminderKind.Schedule,223,385,15);
                Art.Star(g,252,368,5,Art.C(0xf5b644));Art.Star(g,194,396,4,Art.C(0xe79564));
                Art.Text(g,"还没有日程",37,417,372,25,14,Ink,true,true);
                Art.Text(g,"填好名称和时间，添加第一条日程吧。",37,442,372,23,12.5f,Soft,false,true);
            }
            Art.Text(g,"日常提醒",458,90,126,30,17,Ink,true,false);
            Art.Text(g,"更改后自动保存",623,91,110,28,12,Soft,false,false);
            DrawSetting(g,ReminderKind.Break,"休息提醒",134);
            Art.Text(g,"每",459,174,30,29,13,Ink,false,false);
            Art.Text(g,"分钟提醒一次",581,174,143,29,13,Ink,false,false);
            Art.Text(g,"连续 5 分钟未操作键鼠，重新计时。",459,207,268,27,12.5f,Soft,false,false);
            Art.Fill(g,Art.C(0xf3ebe1),460,242,260,1,.5f);
            DrawSetting(g,ReminderKind.Lunch,"午饭提醒",256);
            Art.Text(g,"午饭时间",460,294,121,28,13,Soft,false,false);
            Art.Fill(g,Art.C(0xf3ebe1),460,335,260,1,.5f);
            DrawSetting(g,ReminderKind.Finish,"下班提醒",350);
            Art.Text(g,"下班时间",460,388,121,28,13,Soft,false,false);
            Art.Fill(g,Art.C(0xf3ebe1),460,435,260,1,.5f);
            string note=engine.Warning??(status==""?"桌宠运行时提醒，11 秒后自动收起。预览不会添加日程。":status);
            ShortText(g,note,22,513,undo.Visible?611:705,29,12.5f,error||engine.Warning!=null?0xb33921:Soft,false);
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if(m.Msg==0x84&&m.Result==new IntPtr(1))
            {
                // Allow dragging the illustrated header, like the pet panel.
                Point at=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
                if(at.Y>=0&&at.Y<Px(75))m.Result=new IntPtr(2);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)clock.Dispose();
            base.Dispose(disposing);
            if(disposing&&body!=null)body.Dispose();
        }
    }
}
