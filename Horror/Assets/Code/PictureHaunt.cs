using System;

namespace Winda
{
    // A painting changes, lives for a while and is innocent again.
    // The frames come from Modele/Korytarze/zywe.py: 0 calm, 1-19 the change, 20-31 a loop.
    public sealed class PictureHaunt
    {
        public const int LastChange = 19, LoopStart = 20, LoopLength = 12;
        public const float Change = 2.2f, Back = .55f, Rate = 10f;
        // Nobody can notice the first part of the change.
        public const float Hidden = .35f * Change;

        float time, living, lean;

        public bool Active { get; private set; }
        public float Duration => Change + living + Back;
        public float Frame { get; private set; }
        public float Next { get; private set; }
        public float Alive { get; private set; }
        public float Swing { get; private set; }
        // True once, when the frame jerks on its hook.
        public bool Jerk { get; private set; }

        public void Begin(Random random)
        {
            time = 0f;
            living = 3.4f + 2.8f * (float)random.NextDouble();
            lean = (random.Next(2) == 0 ? -1f : 1f) * (2.2f + 1.8f * (float)random.NextDouble());
            Active = true;
            Sample(0f);
        }

        // How long the changed picture has been alive.
        public float Lived => Active ? Math.Max(0f, time - Change) : 0f;

        // Somebody else turns to look. The picture is innocent before he sees it.
        public void Leave()
        {
            if (Active && time > Change) living = Math.Min(living, time - Change);
        }

        public void Reset()
        {
            Active = Jerk = false;
            time = Frame = Next = Alive = Swing = 0f;
        }

        public void Tick(float dt)
        {
            Jerk = false;
            if (!Active || !(dt > 0f)) return;
            float before = time;
            time += dt;
            Jerk = before < Change * .62f && time >= Change * .62f;
            if (time >= Duration) Reset();
            else Sample(time);
        }

        static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        void Sample(float t)
        {
            if (t < Change)
            {
                float u = t / Change;
                Set(LastChange * u * u * (1.6f - .6f * u));
            }
            else if (t < Change + living)
            {
                float f = (t - Change) * Rate % LoopLength;
                Frame = Math.Min(LoopStart + f, LoopStart + LoopLength - .001f);
                Next = LoopStart + ((int)f + 1) % LoopLength;
            }
            else Set(LastChange * (1f - Smooth((t - Change - living) / Back)));

            float leaving = Smooth((t - Change - living) / Back);
            Alive = Smooth((t - Hidden) / (Change - Hidden)) * (1f - leaving);
            // The frame swings to one side, trembles and does not quite come back.
            float s = t - Change * .62f;
            float fall = s <= 0f ? 0f : 1f - (float)(Math.Exp(-3.2 * s) * Math.Cos(9.5 * s));
            float tremble = s <= 0f ? 0f : .22f * (float)Math.Sin(31.0 * t) * (1f - leaving);
            Swing = lean * fall * (1f - .72f * leaving) + tremble;
        }

        void Set(float frame)
        {
            Frame = Math.Max(0f, Math.Min(LastChange, frame));
            Next = Math.Min(LastChange, (int)Frame + 1);
        }
    }
}
