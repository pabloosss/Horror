using System;

namespace Winda
{
    // One decision per passenger, not per renderer. All times are seconds on
    // the ride clock. The camera, hands, reflection and face consume one pose.
    sealed class MarianBehaviour
    {
        public const int Look = 7, Wipe = 8, Counter = 9, Strap = 10, Cancel = 11,
            Print = 12, Point = 13, Nod = 14, Mirror = 15, Inspect = 16, Shrug = 17, Doors = 18;

        static readonly float[] Seconds =
            { 0, 3.28f, 1.26f, 2.45f, 1.96f, 2.18f, 3.16f, 2.54f, 4.8f, 3.2f,
              3.4f, 3.8f, 5.9f, 2.95f, 1.28f, 2.48f, 2.81f, 2.78f, 2.61f };

        public struct Input
        {
            public float Time, Waiting, Pitch, Fatigue;
            public int Trip, Command;
            public MarianMood Mood;
            public bool Seen, AtMirror, CanNod, Busy, Leaving, Wrong, Selected;
        }

        public int Action { get; private set; }
        public bool Awaiting => pending > 0 && pendingManual;
        public bool Manual { get; private set; }
        public float Age { get; private set; }
        public float Weight { get; private set; }
        public int PrintNumber { get; private set; }
        int pending, last, before, previous, count;
        float start, due, clock, stopping, seen, away, mirror, nodAt, baseline, nodDue;
        bool answered, pointed, reflected, dipping, pendingManual, first;
        float nodPeak;
        int printCount;

        public void Begin(int trips)
        {
            if (trips == 0) last = before = previous = count = printCount = 0;
            CancelAction();
            seen = away = mirror = nodAt = -1;
            answered = pointed = reflected = dipping = false;
            nodDue = 0f;
            // Occasional completely uneventful short rides. The first test ride
            // still shows the characteristic single-handed camera inspection.
            first = trips == 0;
            due = first ? 3.98f : 5.7f + ((trips * 7) % 13);
        }

        public void CancelAction()
        {
            pendingManual = false;
            pending = Action = 0;
            start = stopping = clock = -1;
            Manual = false;
            Age = Weight = 0;
        }

        void Start(int action, float t, bool manual)
        {
            Action = action;
            Manual = manual;
            stopping = -1;
            start = t;
            Age = 0;
            Weight = 1;
            if (action == Print) PrintNumber = printCount++ % 2;
            if (action == Look || action == Nod) answered = true;
            if (action == Point) pointed = true;
            if (action == Mirror) reflected = true;
            previous = before;
            before = last;
            last = action;
            first = false;
        }

        int Choose(Input x)
        {
            if (first) return Inspect;
            // Rotate choices without consuming the random stream of the lift.
            int preferred = x.Fatigue > .74f ? 1 :
                x.Mood == MarianMood.Cheerful ? (x.Trip > 1 ? Print : Counter) :
                x.Mood == MarianMood.Thoughtful ? Wipe : x.Mood == MarianMood.Tired ? 6 :
                x.Mood == MarianMood.Nervous ? Strap : x.Mood == MarianMood.Irritated ? 2 : 3;
            int seed = count++ * 7 + 11 * x.Trip + 3 * (int)x.Mood;
            for (int i = 0; i < 16; ++i)
            {
                int id = i == 0 && (seed & 1) == 0 ? preferred : Options[(seed + i) % Options.Length];
                if (id == last || id == before || id == previous) continue;
                if (id == Print && (x.Trip < 2 || x.Mood == MarianMood.Irritated || x.Mood == MarianMood.Sad)) continue;
                if (id == 1 && x.Fatigue < .32f) continue;
                return id;
            }
            return Shrug;
        }

        static readonly int[] Options = { 5, Counter, 1, Wipe, 6, Inspect, 3, Strap, 2, Print, 4, Cancel, Doors, Shrug, 5 };

        // A brief downward mouse movement and return, not a held pitch, a
        // horizontal glance or an automatic F/R camera interpolation.
        bool Nodded(Input x, float dt)
        {
            float t = x.Time;
            if (!x.CanNod || x.AtMirror || dt > .18f || t < nodDue || (!dipping && !x.Seen))
            {
                dipping = false;
                baseline = x.Pitch;
                return false;
            }
            float delta = x.Pitch - baseline;
            if (!dipping)
            {
                if (delta < 2.4f)
                {
                    baseline += (x.Pitch - baseline) * Math.Min(1f, 6f * dt);
                    return false;
                }
                dipping = true;
                nodAt = t;
                nodPeak = 0;
            }
            nodPeak = Math.Max(nodPeak, delta);
            if (nodPeak > 19f || t - nodAt > .90f || delta < -5f)
            {
                dipping = false;
                baseline = x.Pitch;
            }
            else if (nodPeak >= 5f && delta <= 1.8f && x.Seen && t - nodAt >= .09f)
            {
                dipping = false;
                nodDue = t + 5.8f;
                return true;
            }
            return false;
        }

        public void Tick(Input x)
        {
            float t = x.Time;
            if (clock == t && x.Command == 0) return;
            float dt = clock < 0 ? 1f : Math.Max(0f, t - clock);
            clock = t;
            if (x.Command > 0 && x.Command <= Mirror) { pending = x.Command; pendingManual = true; }
            if (x.Selected || x.Leaving) pending = 0;
            bool nod = Nodded(x, dt);
            if (x.AtMirror)
            {
                if (mirror < 0f) mirror = t;
            }
            else { mirror = -1f; reflected = false; }
            if (x.Seen && !x.AtMirror)
            {
                if (seen < 0) seen = t;
                away = -1;
            }
            else
            {
                if (away < 0) away = t;
                if (t - away > .35f) answered = false;
                seen = -1;
            }
            if (x.Waiting <= 0f) pointed = false;

            if (Action != 0)
            {
                Age = t - start;
                bool interrupted = x.Leaving || x.Selected || pending > 0 || x.Busy ||
                    (!Manual && ((Action == Look && away >= 0f) || (Action == Mirror && !x.AtMirror) || nod));
                if (interrupted && stopping < 0) stopping = t;
                if (stopping >= 0)
                {
                    float f = Math.Min(1f, (t - stopping) / .32f);
                    Weight = 1f - f * f * (3f - 2f * f);
                }
                if (Age >= Seconds[Action] || Weight <= 0f)
                {
                    Action = 0;
                    Manual = false;
                    Weight = 0;
                    due = t + 12.4f + (x.Trip + last + count) % 7;
                }
            }

            if (nod && !Manual && pending == 0 && !x.Busy) { pending = Nod; pendingManual = false; }
            if (x.Busy || x.Leaving || x.Selected || Action != 0) return;
            if (pending > 0)
            {
                Start(pending, t, pendingManual);
                pending = 0;
            }
            else if (!pointed && x.Waiting > (x.Wrong ? 6.7f : 13.4f)) Start(Point, t, false);
            else if (!reflected && mirror >= 0f && t - mirror > .72f &&
                     (x.Trip + (int)x.Mood) % 3 != 2) Start(Mirror, t, false);
            else if (!answered && seen >= 0f && t - seen > 3.1f) Start(Look, t, false);
            else if (t >= due && !(x.Waiting >= 7.5f && x.Waiting < 13.5f && !x.Wrong))
                Start(Choose(x), t, false);
        }
    }
}
