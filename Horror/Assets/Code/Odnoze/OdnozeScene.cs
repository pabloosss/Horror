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

        public void Tick(float dt, OdnozeEvent encounter, int floor)
        {
            if (!encounter.Active)
            {
                if (playing) Stop();
                return;
            }
            if (dt<=0) return;
            Warm();
            float p=encounter.Progress;
            pose.Sample(encounter.Kind,p,encounter.Time,floor,encounter.Watching);
            rig.Show(pose);
            Vector3 head=cabin.TransformPoint(Origin+pose.Head);
            float speed=playing ? (head-Point).magnitude/dt : 0f;
            Point=head;
            int step=-1;
            for (int i=0;i<4;++i)
            {
                if (airborne[i] && pose.Lift[i]<=.01f) step=i;
                airborne[i]=pose.Lift[i]>.01f;
            }
            Vector3 contact=step<0 ? head :
                cabin.TransformPoint(Origin+pose.Place[OdnozePose.Arm+step*OdnozePose.HandBones+2]);
            audio.Tick(dt,head,pose.Jaw,speed,step,contact,pose.Strike,pose.Retreat);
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
