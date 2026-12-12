using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using Lulu;

// This substitute for the installed executable exercises the panel's actual
// startup code, strictly against the smoke test's own disposable registry key.
internal static class SetupProbe
{
    private static void Main()
    {
        Guid id;
        if(!Guid.TryParseExact(Environment.GetEnvironmentVariable("LULU_INSTALL_TEST"),"N",out id))return;
        string path=Assembly.GetExecutingAssembly().Location;
        string marker=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"launched.txt");
        using(var key=Registry.CurrentUser.CreateSubKey(@"Software\OhMyLulu-Test-"+id.ToString("N")+@"\Run"))
        {
            bool initial=Login.Enabled(key);
            Login.Set(key,!initial);
            if(Login.Enabled(key)==initial)return;
            Login.Set(key,initial);
            if(Login.Enabled(key)!=initial)return;
            File.WriteAllText(marker+".tmp",path+"|"+initial);
        }
        File.Move(marker+".tmp",marker);
    }
}
