using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Lulu
{
    // The release installer is never executed by this test. The test variant
    // has private paths, a unique HKCU key, and a harmless first-run probe.
    internal static class InstallerTests
    {
        private delegate bool EnumProc(IntPtr window,IntPtr data);
        [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr root,EnumProc cb,IntPtr data);
        [DllImport("user32.dll")] private static extern IntPtr GetDlgItem(IntPtr parent,int id);
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="SendMessageW")]
        private static extern IntPtr ReadText(IntPtr h,int msg,int wp,StringBuilder text);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h,out Rect rect);
        private struct Rect {public int Left,Top,Right,Bottom;}

        private static readonly string id=Guid.NewGuid().ToString("N");
        private static readonly string root=Path.GetFullPath(@"build\安装 测试 "+id);
        private static readonly string setup=Path.Combine(root,"LuluTest-Setup.exe");
        private static readonly string home=Path.Combine(root,@"Programs\Oh My Lulu");
        private static readonly string pet=Path.Combine(home,"Lulu.exe");
        private static readonly string marker=Path.Combine(home,"launched.txt");
        private static readonly string uninstall=Path.Combine(home,"Uninstall.exe");
        private static readonly string key=@"Software\OhMyLulu-Test-"+id;
        private static readonly string run=key+@"\Run";
        private static readonly string entry=key+@"\Uninstall";
        private const string value="LuluDeskPet";
        private static int checks;
        private static string Quote(string s){return "\""+s+"\"";}
        private static string Get(string path,string name)
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\"+path,name,null) as string;
        }
        private static void Check(bool ok,string detail)
        {
            if(!ok)throw new Exception("FAILED: "+detail);
            checks++;
        }
        private static void Wait(Func<bool> ready,string detail)
        {
            var clock=Stopwatch.StartNew();
            while(!ready())
            {
                if(clock.ElapsedMilliseconds>25000)throw new TimeoutException(detail);
                Thread.Sleep(40);
            }
        }
        private static int Run(string file,string args)
        {
            using(Process p=Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false}))
            {
                Wait(()=>p.HasExited,"exit "+file);
                return p.ExitCode;
            }
        }
        private static string Text(IntPtr h)
        {
            var text=new StringBuilder(256);
            ReadText(h,13,text.Capacity,text);
            return text.ToString();
        }
        private static IntPtr Find(IntPtr h,string label)
        {
            IntPtr result=IntPtr.Zero;
            EnumChildWindows(h,delegate(IntPtr child,IntPtr unused)
            {
                if(Text(child).Contains(label))result=child;
                return result==IntPtr.Zero;
            },IntPtr.Zero);
            return result;
        }
        private static bool Checked(IntPtr box)
        {
            return SendMessage(box,0xf0,IntPtr.Zero,IntPtr.Zero).ToInt32()==1;
        }
        private static void Toggle(IntPtr box,bool on)
        {
            if(Checked(box)!=on)SendMessage(box,0xf5,IntPtr.Zero,IntPtr.Zero);
            Check(Checked(box)==on,"toggle "+Text(box));
        }
        private static void Capture(IntPtr window)
        {
            Rect r;
            Check(GetWindowRect(window,out r),"installer size");
            using(var bmp=new Bitmap(r.Right-r.Left,r.Bottom-r.Top,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(bmp))
            {
                IntPtr dc=g.GetHdc();
                try {Check(PrintWindow(window,dc,2),"render installer window");}
                finally {g.ReleaseHdc(dc);}
                bmp.Save(@"build\test-setup.png",ImageFormat.Png);
            }
        }
        private static void Install(bool previousDesktop,bool previousStartup,bool desktop,bool startup,bool first)
        {
            Console.WriteLine("Checking setup: desktop={0}, login={1}",desktop,startup);
            var start=new ProcessStartInfo(setup){UseShellExecute=false};
            start.EnvironmentVariables["LULU_INSTALL_TEST"]=id;
            using(Process p=Process.Start(start))
            {
                try
                {
                    IntPtr window=IntPtr.Zero,desk=IntPtr.Zero,login=IntPtr.Zero;
                    Wait(delegate
                    {
                        if(p.HasExited)throw new Exception("Setup exited early, code "+p.ExitCode);
                        p.Refresh();
                        window=p.MainWindowHandle;
                        if(window==IntPtr.Zero)return false;
                        desk=Find(window,"桌面快捷方式");
                        login=Find(window,"开机自启");
                        return desk!=IntPtr.Zero&&login!=IntPtr.Zero;
                    },"Chinese setup page");
                    IntPtr install=GetDlgItem(window,1);
                    p.WaitForInputIdle(3000);
                    Thread.Sleep(230);
                    if(first)Capture(window);
                    Check(Text(install)=="安装并启动","button "+Text(install));
                    Check(Checked(desk)==previousDesktop&&Checked(login)==previousStartup,"preserved checkbox states");
                    Toggle(desk,desktop);
                    Toggle(login,startup);
                    Check(PostMessage(install,0xf5,IntPtr.Zero,IntPtr.Zero),"click install");
                    Wait(()=>p.HasExited,"installer close (desktop="+desktop+", login="+startup+")");
                    Check(p.ExitCode==0,"installer exit");
                }
                finally { if(!p.HasExited)p.CloseMainWindow(); }
            }
            Wait(()=>File.Exists(marker),"automatic startup of installed copy");
            Check(File.ReadAllText(marker)==pet+"|"+startup,"panel recognizes and toggles installer startup");
            File.Delete(marker);
            Check(File.ReadAllBytes(pet).SequenceEqual(File.ReadAllBytes(Path.Combine(root,"Probe.exe"))),"payload");
            Check(File.Exists(uninstall)&&File.Exists(Path.Combine(home,"LICENSE.txt")),"license and uninstaller");
            Check(Get(entry,"InstallLocation")==home&&Get(entry,"UninstallString")==Quote(uninstall),"registration");
            Check(Get(run,value)==(startup?Quote(pet):null),"startup command and quoting");
            foreach(string folder in new[]{"Menu","Desktop"})
            {
                string[] shortcuts=Directory.GetFiles(Path.Combine(root,folder),"*.lnk");
                Check(shortcuts.Length==(desktop||folder=="Menu"?1:0),"shortcut count "+folder);
                if(shortcuts.Length==0)continue;
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                string target=shell.CreateShortcut(shortcuts[0]).TargetPath;
                Check(target==pet,"shortcut target "+folder);
            }
        }

        private static void Remove()
        {
            Check(Run(uninstall,"/S")==0,"uninstaller exit");
            Wait(()=>!File.Exists(uninstall)&&Get(entry,"InstallLocation")==null,"uninstall completed");
            Check(!File.Exists(pet)&&!File.Exists(Path.Combine(home,"LICENSE.txt")),"owned files removed");
            foreach(string folder in new[]{"Menu","Desktop"})
                Check(Directory.GetFiles(Path.Combine(root,folder),"*.lnk").Length==0,"remove shortcut "+folder);
        }
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                string version=FileVersionInfo.GetVersionInfo(@"build\Lulu.exe").FileVersion;
                string shortVersion=new Version(version).ToString(3);
                Directory.CreateDirectory(Path.Combine(root,"Desktop"));
                Directory.CreateDirectory(Path.Combine(root,"Menu"));
                File.Copy(@"build\SetupProbe.exe",Path.Combine(root,"Probe.exe"));
                int exit=Run(args[0],"/V2 /WX /INPUTCHARSET UTF8 /DAPP_VERSION="+shortVersion+
                    " /DAPP_FILE_VERSION="+version+" /DTEST_ID="+id+" "+Quote("/DTEST_ROOT="+root)+
                    @" Installer\OhMyLulu.nsi");
                Check(exit==0&&File.Exists(setup),"isolated NSIS build, exit "+exit);
                using(var running=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\OhMyLulu-Test-"+id))
                {
                    Check(Run(setup,"/S")!=0&&!File.Exists(pet),"block installation while running");
                    Check(!running.WaitOne(0),"running pet left undisturbed");
                }
                Install(true,false,true,false,true);
                Check(Get(entry,"DisplayVersion")==shortVersion,"version from app");
                Install(true,false,false,true,false);
                Install(false,true,false,true,false);
                Install(false,true,true,false,false);
                Install(true,false,true,true,false);
                using(var running=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\OhMyLulu-Test-"+id))
                {
                    // _?= skips the temporary uninstaller process, so the
                    // actual return code and the running lock can be checked.
                    Check(Run(uninstall,"/S _?="+home)!=0&&File.Exists(pet),"block removal while running");
                    Check(!running.WaitOne(0),"uninstall leaves the running pet alone");
                }
                string keep=Path.Combine(home,"reminders.xml");
                File.WriteAllText(keep,"preserve");
                Remove();
                Check(Get(run,value)==null,"remove own startup");
                Check(File.ReadAllText(keep)=="preserve","leave unrelated data intact");
                File.Delete(keep);
                Install(true,false,true,true,false);
                using(RegistryKey k=Registry.CurrentUser.CreateSubKey(run))k.SetValue(value,"another copy");
                Remove();
                Check(Get(run,value)=="another copy","preserve a different startup command");
                File.Delete(setup);
                File.Delete(Path.Combine(root,"Probe.exe"));
                foreach(string name in new[]{"Menu","Desktop","Programs"})Directory.Delete(Path.Combine(root,name));
                Directory.Delete(root);
                Console.WriteLine("PASS: "+checks+" installer checks");
                return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
            finally
            {
                Registry.CurrentUser.DeleteSubKey(run,false);
                Registry.CurrentUser.DeleteSubKey(entry,false);
                Registry.CurrentUser.DeleteSubKey(key,false);
            }
        }
    }
}
