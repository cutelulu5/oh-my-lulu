using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Lulu;

// Shared by the Qt window callbacks and the single desktop controller.
internal enum QtEvent
{
    Tick = 1, RestorePet, TrayClick, ExitPet, LayoutChanged, CloseLayer,
    PanelLeave, PanelWheel, PanelKey, PanelEdit, PanelBlur, PlannerEvent,
    MouseMove = 0x200, LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205, Ungrab = 0x215
}

internal sealed partial class DesktopPet : IDisposable
{
    private int interval;
    private int Interval
    {
        get => interval;
        set { interval = value; qtTimer(value); }
    }
    private void StartTimer() => Interval = 25;
    private void StopTimer() => Interval = 0;
    private void ExitThread() => Program.Quit();
    private void HideToTray()
    {
        // A window manager can close both the pet and its effects layer.
        if (hidden) return;
        if (PanelVisible) panel.Close();
        if (pressed != Hit.None || rotation.Captured) Mouse((int)QtEvent.Ungrab);
        Choose(Choice.Hide);
    }
    private void CreateTray() { if (!test) trayCreate(); }
    private void RefreshIcon(bool female) => planner?.UpdatePortraits(faces, settings.Girl);
    private void UpdateTray()
    {
        if (test) return;
        string tip = hidden ? "单击显示桌宠" : settings.Pass ? "鼠标穿透中，点击管理" : "点击打开桌宠面板";
        trayUpdate((settings.Girl ? faces.Girl : faces.Boy).Handle, (settings.Girl ? "噜妹" : "噜噜")+" · "+tip);
    }
    private void Warn(string text, bool balloon = false) => trayWarn(text);
    private bool PlannerActive => planner != null && !planner.IsDisposed && planner.Visible;
    private void ShowPlanner()
    {
        if (planner == null || planner.IsDisposed)
            planner = new PlannerForm(reminders,faces,settings.Girl,PreviewNotice,PetBounds);
        planner.Show();
    }
    // The Linux snack is drawn entirely on our own surface. No file manager
    // APIs, screen capture or access to desktop files are required.
    private void RequestSnack(double now)
    {
        visits.UsedIcon();
        var spot = SnackScene.Example(workingArea, anchor, density);
        StartVisit(new VisitWindow(Actor,spot,settings,now,waitForInput:true),now);
    }
    private bool LookingForIcon => false;
    private bool PollSnack(bool free,double now,double idle) => false;
    public void Dispose() => DisposePet();

    internal int Event(nint sender, QtEvent message, int x, int y, nint payload)
    {
        if (disposed) return 0;
        switch (message)
        {
            case QtEvent.Tick:
                FrameStep();
                break;
            case QtEvent.RestorePet:
                if (PanelVisible) panel.Close();
                RestorePet();
                break;
            case QtEvent.TrayClick:
                if (hidden && x == 0) ShowPet();
                else ShowPanel(X11.CursorPoint());
                break;
            case QtEvent.ExitPet:
                ExitThread();
                break;
            case QtEvent.LayoutChanged:
                Layer.LayoutAll();
                break;
            case QtEvent.PlannerEvent:
                return planner?.HandleEvent(x,y,payload) ?? 0;
            default:
                return Layer.Send(sender,message,x,y,payload) ? 1 : 0;
        }
        return 1;
    }
    [DllImport("luluqt")] private static extern void qtTimer(int ms);
    [DllImport("luluqt")] private static extern void trayCreate();
    [DllImport("luluqt")] private static extern void trayUpdate(nint portrait, [MarshalAs(UnmanagedType.LPUTF8Str)] string caption);
    [DllImport("luluqt")] private static extern void trayWarn([MarshalAs(UnmanagedType.LPUTF8Str)] string text);
}

internal static unsafe class Program
{
    private static DesktopPet app;
    private static Exception failure;
    private static Stopwatch check;

    [UnmanagedCallersOnly]
    private static int Dispatch(nint sender, int message, int x, int y, nint payload)
    {
        // Never unwind through the native event loop.
        try
        {
            if (failure != null || app == null) return 0;
            if (message == (int)QtEvent.Tick && check?.ElapsedMilliseconds >= 3000)
            {
                Quit();
                return 1;
            }
            return app.Event(sender,(QtEvent)message,x,y,payload);
        }
        catch (Exception ex)
        {
            failure = ex;
            Quit();
            return 0;
        }
    }
    private static int Main(string[] args)
    {
        if (args is ["--help"] or ["-h"])
        {
            Console.WriteLine("oh-my-lulu [--check | --version | --render-icon PATH]\n" +
                "直接启动桌宠，再次启动可显示桌宠并关闭鼠标穿透。\n" +
                "--check  在当前 X11 桌面试运行 3 秒，不读取或保存个人设置。");
            return 0;
        }
        if (args is ["--version"])
        {
            Console.WriteLine("Oh My Lulu " + typeof(Program).Assembly.GetName().Version.ToString(3));
            return 0;
        }
        int mode = args switch { [] => 0, ["--check"] => 1, ["--render-icon",_] => 2, _ => -1 };
#if LULU_TEST
        if (args is ["--verify"]) mode = 2;
#endif
        if (mode < 0) { Console.Error.WriteLine("无效参数，请查看 --help。"); return 2; }
        if (mode != 2 && (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ||
            Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") == "wayland"))
        {
            Console.Error.WriteLine("此版本需要 X11 图形桌面。请登录 UKUI 的 X11 会话后再启动。");
            return 2;
        }
        try
        {
            int started = qtInit(&Dispatch,mode);
            if (started <= 0) return started == 0 ? 0 : 1;
#if LULU_TEST
            if (args is ["--verify"]) return Verification.RunLinux();
#endif
            if (mode == 2)
            {
                using var faces = new Portraits(new Model(false),new Model(true));
                using var icon = new Bitmap(256,256);
                using (var g = Graphics.FromImage(icon))
                {
                    g.Antialias();
                    g.DrawImage(faces.Boy,0,6,256,244);
                }
                icon.Save(args[1]);
                return 0;
            }
            if (mode == 1) { displayInfo(); check = Stopwatch.StartNew(); }
            app = new DesktopPet(null,mode == 1 ? new Options() : Options.Read(Options.FilePath),mode == 1);
            int code = qtRun();
            if (failure != null) throw failure;
            return code;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("桌宠遇到了问题。"+e);
            return 1;
        }
        finally
        {
            app?.Dispose();
            app = null;
            qtFinish();
        }
    }

    [DllImport("luluqt")] private static extern int qtInit(delegate* unmanaged<nint,int,int,int,nint,int> callback,int mode);
    [DllImport("luluqt")] private static extern int qtRun();
    [DllImport("luluqt", EntryPoint="qtQuit")] internal static extern void Quit();
    [DllImport("luluqt")] private static extern void qtFinish();
    [DllImport("luluqt")] private static extern void displayInfo();
}
