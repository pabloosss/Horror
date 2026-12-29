using System;

namespace Winda
{
    // Sample the lift's motion clock. A pause, a second camera or a repeated
    // pose cannot advance the sequence or roll another event.
    public sealed class MirrorFlicker
    {
        readonly Random random = new Random();
        readonly float[] start = new float[4], end = new float[4], light = new float[4];
        int count;

        public bool Planned => count != 0;
        public int Pulse { get; private set; }
        public bool Visible => Pulse != 0;
        public bool Staring => Visible && Pulse == count;
        public float Brightness => Visible ? light[Pulse - 1] : 1f;

        float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

        // Only called for an accepted, occupied trip to the requested floor.
        // Keep this RNG independent of the roster, voice lines and mood.
        internal void Plan(LiftMotion lift, int chance)
        {
            Reset();
            float duration = lift.TravelDuration;
            if (chance <= 0 || duration < 1.8f || random.Next(100) >= chance) return;
            count = duration < 3.4f ? 3 : random.Next(3, 5);
            float length = 0f;
            for (int i = 0; i < count; ++i)
            {
                if (i > 0) length += Range(.34f, .52f);
                start[i] = length;
                bool last = i == count - 1;
                length += last ? Range(.54f, .71f) : Range(.10f, .14f) + .105f * i;
                end[i] = length;
                light[i] = last ? .40f : Range(.16f, .31f);
            }

            // A one-floor correction has only 2.05 s of travel. Leave both
            // ends clear and preserve a readable final stare on longer trips.
            float margin = Math.Min(.55f, duration * .14f);
            float scale = Math.Min(1f, (duration - 2f * margin) / length);
            float delay = Range(margin, duration - margin - length * scale);
            for (int i = 0; i < count; ++i)
            {
                start[i] = delay + start[i] * scale;
                end[i] = delay + end[i] * scale;
            }
        }

        internal void Sample(LiftMotion lift)
        {
            if (!Planned || lift.State == LiftMotion.Phase.Closing) return;
            float t = lift.MovingSeconds;
            if (lift.State != LiftMotion.Phase.Moving || t >= end[count - 1])
            {
                Reset();
                return;
            }
            Pulse = 0;
            for (int i = 0; i < count; ++i)
                if (t >= start[i] && t < end[i]) { Pulse = i + 1; break; }
        }

        internal void Reset() => Pulse = count = 0;
    }
}
