namespace Winda
{
    // Both versions of the passenger use this clock. Opening the doors at an
    // intermediate stop never restarts the ride or creates another passenger.
    public sealed class BusinessCue
    {
        public enum Phase { Quiet, Boarding, Riding, Exiting }
        public const float Duration = 4.4f;
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Crossing => State == Phase.Boarding || State == Phase.Exiting;
        public int Queued { get; private set; } = -1;
        public int Destination { get; private set; } = 4;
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
            elapsed = 0;
        }

        // Tick after Helena. She has priority at the lobby and closes the
        // doors behind her. He can board the next time they actually open.
        public void Tick(float dt, LiftMotion ride, HelenaCue helena)
        {
            if (dt > 0f) elapsed += dt;
            if (Crossing)
            {
                if (Time < Duration) return;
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
