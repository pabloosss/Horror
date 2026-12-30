using System;

namespace Winda
{
    // One director per shift. The sound, passenger and both cameras sample the
    // same clock. A missed frame cannot add a pulse or advance a second timer.
    public sealed class RideScares
    {
        public const int Count = (int)TestEvent.RoguePanel - (int)TestEvent.RoofSteps + 1;
        public const float SilenceAt = .43f;
        const float PanelHold = 3.1f;
        readonly Random random;
        TestEvent previous, older;
        int quietTrips;
        float start, duration;

        public RideScares(Random random) => this.random = random;
        public TestEvent Kind { get; private set; }
        public bool Active { get; private set; }
        public bool Is(TestEvent id) => Active && Kind == id;
        public float Time { get; private set; }
        public float Progress { get; private set; }
        public static bool Supports(TestEvent id) => id >= TestEvent.RoofSteps && id <= TestEvent.RoguePanel;
        public static bool MirrorOnly(TestEvent id) => id == TestEvent.ExtraPassenger ||
            id == TestEvent.GlassBreath || id == TestEvent.MirrorDelay || id == TestEvent.MirrorFlicker;

        public void Reset()
        {
            Active = false;
            Time = Progress = start = duration = 0;
            Kind = TestEvent.None;
        }

        public static bool Major(TestEvent id) => id == TestEvent.Blackout ||
            id == TestEvent.Basement || id == TestEvent.ExtraPassenger;

        // Start gently and keep the last two choices out of the new pool.
        TestEvent Pick(int completed, bool mirror, int floor)
        {
            TestEvent choice = TestEvent.None;
            int choices = 0;
            for (TestEvent id = TestEvent.RoofSteps; id <= TestEvent.RoguePanel; id++)
            {
                if (id == previous || id == older || !mirror && MirrorOnly(id)) continue;
                if (id == TestEvent.Basement && floor > 2) continue;
                if (completed == 0 && Major(id)) continue;
                if (random.Next(++choices) == 0) choice = id;
            }
            return choice;
        }

        internal void Plan(LiftMotion lift, MirrorFlicker flicker, TestEvent forced,
                           int completed, int flickerChance, int chance, bool mirror)
        {
            Reset();
            flicker.Reset();
            if (forced == TestEvent.MirrorFlicker) flicker.Plan(lift, 100);
            else if (Supports(forced)) Kind = forced;
            else
            {
                // Optional probabilities are supplied by the station. A forced
                // rehearsal never depends on these or on another guest's RNG.
                bool ready = previous == TestEvent.None || quietTrips >= (Major(previous) ? 2 : 1);
                if (ready && mirror && (previous != TestEvent.MirrorFlicker || quietTrips >= 2))
                    flicker.Plan(lift, flickerChance);
                if (ready && !flicker.Planned && chance > 0 && random.Next(100) < chance)
                    Kind = Pick(completed, mirror, lift.Current);
                if (!flicker.Planned && Kind == TestEvent.None)
                {
                    ++quietTrips;
                    return;
                }
                older = previous;
                previous = flicker.Planned ? TestEvent.MirrorFlicker : Kind;
                quietTrips = 0;
            }
            if (Kind == TestEvent.None) return;
            if (Kind == TestEvent.RoguePanel)
            {
                duration = PanelHold;
                lift.HoldDoors(PanelHold);
            }
            else if (Kind == TestEvent.Basement)
            {
                lift.ViaBasement();
                duration = lift.TravelDuration;
            }
            else
            {
                float ride = lift.TravelDuration;
                duration = Math.Min(ride, Kind == TestEvent.MirrorDelay ? 6f : 4.4f);
                start = .46f * (ride - duration);
            }
            Sample(lift);
        }

        internal void Sample(LiftMotion lift)
        {
            if (Kind == TestEvent.None) return;
            bool panel = Kind == TestEvent.RoguePanel;
            if (!panel && lift.State == LiftMotion.Phase.Closing) return;
            float age = panel ? lift.DepartureSeconds : lift.MovingSeconds - start;
            if (lift.State != (panel ? LiftMotion.Phase.Closing : LiftMotion.Phase.Moving) ||
                age >= duration || duration <= 0f)
            {
                Reset();
                return;
            }
            Active = age >= 0f;
            Time = Math.Max(0f, age);
            Progress = Time / duration;
        }

        // First the buttons count up, then they all light up. The indicator
        // counts back down before the original destination takes over.
        public int FalseFloor => !Is(TestEvent.RoguePanel) ? -1 :
            (int)(Math.Min(1f, Math.Min(Progress / .46f, (1f - Progress) / .31f)) * 7.99f);
    }
}
