using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    // One temporary Shell icon. Never request a display name, file path,
    // file contents, thumbnail, or any pixels from the screen.
    internal sealed class IconSpot : IDisposable
    {
        public readonly Point Center;
        public readonly int Size;
        public readonly IntPtr Desktop;
        public readonly Bitmap Image;
        public readonly Rectangle Area;
        public readonly float Dpi;
        public bool Sample { get { return Desktop==IntPtr.Zero; } }

        public IconSpot(Point center,int size,IntPtr desktop,Bitmap image,Rectangle area,float dpi)
        {
            Center=center;Size=size;Desktop=desktop;Image=image;Area=area;Dpi=dpi;
        }
        public void Dispose(){if(Image!=null)Image.Dispose();}
    }

#if !LULU_LINUX
    // IFolderView2 is the Shell's own desktop view. Unused vtable slots
    // are intentionally left as gaps. There is no operation here for
    // selecting, moving, hiding, renaming or deleting an item.
    internal static class ShellIcons
    {
        [ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface IShellWindows
        {
            void _VtblGap1_8();
            [PreserveSig] int FindWindowSW([In]ref object location,[In]ref object root,int kind,
                out int window,int flags,[MarshalAs(UnmanagedType.IDispatch)]out object dispatch);
        }
        [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IServices
        {
            [PreserveSig] int QueryService(ref Guid service,ref Guid iid,out IBrowser browser);
        }
        [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IBrowser
        {
            void _VtblGap1_12();
            [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)]out object shellView);
        }
        [ComImport,Guid("000214E3-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellView
        {
            [PreserveSig] int GetWindow(out IntPtr hwnd);
        }
        [ComImport,Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IView
        {
            void _VtblGap1_3();
            [PreserveSig] int Item(int index,out IntPtr pidl);
            [PreserveSig] int ItemCount(uint flags,out int count);
            void _VtblGap2_3();
            [PreserveSig] int GetItemPosition(IntPtr pidl,out Point point);
            [PreserveSig] int GetSpacing(out Point point);
            void _VtblGap3_23();
            [PreserveSig] int GetViewModeAndIconSize(out uint mode,out int size);
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        private struct FileInfo
        {
            public IntPtr Icon;
            public int Index;
            public uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)] public string UnusedName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=80)] public string UnusedType;
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(IntPtr item,uint attributes,out FileInfo info,uint size,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent,IntPtr previous,string type,string title);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd,ref Point point);
        [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent,IntPtr window);

        private static bool DesktopAt(IntPtr list,Point point)
        {
            IntPtr window=Win.WindowFromPoint(point);
            return window==list||IsChild(list,window);
        }
        internal static bool Exposed(IntPtr list,Point center,int size)
        {
            if(!Win.IsWindowVisible(list)||!DesktopAt(list,center))return false;
            int radius=size/2;
            return DesktopAt(list,new Point(center.X-radius,center.Y-radius))
                && DesktopAt(list,new Point(center.X+radius,center.Y-radius))
                && DesktopAt(list,new Point(center.X-radius,center.Y+radius))
                && DesktopAt(list,new Point(center.X+radius,center.Y+radius));
        }
        private static Bitmap ReadIcon(IntPtr pidl)
        {
            FileInfo info;
            // The desktop is the shell namespace root, so this child PIDL is absolute.
            const uint icon=0x100,pidlFlag=0x8,overlays=0x20;
            if(SHGetFileInfo(pidl,0,out info,(uint)Marshal.SizeOf(typeof(FileInfo)),icon|pidlFlag|overlays)==IntPtr.Zero
               ||info.Icon==IntPtr.Zero)return null;
            try {using(Icon i=Icon.FromHandle(info.Icon))return i.ToBitmap();}
            finally {Win.DestroyIcon(info.Icon);}
        }
        // Run off the animation thread. Release every item immediately after
        // reading its position, and acquire an icon only for the chosen spot.
        internal static IconSpot Pick(Rectangle area,float dpi,int seed)
        {
            IShellWindows windows=null;
            object desktop=null,view=null;
            IBrowser browser=null;
            try
            {
                var type=Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"));
                windows=(IShellWindows)Activator.CreateInstance(type);
                object location=0,root=null;
                int ignored;
                if(windows.FindWindowSW(ref location,ref root,8,out ignored,1,out desktop)!=0||desktop==null)return null;
                Guid service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),iid=typeof(IBrowser).GUID;
                if(((IServices)desktop).QueryService(ref service,ref iid,out browser)!=0||browser==null)return null;
                if(browser.QueryActiveShellView(out view)!=0||view==null)return null;
                IntPtr host;
                if(((IShellView)view).GetWindow(out host)!=0)return null;
                IntPtr list=FindWindowEx(host,IntPtr.Zero,"SysListView32",null);
                if(list==IntPtr.Zero||!Win.IsWindowVisible(list))return null;
                var folder=(IView)view;
                int count,logical;
                uint mode;
                Point cell;
                if(folder.ItemCount(2,out count)!=0||count<=0||folder.GetSpacing(out cell)!=0)return null;
                if(folder.GetViewModeAndIconSize(out mode,out logical)!=0||logical<=0)return null;
                int size=(int)Math.Round(logical*dpi);
                if(cell.X<16||cell.Y<16||size<12||size>104*dpi)return null;
                int first=new Random(seed).Next(count),limit=Math.Min(64,count),fallback=-1;
                for(int n=0;n<limit||(n==limit&&fallback>=0);n++)
                {
                    int index=n==limit?fallback:(first+n)%count;
                    IntPtr item;
                    if(folder.Item(index,out item)!=0||item==IntPtr.Zero)continue;
                    try
                    {
                        Point itemOrigin;
                        if(folder.GetItemPosition(item,out itemOrigin)!=0||!ClientToScreen(list,ref itemOrigin))continue;
                        // In icon mode GetItemPosition returns the image origin,
                        // not the left edge of its wider label/spacing cell.
                        var center=new Point(itemOrigin.X+size/2,itemOrigin.Y+size/2);
                        if(!area.Contains(center)||!Exposed(list,center,size))continue;
                        // Prefer room to sit over the icon. Keep corner icons
                        // as a fallback on sparse desktops.
                        if(n<limit&&(center.Y<area.Top+161*dpi||center.Y>area.Bottom-115*dpi))
                        {
                            if(fallback<0)fallback=index;
                            continue;
                        }
                        var image=ReadIcon(item);
                        if(image!=null)return new IconSpot(center,size,list,image,area,dpi);
                    }
                    finally {Marshal.FreeCoTaskMem(item);}
                }
                return null;
            }
            finally
            {
                if(view!=null)Marshal.ReleaseComObject(view);
                if(browser!=null)Marshal.ReleaseComObject(browser);
                if(desktop!=null)Marshal.ReleaseComObject(desktop);
                if(windows!=null)Marshal.ReleaseComObject(windows);
            }
        }
    }

    // At most one STA request, including when Explorer is slow or restarting.
    internal sealed class IconRequest : IDisposable
    {
        private readonly object sync=new object();
        private bool busy,discard;
        private IconSpot ready;
        public bool Start(Rectangle area,float dpi,int seed)
        {
            lock(sync)
            {
                if(busy||ready!=null)return false;
                busy=true;discard=false;
            }
            var worker=new Thread(delegate()
            {
                IconSpot result=null;
                try {result=ShellIcons.Pick(area,dpi,seed);}
                // This optional Shell service can disappear during Explorer restarts,
                // and third-party icon handlers can fail independently of the pet.
                catch(Exception) { result=null; }
                finally
                {
                    lock(sync)
                    {
                        if(discard){if(result!=null)result.Dispose();}
                        else ready=result;
                        busy=false;
                    }
                }
            });
            worker.IsBackground=true;
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            return true;
        }
        public bool Take(out IconSpot spot)
        {
            lock(sync){spot=ready;ready=null;return !busy;}
        }
        public void Cancel()
        {
            lock(sync){discard=true;if(ready!=null)ready.Dispose();ready=null;}
        }
        public void Dispose(){Cancel();}
    }
#endif
}
