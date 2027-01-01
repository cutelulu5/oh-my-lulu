using System;
using System.Drawing;

namespace Lulu
{
    // A right press remains a menu click until the pointer crosses the drag
    // threshold. Angles belong to the view, never the saved desktop position.
    internal sealed class ViewRotation
    {
        private const double Rise=.36,Hold=8,Return=.55;
        internal const float PreviewSmile=.28f;
        public const float MinPitch=-18,MaxPitch=22;
        private Point last;
        private float threshold,turnSpeed,pitchSpeed,startTurn,startPitch;
        private double riseAt,returnAt;
        private float stand,startStand;
        private bool returning;
        public bool Captured {get;private set;}
        public bool Dragging {get;private set;}
        public bool Active {get;private set;}
        public bool Animating {get{return Captured||Active&&stand<1;}}
        public float Turn {get;private set;}
        public float Pitch {get;private set;}

        public void Begin(Point cursor,float scale,float density)
        {
            Captured=true;
            last=cursor;
            threshold=4*density;
            turnSpeed=180/Math.Max(96*density,140*scale);
            pitchSpeed=26/Math.Max(52*density,90*scale);
        }

        // Return true only on the first movement that takes over the pose.
        public bool Move(Point cursor,double now)
        {
            if(!Captured)return false;
            int dx=cursor.X-last.X,dy=cursor.Y-last.Y;
            if(!Dragging&&Math.Abs(dx)<=threshold&&Math.Abs(dy)<=threshold)return false;
            bool first=!Dragging;
            if(first){riseAt=now;startStand=stand;returnAt=now+Hold;}
            Dragging=Active=true;
            last=cursor;
            // Keep the shortest route home after any number of revolutions.
            Turn=(Turn+dx*turnSpeed)%360;
            if(Turn>180)Turn-=360;
            if(Turn< -180)Turn+=360;
            Pitch=Math.Max(MinPitch,Math.Min(MaxPitch,Pitch+dy*pitchSpeed));
            return first;
        }

        public bool Release(double now)
        {
            bool menu=Captured&&!Dragging;
            Captured=Dragging=false;
            startTurn=Turn;
            startPitch=Pitch;
            returnAt=now+Hold;
            return menu;
        }

        public void Reset()
        {
            Captured=Dragging=Active=returning=false;
            Turn=Pitch=stand=0;
        }

        public void Update(double now,bool panel)
        {
            if(!Active)return;
            // Keep the chosen view while trying several outfits in a row.
            if(panel||Captured)
            {
                startTurn=Turn;startPitch=Pitch;
                returnAt=now+Hold;
            }
            if(now<returnAt)
            {
                if(returning){riseAt=now;startStand=stand;returning=false;}
                stand=Mathx.Lerp(startStand,1,Mathx.Smooth(0,(float)Rise,(float)(now-riseAt)));
                return;
            }
            if(now>=returnAt+Return){Reset();return;}
            returning=true;
            float amount=Mathx.Smooth(1,0,(float)((now-returnAt)/Return));
            Turn=startTurn*amount;
            Pitch=startPitch*amount;
            stand=amount;
        }

        public void Apply(ref Pose pose,bool girl)
        {
            if(!Active)return;
            Inspect(ref pose,girl,Turn,Pitch,stand);
        }

        internal static void Inspect(ref Pose pose,bool girl,float turn,float pitch,float up)
        {
            // Rise in place to show the whole garment. Preserve the apparent
            // height and compensate for the toes moving below the horizon.
            float width=girl?17.4f:20,sole=girl?10.5f:11.6f;
            pose.Stride=new Stride{Stand=up,Left=new V(-width,sole,5),Right=new V(width,sole,5)};
            pose.Turn=pose.Yaw=pose.Nod=pose.LookX=pose.LookY=0;
            pose.Y=(girl?24:26)*up;
            // Even the first and last frame of a drag use the relaxed fitting-room smile.
            pose.Smile=PreviewSmile;
            pose.ArmL+=6*up;
            pose.ArmR+=6*up;
            // Ease into the steepest angles as the legs tuck under the body.
            // This also keeps the crown inside the work area at the top edge.
            Frame camera=Frame.I.RX(3+pitch*(.22f+.78f*up));
            camera.O.Y=Math.Max(0,Math.Abs(camera.Z.Y)-Mathx.Sin(3*Mathx.Rad))*Mathx.Lerp(62,29,up);
            pose.View=camera.RY(turn).RX(-3).Size(1-.115f*up);
        }
    }
}
