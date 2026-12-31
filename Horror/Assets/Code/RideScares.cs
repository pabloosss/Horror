using System;

namespace Winda
{
    // The events of the ride itself. ScareDirector decides when, this class which one and how long.
    // The sound, passenger and both cameras sample the same clock. A missed frame cannot add a pulse
    // or advance a second timer.
    public sealed class RideScares
    {
        public const int Count = (int)TestEvent.RoguePanel - (int)TestEvent.RoofSteps + 1;
        public const float SilenceAt = .43f;
        const float PanelHold = 3.1f;
        readonly Random random;
        TestEvent previous, older;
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

        // Keep the last two choices out of the new pool, as long as something else is left.
        TestEvent Pick(bool major, bool mirror, int floor)
        {
            for (int memory = 2; ; --memory)
            {
                TestEvent choice = TestEvent.None;
                int choices = 0;
                for (TestEvent id = TestEvent.RoofSteps; id <= TestEvent.RoguePanel; id++)
                {
                    if (Major(id) != major || !mirror && MirrorOnly(id)) continue;
                    if (id == TestEvent.Basement && floor > 2) continue;
                    if (memory > 0 && id == previous || memory > 1 && id == older) continue;
                    if (random.Next(++choices) == 0) choice = id;
                }
                if (choice != TestEvent.None || memory == 0) return choice;
            }
        }

        // beat comes from the director. A forced rehearsal does not ask him.
        internal void Plan(LiftMotion lift, MirrorFlicker flicker, TestEvent forced, Beat beat, bool mirror)
        {
            Reset();
            flicker.Reset();
            if (forced != TestEvent.None) beat = Beat.Calm;
            if (forced == TestEvent.MirrorFlicker || beat == Beat.Flicker) flicker.Plan(lift);
            else if (Supports(forced)) Kind = forced;
            else if (beat == Beat.Cabin || beat == Beat.Shock)
            {
                Kind = Pick(beat == Beat.Shock, mirror, lift.Current);
                older = previous;
                previous = Kind;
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
