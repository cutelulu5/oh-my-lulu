using System;
using System.IO;
using System.Text;

namespace Lulu;

// XDG Autostart is opt-in. Only touch a file created by this application.
internal static class Login
{
    private const string Marker = "X-OhMyLulu-Managed=true";
    public static string ConfigHome
    {
        get
        {
            string value = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            return Path.IsPathFullyQualified(value ?? "") ? value :
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        }
    }
    private static string Entry => Path.Combine(ConfigHome, "autostart", "oh-my-lulu.desktop");
    private static string Command
    {
        get
        {
            string exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe) || exe.IndexOfAny(['\n','\r']) >= 0)
                throw new IOException("请将程序放在普通路径后再试。");
            // Desktop Entry string escaping is applied after Exec quoting.
            var escaped = exe.Replace("\\","\\\\").Replace("\"","\\\"").Replace("$","\\$").Replace("`","\\`");
            return "Exec=\"" + escaped.Replace("\\","\\\\").Replace("%","%%") + "\"";
        }
    }
    public static bool Enabled()
    {
        try
        {
            if (!File.Exists(Entry)) return false;
            string[] lines = File.ReadAllLines(Entry);
            return Array.IndexOf(lines,Marker)>=0 && Array.IndexOf(lines,Command)>=0 &&
                Array.IndexOf(lines,"Hidden=true")<0;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    public static void Set(bool enable)
    {
        string file = Entry;
        if (File.Exists(file) && Array.IndexOf(File.ReadAllLines(file),Marker)<0)
            throw new IOException("已有同名的自定义启动项，已保留原文件。");
        if (!enable) { if (Enabled()) File.Delete(file); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(tmp, "[Desktop Entry]\nType=Application\nName=Oh My Lulu 噜噜桌宠\n" +
                Marker + "\nTerminal=false\n" + Command + "\n", new UTF8Encoding(false));
            File.Move(tmp,file,true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}
