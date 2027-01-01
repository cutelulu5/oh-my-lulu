#if !LULU_LINUX
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Lulu
{
    internal sealed class StudioWindow : Form
    {
        internal readonly Studio Room;
        internal readonly float Density;
        private TextBox editor;
        private Tool editing;
        private Point? grab;
        private bool pressed;

        public StudioWindow(Point origin,Options settings,Portraits faces,Func<SkinDesign,bool,bool> save)
        {
            Text="噜噜桌宠 · 配色试衣间";
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            DoubleBuffered=true;TopMost=true;
            Rectangle work=Screen.FromPoint(origin).WorkingArea;
            Density=Studio.Fit(work,Win.Density(origin));
            Bounds=Studio.BoundsFor(work,Density);
            Room=new Studio(settings,faces,save,Density);
        }
        public void Open()
        {
            if(!Visible)Show();
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            BringToFront();Activate();
        }
        private int Units(int pixels){return (int)Math.Floor(pixels/Density);}
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.ScaleTransform(Density,Density);
            Room.Draw(e.Graphics);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int x=Units(e.X),y=Units(e.Y);
            if(e.Button!=MouseButtons.Left&&(e.Button!=MouseButtons.Right||Room.At(x,y)!=Tool.Turn))return;
            if(!Finish(true))return;
            Focus();
            pressed=true;
            Capture=true;
            if(Room.Down(x,y)==Tool.Move)grab=e.Location;
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(grab.HasValue)
            {
                Point p=Cursor.Position;
                Rectangle work=Screen.FromPoint(p).WorkingArea;
                Location=new Point(Math.Max(work.Left,Math.Min(work.Right-Width,p.X-grab.Value.X)),
                    Math.Max(work.Top,Math.Min(work.Bottom-Height,p.Y-grab.Value.Y)));
                return;
            }
            int x=Units(e.X),y=Units(e.Y);
            if(Room.Move(x,y))Invalidate();
            Tool t=Room.At(x,y);
            Cursor=t==Tool.Move||t==Tool.Turn?Cursors.SizeAll:Studio.IsField(t)?Cursors.IBeam:
                Studio.IsSlide(t)?Cursors.SizeWE:t==Tool.None?Cursors.Default:Cursors.Hand;
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            if(!pressed&&Room.Move(-1,-1))Invalidate();
            base.OnMouseLeave(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(!pressed)return;
            pressed=false;grab=null;
            Tool field=Room.Up(Units(e.X),Units(e.Y));
            Capture=false;
            if(Room.Closed){Close();return;}
            if(field!=Tool.None)BeginEdit(field);
            Invalidate();
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if(pressed&&!Capture){grab=null;pressed=false;Room.CancelDrag();Invalidate();}
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if(pressed||!Finish(true))return;
            Room.Wheel(Units(e.X),Units(e.Y),e.Delta);
            Invalidate();
        }
        private void BeginEdit(Tool field)
        {
            editing=field;
            Rectangle r=Room.Box(field);
            bool numeric=field>=Tool.Red&&field<=Tool.Blue;
            var box=editor=new TextBox{
                Text=Room.FieldText(field),TextAlign=field==Tool.Name?HorizontalAlignment.Left:HorizontalAlignment.Center,
                MaxLength=field==Tool.Name?SkinDesign.NameLength:numeric?3:7,BorderStyle=BorderStyle.None,
                Font=Lulu.Paint.FontOf(15*Density,false),ForeColor=Lulu.Paint.C(0x723415),BackColor=Lulu.Paint.C(0xffefd9),
                AccessibleName=field==Tool.Name?"皮肤名称":numeric?field.ToString():"十六进制色值"
            };
            Controls.Add(box);
            box.SetBounds((int)((r.Left+5)*Density),(int)((r.Top+r.Height*.5f)*Density-box.PreferredHeight*.5f),
                (int)((r.Width-10)*Density),box.PreferredHeight);
            box.Leave+=delegate{Finish(true);};
            box.Focus();box.SelectAll();
        }
        private bool Finish(bool apply)
        {
            TextBox box=editor;
            if(box==null)return true;
            editor=null;
            bool ok=!apply||Room.Edit(editing,box.Text);
            Font font=box.Font;
            box.Dispose();font.Dispose();
            Invalidate();
            return ok;
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key)
        {
            if(editor!=null)
            {
                if(key==Keys.Return||key==Keys.Escape||key==Keys.Tab||key==(Keys.Tab|Keys.Shift))
                {
                    Tool was=editing;
                    if(Finish(key!=Keys.Escape)&&(key&Keys.KeyCode)==Keys.Tab)
                    {
                        Tool next=was+((key&Keys.Shift)!=0?-1:1);
                        BeginEdit(next>Tool.Name?Tool.Red:next<Tool.Red?Tool.Name:next);
                    }
                    return true;
                }
                return base.ProcessCmdKey(ref msg,key);
            }
            if(key==Keys.Escape){Close();return true;}
            if(key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down)
                Room.KeyPress(key==Keys.Left||key==Keys.Up?-1:1,key==Keys.Up||key==Keys.Down);
            else if(key==(Keys.Control|Keys.Z))Room.Click(Tool.Undo);
            else if(key==(Keys.Control|Keys.S))Room.Click(Tool.Save);
            else return base.ProcessCmdKey(ref msg,key);
            Invalidate();return true;
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Finish(true);
            if(!Room.Closed&&e.CloseReason==CloseReason.UserClosing)
            {
                Room.RequestClose();
                if(!Room.Closed){e.Cancel=true;Invalidate();}
            }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!IsDisposed)
            {
                Finish(false);
                if(Room!=null)Room.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
#endif
