using UnityEngine;

namespace Winda
{
    // One mouth, one moving source behind the walls and independent impacts.
    // The operator hears only one actor, including in the reflection.
    sealed class SpiderAudio
    {
        enum Cue { Breath, Pant, Foot, Palm, Crack, Hiss, Teeth, Cough, Laugh, Shriek,
                   Wood, Metal, Glass, Slam, Knock, Button }

        public static readonly string[] Names =
        {
            "Spokojny oddech", "Szybki oddech", "Krok", "Uderzenie dłoni",
            "Trzask stawu", "Syk", "Szczękanie zębami", "Próba kaszlu",
            "Urwany śmiech", "Krzyk", "Pazury na drewnie", "Pazury na metalu",
            "Ślad na szkle", "Uderzenie o drzwi", "Pukanie", "Przycisk"
        };

        readonly AudioClip[] clips = new AudioClip[Names.Length];
        readonly Transform cabin;
        readonly AudioSource mouth, scrape, test;
        readonly AudioSource[] hits = new AudioSource[6];
        TestEvent previous;
        SpiderMove lastMove;
        bool seen;
        float lastTime = -1f, lastProgress, lastAction, nextBreath;
        int nextHit, contact;

        public SpiderAudio(Transform cabin)
        {
            this.cabin = cabin;
            mouth = Source("Oddech");
            scrape = Source("Szyb");
            test = Source("Próba dźwięku");
            test.spatialBlend = 0f;
            test.ignoreListenerPause = true;
            for (int i = 0; i < hits.Length; ++i) hits[i] = Source("Kontakt " + i);
            AudioSource Source(string part)
            {
                var source = new GameObject("Pająk — " + part).AddComponent<AudioSource>();
                source.transform.SetParent(cabin, false);
                source.playOnAwake = false;
                source.spatialBlend = .95f;
                source.minDistance = 1.8f;
                source.maxDistance = 18f;
                source.dopplerLevel = 0f;
                source.priority = 90;
                return source;
            }
            void Load(Cue cue, string path) => clips[(int)cue] = Resources.Load<AudioClip>("Audio/" + path);
            Load(Cue.Breath,"breath");
            Load(Cue.Pant,"breath");
            Load(Cue.Foot,"heel");
            Load(Cue.Palm,"pad");
            Load(Cue.Crack,"chitin");
            Load(Cue.Glass,"glass");
            Load(Cue.Slam,"slam");
            Load(Cue.Knock,"door_tap");
            Load(Cue.Button,"button");
            // Generate the creature's non-verbal sounds once, never on a step.
            for (Cue cue = Cue.Hiss; cue <= Cue.Metal; ++cue) clips[(int)cue] = Sound(cue);
        }

        // A damped click train, filtered friction or an irregular air pulse through
        // a constricted throat. Fixed seeds keep Backspace and the lab consistent.
        static AudioClip Sound(Cue cue)
        {
            int index = (int)cue;
            const int rate = 22050;
            float seconds = cue == Cue.Teeth ? .56f : cue == Cue.Cough ? .87f :
                cue == Cue.Laugh ? 1.1f : cue == Cue.Shriek ? 1.32f : 1.5f;
            float[] data = new float[Mathf.RoundToInt(rate * seconds)];
            var random = new System.Random(313 + index);
            float low = 0, slow = 0, phase = 0, peak = .001f;
            for (int i = 0; i < data.Length; ++i)
            {
                float t = (float)i / rate, p = t / seconds;
                float air = (float)random.NextDouble() * 2f - 1f;
                low += .32f * (air - low);
                slow += .06f * (low - slow);
                float rasp = low - slow, edge = air - low;
                float sound;
                if (cue == Cue.Hiss)
                    sound = (.55f * edge + rasp) * (.8f + .2f * Mathf.Sin(33f * t)) *
                            Mathf.Clamp01(14f * p) * (1f - p);
                else if (cue == Cue.Teeth)
                {
                    float age = t - (t >= .399f ? .399f : t >= .315f ? .315f :
                        t >= .163f ? .163f : t >= .068f ? .068f : 0f);
                    sound = Mathf.Exp(-96f * age) * (.55f * edge + Mathf.Sin(age * 15320f));
                }
                else if (cue == Cue.Wood || cue == Cue.Metal)
                {
                    bool metal = cue == Cue.Metal;
                    phase += (metal ? .41f : .087f) * (1f + .21f * Mathf.Sin(15f * t) + .47f * air);
                    sound = (rasp + .28f * Mathf.Sin(phase) + (metal ? .23f * edge : .9f * slow)) *
                        (.43f + .57f * Mathf.Abs(Mathf.Sin(21f*t + 1.6f*Mathf.Sin(6f*t))));
                }
                else
                {
                    bool cough = cue == Cue.Cough, laugh = cue == Cue.Laugh;
                    float pulse = cough ? Mathf.Clamp01(1f - 9f * Mathf.Abs(t - (t < .25f ? .12f : .42f))) :
                        laugh ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(24f*t + 1.2f*p*p)), 1.6f) :
                        Mathf.Clamp01(14f*p) * (1f - p*p);
                    float rateHz = cough ? 106f : laugh ? 128f + 106f*pulse :
                        144f + 310f * Mathf.Sin(3.1f * Mathf.Sqrt(p));
                    phase += (6.283185f / rate) * rateHz * (1f + .24f*air + .12f*Mathf.Sin(66f*t));
                    float throat = Mathf.Sin(phase + .63f * Mathf.Sin(phase * 2.71f));
                    sound = (throat * .48f + .13f * Mathf.Sin(.5f*phase) + 1.15f * rasp) * pulse;
                }
                data[i] = sound * Mathf.Min(1f,t * 260f) * Mathf.Clamp01((seconds - t) * 6f);
                peak = Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for (int i = 0; i < data.Length; ++i) data[i] *= .79f / peak;
            var clip = AudioClip.Create(Names[index], data.Length, 1, rate, false);
            clip.SetData(data,0);
            return clip;
        }

        void Play(AudioSource source, Cue cue, Vector3 at, float volume, float pitch = 1f)
        {
            AudioClip clip = clips[(int)cue];
            if (!clip) return;
            source.Stop();
            source.transform.position = at;
            source.pitch = cue == Cue.Pant ? pitch * 1.56f : pitch;
            source.volume = volume;
            source.clip = clip;
            source.Play();
        }

        void Hit(Cue cue, Vector3 at, float volume, float pitch = 1f)
        {
            Play(hits[nextHit], cue, at, volume, pitch);
            nextHit = (nextHit + 1) % hits.Length;
        }

        public void Preview(int index)
        {
            if ((uint)index < Names.Length) Play(test,(Cue)index,cabin.position,.54f);
        }

        public void StopPreview() { if (test) test.Stop(); }

        public void Tick(TestEvent id, float elapsed, float progress, in SpiderPose pose, SpiderRig rig, bool visible)
        {
            if (AudioListener.pause) return;
            if (id != previous || elapsed < lastTime) Reset();
            previous = id;
            int number = (int)id;
            bool live = visible && rig != null && rig.Ready;
            Vector3 body = live ? rig.Head : pose.Position;
            bool Cross(float at) => lastProgress < at && progress >= at;
            // Purely acoustic events use a continuously moving emitter, not the
            // hidden rig's previous coordinates. Impacts stay where they landed.
            switch (number)
            {
                case 46:
                    if (Cross(.15f)) Hit(Cue.Metal,pose.Position,.37f,.8f);
                    if (Cross(.82f)) Hit(Cue.Slam,pose.Position,.68f,.89f);
                    break;
                case 53:
                    if (Cross(.16f) || Cross(.46f) || Cross(.76f)) Hit(Cue.Teeth,body,.3f + .31f * progress);
                    break;
                case 61:
                    scrape.transform.position = pose.Position;
                    if (lastTime < 0f || Cross(.34f) || Cross(.67f))
                        Play(scrape,Cue.Metal,pose.Position,.34f,.83f + .29f*progress);
                    break;
                case 65:
                    if (lastTime < 0f || (int)(elapsed * 5.2f) != (int)(lastTime * 5.2f))
                        Hit(Cue.Foot,pose.Position,.62f,.72f + .2f*progress);
                    break;
                case 66:
                    if (Cross(.07f) || Cross(.21f) || Cross(.34f) || Cross(.45f) || Cross(.57f))
                        Hit(Cue.Foot,pose.Position,.55f + .4f * progress,.82f);
                    if (Cross(.86f)) Hit(Cue.Foot,pose.Position,.92f,.63f);
                    break;
                case 67:
                    if (Cross(.13f) || Cross(.24f) || Cross(.63f))
                        Hit(Cue.Knock,cabin.TransformPoint(-.22f,1.42f,1.36f),.86f,.78f + .2f * progress);
                    break;
                case 71:
                    if (lastTime < 1f && elapsed >= 1f) Hit(Cue.Crack,body,.43f,.74f);
                    break;
                case 74:
                    if (lastTime < 2.75f && elapsed >= 2.75f) Hit(Cue.Palm,body,.91f,.8f);
                    if (lastTime < 3.45f && elapsed >= 3.45f) Hit(Cue.Wood,pose.Position,.52f,.86f);
                    break;
            }
            bool entering = !seen || pose.Move != lastMove ||
                id == TestEvent.None && progress < lastProgress;
            if (live)
            {
                var move = pose.Move;
                mouth.transform.position = body;
                bool fast = move == SpiderMove.Sprint || move == SpiderMove.Scuttle || move == SpiderMove.Climb;
                bool silent = move == SpiderMove.Dead || move == SpiderMove.Freeze || move == SpiderMove.Crouch;
                if (silent && entering) mouth.Stop();
                if (!silent && (fast && entering || elapsed >= nextBreath && !mouth.isPlaying))
                {
                    nextBreath = elapsed + (fast ? 1.95f : 3.6f);
                    Play(mouth,fast ? Cue.Pant : Cue.Breath,body,.16f + .25f * pose.Intensity,.87f + .18f * pose.Intensity);
                }
                int step = SpiderRig.StepIndex(move,pose.Distance);
                if (!entering && step != contact)
                {
                    bool left = ((step < contact ? contact : step) & 1) == 0;
                    float power = fast ? .83f : move == SpiderMove.Stalk || move == SpiderMove.Belly ? .28f : .54f;
                    Hit(Cue.Foot,left ? rig.LeftFoot : rig.RightFoot,power,left ? .73f : .81f);
                    if (SpiderRig.Crawling(move))
                        Hit(Cue.Palm,left ? rig.RightHand : rig.LeftHand,.82f * power,left ? 1f : .88f);
                }
                contact = step;
                // Door contacts and the cut to the mirror have their own cues.
                if (id != TestEvent.SpiderKnock && !(id == TestEvent.SpiderTooLate && move == SpiderMove.Straighten))
                    Action(pose,rig,entering);
            }
            else if (seen) mouth.Stop();
            seen = live;
            lastTime = elapsed;
            lastProgress = progress;
            lastAction = pose.Progress;
            lastMove = pose.Move;
        }

        void Action(in SpiderPose pose, SpiderRig rig, bool start)
        {
            float p = pose.Progress;
            bool Reached(float mark) => p >= mark && (start || lastAction < mark);
            var head = rig.Head;
            switch (pose.Move)
            {
                case SpiderMove.SnapNeck:
                    if (Reached(.32f)) Hit(Cue.Crack,head,.51f,1.24f);
                    break;
                case SpiderMove.Jerk: case SpiderMove.Twitch:
                case SpiderMove.Rise: case SpiderMove.Straighten: case SpiderMove.Bow:
                    if (start) Hit(Cue.Crack,head,.37f,.76f);
                    break;
                case SpiderMove.Scratch: case SpiderMove.Scrape:
                    if (start) Hit(Cue.Wood,rig.RightHand,.33f);
                    break;
                case SpiderMove.Headbutt: case SpiderMove.Slam:
                    if (Reached(.43f)) Hit(Cue.Slam,head,.75f,.91f);
                    break;
                case SpiderMove.PressButton:
                    if (Reached(.49f)) Hit(Cue.Button,rig.RightHand,.84f);
                    break;
                case SpiderMove.TouchGlass: case SpiderMove.FaceGlass:
                    if (Reached(.36f)) Hit(Cue.Glass,pose.Move == SpiderMove.TouchGlass ? rig.RightHand : head,.35f);
                    break;
                case SpiderMove.Fingers: case SpiderMove.Clench: case SpiderMove.Moustache:
                case SpiderMove.CoverEyes: case SpiderMove.GripFrame:
                    if (start) Hit(Cue.Teeth,rig.RightHand,.37f,.87f);
                    break;
                case SpiderMove.Drop: case SpiderMove.Stumble:
                    if (Reached(pose.Move == SpiderMove.Drop ? .76f : .44f)) Hit(Cue.Slam,rig.LeftFoot,.45f,.73f);
                    break;
                case SpiderMove.Cough:
                    if (Reached(.18f)) Play(mouth,Cue.Cough,head,.38f);
                    break;
                case SpiderMove.Coat: case SpiderMove.Nod: case SpiderMove.Feint:
                    if (start) Play(mouth,Cue.Laugh,head,.27f,.76f);
                    break;
                case SpiderMove.Pounce: case SpiderMove.Lunge:
                    if (start) Play(mouth,Cue.Shriek,head,.55f);
                    break;
                case SpiderMove.Recoil: case SpiderMove.Claw: case SpiderMove.Grab:
                case SpiderMove.Peek: case SpiderMove.Sniff:
                    if (start) Hit(Cue.Hiss,head,.39f,.9f);
                    break;
            }
        }

        public void Reset()
        {
            seen = false;
            lastTime = lastAction = lastProgress = -1f;
            nextBreath = 0f;
            nextHit = 0;
            if (mouth) mouth.Stop();
            if (scrape) scrape.Stop();
            foreach (var hit in hits) if (hit) hit.Stop();
            StopPreview();
        }

        public void Dispose()
        {
            Reset();
            if (test) Object.Destroy(test.gameObject);
            if (mouth) Object.Destroy(mouth.gameObject);
            if (scrape) Object.Destroy(scrape.gameObject);
            foreach (var hit in hits) if (hit) Object.Destroy(hit.gameObject);
            for (Cue cue = Cue.Hiss; cue <= Cue.Metal; ++cue)
                if (clips[(int)cue]) Object.Destroy(clips[(int)cue]);
        }
    }
}
