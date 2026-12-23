using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Lulu;

// The native planner owns the controls. Only this controller can commit a
// change, always through the same transactional reminder book as on Windows.
internal sealed class PlannerForm : IDisposable
{
    private readonly ReminderEngine engine;
    private readonly Action<ReminderKind> preview;
    private nint window;
    private Appointment removed;
    public bool IsDisposed => window == 0;
    public bool Visible => plannerVisible(window) != 0;

    public PlannerForm(ReminderEngine source, Portraits faces, bool girl, Action<ReminderKind> show, System.Drawing.Rectangle pet)
    {
        engine = source;
        preview = show;
        window = plannerCreate(ReminderBook.TitleLimit,pet.X,pet.Y,pet.Width,pet.Height);
        UpdatePortraits(faces,girl);
        LoadDaily();
    }
    private void LoadDaily()
    {
        var b = engine.Book;
        plannerDaily(window, b.BreakOn ? 1 : 0, b.WorkMinutes, b.LunchOn ? 1 : 0, b.LunchAt,
                     b.FinishOn ? 1 : 0, b.FinishAt, b.WeekdaysOnly ? 1 : 0);
    }
    public void UpdatePortraits(Portraits faces, bool girl)
    {
        if (!IsDisposed) plannerPortraits(window, faces.Boy.Handle, faces.Girl.Handle, girl ? 1 : 0);
    }
    public void Show()
    {
        Refresh();
        plannerShow(window);
    }
    private void Refresh()
    {
        DateTime now = DateTime.Now;
        var b = engine.Book;
        string work = b.BreakOn ? "已连续工作 " + ReminderEngine.Duration(engine.WorkMinutes) : "休息提醒已关闭";
        plannerStartRows(window,work,b.Items.Count);
        var order = new List<(DateTime next, int index)>();
        for (int i=0;i<b.Items.Count;i++) order.Add((b.Items[i].Next(now) ?? DateTime.MaxValue,i));
        order.Sort();
        foreach (var (next, index) in order)
        {
            var item = b.Items[index];
            bool done = next == DateTime.MaxValue;
            var at = done ? item.Start : next;
            string day = at.Date == now.Date ? "今天" : at.Date == now.Date.AddDays(1) ? "明天" :
                at.ToString(at.Year == now.Year ? "MM 月 dd 日" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            string detail = day+"  ·  "+(done ? "已结束" : ReminderBook.Patterns[(int)item.Pattern]) +
                (!done && item.Notified == next ? "  ·  已提醒" : "");
            plannerRow(window,index,item.Title,at.ToString("HH:mm"),detail,DateKey(item.Start),
                       item.Start.Hour*60+item.Start.Minute,(int)item.Pattern);
        }
        plannerEndRows(window);
        if (engine.Warning != null) Message(engine.Warning,true);
    }
    private static int DateKey(DateTime d) => d.Year*10000+d.Month*100+d.Day;
    private int Message(string text, bool error = false)
    {
        plannerMessage(window, text, error ? 1 : 0);
        return error ? 0 : 1;
    }
    private bool Commit(ReminderBook next)
    {
        if (engine.Commit(next)) { Refresh(); return true; }
        Message(engine.Warning,true);
        return false;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public nint Title; public int Date, Minutes, Pattern; }
    private static bool Same(Appointment a, Appointment b) =>
        a.Title == b.Title && a.Start == b.Start && a.Pattern == b.Pattern;
    private int Save(int index, Input input)
    {
        string name = Marshal.PtrToStringUTF8(input.Title)?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length>ReminderBook.TitleLimit)
            return Message("请填写日程名称，最多 40 个字。",true);
        int day = input.Date;
        var start = new DateTime(day/10000, day/100%100, day%100).AddMinutes(input.Minutes);
        var now = DateTime.Now;
        var item = new Appointment { Title=name, Start=start, Pattern=(Repeat)input.Pattern };
        if (item.Pattern == Repeat.Once && start <= now)
            return Message("开始时间已经过去了，请选一个未来的时间。",true);
        var next = engine.Book.Copy();
        for (int i=0; i<next.Items.Count; i++)
            if (i != index && Same(next.Items[i],item)) return Message("这条日程已经添加过了。",true);
        if (index < 0) next.Items.Add(item);
        else
        {
            Appointment old = next.Items[index];
            if (old.Start == item.Start && old.Pattern == item.Pattern) item.Notified = old.Notified;
            next.Items[index] = item;
        }
        if (!Commit(next)) return 0;
        DateTime first = item.Next(now).Value;
        if (first == item.Notified) return Message("修改已保存，这次日程已提醒过。");
        var alarm = first.AddMinutes(-ReminderBook.LeadMinutes);
        return Message(alarm <= now ? "日程已保存，马上提醒。" :
            "日程已保存，将于 "+alarm.ToString("MM 月 dd 日 HH:mm")+" 提醒。");
    }
    public unsafe int HandleEvent(int action, int index, nint payload)
    {
        switch (action)
        {
            case 1: Refresh(); return 1;
            case 2: preview((ReminderKind)index); return 1;
            case 3: return Save(index,*(Input*)payload);
            case 4:
                var next = engine.Book.Copy();
                var old = next.Items[index];
                next.Items.RemoveAt(index);
                if (!Commit(next)) return 0;
                removed = old;
                return Message("已删除「"+old.Title+"」");
            case 5:
                if (removed == null) return 0;
                var restored = engine.Book.Copy();
                if (!restored.Items.Exists(a => Same(a,removed))) restored.Items.Add(removed);
                if (!Commit(restored)) return 0;
                removed = null;
                return Message("日程已恢复。");
            case 6:
                int* data = (int*)payload;
                var daily = engine.Book.Copy();
                daily.BreakOn = data[0]!=0;
                daily.WorkMinutes = data[1];
                daily.LunchOn = data[2]!=0;
                daily.LunchAt = data[3];
                daily.FinishOn = data[4]!=0;
                daily.FinishAt = data[5];
                daily.WeekdaysOnly = data[6]!=0;
                if (Commit(daily)) return Message("日常提醒已保存。");
                LoadDaily(); // Don't leave an uncommitted switch looking enabled.
                return 0;
            default: return 0;
        }
    }
    public void Dispose()
    {
        if (!IsDisposed) plannerFree(window);
        window = 0;
    }
    [DllImport("luluqt")] private static extern nint plannerCreate(int limit, int x, int y, int width, int height);
    [DllImport("luluqt")] private static extern void plannerDaily(nint p, int breaks, int work, int meals, int lunch, int end, int finish, int weekdays);
    [DllImport("luluqt")] private static extern void plannerShow(nint p);
    [DllImport("luluqt")] private static extern void plannerPortraits(nint p, nint boy, nint girl, int female);
    [DllImport("luluqt")] private static extern int plannerVisible(nint p);
    [DllImport("luluqt")] private static extern void plannerFree(nint p);
    [DllImport("luluqt")] private static extern void plannerStartRows(nint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string work, int count);
    [DllImport("luluqt")] private static extern void plannerRow(nint p, int index,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string time,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string detail, int date, int minutes, int pattern);
    [DllImport("luluqt")] private static extern void plannerEndRows(nint p);
    [DllImport("luluqt")] private static extern void plannerMessage(nint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, int error);
}
