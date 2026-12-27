namespace Winda
{
    // Reserve the mirror at departure. A stop at 3 from another floor
    // still belongs to the porter. Crossing the landing always takes priority.
    public sealed class HelenaCue
    {
        public enum Phase { Quiet, Reserved, Boarding, Riding, Exiting, Farewell }
        public const float BoardingSeconds = 3.6f, ExitSeconds = 3.6f, Threshold = 3.5f;
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public int Queued { get; private set; } = -1;
        double time, gaze;
        public float Time => (float)time;
        public float Gaze => (float)gaze;

        void Enter(Phase phase)
        {
            State = phase;
            time = gaze = 0;
        }

        public bool Select(LiftMotion ride, int floor)
        {
            if (State == Phase.Boarding || State == Phase.Exiting || State == Phase.Farewell)
            {
                if (floor < 0 || floor >= ride.Count || floor == ride.Current) return false;
                Queued = floor;
                return true;
            }
            if (!ride.Select(floor)) return false;
            if (State == Phase.Quiet && ride.Current == 0 && floor == 3) Enter(Phase.Reserved);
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
            switch (State)
            {
                case Phase.Reserved:
                    if (open && ride.Current == 3) Enter(Phase.Boarding);
                    break;
                case Phase.Boarding:
                    if (Time >= BoardingSeconds) Release(ride, Phase.Riding);
                    break;
                case Phase.Riding:
                    gaze = watching ? gaze + dt : 0;
                    if (open && ride.Current == 0) Enter(Phase.Exiting);
                    break;
                case Phase.Exiting:
                    if (Time >= ExitSeconds && ride.CloseAtStop()) Enter(Phase.Farewell);
                    break;
                case Phase.Farewell:
                    if (ride.State == LiftMotion.Phase.Closed) Release(ride, Phase.Quiet);
                    break;
            }
        }
    }
}
