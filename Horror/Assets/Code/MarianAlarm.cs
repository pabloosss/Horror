using System;
using UnityEngine;

namespace Winda
{
    // What frightens him: the failing lamp of the cabin, the landing that goes dark
    // behind his back, a knock on the closed doors. It only remembers when each of them
    // happened. The pose is again a function of the ride clock.
    sealed class MarianAlarm
    {
        // A jolt of the whole body, looks at the lamp, over the shoulder and at the
        // operator, wide eyes and the breath he lets out when it is over.
        public struct Fright
        {
            public float jolt, lamp, back, look, fear, relief;
        }

        const float Never = -99f;
        readonly (float at, float force)[] jolts = new (float, float)[4];
        int jolt, lamps, place;
        float first, last, dark, gone, black, shut, knock;
        bool lit, night, told;

        public MarianAlarm() => Reset();

        public void Reset()
        {
            for (int i = 0; i < jolts.Length; ++i) jolts[i] = (Never, 0f);
            first = last = Never;
            lit = night = false;
            told = true;
            Forget();
        }

        void Forget()
        {
            dark = gone = black = shut = knock = Never;
            lamps = 0;
            place = -1;
        }

        void Jolt(float t, float force) => jolts[jolt++ % jolts.Length] = (t, force);

        // True in the frame when something new happens.
        public bool Tick(float t, MirrorFlicker flicker, Omen omen, LiftMotion.Phase doors)
        {
            bool started = false;
            if (flicker.Visible && !lit)
            {
                if (t - last > 3f)
                {
                    first = t;
                    started = true;
                    told = false;
                }
                last = t;
                Jolt(t, started ? 1.2f : flicker.Staring ? .9f : .6f);
            }
            lit = flicker.Visible;

            if (omen.Dark)
            {
                if (!night) Forget();
                if (omen.LampsOut > lamps)
                {
                    if (dark < 0f) { dark = t; started = true; told = false; }
                    lamps = omen.LampsOut;
                    Jolt(t, .3f);
                }
                // Every flash brings the steps closer.
                if (omen.Place > place)
                {
                    if (gone < 0f) gone = t;
                    else Jolt(t, .3f + .1f * omen.Place);
                    place = omen.Place;
                }
                if (omen.Blackout && black < 0f) { black = t; Jolt(t, 1.3f); }
                if (doors == LiftMotion.Phase.Closing && shut < 0f) shut = t;
            }
            else if (night && shut >= 0f)
            {
                knock = t;
                Jolt(t, 1.2f);
            }
            night = omen.Dark;
            return started;
        }

        static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Pulse(float t, float a, float b, float c, float d) => Ease(t, a, b) * (1f - Ease(t, c, d));

        public bool Busy(float t) => t - last < 3.8f ||
            dark >= 0f && (black >= 0f ? t - black < 4.6f : knock >= 0f ? t - knock < 3.4f : night);

        // Once after each fright: time to wipe the sweat off his forehead.
        public bool Over(float t)
        {
            if (told || Busy(t)) return false;
            return told = true;
        }

        public Fright At(float t)
        {
            var f = new Fright();
            foreach (var (at, force) in jolts) f.jolt = Mathf.Max(f.jolt, force * Pulse(t - at, 0f, .10f, .18f, .72f));
            if (t - last < 4f)
            {
                float a = t - first, b = t - last;
                f.lamp = Ease(a, .18f, .62f) * (1f - Ease(b, .8f, 1.45f));
                f.look = .92f * Pulse(b, 1.1f, 1.75f, 2.8f, 3.6f);
                f.fear = .7f * Ease(a, .02f, .2f) * (1f - Ease(b, 1.5f, 3.6f));
            }
            if (dark < 0f) return f;

            // First a glance at the landing, then at the operator: did you see that?
            float d = t - dark, g = gone < 0f ? -1f : t - gone, ending = Mathf.Max(black, knock), e = ending < 0f ? -1f : t - ending;
            float hush = 1f - Ease(g, 0f, .4f), after = 1f - Ease(e, 0f, .4f);
            // The next event calls his eyes to the same landing, so they stay there.
            f.back = Mathf.Max(f.back, (1f - Ease(g, .5f, .9f)) * after * Pulse(d, .3f, 1.05f, 2.3f, 3.1f));
            f.look = Mathf.Max(f.look, hush * after * .9f * Pulse(d, 2.9f, 3.5f, 4.8f, 5.6f));
            f.fear = Mathf.Max(f.fear, .35f * Ease(d, .2f, .8f) * (1f - Ease(e, 1.4f, 3.6f)));
            if (gone >= 0f)
            {
                // Once he has seen the eyes he does not dare to turn round again.
                f.back = Mathf.Max(f.back, after * Pulse(g, .15f, .85f, 1.65f, 2.3f));
                f.look = Mathf.Max(f.look, Ease(g, 1.95f, 2.6f) * (1f - Ease(e, 1.2f, 1.9f)));
                f.fear = Mathf.Max(f.fear, Ease(g, .9f, 2.2f) * (1f - Ease(e, 1.4f, 3.6f)));
            }
            if (shut >= 0f)
            {
                float s = t - shut;
                f.back = Mathf.Max(f.back, Pulse(s, .05f, .68f, 1.0f, 1.65f));
                f.look *= 1f - Pulse(s, .05f, .55f, 1.05f, 1.65f);
                f.fear = Mathf.Max(f.fear, .8f * Ease(s, 0f, .4f) * (1f - Ease(e, 1.4f, 3.4f)));
            }
            if (e >= 0f)
            {
                f.look = Mathf.Max(f.look, .9f * Pulse(e, .5f, 1f, 1.4f, 2f));
                f.back = Mathf.Max(f.back, Pulse(e, 1.7f, 2.4f, 3.0f, 3.8f));
                f.relief = Pulse(e, 2.9f, 3.6f, 3.8f, 4.6f);
            }
            return f;
        }
    }
}
