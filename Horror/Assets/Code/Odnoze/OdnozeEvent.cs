using System;
using Phase = Winda.LiftMotion.Phase;

namespace Winda
{
    // One encounter per pickup. The station supplies the actual direction of the
    // operator's gaze. Both cameras and the sound read the same clock.
    public sealed class OdnozeEvent
    {
        public const int Count = 1 + (TestEvent.OdnozeWatcher - TestEvent.OdnozeCeiling);
        public const float StopAt = .22f, RevealAt = .62f;
        public static bool Floor(int floor) => floor == 2 || floor == 7;
        public static bool Supports(TestEvent id) => id >= TestEvent.OdnozeCeiling && id <= TestEvent.OdnozeWatcher;
        public static bool OnDeparture(TestEvent id) => id == TestEvent.OdnozePry || id == TestEvent.OdnozeMirror;

        // For 91 and 94 these are preview lengths only. Play uses the motion clock.
        internal static float Duration(TestEvent kind) => kind switch
        {
            TestEvent.OdnozeCeiling => 8.6f,
            TestEvent.OdnozeRush => 6.4f,
            TestEvent.OdnozeBlind => 8f,
            TestEvent.OdnozeDead => 8.2f,
            TestEvent.OdnozePry => LiftMotion.PryDuration,
            TestEvent.OdnozeDrop => 7.4f,
            TestEvent.OdnozeFlee => 9.6f,
            TestEvent.OdnozeMirror => 3.65f,
            TestEvent.OdnozeWatcher => 10f,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        readonly Random random;
        int trip = -1;
        float wait;
        TestEvent previous;
        public TestEvent Kind { get; private set; }
        public int Landing { get; private set; }
        public bool Active { get; private set; }
        public bool Watching { get; private set; }
        public bool Attacked => Kind switch
        {
            TestEvent.OdnozeRush => Progress > .55f,
            TestEvent.OdnozeBlind => Progress > RevealAt,
            TestEvent.OdnozeDead => Progress >= .46f,
            TestEvent.OdnozePry => Progress >= .28f,
            TestEvent.OdnozeDrop => Progress >= .40f,
            TestEvent.OdnozeFlee => Progress >= .70f,
            _ => false
        };
        public float Time { get; private set; }
        public float Progress { get; private set; }

        internal OdnozeEvent(Random random) => this.random = random;

        // Draw once per pickup. A cancelled variant is still eligible next time.
        TestEvent Pick(bool mirror)
        {
            bool eligible(TestEvent id) => id != previous && (id != TestEvent.OdnozeMirror || mirror);
            int options = 0;
            for (var id = TestEvent.OdnozeCeiling; id <= TestEvent.OdnozeWatcher; ++id)
                if (eligible(id)) ++options;
            int index = random.Next(options);
            for (var id = TestEvent.OdnozeCeiling; id <= TestEvent.OdnozeWatcher; ++id)
                if (eligible(id) && index-- == 0) return id;
            return TestEvent.None;
        }

        void Clear()
        {
            Active = Watching = false;
            Time = Progress = wait = 0f;
            Kind = TestEvent.None;
        }

        void Plan(NightShift shift, bool mirror)
        {
            if (trip == shift.Completed) return;
            trip = shift.Completed;
            Clear();
            Landing = shift.Lift.Current;
            if (!Floor(Landing)) return;
            if (Supports(shift.Trial))
            {
                Kind = shift.Trial;
                wait = .8f;
            }
            else if (shift.Director.Wants(Beat.Odnoze))
            {
                Kind = Pick(mirror);
                wait = shift.Director.Patience * .55f;
            }
        }

        // A wrong stop cancels this visit. Choosing the right floor must not let
        // Director.Depart replace a pending 91 or 94 with a second scare.
        internal bool Selected(NightShift shift, bool correct, bool mirror)
        {
            Plan(shift, mirror);
            if (!correct || !OnDeparture(Kind) || Kind == TestEvent.OdnozeMirror && !mirror)
            {
                Clear();
                return false;
            }
            if (Kind == TestEvent.OdnozePry) shift.Lift.CatchDoors();
            return true;
        }

        public void Tick(float dt, NightShift shift, bool watching, bool mirror = true, bool mirrorFocused = false)
        {
            if (!(dt > 0f)) return;
            if (shift.Requesting && !shift.WrongStop) Plan(shift, mirror);
            if (Kind == TestEvent.None || Progress >= 1f) return;
            if (OnDeparture(Kind))
            {
                var lift = shift.Lift;
                bool pry = Kind == TestEvent.OdnozePry;
                if (shift.Requesting || !pry && lift.State == Phase.Closing) return;
                if (pry ? lift.State != Phase.Closing : lift.State != Phase.Moving || !mirror)
                {
                    Clear();
                    return;
                }
                // During closing, MovingSeconds is the negative time until the
                // motor starts. The difference is the full closing duration.
                Time = pry ? lift.DepartureSeconds : lift.MovingSeconds;
                float duration = pry ? Time - lift.MovingSeconds : lift.TravelDuration;
                Progress = Math.Min(1f, Time / duration);
                Watching = pry ? watching : mirrorFocused;
            }
            else
            {
                if (!shift.Requesting || shift.WrongStop) return;
                if (wait > 0f)
                {
                    wait -= dt;
                    if (wait > 0f) return;
                    dt = -wait;
                }
                Watching = watching;
                Time += dt;
                float next = Progress + dt / Duration(Kind);
                if (Kind == TestEvent.OdnozeBlind)
                {
                    // Short glances away accumulate. Hold the close pose until the
                    // operator can actually see the door again.
                    if (watching && Progress < RevealAt) next = Math.Min(next, Math.Max(StopAt, Progress));
                    if (!watching && Progress <= RevealAt) next = Math.Min(next, RevealAt);
                }
                Progress = Math.Min(1f, next);
            }
            previous = Kind;
            Active = Progress < 1f;
            shift.Director.Happened(Attacked);
        }
    }
}
