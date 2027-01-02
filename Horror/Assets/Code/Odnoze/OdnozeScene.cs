using UnityEngine;

namespace Winda
{
    sealed class OdnozeScene
    {
        public static readonly Vector3 Origin = new Vector3(-.22f,0,0);
        readonly Transform cabin;
        readonly CabinFlicker lamp;
        readonly OdnozePose pose = new OdnozePose();
        readonly bool[] airborne = new bool[4];
        OdnozeRig rig;
        OdnozeAudio audio;
        bool playing, dimmed;
        float lookX, lookY;
        public Vector3 Point { get; private set; }

        public OdnozeScene(Transform cabin, CabinFlicker lamp)
        {
            this.cabin=cabin;
            this.lamp=lamp;
        }

        public void Warm()
        {
            if (rig==null) rig=new OdnozeRig(cabin,pose);
            if (audio==null) audio=new OdnozeAudio(cabin);
        }

        public void Tick(float dt, OdnozeEvent encounter, float opening, float yaw, float pitch, float focus)
        {
            if (!encounter.Active)
            {
                if (playing) Stop();
                return;
            }
            if (dt<=0) return;
            Warm();
            float p=encounter.Progress;
            if (encounter.Kind == TestEvent.OdnozeWatcher)
            {
                // A short delay separates the operator's turn and the answering
                // tilt. Saturate before the yaw wraps when looking behind.
                float catchUp = 1-Mathf.Exp(-11*dt);
                float horizontal = Mathf.Lerp(yaw,49,focus);
                lookX = Mathf.Lerp(lookX,Mathf.Clamp(horizontal/40,-1,1),catchUp);
                lookY = Mathf.Lerp(lookY,Mathf.Clamp(pitch/32,-1,1),catchUp);
            }
            pose.Sample(encounter.Kind,p,encounter.Time,encounter.Landing,encounter.Watching,lookX,lookY,opening);
            rig.Show(pose,encounter.Kind == TestEvent.OdnozeMirror);
            Vector3 head=rig.World(pose.Head);
            float speed=playing ? (head-Point).magnitude/dt : 0f;
            Point=head;
            int step=-1;
            for (int i=0;i<4;++i)
            {
                if (airborne[i] && pose.Lift[i]<=.01f) step=i;
                airborne[i]=pose.Lift[i]>.01f;
            }
            Vector3 contact=step<0 ? head :
                rig.World(pose.Place[OdnozePose.Arm+step*OdnozePose.HandBones+2]);
            audio.Tick(dt,head,pose.Jaw,speed,step,contact,pose.Strike,pose.Retreat,encounter.Kind,p);
            // One fall and recovery of light before the lunge. The reflection
            // sees the same dimmer. No change at all in reduced-flicker mode.
            bool dark=encounter.Kind==TestEvent.OdnozeRush && p>.35f && p<.606f && !GameSettings.CalmFlicker;
            if (dark)
            {
                float shade=Mathf.SmoothStep(0,1,(p-.35f)/.14f)*Mathf.SmoothStep(0,1,(.606f-p)/.06f);
                lamp.Apply(1-.84f*shade,false);
            }
            else if (dimmed) lamp.Apply(1,false);
            dimmed=dark;
            playing=true;
        }

        public void Stop()
        {
            if (dimmed) lamp.Apply(1,false);
            rig?.Hide();
            audio?.Stop();
            Point=Vector3.zero;
            playing=dimmed=false;
            lookX=lookY=0;
            for (int i=0;i<4;++i) airborne[i]=false;
        }

        public void Dispose()
        {
            Stop();
            rig?.Dispose();
            audio?.Dispose();
        }
    }
}
