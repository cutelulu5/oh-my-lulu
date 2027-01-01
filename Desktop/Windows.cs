using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Lulu
{
    internal static class Win
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct LastInput {public uint Size,Time;}
        [StructLayout(LayoutKind.Sequential)]
        internal struct BitmapInfo
        {
            public uint Size;
            public int Width,Height;
            public ushort Planes,BitCount;
            public uint Compression,ImageSize;
            public int XPels,YPels;
            public uint Used,Important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        internal struct Blend { public byte Op,Flags,Opacity,Alpha; }
        [DllImport("user32.dll")] internal static extern bool GetLastInputInfo(ref LastInput info);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Point p,uint flags);
        [DllImport("shcore.dll")] internal static extern int GetDpiForMonitor(IntPtr screen,int type,out uint x,out uint y);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr wnd,IntPtr insert,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr wnd,int cmd);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetCapture();
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        internal static bool RightButtonHeld()
        {
            return GetAsyncKeyState(SystemInformation.MouseButtonsSwapped?1:2)<0;
        }
        [DllImport("user32.dll")] internal static extern IntPtr SetCapture(IntPtr wnd);
        [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
        [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr wnd,int index);
        [DllImport("user32.dll")] internal static extern int SetWindowLong(IntPtr wnd,int index,int value);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(
            IntPtr handle,IntPtr screen,ref Point location,ref Size size,IntPtr dc,
            ref Point source,uint key,ref Blend blend,uint mode);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr wnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();

        // Temporary mouse-only subscription for a visible flyout. Windows that
        // use MA_NOACTIVATE can be clicked without deactivating the panel.
        [StructLayout(LayoutKind.Sequential)]
        private struct InputDevice
        {
            public ushort UsagePage,Usage;
            public uint Flags;
            public IntPtr Target;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public uint Type,Size;
            public IntPtr Device,WParam;
            public uint Flags;
            public ushort Buttons,ButtonData;
            public uint RawButtons;
            public int X,Y;
            public uint Extra;
        }
        [DllImport("user32.dll")] private static extern bool RegisterRawInputDevices(
            ref InputDevice device,uint count,uint size);
        [DllImport("user32.dll")] private static extern uint GetRawInputData(
            IntPtr data,uint command,out MouseInput mouse,ref uint size,uint headerSize);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
        internal static bool PanelMouseInput(IntPtr target)
        {
            var device=new InputDevice{UsagePage=1,Usage=2,Target=target,
                Flags=target==IntPtr.Zero?1u:0x100u}; // REMOVE or INPUTSINK. Leave regular mouse messages intact.
            return RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(InputDevice)));
        }
        private static readonly uint MouseSize=(uint)Marshal.SizeOf(typeof(MouseInput));
        internal static ushort PressedButtons(IntPtr data)
        {
            MouseInput mouse;
            uint size=MouseSize;
            uint read=GetRawInputData(data,0x10000003,out mouse,ref size,(uint)(8+2*IntPtr.Size));
            return read==MouseSize&&mouse.Type==0?(ushort)(mouse.Buttons&0x155):(ushort)0;
        }

        public static int DoubleClickTime {get{return SystemInformation.DoubleClickTime;}}
        public static Point CursorPoint()
        {
            Point p; GetCursorPos(out p);return p;
        }
        public static float Density(Point p)
        {
            try
            {
                uint x,y;
                if(GetDpiForMonitor(MonitorFromPoint(p,2),0,out x,out y)==0)
                    return Math.Min(4,Math.Max(1,x/96f));
            }
            catch(DllNotFoundException) {}
            catch(EntryPointNotFoundException) {}
            using(Graphics g=Graphics.FromHwnd(IntPtr.Zero))return g.DpiX/96;
        }
        public static double IdleSeconds()
        {
            LastInput info=new LastInput {Size=8};
            if(!GetLastInputInfo(ref info)) return 0;
            return unchecked((uint)Environment.TickCount-info.Time)/1000.0;
        }
    }

    // One passive layer for particles and bubbles, one for the model itself.
    // Fully transparent pixels of a layered HWND are excluded by Windows hit testing.
    internal sealed class Layer : NativeWindow, IDisposable
    {
        private IntPtr dc,buffer,old;
        public Bitmap Canvas { get; private set; }
        public byte Opacity {get;private set;}
        public Action<int> Input;
        public Action LayoutChanged,Quit;
        private const int Transparent=0x20;
        public Layer(string name,IntPtr owner,bool passive)
        {
            CreateHandle(new CreateParams {
                Caption=name,Style=unchecked((int)0x80000000),Parent=owner,
                ExStyle=0x80000|0x80|0x08000000|(passive?Transparent:0),
                Width=1,Height=1
            });
        }
        public void Resize(int w,int h)
        {
            DropBuffer();
            dc=Win.CreateCompatibleDC(IntPtr.Zero);
            Win.BitmapInfo info=new Win.BitmapInfo {Size=40,Width=w,Height=-h,Planes=1,BitCount=32};
            IntPtr bits;
            buffer=Win.CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);
            if(buffer==IntPtr.Zero) throw new InvalidOperationException("无法创建桌宠画布。");
            old=Win.SelectObject(dc,buffer);
            Canvas=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,bits);
        }
        private void DropBuffer()
        {
            if(Canvas!=null){Canvas.Dispose();Canvas=null;}
            if(old!=IntPtr.Zero){Win.SelectObject(dc,old);old=IntPtr.Zero;}
            if(buffer!=IntPtr.Zero){Win.DeleteObject(buffer);buffer=IntPtr.Zero;}
            if(dc!=IntPtr.Zero){Win.DeleteDC(dc);dc=IntPtr.Zero;}
        }
        public void BeginDrag(){Win.SetCapture(Handle);}
        public void EndDrag(){if(Win.GetCapture()==Handle)Win.ReleaseCapture();}
        public void Move(int x,int y){Win.SetWindowPos(Handle,IntPtr.Zero,x,y,0,0,0x15);}
        public void PassThrough(bool value)
        {
            int style=Win.GetWindowLong(Handle,-20);
            Win.SetWindowLong(Handle,-20,value?style|Transparent:style&~Transparent);
        }
        public void Top(bool value)
        {
            Win.SetWindowPos(Handle,new IntPtr(value?-1:-2),0,0,0,0,0x0013);
        }
        public void Visible(bool value) { Win.ShowWindow(Handle,value?4:0); }
        public void Present(int x,int y,byte opacity=255)
        {
            Point pos=new Point(x,y),source=new Point();
            Size size=Canvas.Size;
            Win.Blend blend=new Win.Blend{Opacity=opacity,Alpha=1};
            if(Win.UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref source,0,ref blend,2))
                Opacity=opacity;
        }
        protected override void WndProc(ref Message m)
        {
            switch(m.Msg)
            {
                case 0x0021: m.Result=new IntPtr(3);return; // MA_NOACTIVATE
                case 0x0020:
                    if(Input!=null) { Cursor.Current=Cursors.Hand; m.Result=new IntPtr(1);return; }
                    break;
                case 0x0200: case 0x0201: case 0x0202: case 0x0204: case 0x0205: case 0x0215:
                    if(Input!=null) {Input(m.Msg);return;}
                    break;
                case 0x007e: case 0x001a: case 0x02e0:
                    if(LayoutChanged!=null) LayoutChanged();
                    break;
                case 0x0010:
                    if(Quit!=null) { Quit();return; }
                    break;
            }
            base.WndProc(ref m);
        }
        public void Dispose()
        {
            Quit=null;Input=null;LayoutChanged=null;
            DestroyHandle();DropBuffer();
        }
    }
}
