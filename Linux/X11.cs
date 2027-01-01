using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Lulu;

internal readonly record struct Screen(Rectangle WorkingArea, Rectangle Bounds, float Density)
{
    public static Screen PrimaryScreen => FromPoint(Point.Empty, true);
    public static unsafe Screen FromPoint(Point p, bool primary = false)
    {
        int* a = stackalloc int[8];
        float scale = screenRect(primary ? 1 : 0, p.X, p.Y, a);
        return new Screen(new Rectangle(a[0], a[1], a[2], a[3]), new Rectangle(a[4], a[5], a[6], a[7]), scale);
    }
    [DllImport("luluqt")] private static extern unsafe float screenRect(int primary, int x, int y, int* area);
}

internal static class X11
{
    public static int DoubleClickTime => doubleClickMs();
    public static Point CursorPoint()
    {
        cursorPosition(out int x, out int y);
        return new Point(x, y);
    }
    public static float Density(Point p) => Screen.FromPoint(p).Density;
    public static double IdleSeconds() => idleSeconds();
    public static WorkEdge Foreground(Point pointer, int height, bool? right)
    {
        nint id = foreground(out int x, out int y, out int w, out int h);
        if (id == 0) return default;
        if (w == 0) return new WorkEdge { Window = id, Desktop = true };
        var screen = Screen.FromPoint(new Point(x+w/2, y+h/2));
        return WorkEdge.Place(id, new Rectangle(x,y,w,h), screen.WorkingArea, screen.Bounds,
                              screen.Density, height, right ?? pointer.X < x+w/2);
    }
    [DllImport("luluqt")] private static extern double idleSeconds();
    [DllImport("luluqt")] private static extern int doubleClickMs();
    [DllImport("luluqt")] private static extern void cursorPosition(out int x, out int y);
    [DllImport("luluqt")] private static extern nint foreground(out int x, out int y, out int w, out int h);
}

internal sealed class Layer : IDisposable
{
    private static readonly Dictionary<nint,Layer> alive = new();
    public nint Handle { get; private set; }
    public Bitmap Canvas { get; private set; }
    public byte Opacity { get; private set; }
    public Action<int> Input;
    public Action Quit, LayoutChanged;
    public Action<string> TextInput;
    public Func<QtEvent,int,int,bool> PanelInput;
    public Layer(string name, nint owner, bool passive, bool menu = false)
    {
        Handle = layerCreate(name, owner, menu ? 1 : 0, passive ? 1 : 0);
        alive.Add(Handle, this);
    }
    public static void LayoutAll()
    {
        foreach (var layer in new List<Layer>(alive.Values)) layer.LayoutChanged?.Invoke();
    }
    public static bool Send(nint handle, QtEvent message, int x, int y, nint payload = 0)
    {
        if (!alive.TryGetValue(handle, out var layer)) return false;
        if (message == QtEvent.CloseLayer) layer.Quit?.Invoke();
        else if (message == QtEvent.PanelEdit && payload != 0) layer.TextInput?.Invoke(Marshal.PtrToStringUTF8(payload));
        else if (layer.PanelInput != null) return layer.PanelInput(message, x, y);
        else layer.Input?.Invoke((int)message);
        return true;
    }
    public void Resize(int width, int height)
    {
        if (Canvas?.Width == width && Canvas.Height == height) return;
        Canvas?.Dispose();
        Canvas = new Bitmap(width,height);
    }
    public void Present(int x, int y, byte opacity = 255)
    {
        Opacity = opacity;
        layerPresent(Handle, Canvas.Handle, x, y, opacity);
    }
    public void Visible(bool value) => layerShow(Handle, value ? 1 : 0);
    public void PassThrough(bool value) => layerPass(Handle, value ? 1 : 0);
    public void Top(bool value) => layerTop(Handle, value ? 1 : 0);
    public void BeginDrag() => layerGrab(Handle, 1);
    public void EndDrag() => layerGrab(Handle, 0);
    public void Move(int x, int y) => layerMove(Handle, x, y);
    public void Activate() => layerActivate(Handle);
    public void Cursor(int kind) => layerCursor(Handle, kind);
    public void EditText(Rectangle r, string text, int limit) =>
        layerEditText(Handle, r.X, r.Y, r.Width, r.Height, text, limit);
    public void Edit(Rectangle r, int n) => layerEdit(Handle, r.X, r.Y, r.Width, r.Height, n);
    public void Dispose()
    {
        if (!alive.Remove(Handle)) return;
        layerFree(Handle);
        Canvas?.Dispose();
        Handle = 0;
    }

    [DllImport("luluqt")] private static extern nint layerCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, nint owner, int panel, int passive);
    [DllImport("luluqt")] private static extern void layerFree(nint layer);
    [DllImport("luluqt")] private static extern void layerShow(nint layer, int show);
    [DllImport("luluqt")] private static extern void layerPass(nint layer, int pass);
    [DllImport("luluqt")] private static extern void layerTop(nint layer, int top);
    [DllImport("luluqt")] private static extern void layerGrab(nint layer, int grab);
    [DllImport("luluqt")] private static extern void layerMove(nint layer, int x, int y);
    [DllImport("luluqt")] private static extern void layerPresent(nint layer, nint image, int x, int y, int opacity);
    [DllImport("luluqt")] private static extern void layerActivate(nint layer);
    [DllImport("luluqt")] private static extern void layerCursor(nint layer, int kind);
    [DllImport("luluqt")] private static extern void layerEditText(nint layer, int x, int y, int w, int h,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string text, int limit);
    [DllImport("luluqt")] private static extern void layerEdit(nint layer, int x, int y, int w, int h, int n);
}
