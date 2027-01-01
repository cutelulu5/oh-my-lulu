using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
#if LULU_LINUX
using Win = Lulu.X11;
#else
using System.Windows.Forms;
#endif

namespace Lulu
{
    internal sealed partial class DesktopPet
    {
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private readonly PetVisibility visibility;
        private readonly EventWaitHandle bringBack;
        private readonly Func<Point> pointer;
        private readonly Options settings;
        private readonly Behavior brain=new Behavior(Environment.TickCount);
        private readonly ViewRotation rotation=new ViewRotation();
        private readonly Model boy,girl;
        private readonly Portraits faces;
        private readonly Layer decor,pet;
        private readonly bool test;
        private PetPanel panel;
        private StudioWindow studio;
        internal StudioWindow FittingRoom {get{return studio;}}
        private readonly ReminderEngine reminders;
        private PlannerForm planner;
        private ReminderPopup popup;
        private readonly VisitSchedule visits=new VisitSchedule();
        private readonly WorkCheers cheers=new WorkCheers(Environment.TickCount^0x1c85);
        private readonly Random routes=new Random(Environment.TickCount^0x527b);
        private Stroll stroll;
        private double walkStart,followStart;
        private const double FollowSeconds=15;
        private bool sampleCheer,autoWalk;
        private VisitWindow visit;
        private Raster raster;
        private Point anchor,down,initial,lastClickPoint,previousCursor;
        private float density,scale,swing;
        private Rectangle workingArea;
        private int foot,decorFoot,laidHeight;
        private Hit pressed;
        private bool dragging,canFeed,hidden,needsLayout,disposed,reported,visibleGirl;
        private double clicked=-10,lastPoll=-1,lastFrame=-1,lastMove,pressedAt;
        private double Now {get {return clock.Elapsed.TotalSeconds;}}
        internal IntPtr Handle {get {return pet.Handle;}}
        internal IntPtr EffectsHandle {get {return decor.Handle;}}
        internal Point Position {get {return anchor;}}
        internal bool PanelVisible {get {return panel!=null&&!panel.IsDisposed&&panel.Visible;}}
        internal Act State {get {return brain.Action;}}
        internal string Caption {get{return brain.Words;}}
        internal byte Opacity {get{return pet.Opacity;}}
        internal Raster Image {get {return raster;}}
        internal IntPtr ReminderHandle {get{return popup==null?IntPtr.Zero:popup.Handle;}}
        internal IntPtr VisitHandle {get{return visit==null?IntPtr.Zero:visit.Handle;}}
        internal Visit ActiveVisit {get{return visit==null?Visit.None:visit.Kind;}}
        internal ReminderEngine Reminders {get{return reminders;}}

        public DesktopPet(EventWaitHandle signal,Options options,bool testing,Func<Point> cursorProvider=null)
        {
            bringBack=signal;settings=options;test=testing;visibleGirl=options.Girl;
            visibility=new PetVisibility(settings);
            pointer=cursorProvider??Win.CursorPoint;
            reminders=new ReminderEngine(test?null:ReminderBook.FilePath,Environment.TickCount^831);
            if(test)reminders.Book.LunchOn=reminders.Book.FinishOn=false;
            boy=new Model(false,settings.BoySkin){SmileSize=settings.SmileSize};
            girl=new Model(true,settings.GirlSkin){SmileSize=settings.SmileSize};
            boy.Wear(settings.BoySkin,settings.Worn(false));
            girl.Wear(settings.GirlSkin,settings.Worn(true));
            faces=new Portraits(boy,girl);
            decor=new Layer("LuluDesk • 光影",IntPtr.Zero,true);
            pet=new Layer("噜噜桌宠",decor.Handle,false);
            pet.Input=Mouse;
#if LULU_LINUX
            pet.Quit=decor.Quit=HideToTray;
#else
            pet.Quit=ExitThread;
#endif
            pet.LayoutChanged=delegate{needsLayout=true;};
            if(settings.Position.HasValue)anchor=settings.Position.Value;
            else Home();
            Layout();
            CreateTray();
            UpdateSettings();
            brain.Play(Act.Hello,Now,settings.Pass?"点托盘图标找我玩。":"右键点我，一起玩吧！");
            FrameStep();
            if(popup==null){decor.Visible(true);pet.Visible(true);}
            StartTimer();
        }

        private void Dress(int skin)
        {
            if(settings.SelectedLook(settings.Girl)==skin)return;
            settings.Wear(skin);
            RefreshLook(settings.Girl);
            if(!rotation.Active)brain.Play(Act.Hello,Now,"");
        }
        private void RefreshLook(bool female)
        {
            Model actor=female?girl:boy;
            actor.Wear(female?settings.GirlSkin:settings.BoySkin,settings.Worn(female));
            faces.Refresh(actor,female);
            RefreshIcon(female);
        }
        private bool SaveLook(SkinDesign draft,bool remove)
        {
            settings.Position=anchor;
            if(!settings.CommitDesign(draft,remove,test?null:Options.FilePath))return false;
            if(PanelVisible)panel.Close();
            EndVisit(true);
            EndNotice();
            faces.ClearCustom();
            RefreshLook(draft.Girl);
            if(!remove&&hidden)ShowPet();
            else UpdateSettings();
            if(!hidden)
            {
                if(!rotation.Active)brain.Play(Act.Watch,Now,"");
                FrameStep();
            }
            return true;
        }
        private void UpdateSettings()
        {
            pet.PassThrough(settings.Pass);
            decor.Top(settings.OnTop);pet.Top(settings.OnTop);
            UpdateTray();
        }
        private void Home()
        {
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            float d=Win.Density(new Point(area.Left+10,area.Top+10));
            anchor=new Point(area.Right-(int)((settings.Height*.47f+24)*d),area.Bottom-(int)(18*d));
        }
        internal static Point LimitToArea(Point p,Rectangle area,float scale)
        {
            int margin=Math.Min(area.Width/2,(int)(scale*96));
            int high=Math.Min(area.Height-3,(int)(scale*211));
            int low=Math.Min(area.Height-high,(int)(scale*7));
            return new Point(Math.Max(area.Left+margin,Math.Min(p.X,area.Right-margin)),
                Math.Max(area.Top+high,Math.Min(p.Y,area.Bottom-low)));
        }
        private void Layout()
        {
            density=Win.Density(anchor);
            Rectangle area=workingArea=Screen.FromPoint(anchor).WorkingArea;
            scale=Math.Min(settings.Height*density/200,Math.Min(area.Width/239f,area.Height/296f));
            laidHeight=settings.Height;
            anchor=LimitToArea(anchor,area,scale);
            settings.Position=anchor;
            int w=2*(int)Math.Ceiling(118*scale),h=(int)Math.Ceiling(288*scale);
            foot=(int)Math.Round(273*scale);
            decorFoot=foot+(int)Math.Ceiling(49*density);
            if(raster!=null)raster.Dispose();
            pet.Resize(w,h);
            decor.Resize(Math.Max(w,(int)Math.Ceiling(336*density)),decorFoot+h-foot);
            raster=new Raster(w,h,scale,foot,2,pet.Canvas);
            needsLayout=false;
            if(PanelVisible)panel.Avoid(PetBounds);
        }
        private void Store()
        {
            settings.Position=anchor;
            if(test)return;
            if(!settings.Save(Options.FilePath)&&!reported)
            {
                reported=true;
                Warn("暂时无法保存设置，本次使用不受影响。",true);
            }
        }
        private void PreviewNotice(ReminderKind kind)
        {
            if(disposed||pressed!=Hit.None||dragging||rotation.Captured||popup!=null&&!popup.Sample)return;
            StartNotice(reminders.Example(kind,DateTime.Now),Now);
        }
        private void StartNotice(Notice item,double now)
        {
            ResetView();
            EndVisit(false);
            if(needsLayout)Layout();
            if(popup!=null)popup.Dispose();
            popup=new ReminderPopup(item,settings.Girl?girl:boy,settings.Girl,anchor,workingArea,
                density,scale,settings.Pass,now);
            pet.Visible(false);decor.Visible(false);
            clicked=-10;
            Interval=25;
        }
        private void EndNotice()
        {
            if(popup==null)return;
            popup.Dispose();popup=null;
            visits.Pause(Now);
            visibility.Reset();
            if(!hidden){decor.Visible(true);pet.Visible(true);}
            lastFrame=Now;
        }
        private Model Actor {get{return settings.Girl?girl:boy;}}
        private void StartWalk(double now,Point cursor,bool automatic)
        {
            stroll=Stroll.Pick(routes,anchor,workingArea,scale,cursor,automatic);
            autoWalk=automatic&&stroll!=null;
            if(stroll==null)return;
            walkStart=now;
            clicked=-10;
            brain.Play(Act.Walk,now,"");
            Interval=24;
        }
        private void StopWalk(double now)
        {
            if(stroll==null&&brain.Action!=Act.Follow)return;
            stroll=null;autoWalk=false;
            visits.Pause(now);
            brain.Play(Act.Watch,now,"");
            // Move the window every frame, but write preferences just
            // once, at the final step or the point where the user stopped us.
            Store();
        }
        private float UpdateWalk(double now,Point cursor)
        {
            bool following=brain.Action==Act.Follow;
            double remaining=FollowSeconds-(now-followStart);
            const double finish=Stroll.Sit+2*Stroll.Beat;
            // Give the user time to move away from the panel button.
            if(following&&stroll==null&&now>=followStart+.5&&remaining>Stroll.Rise+finish)
            {
                stroll=Stroll.Toward(anchor,workingArea,scale,cursor);
                walkStart=now;
            }
            float t=(float)(now-walkStart);
            if(stroll!=null)
            {
                if(following)stroll.Follow(t,cursor,remaining<=finish||!workingArea.Contains(cursor));
                anchor=stroll.Position(t);
                if(t>=stroll.Duration)
                {
                    if(following)stroll=null;
                    else StopWalk(now);
                }
            }
            if(following&&stroll==null&&remaining<=0)StopWalk(now);
            return t;
        }
        private void Encourage(double now,bool sample)
        {
            sampleCheer=sample;
            brain.Play(Act.Cheer,now,cheers.Say(sample));
            Interval=24;
        }
        private void StartVisit(VisitWindow next,double now)
        {
            visit=next;
            pet.Visible(false);decor.Visible(false);
            brain.Play(Act.Watch,now,"");
            clicked=-10;
            Interval=24;
        }
        partial void CancelLookup();
        partial void CloseHost();
        partial void TrackRotation(Point cursor,double now);

        private void EndVisit(bool restore)
        {
            StopWalk(Now);
            if(brain.Inviting)brain.Play(Act.Watch,Now,"");
            CancelLookup();
            if(visit==null)return;
            visit.Dispose();visit=null;
            lastFrame=Now;
            visits.Pause(lastFrame);
            visibility.Reset();
            if(restore&&!hidden&&popup==null){decor.Visible(true);pet.Visible(true);}
        }
        private void PollVisits(double now,double idle,Point cursor)
        {
            bool free=pressed==Hit.None&&!dragging&&!rotation.Captured&&!rotation.Active&&!PanelVisible&&
                (settings.Pass||raster.At(cursor.X-anchor.X+raster.Width/2,cursor.Y-anchor.Y+foot)==Hit.None)&&
                !PlannerActive&&(studio==null||studio.IsDisposed)&&
                (brain.Action==Act.Watch||brain.IdleAction&&!brain.Inviting);
            if(PollSnack(free,now,idle))return;
            WorkEdge edge=new WorkEdge();
            bool autoCheer=brain.Action==Act.Cheer&&!sampleCheer;
            bool available=settings.Walk&&idle<20||settings.Perch&&idle<5||settings.Cheer&&settings.Talk&&idle<8;
            if(free&&available||autoWalk||autoCheer)
                edge=WorkEdge.Foreground(cursor,settings.Height,null);
            if(autoWalk&&!edge.Ready&&!edge.Desktop)StopWalk(now);
            if(autoCheer&&!edge.Ready)brain.Play(Act.Watch,now,"");
            cheers.Observe(settings,now,idle,free&&edge.Ready);
            if(free&&cheers.Due(settings))
            {
                Encourage(now,false);
                return;
            }
            Visit due=visits.Poll(settings,now,idle,free,edge.Window,edge.Desktop);
            if(due==Visit.Walk)
            {
                StartWalk(now,cursor,true);
                if(stroll!=null)visits.UsedMotion(due,now);
            }
            else if(due==Visit.Window&&edge.Ready)
            {
                visits.UsedMotion(due,now);
                StartVisit(new VisitWindow(Actor,edge,settings,now),now);
            }
            else if(due==Visit.Icon)RequestSnack(now);
        }
        private void FrameStep()
        {
            if(disposed)return;
            double now=Now;
            rotation.Update(now,PanelVisible);
            bool poll=now-lastPoll>.24;
            if(poll)
            {
                lastPoll=now;
                if(bringBack!=null&&bringBack.WaitOne(0))RestorePet();
                // Observe work even when an animation or a drag temporarily
                // occupies the pet. Real alarms take priority over previews.
                bool free=(popup==null||popup.Sample)&&pressed==Hit.None&&!dragging&&!rotation.Captured&&
                    (hidden||brain.Action!=Act.Change);
                Notice item=reminders.Poll(DateTime.Now,now,Win.IdleSeconds(),free);
                if(item!=null){StartNotice(item,now);return;}
            }
            if(popup!=null)
            {
                if(popup.Frame(now))return;
                EndNotice();
            }
            if(hidden){Interval=250;return;}
            if(laidHeight!=settings.Height)needsLayout=true;
            if(needsLayout&&!dragging)
            {
                StopWalk(now);
                Layout();
            }
            Point cursor=pointer();
            if(rotation.Captured&&!test)TrackRotation(cursor,now);
            if(!dragging||now-lastMove>.060)swing=0;
            double idle=Math.Min(now,Win.IdleSeconds());
            if(poll&&!test)
            {
                if(visit==null)PollVisits(now,idle,cursor);
                else cheers.Observe(settings,now,idle,visit.Working);
            }
            float walking=UpdateWalk(now,cursor);
            float dx=(cursor.X-anchor.X)/scale,dy=(anchor.Y-cursor.Y)/scale-(visibleGirl?128:130);
            if(visit!=null)
            {
                if(visit.Frame(now,idle,cursor))
                {
                    if(Interval!=visit.Interval)Interval=visit.Interval;
                    return;
                }
                bool menu=visit.Menu,pat=visit.Patted;
                EndVisit(true);
                previousCursor=cursor;
                if(menu)ShowPanel(cursor);
                if(pat)brain.Touch(Hit.Cheek,false,now);
            }
            Hit hover=raster.At(cursor.X-anchor.X+raster.Width/2,cursor.Y-anchor.Y+foot);
            bool viewing=rotation.Active||rotation.Captured;
            bool gestures=!settings.Pass&&!PanelVisible&&pressed==Hit.None&&!viewing;
            bool overHead=gestures&&hover==Hit.Cheek;
            if(pressed==Hit.Cheek&&!dragging&&now-pressedAt>=.55&&brain.Action!=Act.Cuddle)
            {
                brain.Perform(Act.Cuddle,now);
                clicked=-10;
            }
            brain.Wave(now,dx,dy,gestures&&hover==Hit.None&&workingArea.Contains(cursor));
            brain.Stroke(now,Math.Abs(cursor.X-previousCursor.X)/scale,(float)(now-lastFrame),overHead);
            previousCursor=cursor;lastFrame=now;
            Pose pose=brain.Tick(now,idle,PanelVisible||dragging||viewing?0:settings.Threshold,
                rotation.Active?0:dx,rotation.Active?0:dy,swing,
                !settings.Pass&&!LookingForIcon);
            bool previewSmile=PanelVisible&&panel.PreviewingSmile&&!viewing;
            visibility.Update(now,hover!=Hit.None,brain.Action,brain.Elapsed,pressed!=Hit.None||viewing||previewSmile);
            visibility.Greet(ref pose,now);
            if(previewSmile)
            {
                // Show the full smile at a stable angle without starting a performance.
                pose.Smile=1;
                pose.Yaw=pose.Nod=pose.Tilt=0;
            }
            rotation.Apply(ref pose,settings.Girl);
            if(stroll!=null)stroll.Apply(ref pose,walking,settings.Girl);
            // Keep jumps and catchable fruit on the monitor even when the user
            // drags the pet to the top edge. Do not move the saved anchor.
            float extra=Math.Max(0,pose.Stretch)*200+pose.Y+pose.HatY;
            float room=(anchor.Y-workingArea.Top)/scale-204;
            if(!dragging&&stroll==null&&extra>0&&room<extra)
            {
                float ratio=Mathx.Sat(room/extra);
                pose.Y*=ratio;pose.HatY*=ratio;
                if(pose.Stretch>0)pose.Stretch*=ratio;
            }
            // Swap outfits at the back of the turn. An interrupted spin
            // always resolves to the selected role on the very next frame.
            if(brain.Action!=Act.Change||brain.Elapsed>=Motion.ChangeAt)visibleGirl=settings.Girl;
            Model model=visibleGirl?girl:boy;
            model.SmileSize=settings.SmileSize;
            model.Render(raster,pose);
            pet.Present(anchor.X-raster.Width/2,anchor.Y-foot,visibility.Alpha);
            bool speaking=(settings.Talk||brain.Action==Act.Cheer&&sampleCheer)&&brain.Fade>0;
            BubbleSpot spot=speaking?BubbleSpot.Place(workingArea,anchor,scale,density,brain.Action):new BubbleSpot();
            // Shift the passive layer, leaving the pet and its hit map still.
            int baseline=spot.Below?foot:decorFoot;
            using(Graphics g=Graphics.FromImage(decor.Canvas))
            {
                g.Clear(Color.Transparent);
                Paint.Smooth(g);
                float mid=decor.Canvas.Width*.5f;
                Paint.Effects(g,mid,baseline,scale,brain.Action,brain.Elapsed,pose);
                Paint.PlayCue(g,mid,baseline,raster,model,brain.Action,brain.Elapsed,pose);
                if(spot.Scale>0)Paint.Bubble(g,brain.Words,brain.Fade,mid+spot.X-anchor.X,
                    baseline+spot.Y-anchor.Y,spot.Scale,settings.Girl,spot.Tail,spot.Below);
            }
            decor.Present(anchor.X-decor.Canvas.Width/2,anchor.Y-baseline,visibility.Alpha);
            // A relaxed update rate for breathing. Interactions and saccades
            // automatically return to full rate, even during a long idle period.
            int rate=brain.IsNapping&&brain.Elapsed>2?106:
                 (brain.Action!=Act.Watch||brain.Following||overHead||dragging||previewSmile||rotation.Animating)?24:idle>8?80:48;
            if(Interval!=rate)Interval=rate;
        }

        private void Mouse(int msg)
        {
            HandleMouse(msg,pointer());
        }
        private void ResetView()
        {
            bool captured=rotation.Captured;
            rotation.Reset();
            if(captured)pet.EndDrag();
        }
        private void Rotate(int msg,Point cursor,double now)
        {
            if(msg==0x0215){ResetView();return;}
            if(msg!=0x0200&&msg!=0x0205)return;
            // A quick flick may only deliver a press and a release.
            if(rotation.Move(cursor,now))
            {
                clicked=-10;
                brain.Play(Act.Watch,now,"");
                Interval=24;
            }
            if(msg==0x0205)
            {
                bool menu=rotation.Release(now);
                // ReleaseCapture can synchronously deliver WM_CAPTURECHANGED.
                pet.EndDrag();
                if(menu)ShowPanel(cursor);
            }
        }
        private V FruitAt(Point cursor)
        {
            // A captured pointer can travel beyond the layered window. Keep
            // the whole fruit, leaves included, on this monitor and canvas.
            float left=Math.Max(-93,(workingArea.Left-anchor.X)/scale+20);
            float right=Math.Min(93,(workingArea.Right-anchor.X)/scale-20);
            float top=Math.Min(245,(anchor.Y-workingArea.Top)/scale-27);
            return new V(Math.Max(left,Math.Min(right,(cursor.X-anchor.X)/scale)),
                Math.Max(18,Math.Min(top,(anchor.Y-cursor.Y)/scale)),94);
        }
        private bool NearMouth(Point cursor)
        {
            PointF mouth=Actor.MouthCenter;
            return Treat.InReach((cursor.X-anchor.X+raster.Width/2-mouth.X)/scale,
                (cursor.Y-anchor.Y+foot-mouth.Y)/scale);
        }
        internal void HandleMouse(int msg,Point cursor)
        {
            if(disposed||hidden||settings.Pass||popup!=null||visit!=null)return;
            double now=Now;
            if(rotation.Captured)
            {
                Rotate(msg,cursor,now);
                return;
            }
            if(msg==0x0204)
            {
                if(pressed!=Hit.None||raster.At(cursor.X-anchor.X+raster.Width/2,cursor.Y-anchor.Y+foot)==Hit.None)return;
                StopWalk(now);
                rotation.Begin(cursor,scale,density);
                pet.BeginDrag();
                return;
            }
            if(msg==0x0201)
            {
                if(PanelVisible)panel.Close();
                pressed=raster.At(cursor.X-anchor.X+raster.Width/2,cursor.Y-anchor.Y+foot);
                if(pressed==Hit.None)return;
                ResetView();
                StopWalk(now);
                pressedAt=now;
                canFeed=pressed==Hit.Orange&&brain.Action!=Act.Toss&&brain.Action!=Act.Magic&&
                    brain.Action!=Act.Change&&brain.Action!=Act.Cry&&!brain.IsNapping;
                initial=anchor;down=cursor;dragging=false;
                pet.BeginDrag();
                return;
            }
            if(pressed==Hit.None)return;
            if(msg==0x0200)
            {
                int x=cursor.X-down.X,y=cursor.Y-down.Y;
                bool moved=Math.Abs(x)>4*density||Math.Abs(y)>4*density;
                if(canFeed&&(moved||brain.Action==Act.Offer))
                {
                    brain.MoveFruit(now,FruitAt(cursor));clicked=-10;
                    return;
                }
                if(!dragging&&moved)
                {
                    dragging=true;brain.StartCarry(now);clicked=-10;
                }
                if(dragging)
                {
                    Point target=new Point(initial.X+x,initial.Y+y);
                    swing=Math.Min(1,Math.Max(-1,(anchor.X-target.X)/(24*scale)));
                    lastMove=now;
                    anchor=LimitToArea(target,Screen.FromPoint(cursor).WorkingArea,scale);
                    pet.Move(anchor.X-raster.Width/2,anchor.Y-foot);
                    decor.Move(anchor.X-decor.Canvas.Width/2,anchor.Y-decorFoot);
                }
                return;
            }
            if(msg!=0x0202&&msg!=0x0215)return;
            Hit hit=pressed;
            pressed=Hit.None;
            pet.EndDrag();
            if(brain.Action==Act.Offer)
            {
                if(msg==0x0202)brain.MoveFruit(now,FruitAt(cursor));
                brain.DropFruit(now,msg==0x0202&&NearMouth(cursor));
            }
            else if(brain.Action==Act.Cuddle)
            {
                if(msg==0x0202)brain.Play(Act.Heart,now,"抱够啦，送你一颗心！");
                else brain.Play(Act.Watch,now,"");
            }
            else if(dragging)
            {
                dragging=false;
                needsLayout=true;
                brain.Drop(now);
                Store();
            }
            else if(msg==0x0202)
            {
                bool twice=now-clicked<Win.DoubleClickTime/1000.0 &&
                    Math.Abs(cursor.X-lastClickPoint.X)<16*density&&Math.Abs(cursor.Y-lastClickPoint.Y)<16*density;
                clicked=twice?-10:now;lastClickPoint=cursor;
                brain.Touch(hit,twice,now);
            }
            if(!disposed)FrameStep();
        }

        internal Rectangle PetBounds
        {
            get
            {
                if(hidden)return Rectangle.Empty;
                return new Rectangle(anchor.X-raster.Width/2,anchor.Y-foot,raster.Width,raster.Height);
            }
        }
        internal void ShowPanel(Point origin)
        {
            EndVisit(true);
            EndNotice();
            if(PanelVisible){panel.Close();return;}
            panel=new PetPanel(origin,settings,faces,hidden,Choose,PetBounds,pet.Handle);
            panel.Open();
        }
        private void RestorePet()
        {
            settings.Pass=false;
            ShowPet();
            Store();
        }
        private void ShowPet()
        {
            ResetView();
            EndVisit(false);
            EndNotice();
            visibility.Reset();
            hidden=false;
            needsLayout=true;
            UpdateSettings();
            brain.Play(Act.Hello,Now,"我回来啦！");
            decor.Visible(true);pet.Visible(true);
            Interval=24;
        }
        internal void Choose(Choice c)
        {
            if(c==Choice.Exit){ExitThread();return;}
            if(PanelArt.IsSlider(c))
            {
                if(c==Choice.SmileSize)
                {
                    boy.SmileSize=girl.SmileSize=settings.SmileSize;
                    faces.SetSmileSize(settings.SmileSize);
                    if(Outfit.IsCollection(false,boy.Skin))
                    {
                        faces.Refresh(boy,false);
                        RefreshIcon(false);
                    }
                }
                Store();return;
            }
            bool fitting=WardrobeList.IsCard(c)&&WardrobeList.Index(c)<settings.LookCount(settings.Girl);
            if(!fitting&&c!=Choice.Girl&&c!=Choice.Boy)ResetView();
            EndVisit(true);
            EndNotice();
            if(c==Choice.Follow||c==Choice.Feed||c==Choice.HighFive)
            {
                if(settings.Pass&&c!=Choice.Follow)return;
                if(hidden)ShowPet();
                if(needsLayout)Layout();
                double now=Now;
                clicked=-10;
                if(c==Choice.Follow)
                {
                    followStart=now;
                    brain.Play(Act.Follow,now,"左右动一动，我跟你走！");
                }
                else brain.Perform(c==Choice.Feed?Act.Feed:Act.HighFive,now);
                Interval=24;
                return;
            }
            if(c==Choice.TryWalk||c==Choice.TryCheer)
            {
                if(hidden)ShowPet();
                if(needsLayout)Layout();
                if(c==Choice.TryWalk)StartWalk(Now,pointer(),false);
                else Encourage(Now,true);
                return;
            }
            if(c==Choice.TryPerch||c==Choice.TrySnack)
            {
                if(hidden)ShowPet();
                if(needsLayout)Layout();
                double now=Now;
                // Previews never inspect the desktop, even with both switches off.
                if(c==Choice.TryPerch)
                    StartVisit(new VisitWindow(Actor,WorkEdge.Demo(workingArea,density,settings.Height,anchor),settings,now),now);
                else StartVisit(new VisitWindow(Actor,SnackScene.Example(workingArea,anchor,density),settings,now),now);
                return;
            }
            if(c==Choice.Studio)
            {
                if(PanelVisible)panel.Close();
                if(studio==null||studio.IsDisposed)
                {
                    studio=new StudioWindow(anchor,settings,faces,SaveLook);
                    // Release the editor's large depth and colour buffers on close.
                    studio.Disposed+=delegate{studio=null;};
                }
                studio.Open();
                return;
            }
            if(c==Choice.Reminders){ShowPlanner();return;}
            if(c==Choice.Hide)
            {
                if(hidden)ShowPet();
                else
                {
                    hidden=true;pet.Visible(false);decor.Visible(false);UpdateSettings();
                }
                return;
            }
            if(c==Choice.Home)
            {
                Home(); ShowPet();
            }
            else if(c==Choice.Girl||c==Choice.Boy)
            {
                if(hidden)ShowPet();
                bool different=settings.Girl!=(c==Choice.Girl);
                settings.Girl=c==Choice.Girl;
                if(!rotation.Active)brain.Play(different?Act.Change:Act.Hello,Now,settings.Girl?"噜妹来啦！":"噜噜来啦！");
            }
            else if(fitting)
            {
                Dress(WardrobeList.Index(c));
            }
            else if(c>=Choice.Laugh&&c<=Choice.Spin)
            {
                if(hidden)ShowPet();
                Act[] plays={Act.Laugh,Act.Cry,Act.Heart,Act.Magic,Act.Dance,Act.Spin};
                brain.Perform(plays[c-Choice.Laugh],Now);
            }
            else if(c==Choice.Size)
            {
                needsLayout=true;
            }
            else if(c>=Choice.Idle0&&c<=Choice.Idle3)settings.IdleIndex=c-Choice.Idle0;
            else if(c==Choice.AutoFade)settings.AutoFade=!settings.AutoFade;
            else if(c==Choice.Perch)settings.Perch=!settings.Perch;
            else if(c==Choice.Snack)settings.Snack=!settings.Snack;
            else if(c==Choice.Walk)settings.Walk=!settings.Walk;
            else if(c==Choice.Cheer)settings.Cheer=!settings.Cheer;
            else if(c>=Choice.Rate0&&c<=Choice.Rate3)settings.CheerIndex=c-Choice.Rate0;
            else if(c==Choice.Top)settings.OnTop=!settings.OnTop;
            else if(c==Choice.Talk)settings.Talk=!settings.Talk;
            else if(c==Choice.Pass)settings.Pass=!settings.Pass;
            else if(c==Choice.Login && !test)
            {
                try {Login.Set(!Login.Enabled());}
                catch(Exception e)
                {
                    Warn("启动项未更改。"+e.Message);
                }
            }
            UpdateSettings();
            if(!hidden)FrameStep();
            if(PanelVisible)panel.BringToFront();
            Store();
        }

        private void DisposePet()
        {
            if(!disposed)
            {
                ResetView();
                StopWalk(Now);
                disposed=true;
                StopTimer();
                if(panel!=null&&!panel.IsDisposed)panel.Dispose();
                if(planner!=null&&!planner.IsDisposed)planner.Dispose();
                if(studio!=null&&!studio.IsDisposed)studio.Dispose();
                if(popup!=null)popup.Dispose();
                if(visit!=null)visit.Dispose();
                CloseHost();
                if(raster!=null)raster.Dispose();
                pet.Dispose();decor.Dispose();
                faces.Dispose();
            }
        }
    }
}
