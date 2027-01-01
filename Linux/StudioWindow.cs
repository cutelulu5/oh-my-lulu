using System;
using System.Drawing;

namespace Lulu;

internal sealed class StudioWindow : IDisposable
{
    internal readonly Studio Room;
    private readonly Layer view;
    private Rectangle bounds;
    private float density;
    private Point? grab;
    private Tool editing;
    private bool pressed;
    public bool IsDisposed { get; private set; }
    public event EventHandler Disposed;

    public StudioWindow(Point origin, Options settings, Portraits faces, Func<SkinDesign,bool,bool> save)
    {
        view = new Layer("噜噜桌宠 · 配色试衣间", 0, false, true);
        Place(origin);
        Room = new Studio(settings, faces, save, density);
        view.PanelInput = Handle;
        view.TextInput = text => { Room.Edit(editing,text); Draw(); };
        view.Quit = Close;
        view.LayoutChanged = () => { Place(bounds.Location); Draw(); };
    }
    private void Place(Point point)
    {
        Screen screen = Screen.FromPoint(point);
        density = Studio.Fit(screen.WorkingArea,screen.Density);
        bounds = Studio.BoundsFor(screen.WorkingArea,density);
        view.Resize(bounds.Width,bounds.Height);
    }
    private void Draw()
    {
        if (IsDisposed) return;
        if (Room.Closed) { Dispose(); return; }
        using (var g = Graphics.FromImage(view.Canvas))
        {
            g.ScaleTransform(density,density);
            Room.Draw(g);
        }
        view.Present(bounds.X,bounds.Y);
    }
    public void Open()
    {
        Draw();
        view.Visible(true);
        view.Activate();
    }
    private void Close() { Room.RequestClose(); Draw(); }
    private int Units(int n) => (int)Math.Floor(n/density);
    private bool Handle(QtEvent type, int x, int y)
    {
        int u=Units(x), v=Units(y);
        switch (type)
        {
            case QtEvent.PanelWheel:
                Point pointer=X11.CursorPoint();
                Room.Wheel(Units(pointer.X-bounds.X),Units(pointer.Y-bounds.Y),x);
                break;
            case QtEvent.LeftDown:
                pressed=true;
                if (Room.Down(u,v)==Tool.Move) grab=new Point(x,y);
                break;
            case QtEvent.MouseMove:
                if (grab is Point start)
                {
                    Point pos=X11.CursorPoint();
                    Rectangle work=Screen.FromPoint(pos).WorkingArea;
                    bounds.X=Math.Max(work.Left,Math.Min(work.Right-bounds.Width,pos.X-start.X));
                    bounds.Y=Math.Max(work.Top,Math.Min(work.Bottom-bounds.Height,pos.Y-start.Y));
                    view.Move(bounds.X,bounds.Y);
                    return true;
                }
                Tool hit=Room.At(u,v);
                view.Cursor(hit is Tool.Move or Tool.Turn ? 9 : Studio.IsField(hit) ? 4 :
                    Studio.IsSlide(hit) ? 6 : hit==Tool.None ? 0 : 13);
                if (!Room.Move(u,v)) return true;
                break;
            case QtEvent.LeftUp:
                if (!pressed) return true;
                pressed=false; grab=null;
                editing=Room.Up(u,v);
                if (editing!=Tool.None)
                {
                    Rectangle r=Room.Box(editing);
                    r=Rectangle.Round(new RectangleF(r.X*density,r.Y*density,r.Width*density,r.Height*density));
                    view.EditText(r,Room.FieldText(editing),editing==Tool.Name ? SkinDesign.NameLength : editing==Tool.Hex ? 7 : 3);
                }
                break;
            case QtEvent.PanelLeave:
                if (pressed || !Room.Move(-1,-1)) return true;
                break;
            case QtEvent.PanelBlur:
            case QtEvent.Ungrab:
                if (!pressed) return true;
                pressed=false; grab=null;
                Room.CancelDrag();
                break;
            case QtEvent.PanelKey:
                const int Escape=0x01000000, Left=0x01000012, Up=0x01000013, Right=0x01000014, Down=0x01000015;
                if (x==Escape) { Close(); return true; }
                if (x is Left or Right or Up or Down) Room.KeyPress(x is Left or Up ? -1 : 1,x is Up or Down);
                else return false;
                break;
            default: return false;
        }
        Draw();
        return true;
    }
    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed=true;
        view.Dispose();
        Room.Dispose();
        Disposed?.Invoke(this,EventArgs.Empty);
    }
}
