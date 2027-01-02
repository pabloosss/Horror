using UnityEngine;

namespace Winda
{
    // One source per hand. The sound stays at the grip even as the head swings forward.
    sealed class OdnozeAudio
    {
        readonly AudioSource[] hands = new AudioSource[4];
        readonly AudioSource breath, jawbone, spine;
        readonly AudioClip claw, teeth, inhale, rush, retreating;
        float nextGrip, nextBreath = .28f;
        bool open, struck, withdrew;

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
        }

        static void Play(AudioSource source, AudioClip clip, float gain, float pitch)
        {
            source.clip = clip;
            source.volume = gain;
            source.pitch = pitch;
            source.Play();
        }

        // Head and contact are in world coordinates. A step is one new grip, never a camera sample.
        public void Tick(float dt, Vector3 head, float jaw, float speed, int step, Vector3 claw,
                         bool strike, bool retreat)
        {
            if (dt <= 0f || AudioListener.pause) return;
            breath.transform.position = jawbone.transform.position = spine.transform.position = head;
            float effort = Mathf.Clamp01(speed * .25f);
            // Several paws can land a few milliseconds apart during the rush.
            // One distinct crack per cluster leaves room for the moving skull.
            nextGrip -= dt;
            if ((uint)step < hands.Length && nextGrip <= 0f)
            {
                var hand = hands[step];
                hand.transform.position = claw;
                Play(hand, this.claw, .28f + .11f * effort, .81f + .073f * step + .14f * effort);
                nextGrip = .09f;
            }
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
            if (nextBreath <= 0f)
            {
                Play(breath, inhale, .15f + .12f * jaw, .86f + .21f * jaw);
                nextBreath = 3.8f - .71f * jaw;
            }
        }

        public void Stop()
        {
            foreach (var hand in hands) if (hand) hand.Stop();
            if (breath) breath.Stop();
            if (jawbone) jawbone.Stop();
            if (spine) spine.Stop();
            open = struck = withdrew = false;
            nextGrip = 0f;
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
        }

        // Synthesise once per model. The same impacts repeat under Backspace without
        // consuming the night director's random sequence or creating clips on contact.
        enum Sound { Grip, Teeth, Inhale, Rush, Retreat }

        static AudioClip Make(string name, float length, Sound kind)
        {
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(length * rate)];
            var noise = new System.Random(2719 + (int)kind);
            float low = 0f, mid = 0f, bass = 0f, dc = 0f, peak = .001f;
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
                else if (kind == Sound.Inhale)
                {
                    float airFlow = Mathf.Sin(Mathf.PI * p) * (.79f + .16f * Mathf.Sin(17f * t) + .05f * Mathf.Sin(71f * t));
                    value = (body + (.14f + .44f * p) * grit + .09f * (air - mid)) * airFlow;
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
