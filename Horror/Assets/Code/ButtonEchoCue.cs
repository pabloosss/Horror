using System;

namespace Winda
{
    // One closed-door pause between fares. All offsets are measured on the
    // simulation clock so K pauses the performance, including the player's rhythm.
    public sealed class ButtonEchoCue
    {
        public const int Limit = 5;
        public const float Silence = 5f, Record = 1.65f, Walk = 2.4f, Answer = Walk + .28f;
        readonly double[] beats = new double[Limit];
        readonly int[] keys = new int[Limit];
        double elapsed;
        public bool Active { get; private set; }
        public int Destination { get; private set; }
        public int Count { get; private set; }
        public int Knocks { get; private set; }
        public float Time => (float)elapsed;
        public float Approach => Count == 0 ? 0f : (float)(elapsed - beats[0]);
        public int Steps => Approach < 18/30f ? 0 : Approach < 31/30f ? 1 :
            Approach < 51/30f ? 2 : Approach < 65/30f ? 3 : 4;
        public bool Accepting => Active && Count < Limit && (Count == 0 ? Time < Silence : Approach < Record);
        public int Button(int index) => keys[index];
        public float SinceClick => Count == 0 ? float.PositiveInfinity : (float)(elapsed - beats[Count-1]);
        public float SinceKnock => Knocks == 0 ? float.PositiveInfinity : (float)(elapsed - beats[Knocks-1]) - Answer;
        public float UntilKnock => Knocks >= Count ? float.PositiveInfinity : (float)(beats[Knocks] - elapsed) + Answer;
        public float Closing => Count == 0 ? Time - Silence : SinceClick - Answer - .82f;

        static float Ease(float value)
        {
            float t = Math.Min(1f,Math.Max(0f,value));
            return t*t*(3f-2f*t);
        }

        // First the safety latch moves. The two sets of doors then part in
        // unison. Even at full travel there is no gap wide enough to board.
        public float Gap
        {
            get
            {
                if (!Active) return 0f;
                float crack = .036f*Ease((Time-.18f)/.22f) + .133f*Ease((Time-.65f)/.88f);
                float shiver = .009f*(1f-Ease(SinceKnock/.13f));
                float part = .085f*Ease((Approach-1.42f)/.77f);
                return (crack + part + shiver) * (1f-Ease(Closing/(Count == 0 ? .8f : .32f)));
            }
        }

        internal void Begin(int fallback)
        {
            Destination = fallback;
            Knocks = Count = 0;
            elapsed = 0;
            Active = true;
        }

        internal bool Press(int floor, int current)
        {
            if (!Accepting || SinceClick < .16f) return false;
            if (floor != current) Destination = floor;
            keys[Count] = floor;
            beats[Count++] = elapsed;
            return true;
        }

        internal void Tick(float dt)
        {
            elapsed += Math.Max(0f,dt);
            while (Knocks < Count && elapsed >= beats[Knocks] + Answer) ++Knocks;
            if (Closing >= (Count == 0 ? 1.02f : .65f)) Active = false;
        }
    }
}
