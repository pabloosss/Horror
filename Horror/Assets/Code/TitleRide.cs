using UnityEngine;

namespace Winda
{
    // The empty lift behind the main menu. It stops at a floor, waits and rides on.
    sealed class TitleRide
    {
        const float Stay = 7.5f;
        readonly LiftMotion lift;
        readonly System.Random random;
        float stopped, time;
        // Percent of the stops where a painting comes alive behind the menu.
        const int PaintingChance = 35;

        public TitleRide(LiftMotion lift, System.Random random)
        {
            this.lift = lift;
            this.random = random;
        }

        public bool Waiting => lift.State == LiftMotion.Phase.Open;
        public Beat Landing { get; private set; }
        // The doors stay on the right, next to the buttons of the menu.
        public float Yaw => -43f + 1.7f * Mathf.Sin(time * .21f);
        public float Pitch => -2.2f + .8f * Mathf.Sin(time * .33f + 1f);

        public void Tick(float dt)
        {
            time += dt;
            lift.Tick(dt);
            if (!Waiting)
            {
                stopped = 0f;
                return;
            }
            if (stopped == 0f) Landing = random.Next(100) < PaintingChance ? Beat.Painting : Beat.Calm;
            stopped += dt;
            if (stopped < Stay) return;
            // Short rides, so that the next landing comes soon.
            int next = lift.Current;
            while (next == lift.Current)
                next = Mathf.Clamp(lift.Current + random.Next(-3, 4), 0, lift.Count - 1);
            lift.Select(next);
        }
    }
}
