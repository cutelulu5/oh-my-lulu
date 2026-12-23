using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Lulu;

// The drawing vocabulary used by the shared artwork. A bitmap owns a QImage,
// and a drawing scope owns a QPainter. There is no GDI+ dependency on Linux.
internal enum PixelFormat { Format32bppArgb, Format32bppPArgb }
internal enum CombineMode { Intersect }

internal sealed class Bitmap : IDisposable
{
    public readonly int Width, Height;
    public readonly PixelFormat PixelFormat;
    public Size Size => new Size(Width, Height);
    public IntPtr Handle { get; private set; }
    public IntPtr Pixels => imagePixels(Handle);

    public Bitmap(int width, int height, PixelFormat format = PixelFormat.Format32bppPArgb)
    {
        Width = width;
        Height = height;
        PixelFormat = format;
        Handle = imageCreate(width, height, format == PixelFormat.Format32bppPArgb ? 1 : 0);
        if (Handle == 0) throw new OutOfMemoryException("无法创建桌宠画布。");
    }
#if LULU_TEST
    public Color GetPixel(int x, int y)
    {
        if ((uint)x>=Width || (uint)y>=Height) throw new ArgumentOutOfRangeException();
        var c=Color.FromArgb(Marshal.ReadInt32(Pixels,4*(y*Width+x)));
        if (c.A==0 || c.A==255 || PixelFormat==PixelFormat.Format32bppArgb) return c;
        int Channel(int n) => Math.Min(255,(255*n+c.A/2)/c.A);
        return Color.FromArgb(c.A,Channel(c.R),Channel(c.G),Channel(c.B));
    }
#endif
    public Bitmap Clone(Rectangle source, PixelFormat format)
    {
        var copy = new Bitmap(source.Width, source.Height, format);
        using var g = Graphics.FromImage(copy);
        g.DrawImageUnscaled(this, -source.X, -source.Y);
        return copy;
    }
    public Bitmap Clone() => Clone(new Rectangle(Point.Empty, Size), PixelFormat);
    public void Save(string path)
    {
        if (imageSave(Handle, path) == 0) throw new System.IO.IOException("无法保存图片 " + path);
    }
    public void Dispose()
    {
        imageFree(Handle);
        Handle = 0;
    }
    [DllImport("luluqt")] private static extern nint imageCreate(int w, int h, int premultiplied);
    [DllImport("luluqt")] private static extern nint imagePixels(nint image);
    [DllImport("luluqt")] private static extern void imageFree(nint image);
    [DllImport("luluqt")] private static extern int imageSave(nint image, [MarshalAs(UnmanagedType.LPUTF8Str)] string path);
}

// These value objects are passed directly to Qt. Only the image, path and
// painter below allocate native resources.
internal readonly struct SolidBrush(Color color) : IDisposable
{
    public int Argb => color.ToArgb();
    public void Dispose() { }
}
internal readonly struct Pen(Color color, float width) : IDisposable
{
    public Color Color => color;
    public float Width => width;
    public void Dispose() { }
}
internal readonly struct Font(float size, bool bold) : IDisposable
{
    public float Size => size;
    public int Bold => bold ? 1 : 0;
    public void Dispose() { }
}
internal readonly struct StringFormat(bool center) : IDisposable
{
    public int Center => center ? 1 : 0;
    public void Dispose() { }
}

internal sealed class GraphicsPath : IDisposable
{
    public nint Handle { get; private set; } = pathCreate();
    public void AddArc(float x, float y, float w, float h, float start, float sweep) =>
        pathArc(Handle, x, y, w, h, start, sweep);
    public void AddBezier(float x, float y, float a, float b, float c, float d, float u, float v) =>
        pathCurve(Handle, x, y, a, b, c, d, u, v);
    public void AddEllipse(float x, float y, float w, float h) => pathEllipse(Handle, x, y, w, h);
    public void CloseFigure() => pathClose(Handle);
    public void Dispose()
    {
        pathFree(Handle);
        Handle = 0;
    }
    [DllImport("luluqt")] private static extern nint pathCreate();
    [DllImport("luluqt")] private static extern void pathFree(nint path);
    [DllImport("luluqt")] private static extern void pathClose(nint path);
    [DllImport("luluqt")] private static extern void pathArc(nint path, float x, float y, float w, float h, float start, float sweep);
    [DllImport("luluqt")] private static extern void pathEllipse(nint path, float x, float y, float w, float h);
    [DllImport("luluqt")] private static extern void pathCurve(nint path, float x, float y, float a, float b, float c, float d, float u, float v);
}

internal readonly record struct GraphicsState(int Depth);
internal sealed unsafe class Graphics : IDisposable
{
    private nint painter;
    private int depth;
    private Graphics(Bitmap image) { painter = painterBegin(image.Handle); }
    public static Graphics FromImage(Bitmap image) => new Graphics(image);
    public void Dispose()
    {
        painterEnd(painter);
        painter = 0;
    }
    // The shared texture builders call Flush before reading back pixels.
    public void Flush() => Dispose();
    public void Antialias() => painterSmooth(painter);
    public void Clear(Color color) => painterClear(painter, color.ToArgb());
    public GraphicsState Save()
    {
        painterSave(painter);
        return new GraphicsState(++depth);
    }
    public void Restore(GraphicsState state)
    {
        if (state.Depth < 1 || state.Depth > depth) throw new InvalidOperationException("Unbalanced painter state.");
        while (depth >= state.Depth) { painterRestore(painter); depth--; }
    }
    public void TranslateTransform(float x, float y) => painterTranslate(painter, x, y);
    public void ScaleTransform(float x, float y) => painterScale(painter, x, y);
    public void RotateTransform(float angle) => painterRotate(painter, angle);
    public void SetClip(RectangleF box) => painterClipRect(painter, box.X, box.Y, box.Width, box.Height);
    public void SetClip(GraphicsPath path, CombineMode mode) => painterClipPath(painter, path.Handle);
    public void DrawImage(Bitmap image, Rectangle box) => DrawImage(image, box.X, box.Y, box.Width, box.Height);
    public void DrawImage(Bitmap image, float x, float y, float w, float h) =>
        painterImage(painter, image.Handle, x, y, w, h);
    public void DrawImageUnscaled(Bitmap image, int x, int y) => DrawImage(image, x, y, image.Width, image.Height);
    public void FillPath(SolidBrush fill, GraphicsPath path) => painterPath(painter, path.Handle, fill.Argb, 0);
    public void DrawPath(Pen pen, GraphicsPath path) => painterPath(painter, path.Handle, pen.Color.ToArgb(), pen.Width);
    public void FillEllipse(SolidBrush fill, float x, float y, float w, float h) =>
        painterEllipse(painter, fill.Argb, 0, x, y, w, h);
    public void DrawEllipse(Pen pen, float x, float y, float w, float h) =>
        painterEllipse(painter, pen.Color.ToArgb(), pen.Width, x, y, w, h);
    public void FillRectangle(SolidBrush fill, float x, float y, float w, float h) =>
        painterRect(painter, fill.Argb, x, y, w, h);
    public void DrawArc(Pen pen, float x, float y, float w, float h, float start, float sweep) =>
        painterArc(painter, pen.Color.ToArgb(), pen.Width, x, y, w, h, start, sweep);
    public void FillPie(SolidBrush fill, float x, float y, float w, float h, float start, float sweep) =>
        painterArc(painter, fill.Argb, 0, x, y, w, h, start, sweep);
    public void DrawLine(Pen pen, float x, float y, float u, float v) =>
        painterLine(painter, pen.Color.ToArgb(), pen.Width, x, y, u, v);
    public void DrawLines(Pen pen, PointF[] points)
    {
        fixed (PointF* data = points) painterPoly(painter, pen.Color.ToArgb(), pen.Width, data, points.Length);
    }
    public void FillPolygon(SolidBrush fill, PointF[] points)
    {
        fixed (PointF* data = points) painterPoly(painter, fill.Argb, 0, data, points.Length);
    }
    public void DrawBezier(Pen pen, float x, float y, float a, float b, float c, float d, float u, float v)
    {
        using var path = new GraphicsPath();
        path.AddBezier(x, y, a, b, c, d, u, v);
        DrawPath(pen, path);
    }
    public SizeF MeasureString(string text, Font font, int limit = int.MaxValue, StringFormat fmt = default)
    {
        fixed (char* chars = text)
            return new SizeF(Math.Min(limit, painterMeasure(painter, chars, text.Length, font.Size, font.Bold)), font.Size);
    }
    public void DrawString(string text, Font font, SolidBrush fill, float x, float y) =>
        DrawString(text, font, fill, new RectangleF(x, y, font.Size * 2, font.Size * 1.4f), default);
    public void DrawString(string text, Font font, SolidBrush fill, RectangleF box, StringFormat fmt)
    {
        fixed (char* chars = text)
            painterLabel(painter, chars, text.Length, font.Size, font.Bold, fill.Argb,
                box.X, box.Y, box.Width, box.Height, fmt.Center);
    }
    [DllImport("luluqt")] private static extern nint painterBegin(nint image);
    [DllImport("luluqt")] private static extern void painterEnd(nint p);
    [DllImport("luluqt")] private static extern void painterSmooth(nint p);
    [DllImport("luluqt")] private static extern void painterClear(nint p, int color);
    [DllImport("luluqt")] private static extern void painterSave(nint p);
    [DllImport("luluqt")] private static extern void painterRestore(nint p);
    [DllImport("luluqt")] private static extern void painterTranslate(nint p, float x, float y);
    [DllImport("luluqt")] private static extern void painterScale(nint p, float x, float y);
    [DllImport("luluqt")] private static extern void painterRotate(nint p, float angle);
    [DllImport("luluqt")] private static extern void painterClipRect(nint p, float x, float y, float w, float h);
    [DllImport("luluqt")] private static extern void painterClipPath(nint p, nint path);
    [DllImport("luluqt")] private static extern void painterImage(nint p, nint image, float x, float y, float w, float h);
    [DllImport("luluqt")] private static extern void painterPath(nint p, nint path, int color, float width);
    [DllImport("luluqt")] private static extern void painterRect(nint p, int color, float x, float y, float w, float h);
    [DllImport("luluqt")] private static extern void painterLine(nint p, int color, float width, float x, float y, float u, float v);
    [DllImport("luluqt")] private static extern void painterEllipse(nint p, int color, float width, float x, float y, float w, float h);
    [DllImport("luluqt")] private static extern void painterArc(nint p, int color, float width, float x, float y, float w, float h, float start, float sweep);
    [DllImport("luluqt")] private static extern void painterPoly(nint p, int color, float width, PointF* xy, int count);
    [DllImport("luluqt")] private static extern float painterMeasure(nint p, char* text, int len, float size, int bold);
    [DllImport("luluqt")] private static extern void painterLabel(nint p, char* text, int len, float size, int bold, int color, float x, float y, float w, float h, int center);
}
