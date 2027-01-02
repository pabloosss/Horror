using System;

namespace Winda
{
    // One ceiling encounter per pickup. The station supplies the actual direction of the
    // operator's gaze once per game tick. Both cameras and the sound read the same clock.
    public sealed class OdnozeEvent
    {
        public const int Count = 1 + (TestEvent.OdnozeBlind - TestEvent.OdnozeCeiling);
        public const float StopAt = .22f, RevealAt = .62f;
        public static bool Floor(int floor) => floor == 2 || floor == 7;
        public static bool Supports(TestEvent id) => id >= TestEvent.OdnozeCeiling && id <= TestEvent.OdnozeBlind;

        internal static float Duration(TestEvent kind) =>
            kind == TestEvent.OdnozeCeiling ? 8.6f : kind == TestEvent.OdnozeRush ? 6.4f : 8f;

        readonly Random random;
        int trip = -1;
        float wait;
        TestEvent previous;
        public TestEvent Kind { get; private set; }
        public bool Active { get; private set; }
        public bool Watching { get; private set; }
        public bool Attacked => Kind == TestEvent.OdnozeRush && Progress > .55f ||
                                Kind == TestEvent.OdnozeBlind && Progress > RevealAt;
        public float Time { get; private set; }
        public float Progress { get; private set; }

        internal OdnozeEvent(Random random) => this.random = random;

        // Only the director decides whether there is an encounter. Vary what it does on
        // consecutive visits. A departure before the first movement doesn't consume a variant.
        TestEvent Pick()
        {
            if (previous == TestEvent.None) return TestEvent.OdnozeCeiling + random.Next(Count);
            var choice = TestEvent.OdnozeCeiling + random.Next(Count - 1);
            return choice < previous ? choice : choice + 1;
        }

        internal void Depart()
        {
            Active = Watching = false;
            Time = Progress = 0f;
            Kind = TestEvent.None;
        }

        public void Tick(float dt, NightShift shift, bool watching)
        {
            if (!(dt > 0f) || !shift.Requesting || shift.WrongStop) return;
            if (trip != shift.Completed)
            {
                trip = shift.Completed;
                Depart();
                if (!Floor(shift.Lift.Current)) return;
                if (Supports(shift.Trial))
                {
                    Kind = shift.Trial;
                    wait = .8f;
                }
                else if (shift.Director.Wants(Beat.Odnoze))
                {
                    Kind = Pick();
                    wait = shift.Director.Patience * .55f;
                }
            }
            if (Kind == TestEvent.None || Progress >= 1f) return;
            if (wait > 0f)
            {
                wait -= dt;
                if (wait > 0f) return;
                dt = -wait;
                previous = Kind;
            }
            Active = true;
            Watching = watching;
            Time += dt;
            float next = Progress + dt / Duration(Kind);
            if (Kind == TestEvent.OdnozeBlind)
            {
                // Initial reveal, then movement only outside the field of view. Several short
                // glances away accumulate. Hold the close pose until the operator looks back.
                if (watching && Progress < RevealAt) next = Math.Min(next, Math.Max(StopAt, Progress));
                if (!watching && Progress <= RevealAt) next = Math.Min(next, RevealAt);
            }
            Progress = Math.Min(1f, next);
            shift.Director.Happened(Attacked);
            if (Progress >= 1f) Active = false;
        }
    }
}
