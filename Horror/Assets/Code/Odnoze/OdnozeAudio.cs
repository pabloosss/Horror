using UnityEngine;

namespace Winda
{
    // One source per hand. The sound stays at the grip even as the head swings forward.
    sealed class OdnozeAudio
    {
        readonly AudioSource[] hands = new AudioSource[4];
        readonly AudioSource breath, jawbone, spine;
        readonly AudioClip claw, teeth, inhale, rush, retreating, crack, scrape, choke;
        float nextGrip, nextBreath = .28f, previous, clickDelay;
        bool open, struck, withdrew, tracking;
        int breaths;

        public OdnozeAudio(Transform cabin)
        {
            AudioSource Source(string part)
            {
                var source = new GameObject("Odnóże — " + part).AddComponent<AudioSource>();
                source.transform.SetParent(cabin, false);
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 2.2f;
                source.maxDistance = 22f;
                source.dopplerLevel = 0f;
                return source;
            }
            for (int i = 0; i < hands.Length; ++i) hands[i] = Source("Pazury " + i);
            breath = Source("Oddech");
            jawbone = Source("Zęby");
            spine = Source("Kręgosłup");
            claw = Make("Chwyt", .23f, Sound.Grip);
            teeth = Make("Rozwarcie", .34f, Sound.Teeth);
            inhale = Make("Wdech", 1.45f, Sound.Inhale);
            rush = Make("Skok", .50f, Sound.Rush);
            retreating = Make("Odskok", .67f, Sound.Retreat);
            crack = Make("Kręgi", .31f, Sound.Crack);
            scrape = Make("Blacha", .86f, Sound.Scrape);
            choke = Make("Zachłyśnięcie", .81f, Sound.Choke);
        }

        static void Play(AudioSource source, AudioClip clip, float gain, float pitch)
        {
            source.clip = clip;
            source.volume = gain;
            source.pitch = pitch;
            source.Play();
        }

        // Use crossings, not exact times. A stalled gaze or a slow frame must
        // neither repeat a snap nor skip the moment when the doors give way.
        bool Special(TestEvent kind, float p, float speed, float dt)
        {
            float last = previous;
            previous = p;
            bool Cross(float at) => last < at && p >= at;
            switch (kind)
            {
                case TestEvent.OdnozeCeiling:
                    if (Cross(.322f)) Play(spine, crack, .19f, .8f);
                    break;
                case TestEvent.OdnozeRush:
                    if (Cross(.218f)) Play(spine, crack, .26f, 1.16f);
                    break;
                case TestEvent.OdnozeDead:
                    if (p < .46f) return true;
                    if (Cross(.46f)) Play(spine, crack, .57f, .89f);
                    break;
                case TestEvent.OdnozePry:
                    // This sound comes from the steel, even when the head recoils.
                    spine.transform.localPosition = new Vector3(-.22f, 1.6f, 1.36f);
                    if (Cross(.31f)) Play(spine, scrape, .44f, 1f);
                    if (Cross(.45f)) Play(breath, choke, .22f, 1.18f);
                    if (Cross(.75f)) Play(jawbone, crack, .4f, 1.13f);
                    return true;
                case TestEvent.OdnozeDrop:
                    // The click remains at the lintel when the head darts down.
                    // Borrow the upper grip source so the lunge cannot cut it off.
                    if (Cross(.13f) || Cross(.4f))
                    {
                        hands[0].transform.localPosition = new Vector3(-.22f, 2.45f, .85f);
                        if (p < .4f) Play(hands[0], claw, .13f, .72f);
                        else Play(hands[0], crack, .43f, .76f);
                    }
                    if (p < .4f) return true;
                    break;
                case TestEvent.OdnozeFlee:
                    // A false retreat never uses up the actual escape cue.
                    if (Cross(.17f)) Play(spine, retreating, .24f, 1.14f);
                    if (Cross(.36f))
                    {
                        Silence();
                        open = false;
                        nextBreath = 2.2f;
                    }
                    if (p >= .36f && p < .55f) return true;
                    break;
                case TestEvent.OdnozeMirror:
                    // Keep the sound close and quiet in the small metal car.
                    if (Cross(.22f)) Play(breath, inhale, .17f, .92f);
                    if (Cross(.59f)) Play(jawbone, teeth, .23f, .76f);
                    return true;
                case TestEvent.OdnozeWatcher:
                    // A neck click on a new tracking movement, never on every
                    // frame while the player pans or the ribs are breathing.
                    clickDelay -= dt;
                    if (speed < .14f) tracking = false;
                    if (p > .22f && p < .78f && !tracking && speed > .39f && clickDelay <= 0f)
                    {
                        tracking = true;
                        clickDelay = .63f;
                        Play(spine, crack, .19f, .93f + .27f * Mathf.Clamp01(speed));
                    }
                    break;
            }
            return false;
        }

        // Head and contact are in world coordinates. A step is one new grip, never a camera sample.
        public void Tick(float dt, Vector3 head, float jaw, float speed, int step, Vector3 claw,
                         bool strike, bool retreat, TestEvent kind, float p)
        {
            if (dt <= 0f || AudioListener.pause) return;
            breath.transform.position = jawbone.transform.position = spine.transform.position = head;
            if (Special(kind, p, speed, dt)) return;
            bool fleeing = kind == TestEvent.OdnozeFlee && p < .55f;
            // Let the last claws die out before the silent interval.
            if (fleeing && p >= .326f) return;
            float effort = Mathf.Clamp01(speed * .25f);
            // Several paws can land a few milliseconds apart during the rush.
            // One distinct crack per cluster leaves room for the moving skull.
            nextGrip -= dt;
            if ((uint)step < hands.Length && nextGrip <= 0f && p < .947f)
            {
                var hand = hands[step];
                hand.transform.position = claw;
                float pressure = retreat || fleeing ? .65f : 1f;
                Play(hand, this.claw, (.28f + .11f * effort) * pressure, .81f + .073f * step + .14f * effort);
                // Each clip already contains three staggered nail impacts.
                nextGrip = .17f - .04f * effort + .012f * step;
            }
            if (fleeing) return;
            if (strike && !struck)
            {
                struck = true;
                breath.Stop();
                Play(spine, rush, .64f, 1f);
                nextBreath = .56f;
            }
            if (retreat && !withdrew)
            {
                withdrew = true;
                breath.Stop();
                Play(spine, retreating, .37f, .90f);
            }
            if (withdrew) return;

            // Hysteresis keeps a trembling jaw from playing the teeth at every frame.
            if (jaw < .14f) open = false;
            if (!open && jaw >= .3f)
            {
                open = true;
                Play(jawbone, teeth, struck ? .48f : .31f, struck ? .88f : 1.09f);
            }
            nextBreath -= dt;
            bool held = kind == TestEvent.OdnozeBlind && p > .55f && !struck;
            if (nextBreath <= 0f && !held)
            {
                bool strangled = struck || (breaths == 0 && kind == TestEvent.OdnozeDead) || breaths % 3 == 2;
                Play(breath, strangled ? choke : inhale, .15f + .12f * jaw, .86f + .21f * jaw);
                nextBreath = (strangled ? 4.3f : breaths % 2 == 0 ? 3.8f : 3.34f) - .71f * jaw;
                ++breaths;
            }
        }

        void Silence()
        {
            foreach (var hand in hands) if (hand) hand.Stop();
            if (breath) breath.Stop();
            if (jawbone) jawbone.Stop();
            if (spine) spine.Stop();
        }

        public void Stop()
        {
            Silence();
            open = struck = withdrew = tracking = false;
            nextGrip = previous = clickDelay = 0f;
            breaths = 0;
            nextBreath = .28f;
        }

        public void Dispose()
        {
            Stop();
            foreach (var hand in hands) if (hand) Object.Destroy(hand.gameObject);
            if (breath) Object.Destroy(breath.gameObject);
            if (jawbone) Object.Destroy(jawbone.gameObject);
            if (spine) Object.Destroy(spine.gameObject);
            Object.Destroy(claw);
            Object.Destroy(teeth);
            Object.Destroy(inhale);
            Object.Destroy(rush);
            Object.Destroy(retreating);
            Object.Destroy(crack);
            Object.Destroy(scrape);
            Object.Destroy(choke);
        }

        // Synthesise once per model. The same impacts repeat under Backspace without
        // consuming the night director's random sequence or creating clips on contact.
        enum Sound { Grip, Teeth, Inhale, Rush, Retreat, Crack, Scrape, Choke }

        static AudioClip Make(string name, float length, Sound kind)
        {
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(length * rate)];
            var noise = new System.Random(2719 + (int)kind);
            float low = 0f, mid = 0f, bass = 0f, dc = 0f, peak = .001f, phase = 0f;
            for (int i = 0; i < samples.Length; ++i)
            {
                float t = (float)i / rate, p = t / length;
                float air = 2f * (float)noise.NextDouble() - 1f;
                mid += .44f * (air - mid);
                low += .105f * (mid - low);
                bass += .031f * (low - bass);
                float grit = mid - low, body = low - bass, value;
                if (kind == Sound.Grip || kind == Sound.Teeth)
                {
                    // A joint snapping under load, then the shorter taps of individual nails.
                    // Teeth separate in a slower, irregular sequence with a harder edge.
                    bool nail = kind == Sound.Grip;
                    float age = nail ? t - (t >= .089f ? .089f : t >= .036f ? .036f : 0f) :
                        t - (t >= .231f ? .231f : t >= .155f ? .155f : t >= .051f ? .051f : 0f);
                    float click = Mathf.Sin(age * (nail ? 7120f : 14700f)) * .39f + .7f * grit;
                    float knock = Mathf.Sin(t * (nail ? 1620f : 2840f)) * .56f + 2f * body;
                    value = click * Mathf.Exp(-120f * age) + knock * Mathf.Exp(-42f * t);
                }
                else if (kind == Sound.Crack)
                {
                    // Three short fractures at different depths followed by a hollow thud.
                    float age = t - (t > .103f ? .103f : t > .028f ? .028f : 0f);
                    float pop = Mathf.Exp(-96f * age) * (grit + .4f * (air - mid) + 2.9f * body);
                    float thud = Mathf.Exp(-27f * t) * (3f * bass + .66f * Mathf.Sin(t * (1020f - 2880f * t)));
                    value = pop * (1f - 4f * (t - age)) + thud;
                }
                else if (kind == Sound.Scrape)
                {
                    // Grip on steel, stick-slip friction and two inharmonic panel resonances.
                    float pressure = Mathf.Sin(Mathf.PI * p);
                    float drag = Mathf.Abs(Mathf.Sin(38f * t + 3f * Mathf.Sin(11f * t)));
                    phase += .24f * (1f + .51f * pressure + .16f * drag + .28f * air);
                    float metal = Mathf.Sin(phase) + .48f * Mathf.Sin(2.71f * phase);
                    value = (2.1f * body + 3f * bass) * Mathf.Exp(-20f * t) +
                        (grit + 1.5f * body + .23f * metal) * pressure * (.32f + .68f * drag);
                }
                else if (kind == Sound.Inhale || kind == Sound.Choke)
                {
                    // A constricting glottis interrupts the air. Two shorter
                    // gulps follow a lunge, with a damp click at each closure.
                    bool gulp = kind == Sound.Choke;
                    float flow = gulp ? Mathf.Clamp01(1f - 4.9f * Mathf.Abs(t - (t < .39f ? .16f : .57f))) :
                        Mathf.Sin(Mathf.PI * p) * (.82f + .18f * Mathf.Sin(17f * t));
                    phase += .016f * (1f + .31f * flow + .22f * Mathf.Sin(41f * t) + .35f * air);
                    float pulse = Mathf.Max(0f, Mathf.Sin(phase + .63f * Mathf.Sin(2.39f * phase)));
                    float rasp = (body + (.18f + .36f * p) * grit + .06f * (air - mid)) * (.56f + .55f * pulse);
                    float wet = pulse * pulse * (bass + .16f * Mathf.Sin(phase * 5.38f));
                    value = flow * (rasp + wet * (gulp ? 1.7f : .62f));
                }
                else
                {
                    // A blast of air and the low impact of the neck extending. On retreat
                    // the impact comes first, and the air fades as the head moves away.
                    float sweep = kind == Sound.Rush ? Mathf.Sin(p * Mathf.PI) : 1f - p;
                    float age = t - (kind == Sound.Rush ? .24f : 0f);
                    float snap = age < 0f ? 0f : Mathf.Exp(-24f * age) * (Mathf.Sin(660f * age) + .46f * grit);
                    value = (4f * bass + body + .24f * grit) * sweep + .87f * snap;
                }
                dc += .008f * (value - dc);
                samples[i] = (value - dc) * Mathf.Clamp01(t * 500f) * Mathf.Clamp01((length - t) * 28f);
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            float gain = .78f / peak;
            for (int i = 0; i < samples.Length; ++i) samples[i] *= gain;
            var clip = AudioClip.Create("Odnóże — " + name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
