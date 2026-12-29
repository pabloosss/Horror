using UnityEngine;

namespace Winda
{
    // Keep the glance in sync with the raised arm.
    public sealed class WatchGesture
    {
        public float Arm { get; private set; }
        public float Glance { get; private set; }
        public bool Playing { get; private set; }
        float elapsed, lowerAt;
        bool cancelling;

        public void Start(float hold)
        {
            if (Playing) return;
            Playing = true;
            cancelling = false;
            elapsed = 0f;
            lowerAt = 1.05f + Mathf.Max(0f, hold);
        }

        public void Tick(float dt, bool interrupted)
        {
            if (!Playing || dt <= 0f) return;
            cancelling |= interrupted;
            if (cancelling)
            {
                // Lower the arm before stepping out at the destination.
                Arm = Mathf.MoveTowards(Arm, 0f, dt / .73f);
                Glance = Mathf.MoveTowards(Glance, 0f, dt / .51f);
                Playing = Arm > 0f || Glance > 0f;
                return;
            }
            elapsed += dt;
            Arm = Weight(0f, 1.05f, lowerAt, .94f);
            Glance = Weight(.16f, .8f, lowerAt - .11f, .72f);
            Playing = elapsed < lowerAt + 1.02f;
            if (!Playing) Arm = Glance = 0f;
        }

        float Weight(float delay, float rise, float release, float fall) =>
            Mathf.SmoothStep(0f, 1f, (elapsed - delay) / rise) *
            Mathf.SmoothStep(1f, 0f, (elapsed - release) / fall);
    }
}
