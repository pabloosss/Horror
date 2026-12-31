using UnityEngine;

namespace Winda
{
    // Presentation for a single actor shared between ordinary play and the lab.
    // The FBX, props, shadow and sound emitters are reused after the first visit.
    sealed class SpiderScene
    {
        readonly Transform cabin, coat;
        readonly Camera eyes;
        readonly CabinMirror mirror;
        readonly CabinFlicker fixture;
        readonly SpiderLab lab;
        readonly SpiderStaging stage = new SpiderStaging();
        readonly SpiderProps props;
        SpiderRig rig;
        SpiderAudio audio;
        ContactShadow shadow;
        bool playing, shown, audition, dimmed;
        uint sample;
        float cap = 1f;
        public float Shade => playing ? stage.Shade : 0f;
        public float Pull => playing ? stage.Pull : 0f;
        public bool Press => playing && stage.Press;
        public float DoorLimit => playing ? stage.Door : cap;
        public Vector3 Point { get; private set; }

        public SpiderScene(Transform cabin, Camera eyes, CabinMirror mirror, CabinFlicker fixture, SpiderLab lab, Transform coat)
        {
            this.cabin = cabin;
            this.coat = coat;
            this.eyes = eyes;
            this.mirror = mirror;
            this.fixture = fixture;
            this.lab = lab;
            props = new SpiderProps(cabin);
        }

        public void Warm(TestEvent id)
        {
            if (audio == null) audio = new SpiderAudio(cabin);
            if (rig == null && !SpiderDirector.SoundOnly(id))
            {
                rig = new SpiderRig(cabin);
                shadow = new ContactShadow(cabin);
            }
        }

        public void Audition()
        {
            if (lab.Open && lab.SoundId != sample)
            {
                sample = lab.SoundId;
                if (audio == null) audio = new SpiderAudio(cabin);
                audio.Preview(lab.Sound);
                audition = true;
            }
            if (!lab.Open && audition)
            {
                audio.StopPreview();
                audition = false;
            }
        }

        bool Sees(Vector3 point, float doors, bool focused = false)
        {
            Vector3 screen = eyes.WorldToViewportPoint(point);
            if (screen.z < .01f || screen.x <= .01f || screen.x >= .99f ||
                screen.y <= .01f || screen.y >= .99f) return false;
            if (focused && (Mathf.Abs(screen.x-.5f) > .21f || Mathf.Abs(screen.y-.5f) > .30f)) return false;
            Vector3 a = cabin.InverseTransformPoint(eyes.transform.position);
            Vector3 b = cabin.InverseTransformPoint(point);
            if (b.z <= 1.28f) return true;
            Vector3 hit = Vector3.Lerp(a,b,Mathf.InverseLerp(a.z,b.z,1.3f));
            return Mathf.Abs(hit.x+.22f) < .73f * doors && hit.y < 2.16f;
        }

        public void Tick(float dt,NightShift night,TestEvent test,bool invited,bool glass,bool atDoor,
                         float yaw,float pitch,Transform button)
        {
            var brain = night.Spider;
            var lift = night.Lift;
            bool available = mirror && mirror.isActiveAndEnabled && PerformanceHUD.MirrorEnabled;
            props.Mark(night.Completed,0f);
            bool looking = shown && !glass && Sees(Point,Mathf.Min(lift.DoorOpen,DoorLimit),
                brain.Kind == TestEvent.SpiderHide || brain.Kind == TestEvent.SpiderHunt);
            brain.Tick(dt,night,test,invited,available,lab.Preview,looking,glass,atDoor,yaw,pitch,lab.Overrides);
            System.Array.Copy(brain.Values,lab.Values,brain.Values.Length);
            if (lift.State != LiftMotion.Phase.Closing) cap = 1f;
            if (!brain.Active)
            {
                if (playing)
                {
                    float closing = lift.State == LiftMotion.Phase.Closing ? stage.Door : 1f;
                    Stop(keepMarks:true);
                    cap = closing;
                }
                if (brain.Reserved && night.Requesting && (audio == null ||
                    rig == null && !SpiderDirector.SoundOnly(brain.Kind))) Warm(brain.Kind);
                lab.State = brain.Reserved && night.Requesting ? "Oczekiwanie" : "Poza kadrem";
                lab.Distance = -1;
                lab.Seen = false;
                return;
            }

            Warm(brain.Kind);
            playing = true;
            var viewer = eyes.transform.position;
            stage.Sample(brain,lab,lift,cabin.InverseTransformPoint(button.position),cabin,viewer,
                mirror ? mirror.VirtualEye : viewer,GameSettings.CalmFlicker);
            if (brain.Kind == TestEvent.SpiderPull && coat && stage.Body.LeftReach > 0f)
            {
                // Reach for the turning uniform. Taper sideways reach
                // when the shoulders are edge-on instead of swapping arms.
                var chest = coat.TransformPoint(0,1.36f,-.06f);
                var span = cabin.right * (.12f + .06f*Mathf.Abs(Vector3.Dot(coat.right,cabin.right)));
                stage.Body.LeftHand = chest + span;
                stage.Body.RightHand = chest - span;
            }
            props.Show(stage.Prop,brain.Origin);
            if (stage.Cuts > 0) props.Mark(night.Completed,stage.Cuts);
            if (stage.Lamp != 1f || dimmed)
            {
                fixture.Apply(stage.Lamp,false);
                dimmed = stage.Lamp != 1f;
            }
            bool visible = stage.Visible && stage.Door > 0f && stage.Opacity > .001f && rig != null && rig.Ready &&
                (stage.Body.Layer != CabinMirror.ReflectionOnly || available);
            if (visible && (!brain.Frozen || !shown))
            {
                rig.SetHandsOnly(stage.Prop == 55);
                rig.SetOpacity(stage.Opacity);
                rig.Sample(stage.Body);
                bool ground = stage.Body.Rotation * Vector3.up == cabin.up &&
                              stage.Body.Move != SpiderMove.Belly && stage.Opacity > .5f;
                if (ground) shadow.Track(rig.LeftAnkle,rig.RightAnkle,stage.Body.Layer);
                else shadow.Hide();
            }
            else if (!visible && shown) { rig.Hide(); shadow.Hide(); }
            shown = visible;
            Point = !visible ? stage.Body.Position : stage.Prop == 55 ? rig.RightHand : rig.Head;
            audio.Tick(brain.Preview ? TestEvent.None : brain.Kind,brain.Time,brain.Progress,stage.Body,rig,visible);
            lab.Distance = Vector3.Distance(viewer,Point);
            lab.Seen = visible && (stage.Body.Layer == CabinMirror.ReflectionOnly ?
                Sees(mirror.Reflect(Point),1f) : Sees(Point,Mathf.Min(lift.DoorOpen,stage.Door)));
            lab.State = brain.Preview ? "Podgląd" : brain.Frozen ? "Bez ruchu" : brain.State;
        }

        public void Stop(bool keepMarks = false)
        {
            if (!keepMarks) props.Mark(-1,0);
            if (dimmed) fixture.Apply(1f,false);
            props.Show(0);
            rig?.Hide();
            shadow?.Hide();
            audio?.Reset();
            audio?.StopPreview();
            cap = 1f;
            playing = shown = dimmed = audition = false;
            lab.Distance = -1f;
            lab.Seen = false;
            lab.State = "Poza kadrem";
        }

        public void Dispose()
        {
            Stop();
            rig?.Dispose();
            audio?.Dispose();
            shadow?.Dispose();
            props.Dispose();
        }
    }
}
