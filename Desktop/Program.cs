using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("噜噜桌宠")]
[assembly: AssemblyDescription("水豚噜噜和噜妹 · 3D 桌面伙伴")]
[assembly: AssemblyProduct("Lulu Desk")]
[assembly: AssemblyVersion("1.16.0.0")]
[assembly: AssemblyFileVersion("1.16.0.0")]

namespace Lulu
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                bool first;
                using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LuluDesk-29B60660-7090-48C7-B96C-45DAB968560D",out first))
                {
                    if(!first){signal.Set();return;}
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using(var app=new DesktopPet(signal,Options.Read(Options.FilePath),false))
                        Application.Run(app);
                }
            }
            catch(Exception e)
            {
                try
                {
                    Directory.CreateDirectory(Options.DirectoryPath);
                    File.WriteAllText(Path.Combine(Options.DirectoryPath,"error.log"),e.ToString());
                }
                catch { }
                MessageBox.Show("桌宠遇到了问题。"+e.Message,"噜噜桌宠",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }
    }
}
