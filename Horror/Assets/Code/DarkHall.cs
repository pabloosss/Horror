using System;
using System.Collections.Generic;

namespace Winda
{
    // The lamps of the landing die one after another towards the lift. Then somebody
    // stands in the dark and is closer after every flash. This is only a clock.
    // HallEvents shows what it says, so LiftChecks can test it without a scene.
    public sealed class DarkHall
    {
        public enum Cue { Lamp, Flash, Step, Breath, Blackout, Tap }

        public const int Places = 5;
        const float FirstLamp = 1.3f, Blink = .36f;
        static readonly float[] Wait = { 1.7f, 1.2f, 1f, .9f };

        readonly List<float> outAt = new List<float>();
        readonly float[] arrive = new float[Places];
        readonly List<KeyValuePair<float, Cue>> cues = new List<KeyValuePair<float, Cue>>();
        float time, end;
        int heard;
        bool calm, closing;

        public bool Active { get; private set; }
        public float Duration => end + (calm ? 1.1f : .5f);
        // Lamps that are out, counted from the far end, and the strength of the others.
        public int LampsOut { get; private set; }
        public float Lamps { get; private set; } = 1f;
        // The lamps between the lift and the visitor come back for a moment.
        public bool Flash { get; private set; }
        // Where the visitor stands: 0 is the far end, 4 the door, -1 nowhere.
        public int Place { get; private set; } = -1;
        public float Eyes { get; private set; }
        public float Cabin { get; private set; } = 1f;
        // Sounds that start in the current step.
        public List<Cue> Sounds { get; } = new List<Cue>();

        // `reduceFlicker` replaces flashes with slow changes.
        public void Begin(int lamps, bool reduceFlicker = false)
        {
            Reset();
            calm = reduceFlicker;
            outAt.Clear();
            cues.Clear();
            float t = FirstLamp;
            for (int i = 0; i < Math.Max(1, lamps); ++i)
            {
                outAt.Add(t);
                cues.Add(new KeyValuePair<float, Cue>(t, Cue.Lamp));
                t += 1.15f - .6f * (lamps > 1 ? (float)i / (lamps - 1) : 0f);
            }
            arrive[0] = outAt[outAt.Count - 1] + 1.4f;
            for (int i = 1; i < Places; ++i)
            {
                arrive[i] = arrive[i - 1] + Wait[i - 1];
                cues.Add(new KeyValuePair<float, Cue>(arrive[i] - .30f, Cue.Flash));
                cues.Add(new KeyValuePair<float, Cue>(arrive[i], Cue.Step));
            }
            cues.Add(new KeyValuePair<float, Cue>(arrive[Places - 1] + .2f, Cue.Breath));
            end = arrive[Places - 1] + 1.9f;
            cues.Add(new KeyValuePair<float, Cue>(end, Cue.Blackout));
            Active = true;
        }

        public void Reset()
        {
            Active = closing = Flash = false;
            time = Eyes = 0f;
            heard = LampsOut = 0;
            Place = -1;
            Lamps = Cabin = 1f;
        }

        public void Tick(float dt, LiftMotion.Phase doors, float doorOpen)
        {
            Sounds.Clear();
            if (!Active || !(dt > 0f)) return;
            if (doors != LiftMotion.Phase.Open)
            {
                bool started = closing || LampsOut > 0;
                if (!started) { Reset(); return; }
                if (doors == LiftMotion.Phase.Closing)
                {
                    // The button was pressed. The visitor makes it to the door before it shuts.
                    closing = true;
                    Flash = false;
                    LampsOut = outAt.Count;
                    Lamps = 0f;
                    Cabin = Eyes = 1f;
                    Place = doorOpen > .72f ? Math.Max(Place, Places - 2) : Places - 1;
                    return;
                }
                Reset();
                Sounds.Add(Cue.Tap);
                return;
            }

            time += dt;
            if (time >= Duration) { Reset(); return; }
            Sample(time);
            for (; heard < cues.Count && cues[heard].Key <= time; ++heard) Sounds.Add(cues[heard].Value);
        }

        void Sample(float t)
        {
            int count = outAt.Count;
            Flash = false;
            LampsOut = 0;
            while (LampsOut < count && outAt[LampsOut] <= t) ++LampsOut;
            Lamps = LampsOut == count ? 0f : 1f;
            if (LampsOut < count && !calm)
            {
                // The next lamp stutters before it gives up.
                float left = outAt[LampsOut] - t;
                if (left < Blink && (left > .29f || left > .13f && left < .20f || left < .05f)) ++LampsOut;
                if (LampsOut == count) Lamps = 0f;
            }

            Place = -1;
            for (int i = 0; i < Places; ++i)
                if (t >= arrive[i]) Place = i;
            Eyes = Place < 0 ? 0f : Place > 0 ? 1f : Math.Min(1f, (t - arrive[0]) / .7f);
            for (int i = 1; i < Places; ++i)
            {
                float left = arrive[i] - t;
                if (left <= 0f || left > (calm ? .60f : .30f)) continue;
                // Light for a moment, then nothing, then the next step.
                float on = calm ? (float)Math.Sin(Math.PI * Math.Min(1f, (.60f - left) / .5f)) * .35f : left > .16f ? .75f : 0f;
                Lamps = Math.Max(0f, on);
                Flash = on > 0f;
                if (!Flash) Eyes = 0f;
            }

            Cabin = 1f;
            if (t < end) return;
            // The cabin goes dark. When it is bright again, the landing is as it was.
            Place = -1;
            Eyes = 0f;
            LampsOut = 0;
            Lamps = 1f;
            float u = (t - end) / (Duration - end);
            Cabin = calm ? .35f + .65f * Math.Abs(2f * u - 1f) : u < .82f ? .02f : 1f;
        }
    }
}
