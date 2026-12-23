using System;
using System.Drawing;
using System.IO;

namespace Lulu;

internal static partial class Verification
{
    public static int RunLinux()
    {
        CheckSettings();
        CheckVisits();
        CheckCompanions();
        CheckPlay();
        CheckBehavior();
        CheckReminders();
        CheckExpressions();
        foreach (bool female in new[]{ false, true })
        {
            CheckRoundness(female);
            CheckMesh(female);
        }
        CheckLinux();
        Console.WriteLine($"PASS  {count} checks (Qt, offscreen)");
        return 0;
    }

    private static void CheckLinux()
    {
        // Only exercise XDG writes in an isolated test profile.
        string root = Path.GetFullPath("build");
        var temp = Directory.CreateTempSubdirectory("lulu-test-");
        string previous = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME",temp.FullName);
            Check(Options.DirectoryPath==Path.Combine(temp.FullName,"oh-my-lulu"),"XDG preferences");
            Check(!Login.Enabled(),"autostart off by default");
            Login.Set(true);
            Check(Login.Enabled(),"autostart can be enabled");
            Login.Set(false);
            Check(!Login.Enabled(),"autostart removed");
            string custom = Path.Combine(temp.FullName,"autostart","oh-my-lulu.desktop");
            File.WriteAllText(custom,"[Desktop Entry]\nName=Custom\n");
            bool rejected = false;
            try { Login.Set(true); } catch(IOException) { rejected=true; }
            Check(rejected && File.ReadAllText(custom).Contains("Custom"),"preserve third party launcher");
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME",previous);
            temp.Delete(true);
        }
        var prefs=new Options();
        var boy=new Model(false);
        using var faces=new Portraits(boy,new Model(true));
        foreach (float d in new[]{1f,1.75f})
        foreach (Choice page in new[]{Choice.Companion,Choice.Play,Choice.Skins,Choice.Settings})
        {
            using var canvas=new Bitmap((int)Math.Ceiling(d*PanelArt.W),(int)Math.Ceiling(d*PanelArt.H));
            using (var g=Graphics.FromImage(canvas))
            {
                g.Clear(Color.Transparent);
                g.ScaleTransform(d,d);
                PanelArt.Draw(g,prefs,faces,false,false,Choice.None,page);
            }
            Check(canvas.GetPixel(0,0).A==0 && canvas.GetPixel(canvas.Width/2,canvas.Height/2).A==255,
                  $"transparent panel on {page} at {d}");
            canvas.Save(Path.Combine(root,$"test-{page}-{d}.png"));
        }
        var area=new Rectangle(0,0,1440,900);
        using var scene=new SnackScene(boy,SnackScene.Example(area,new Point(1150,830),1),prefs,true);
        using var frame=new Bitmap(scene.Size.Width,scene.Size.Height);
        scene.Draw(frame,1,false);
        Check(scene.Draw(frame,30,false) && scene.Holding,"wait for user without a file manager");
        scene.Draw(frame,31,true);
        Check(scene.Returning && !scene.Draw(frame,38,false),"return synthetic icon on activity");
    }
}
