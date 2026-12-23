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
        // Also render Lumei's wardrobe and the full 4x2 outfits comparison sheet.
        using (var girlPanel=new Bitmap((int)Math.Ceiling(1.75f*PanelArt.W),(int)Math.Ceiling(1.75f*PanelArt.H)))
        using (var g=Graphics.FromImage(girlPanel))
        {
            g.Clear(Color.Transparent);
            g.ScaleTransform(1.75f,1.75f);
            PanelArt.Draw(g,new Options{Girl=true},faces,false,false,Choice.None,Choice.Skins);
            girlPanel.Save(Path.Combine(root,"test-GirlSkins-1.75.png"));
        }
        const int ow=236,oh=726;
        using (var outfits=new Bitmap(ow*Options.SkinCount,oh))
        using (var g=Graphics.FromImage(outfits))
        {
            Paint.Smooth(g);
            for(int style=0;style<Options.SkinCount;style++)
            {
                int x=ow*style+ow/2;
                Outfit boyLook=Outfit.For(false,style),girlLook=Outfit.For(true,style);
                Paint.Fill(g,Paint.C(boyLook.Paper),x-ow/2+5,4,ow-10,oh/2-8,26);
                Paint.Fill(g,Paint.C(girlLook.Paper),x-ow/2+5,oh/2+4,ow-10,oh/2-8,26);
                Paint.Text(g,boyLook.Name,x-ow/2,14,ow,38,20,boyLook.Ink,true,true);
                Paint.Text(g,girlLook.Name,x-ow/2,oh/2+12,ow,38,20,girlLook.Ink,true,true);
                for(int role=0;role<2;role++)
                {
                    Outfit outfit=role==0?boyLook:girlLook;
                    int y=344+role*356;
                    float side=role==0?1:-1;
                    var model=new Model(role==1,style);
                    var pose=new Pose{Yaw=5*side,LookX=.35f*side,Tilt=(style%2==0?-2:3)*side,
                        Smile=style==0?.15f:style%2==1?.65f:.86f};
                    Paint.Oval(g,Paint.C(outfit.Ink,29),x,y,78,10);
                    using var r=new Raster((int)Math.Ceiling(236*1.26f),(int)Math.Ceiling(288*1.26f),1.26f,273*1.26f,2);
                    model.Render(r,pose);
                    g.DrawImageUnscaled(r.Image,(int)Math.Round(x-r.Width*.5f),(int)Math.Round(y-r.Floor));
                }
            }
            outfits.Save(Path.Combine(root,"test-Outfits.png"));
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
