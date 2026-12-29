namespace Winda
{
    // Both versions of the passenger use this clock. Opening the doors at an
    // intermediate stop never restarts the ride or creates another passenger.
    public sealed class BusinessCue
    {
        public enum Phase { Quiet, Boarding, Riding, Exiting }
        public const float Duration = 4.4f;
        // Marian uses the same boarding/request/exit sequence, at his own cadence.
        readonly float crossingSeconds;
        public BusinessCue(float crossingSeconds = Duration) => this.crossingSeconds = crossingSeconds;
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Crossing => State == Phase.Boarding || State == Phase.Exiting;
        public int Queued { get; private set; } = -1;
        public int Destination { get; private set; } = 4;
        // The listener reacts once to the first request, never to a reminder.
        public bool Asked { get; private set; }
        bool spoke;
        double elapsed;
        public float Time => (float)elapsed;

        // The stalker usually appears as soon as the doors start to slide.
        // Keep the landing clear until the last frame of the passenger's exit.
        public bool ReservesHall(LiftMotion ride) => Crossing ||
            (State == Phase.Riding && ride.Current == Destination && ride.State == LiftMotion.Phase.Opening);

        internal void Board(int destination)
        {
            Destination = destination;
            Enter(Phase.Boarding);
        }

        // Consume a line only once per stop. An intermediate stop keeps the
        // passenger in Riding, so reset the latch when the doors close.
        public string TakeLine(NightShift shift, TestEvent test)
        {
            bool ask = State == Phase.Riding && (shift?.Requesting ?? TestPlan.SpokenRide(test));
            bool thanks = State == Phase.Exiting && (shift != null || TestPlan.SpokenRide(test));
            if (!ask && !thanks) { spoke = false; return null; }
            if (spoke) return null;
            spoke = true;
            int line = shift?.Line ?? 0;
            if (thanks) return PassengerLines.Thanks(line);
            Asked = true;
            return PassengerLines.Request(Destination, line, shift?.WrongStop == true);
        }

        public bool Select(LiftMotion ride, HelenaCue helena, int floor)
        {
            if (!Crossing) return helena != null ? helena.Select(ride, floor) : ride.Select(floor);
            if (floor < 0 || floor >= ride.Count || floor == ride.Current) return false;
            Queued = floor;
            return true;
        }

        void Enter(Phase phase)
        {
            State = phase;
            if (phase == Phase.Quiet) Asked = false;
            spoke = false;
            elapsed = 0;
        }

        // Tick after Helena. She has priority at the lobby and closes the
        // doors behind her. He can board the next time they actually open.
        public void Tick(float dt, LiftMotion ride, HelenaCue helena)
        {
            if (dt > 0f) elapsed += dt;
            if (Crossing)
            {
                if (Time < crossingSeconds) return;
                Enter(State == Phase.Boarding ? Phase.Riding : Phase.Quiet);
                // A request queued at the lobby may itself be Helena's 0→3 ride.
                if (Queued >= 0 && Select(ride, helena, Queued)) Queued = -1;
                return;
            }
            if (ride.State != LiftMotion.Phase.Open) return;
            if (State == Phase.Quiet && ride.Current == 0 && helena?.Active != true)
                Enter(Phase.Boarding);
            else if (State == Phase.Riding && ride.Current == Destination)
                Enter(Phase.Exiting);
        }
    }
}
