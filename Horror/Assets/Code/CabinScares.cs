using UnityEngine;

namespace Winda
{
    // Presentation only. Motion, Marian and the panel use the same RideScares
    // timeline even when Unity skips a frame or pauses between two beats.
    sealed class CabinScares
    {
        readonly CabinMirror mirror;
        readonly CabinFlicker fixture;
        readonly AudioSource[] emitters = new AudioSource[3];
        readonly AudioClip step, slam, breath, tap, latch, glass, click;
        readonly Vector3 pane, panel;
        static readonly Vector3 Doors = new Vector3(-.2f,1.3f,1.18f);
        static readonly Vector3 Behind = new Vector3(.35f,1.6f,-1.28f);
        int next, previousButton = -1;
        bool atBottom, returned;
        float previous, bump;
        TestEvent active;
        public float Shade { get; private set; }
        public float Tremor { get; private set; }

        public CabinScares(Transform cabin, CabinMirror mirror, CabinFlicker fixture, Transform key)
        {
            this.mirror = mirror;
            this.fixture = fixture;
            pane = mirror ? cabin.InverseTransformPoint(mirror.transform.position) : Behind;
            panel = cabin.InverseTransformPoint(key.position);
            step = Resources.Load<AudioClip>("Audio/heel");
            slam = Resources.Load<AudioClip>("Audio/slam");
            breath = Resources.Load<AudioClip>("Audio/breath");
            tap = Resources.Load<AudioClip>("Audio/door_tap");
            latch = Resources.Load<AudioClip>("Audio/latch");
            glass = Resources.Load<AudioClip>("Audio/glass");
            click = Resources.Load<AudioClip>("Audio/button");
            for (int i = 0; i < emitters.Length; ++i)
            {
                var source = new GameObject("Odgłosy kabiny " + i).AddComponent<AudioSource>();
                source.transform.SetParent(cabin, false);
                source.playOnAwake = false;
                source.spatialBlend = .94f;
                source.dopplerLevel = 0f;
                source.minDistance = 1.4f;
                source.maxDistance = 6f;
                emitters[i] = source;
            }
        }

        void Play(AudioClip clip, Vector3 at, float volume, float pitch = 1f)
        {
            if (!clip) return;
            var source = emitters[next];
            next = (next + 1) % emitters.Length;
            source.Stop();
            source.transform.localPosition = at;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        // Two dips to black mask the changes of position at .19 and .78.
        // In calm mode the fades take longer and the middle stays dim.
        static float Dip(float t, float cut, float width) =>
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.054f, width, Mathf.Abs(t - cut)));

        public void Tick(RideScares scare, LiftMotion lift)
        {
            if (!scare.Active)
            {
                if (active != TestEvent.None) Clear();
                return;
            }
            active = scare.Kind;
            float p = scare.Progress;
            bool Crossed(float at) => previous < at && p >= at;
            switch (active)
            {
                case TestEvent.RoofSteps:
                    if (Crossed(.08f)) Play(step,new Vector3(-.6f,2.54f,1f),.8f,.67f);
                    if (Crossed(.30f)) Play(step,new Vector3(.35f,2.54f,.31f),.93f,.74f);
                    if (Crossed(.54f)) Play(step,new Vector3(-.28f,2.54f,-.45f),1f,.62f);
                    if (Crossed(.76f)) Play(slam,new Vector3(.09f,2.54f,-1.07f),.68f,.83f);
                    float Impact(float at) => Mathf.Clamp01(1f - (p - at) * 13f) * (p >= at ? 1f : 0f);
                    float force = .26f*Impact(.08f) + .36f*Impact(.30f) + .43f*Impact(.54f) + Impact(.76f);
                    Tremor = (GameSettings.CalmFlicker ? .12f : .52f) * force * Mathf.Sin(48f * scare.Time);
                    fixture.Apply(1f - .21f * force, false);
                    break;
                case TestEvent.ExtraPassenger:
                    if (Crossed(.09f)) Play(step,pane,.63f,.78f);
                    if (Crossed(.57f)) Play(tap,pane,.53f,.72f);
                    if (mirror) mirror.SetHaunt(p,0f);
                    break;
                case TestEvent.Basement:
                    if (lift.DisplayFloor == -1 && lift.Direction == 0 && !atBottom)
                    {
                        atBottom = true;
                        bump = scare.Time;
                        Play(latch,Doors,.68f,.76f);
                        fixture.Apply(.46f,false);
                    }
                    if (atBottom && !returned)
                    {
                        float wait = scare.Time - bump;
                        float last = previous * lift.TravelDuration - bump;
                        if (last < .41f && wait >= .41f) Play(tap,Doors,.72f,.81f);
                        if (last < .83f && wait >= .83f) Play(tap,Doors,1f,.71f);
                        if (lift.Direction > 0) { returned = true; fixture.Apply(1f,false); }
                    }
                    break;
                case TestEvent.GlassBreath:
                    if (Crossed(.045f)) Play(breath,pane,.63f);
                    if (Crossed(.51f)) Play(tap,pane,.34f,.78f);
                    if (mirror) mirror.SetHaunt(0f,p);
                    break;
                case TestEvent.Blackout:
                    bool calm = GameSettings.CalmFlicker;
                    float width = calm ? .186f : .106f;
                    Shade = Mathf.Max(Dip(p,.19f,width), Dip(p,.78f,width));
                    if (calm && p > .19f && p < .78f) Shade = Mathf.Lerp(.32f,1f,Shade);
                    fixture.Apply(1f - Shade, Crossed(.11f) || Crossed(.70f));
                    if (Crossed(.23f)) Play(breath,Behind,.48f,1.1f);
                    break;
                case TestEvent.BehindYou:
                    if (Crossed(RideScares.SilenceAt)) Play(tap,Behind,.9f,.65f);
                    if (Crossed(.57f)) Play(breath,Behind,.47f,1.07f);
                    break;
                case TestEvent.MirrorDelay:
                    if (Crossed(.17f)) Play(glass,pane,.18f,.89f);
                    break;
                case TestEvent.RoguePanel:
                    int button = scare.FalseFloor;
                    if (button != previousButton) Play(click,panel,.52f,.83f + .06f*button);
                    previousButton = button;
                    break;
            }
            previous = p;
        }

        void Clear()
        {
            if (mirror) mirror.SetHaunt(0f,0f);
            if (active == TestEvent.RoofSteps || active == TestEvent.Blackout || active == TestEvent.Basement)
                fixture.Apply(1f,false);
            active = TestEvent.None;
            previous = Shade = Tremor = 0f;
            previousButton = -1;
            atBottom = returned = false;
        }

        public void Reset()
        {
            Clear();
            foreach (var source in emitters) if (source) source.Stop();
        }

        public void Dispose()
        {
            Reset();
            foreach (var source in emitters) if (source) Object.Destroy(source.gameObject);
        }
    }
}
