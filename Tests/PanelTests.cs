using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
#if !LULU_LINUX
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal static partial class Verification
    {
        private static void CheckPanelOptions()
        {
            string path=Path.GetFullPath("build/test-fade.ini");
            var options=new Options{Girl=true,AutoFade=false,Transparency=67,FadeDelay=37,SmileSize=114};
            Check(options.Save(path),"save idle transparency");
            Options restored=Options.Read(path);
            Check(restored.SmileSize==114,"smile size persists across restarts");
            Check(!restored.AutoFade&&restored.Transparency==67&&restored.FadeDelay==37,"idle transparency persistence");
            File.WriteAllText(path,"girl=1\nsize=2\nidle=1\n");
            restored=Options.Read(path);
            Check(restored.SmileSize==100,"legacy smile size defaults to 100%");
            Check(restored.Girl&&restored.Height==230&&restored.Threshold==60&&restored.AutoFade
                &&restored.Transparency==50&&restored.FadeDelay==0,"legacy settings keep original opacity");
            File.WriteAllText(path,"fade=0\ntransparency=100\nfadeDelay=-1\nheight=999\nsmileSize=999\n");
            restored=Options.Read(path);
            Check(!restored.AutoFade&&restored.Transparency==50&&restored.FadeDelay==0&&restored.Height==Options.DefaultHeight,"invalid fade and height values");
            Check(restored.SmileSize==100,"ignore invalid smile size");
            Check(PanelArt.SliderEnabled(Choice.SmileSize,restored)&&PanelArt.SliderValue(Choice.SmileSize,168)==100,
                "centred smile slider works independently of automatic transparency");
            Check(PanelArt.Pick(125,261,Choice.Settings)==Choice.Size
                  &&PanelArt.Pick(125,293,Choice.Settings)==Choice.SmileSize
                  &&PanelArt.Pick(280,442,Choice.Settings)==Choice.AutoFade&&PanelArt.Pick(125,469,Choice.Settings)==Choice.Transparency
                  &&PanelArt.Pick(287,504,Choice.Settings)==Choice.FadeDelay,"slider controls");
            foreach(Choice c in new[]{Choice.Size,Choice.SmileSize,Choice.Transparency,Choice.FadeDelay})
            {
                int lo=c==Choice.Size?Options.MinHeight:c==Choice.SmileSize?70:0;
                int hi=c==Choice.Size?Options.MaxHeight:c==Choice.SmileSize?130:c==Choice.Transparency?Options.MaxTransparency:Options.MaxFadeDelay;
                Check(PanelArt.SliderValue(c,-30)==lo&&PanelArt.SliderValue(c,340)==hi,"clamped track "+c);
                int previous=lo;
                for(int x=PanelArt.TrackX;x<=PanelArt.TrackX+PanelArt.TrackWidth;x++)
                {
                    int v=PanelArt.SliderValue(c,x);
                    Check(v>=previous&&v<=hi&&PanelArt.SliderValue(c,PanelArt.SliderPosition(c,v))==v,
                        "monotone slider "+c+" at "+x);
                    previous=v;
                }
            }
            var vfx=new PetVisibility(options);
            for(int i=0;i<=40;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==255,"disable transparency");
            options.AutoFade=true;options.FadeDelay=2;options.Transparency=70;
            for(int i=41;i<=80;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==255,"no early fade");
            for(int i=81;i<=94;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==77,"70 percent transparent preserves 30 percent opacity");
            options.Transparency=99;
            Check(vfx.Alpha==3,"99 percent transparent remains slightly visible");
            options.Transparency=0;
            Check(vfx.Alpha==255,"0 percent transparent is fully opaque");
            options.Transparency=90;
            Check(vfx.Alpha==26,"live adjustment remains visible");
            vfx.Update(4.8,false,Act.Dance,.5f,false);
            Check(vfx.Alpha==255,"action overrides custom transparency");
            for(int i=97;i<=132;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==255,"action restarts delay");
            for(int i=133;i<=155;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==26,"action completed and delay elapsed");
            for(int i=156;i<=203;i++)vfx.Update(i*.05,true,Act.Watch,0,false);
            Check(vfx.Alpha==255,"dwell overrides custom transparency");
            for(int i=204;i<=240;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==255,"dwell exit restarts delay");
            for(int i=241;i<=256;i++)vfx.Update(i*.05,false,Act.Watch,0,false);
            Check(vfx.Alpha==26,"dwell exit eventually fades");
            options.AutoFade=false;
            Check(vfx.Alpha==255,"disable while translucent");
            CheckPanelPlacement();
        }
        private static void CheckPanelPlacement()
        {
            foreach(Rectangle area in new[]{new Rectangle(-1920,-130,1920,1040),new Rectangle(0,0,1366,720),
                new Rectangle(1920,20,1080,1840),new Rectangle(-900,-900,900,850)})
            foreach(float scale in new[]{1,1.25f,1.5f,2})
            foreach(int size in new[]{132,180,230,282})
            foreach(int fx in new[]{0,1,2})
            foreach(int fy in new[]{0,1,2})
            {
                int w=(int)(size*scale*1.18f),h=(int)(size*scale*1.44f);
                var pet=new Rectangle(area.Left+(area.Width-w)*fx/2,area.Top+(area.Height-h)*fy/2,w,h);
                Point face=new Point(pet.Left+w/2,pet.Top+h/2);
                float dpi=PetPanel.FitScale(area,scale,pet);
                Rectangle panel=PetPanel.Placement(face,area,dpi,null,pet);
                Check(area.Contains(panel),"panel inside monitor "+area+" at "+scale);
                bool space=pet.Left-area.Left>=panel.Width+6||area.Right-pet.Right>=panel.Width+6
                    ||pet.Top-area.Top>=panel.Height+6||area.Bottom-pet.Bottom>=panel.Height+6;
                if(space)Check(!panel.IntersectsWith(pet),"avoid pet "+pet+" panel "+panel);
            }
            var work=new Rectangle(0,0,800,1500);
            var middle=new Rectangle(240,700,320,250);
            var above=PetPanel.Placement(new Point(400,835),work,1,null,middle);
            Check(above.Bottom<middle.Top,"use vertical space on a portrait monitor");
        }

#if !LULU_LINUX
        [StructLayout(LayoutKind.Sequential)]
        private struct RegisteredInput
        {
            public ushort Page,Usage;
            public uint Flags;
            public IntPtr Window;
        }
        [DllImport("user32.dll")]
        private static extern uint GetRegisteredRawInputDevices([Out] RegisteredInput[] devices,ref uint count,uint size);
        private static bool ListeningForClicks(IntPtr handle)
        {
            uint count=16;
            var inputs=new RegisteredInput[count];
            uint read=GetRegisteredRawInputDevices(inputs,ref count,(uint)Marshal.SizeOf(typeof(RegisteredInput)));
            Check(read<=inputs.Length,"query mouse registration");
            foreach(RegisteredInput item in inputs)
                if(item.Window==handle&&item.Page==1&&item.Usage==2)return true;
            return false;
        }
        private static void LivePanel(DesktopPet app,Options options,Point face)
        {
            PetPanel panel=OpenPanel();
            IntPtr handle=panel.Handle;
            Check(!panel.Bounds.IntersectsWith(app.PetBounds),"native panel opens beside pet");
            Check(ListeningForClicks(handle),"temporary mouse subscription active");
            panel.CheckOutside(panel.PointToScreen(PanelPoint(panel,130,430)),false);
            Check(app.PanelVisible,"inside press stays open");
            ClickPanel(256,218);
            ClickPanel(236,261);
            Check(options.Height==Options.MaxHeight&&!panel.Bounds.IntersectsWith(app.PetBounds),"resizing makes room "+options.Height+" "+panel.Bounds+" pet "+app.PetBounds);
            ClickPanel(277,442);
            Check(!options.AutoFade&&app.Opacity==255&&app.PanelVisible,"disable automatic transparency");
            Point small=PanelPoint(panel,100,293),large=PanelPoint(panel,236,293);
            PanelMouse(panel,0x201,small,true);Pump(140);
            Check(panel.PreviewingSmile&&panel.Capture&&options.SmileSize==70,"preview a smaller smile with fading off");
            PanelMouse(panel,0x200,large,true);Pump(140);
            Check(panel.PreviewingSmile&&options.SmileSize==130,"preview while dragging before release");
            PanelMouse(panel,0x202,large,false);
            ClickPanel(271,293);
            var smileEdit=panel.Controls["SmileSize"] as TextBox;
            Check(smileEdit!=null&&smileEdit.Text=="130","enter smile size numerically");
            smileEdit.Text="105";
            ClickPanel(236,470);
            Check(options.SmileSize==105,"smile size commits on focus change");
            ClickPanel(168,293);
            Check(options.SmileSize==100&&app.PanelVisible,"reset smile without dismissing the panel");
            Check(options.Transparency==50,"no changes to disabled slider");
            ClickPanel(277,442);
            Check(options.AutoFade,"enable again");
            Point left=PanelPoint(panel,100,469),right=PanelPoint(panel,236,469);
            PanelMouse(panel,0x201,left,true);
            Check(panel.Capture&&options.Transparency==0,"minimum transparency");
            panel.CheckOutside(new Point(panel.Right+20,panel.Bottom+20),false);
            PanelMouse(panel,0x200,right+new Size(200,0),true);
            Check(options.Transparency==99&&app.PanelVisible,"dragging outside does not dismiss");
            PanelMouse(panel,0x202,right,false);
            Check(!panel.Capture&&app.PanelVisible,"release slider");
            ClickPanel(236,503);
            Check(options.FadeDelay==300,"maximum fade delay");
            ClickPanel(270,503);
            var edit=panel.Controls["FadeDelay"] as TextBox;
            Check(edit!=null&&edit.Text=="300","edit exact seconds");
            edit.Text="12";
            ClickPanel(270,470);
            Check(options.FadeDelay==12,"commit exact delay on next click");
            edit=panel.Controls["Transparency"] as TextBox;
            Check(edit!=null,"edit exact transparency");
            edit.Text="65";
            panel.CheckOutside(new Point(panel.Left-22,panel.Top),false);Pump(80);
            Check(!app.PanelVisible&&options.Transparency==65,"outside press commits then closes");
            Check(!ListeningForClicks(handle),"mouse subscription removed");
            app.ShowPanel(face);Pump(80);
            ClickPanel(256,218);
            ClickPanel(168,470);ClickPanel(100,503);
            Check(options.Transparency==50&&options.FadeDelay==0,"reset sliders");
            Point onPet=new Point(app.Position.X,app.Position.Y-(int)(130*app.Image.Scale));
            app.HandleMouse(0x201,onPet);
            Check(!app.PanelVisible,"non-activating pet press dismisses panel");
            app.HandleMouse(0x202,onPet);Pump(80);
            app.ShowPanel(face);Pump(90);
        }
#endif
    }
}
