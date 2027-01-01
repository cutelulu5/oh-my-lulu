using System;
using System.Drawing;

namespace Lulu;

// Placement, hit targets and every page of the illustrated flyout are shared
// with Windows. Here a Qt tool window translates physical input to those targets.
internal sealed partial class PetPanel : IDisposable
{
    private readonly Options prefs;
    private readonly Portraits faces;
    private readonly Action<Choice> choose;
    private readonly bool hidden;
    private readonly Layer view;
    private Rectangle bounds;
    private float dpi;
    private Choice page = Choice.Companion, hover, down, editing;
    private Point? grab;
    private bool login;
    public bool IsDisposed { get; private set; }
    public bool Visible => !IsDisposed;
    public PetPanel(Point origin, Options options, Portraits portraits, bool isHidden,
                    Action<Choice> callback, Rectangle pet, IntPtr petHandle)
    {
        prefs = options;
        wardrobe.Preferences = prefs;
        faces = portraits;
        hidden = isHidden;
        choose = callback;
        login = Login.Enabled();
        view = new Layer("噜噜桌宠 · 面板", 0, false, true);
        view.PanelInput = OnInput;
        view.Quit = Close;
        view.LayoutChanged = Close;
        Place(origin, null, pet);
    }
    private void Place(Point origin, PointF? offset, Rectangle pet)
    {
        var screen = Screen.FromPoint(origin);
        dpi = FitScale(screen.WorkingArea, screen.Density, pet);
        bounds = Placement(origin, screen.WorkingArea, dpi, offset, pet);
        view.Resize(bounds.Width, bounds.Height);
        Draw();
    }
    public void Open()
    {
        view.Visible(true);
        view.Activate();
    }
    public void BringToFront() { if (!IsDisposed) view.Activate(); }
    public void Avoid(Rectangle pet)
    {
        if (bounds.IntersectsWith(pet) && !grab.HasValue && !wardrobe.Pressed && !PanelArt.IsSlider(down))
            Place(new Point(pet.Left+pet.Width/2, pet.Top+pet.Height/2), null, pet);
    }
    private void Draw()
    {
        if (IsDisposed) return;
        using (var g = Graphics.FromImage(view.Canvas))
        {
            g.Clear(Color.Transparent);
            g.ScaleTransform(dpi,dpi);
            PanelArt.Draw(g,prefs,faces,login,hidden,hover,page,wardrobe.Offset);
        }
        view.Present(bounds.Left,bounds.Top);
    }
    private bool Blocked(Choice c) => prefs.Pass && (c == Choice.Feed || c == Choice.HighFive)
        || PanelArt.IsSlider(c) && !PanelArt.SliderEnabled(c, prefs);
    private void Select(Choice c)
    {
        if (Blocked(c) || c == Choice.None || PanelArt.IsSlider(c)) return;
        RevealLook(c);
        if (c >= Choice.Companion && c <= Choice.Settings)
        {
            page = hover = c;
            Draw();
            return;
        }
        bool keepRole = page == Choice.Skins && !hidden && (c == Choice.Girl || c == Choice.Boy);
        if (!keepRole && !WardrobeList.IsCard(c) && (c <= Choice.Spin || c >= Choice.TryPerch)) Close();
        if (c != Choice.Close) choose(c);
        if (keepRole) wardrobe.Clamp(prefs.Girl);
        if (!IsDisposed) { login = Login.Enabled(); Draw(); }
    }
    private bool Key(int key, bool shift)
    {
        // Qt::Key constants. QLineEdit handles its own keypad and IME events.
        const int Escape=0x01000000, Tab=0x01000001, BackTab=0x01000002,
                  Return=0x01000004, Enter=0x01000005, Home=0x01000010, End=0x01000011,
                  Left=0x01000012, Up=0x01000013, Right=0x01000014, Down=0x01000015;
        if (key == Escape) Close();
        else if (key is Return or Enter or 32) Select(hover);
        else if (page == Choice.Skins && key is Up or Down or Home or End)
        {
            int step = key switch {
                Home => -wardrobe.Count(prefs.Girl), End => wardrobe.Count(prefs.Girl),
                Up => -WardrobeList.Columns, _ => WardrobeList.Columns
            };
            hover = wardrobe.Navigate(prefs.Girl,hover,prefs.SelectedLook(prefs.Girl),step);
            Draw();
        }
        else if (PanelArt.IsSlider(hover) && key is Left or Right or Up or Down or Home or End)
            SetSlider(hover, key switch {
                Home => PanelArt.Minimum(hover),
                End => PanelArt.Maximum(hover),
                Left or Down => Value(hover)-1, _ => Value(hover)+1
            }, true);
        else if (key is Tab or BackTab or Left or Right or Up or Down)
        {
            int step = shift || key is BackTab or Left or Up ? -1 : 1;
            int count = (int)Choice.Exit + wardrobe.Count(prefs.Girl) - Options.SkinCount(prefs.Girl);
            do { hover = (Choice)(((int)hover-1+step+count)%count+1); }
            while (!PanelArt.OnPage(hover,page,prefs.Girl,wardrobe.Count(prefs.Girl)) || Blocked(hover));
            if (WardrobeList.IsCard(hover)) RevealLook(hover);
            Draw();
        }
        else return false;
        return true;
    }
    private bool OnInput(QtEvent type, int x, int y)
    {
        Choice hit = PanelArt.Pick(x/dpi,y/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
        switch (type)
        {
            case QtEvent.PanelBlur:
                if (!grab.HasValue && down == Choice.None) Close();
                break;
            case QtEvent.PanelLeave:
                if (down == Choice.None) { hover = Choice.None; Draw(); }
                break;
            case QtEvent.PanelKey: return Key(x,y != 0);
            case QtEvent.PanelEdit:
                SetSlider(editing, x, true);
                editing = Choice.None;
                break;
            case QtEvent.PanelWheel:
                if (page == Choice.Skins && down == Choice.None && !grab.HasValue)
                {
                    wardrobe.Wheel(prefs.Girl,x);
                    Point pointer = X11.CursorPoint();
                    hover = PanelArt.Pick((pointer.X-bounds.X)/dpi,(pointer.Y-bounds.Y)/dpi,page,prefs.Girl,wardrobe.Offset,wardrobe.Count(prefs.Girl));
                    Draw();
                }
                else if (x != 0) SetSlider(hover,Value(hover)+Math.Sign(x)*Math.Max(1,Math.Abs(x)/120),true);
                break;
            case QtEvent.MouseMove:
                if (wardrobe.Pressed)
                {
                    wardrobe.Move(prefs.Girl,y/dpi);
                    if (wardrobe.Dragging) { hover = Choice.None; view.Cursor(5); Draw(); }
                }
                else if (grab is Point start)
                {
                    bounds.Location = X11.CursorPoint()-new Size(start);
                    view.Move(bounds.Left,bounds.Top);
                }
                else if (PanelArt.IsSlider(down)) SetSlider(down,PanelArt.SliderValue(down,x/dpi),false);
                else
                {
                    // Arrow, size-all, text, horizontal resize, pointing hand.
                    int cursor = Blocked(hit) ? 0 : hit == Choice.None ? (InWardrobe(x,y) ? 5 : 9) :
                        PanelArt.IsSlider(hit) ? (x/dpi >= PanelArt.ValueBox(hit).Left ? 4 : 6) : 13;
                    view.Cursor(cursor);
                    if (hit != hover) { hover = hit; Draw(); }
                }
                break;
            case QtEvent.LeftDown:
                if (Blocked(hit)) break;
                down = hit;
                if (InWardrobe(x,y))
                {
                    wardrobe.Begin(prefs.Girl,x/dpi,y/dpi);
                    if (wardrobe.Dragging) { hover = Choice.None; Draw(); }
                }
                else if (hit == Choice.None) grab = new Point(x,y);
                else if (PanelArt.IsSlider(hit))
                {
                    Rectangle box = PanelArt.ValueBox(hit);
                    if (x/dpi >= box.Left)
                    {
                        down = Choice.None;
                        editing = hit;
                        view.Edit(Rectangle.Round(new RectangleF(box.X*dpi,box.Y*dpi,box.Width*dpi,box.Height*dpi)),Value(hit));
                    }
                    else SetSlider(hit,PanelArt.SliderValue(hit,x/dpi),false);
                }
                break;
            case QtEvent.LeftUp:
            case QtEvent.Ungrab:
                var pressed = down;
                down = Choice.None;
                if (wardrobe.Pressed)
                {
                    if (type == QtEvent.LeftUp) wardrobe.Move(prefs.Girl,y/dpi);
                    if (wardrobe.Release()) { hover = Choice.None; Draw(); break; }
                }
                if (grab is Point offset)
                {
                    grab = null;
                    Place(X11.CursorPoint(),new PointF(offset.X/dpi,offset.Y/dpi),Rectangle.Empty);
                }
                else if (PanelArt.IsSlider(pressed))
                    SetSlider(pressed,type == QtEvent.LeftUp ? PanelArt.SliderValue(pressed,x/dpi) : Value(pressed),true);
                else if (type == QtEvent.LeftUp && pressed == hit) Select(hit);
                break;
        }
        return true;
    }
    public void Close() => Dispose();
    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        view.Dispose();
    }
}
