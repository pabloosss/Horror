namespace Winda
{
    // Reserve the mirror at departure. A stop at 3 from another floor
    // still belongs to the porter. Crossing the landing always takes priority.
    public sealed class HelenaCue
    {
        public enum Phase { Quiet, Reserved, Boarding, Riding, Exiting, Farewell, Knocking, Choice, Declined, Echo, Remnant }
        public const float BoardingSeconds = 3.6f, ExitSeconds = 3.6f, Threshold = 3.5f;
        public const float KnockSeconds = 5f;
        static readonly TestEvent[] Sequence =
            { TestEvent.Helena, TestEvent.Knock, TestEvent.Twins, TestEvent.Remains, TestEvent.Arm };
        readonly TestEvent requested;
        readonly bool enabled;
        int next;
        bool refused;
        public TestEvent Variant { get; private set; }
        public bool Dispatched { get; private set; }
        public int Destination { get; private set; }
        public bool Solo { get; private set; }
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public int Queued { get; private set; } = -1;
        double time, gaze;
        public float Time => (float)time;
        public float Gaze => (float)gaze;

        public HelenaCue(TestEvent requested = TestEvent.None)
        {
            this.requested = requested;
            enabled = requested == TestEvent.None || requested == TestEvent.LateExit ||
                System.Array.IndexOf(Sequence, requested) >= 0;
        }

        TestEvent Upcoming => refused ? TestEvent.Twins :
            requested == TestEvent.None ? Sequence[next] : requested;

        // The shift supplies both stops. Only console rehearsals use the
        // fixed 0 → 3 → 0 itinerary and wait for an invitation.
        internal void Dispatch(int destination, TestEvent variant)
        {
            Dispatched = true;
            Destination = destination;
            Variant = variant;
            Enter(Phase.Reserved);
        }

        void Reserve()
        {
            Variant = Upcoming;
            Solo = refused;
            refused = false;
            if (!Solo && requested == TestEvent.None) next = (next + 1) % Sequence.Length;
            Enter(Phase.Reserved);
        }

        public bool Decide(bool accept)
        {
            if (State != Phase.Choice) return false;
            refused = !accept;
            Enter(accept ? Phase.Boarding : Phase.Declined);
            return true;
        }

        void Enter(Phase phase)
        {
            State = phase;
            time = gaze = 0;
            if (phase == Phase.Quiet)
            {
                Variant = TestEvent.None;
                Solo = false;
            }
        }

        public bool Select(LiftMotion ride, int floor)
        {
            if (State == Phase.Boarding || State == Phase.Exiting || State == Phase.Farewell ||
                State == Phase.Choice || State == Phase.Declined)
            {
                if (floor < 0 || floor >= ride.Count || floor == ride.Current) return false;
                Queued = floor;
                return true;
            }
            bool trip = enabled && ride.Current == 0 && floor == 3 &&
                (State == Phase.Quiet || State == Phase.Remnant);
            if (!ride.Select(floor, trip && Upcoming == TestEvent.Knock)) return false;
            // A lingering reflection owns the mirror right up to the next stop.
            if (trip && State == Phase.Quiet) Reserve();
            return true;
        }

        void Release(LiftMotion ride, Phase next)
        {
            Enter(next);
            if (Queued >= 0 && Select(ride, Queued)) Queued = -1;
        }

        // Called after the lift clock so state transitions use the actual door position.
        public void Tick(float dt, LiftMotion ride, bool watching)
        {
            if (!Active) return;
            if (dt < 0f) dt = 0f;
            time += dt;
            bool open = ride.State == LiftMotion.Phase.Open;
            if (State == Phase.Remnant && ride.Current != Destination &&
                (open || ride.State == LiftMotion.Phase.Opening || ride.State == LiftMotion.Phase.Held))
            {
                if (!Dispatched && ride.Current == 3) Reserve();
                else Enter(Phase.Quiet);
            }
            switch (State)
            {
                case Phase.Reserved:
                    if (ride.State == LiftMotion.Phase.Held) Enter(Phase.Knocking);
                    else if (open && (Dispatched || ride.Current == 3))
                        Enter(Solo ? Phase.Echo : !Dispatched && Variant == TestEvent.Twins ? Phase.Choice : Phase.Boarding);
                    break;
                case Phase.Knocking:
                    if (Time >= KnockSeconds)
                    {
                        ride.OpenHeldDoors();
                        Enter(Phase.Quiet);
                    }
                    break;
                case Phase.Declined:
                    if (open) ride.CloseAtStop();
                    else if (ride.State == LiftMotion.Phase.Closed) Release(ride, Phase.Quiet);
                    break;
                case Phase.Echo:
                    if (ride.State != LiftMotion.Phase.Closing && !(open && ride.Current == 3))
                        Enter(Phase.Quiet);
                    break;
                case Phase.Boarding:
                    if (Time >= BoardingSeconds) Release(ride, Phase.Riding);
                    break;
                case Phase.Riding:
                    gaze = watching ? gaze + dt : 0;
                    if (open && ride.Current == Destination) Enter(Phase.Exiting);
                    break;
                case Phase.Exiting:
                    if (Time >= ExitSeconds && ride.CloseAtStop()) Enter(Phase.Farewell);
                    break;
                case Phase.Farewell:
                    if (ride.State == LiftMotion.Phase.Closed)
                        Release(ride, Variant == TestEvent.Remains ? Phase.Remnant : Phase.Quiet);
                    break;
            }
        }
    }
}
