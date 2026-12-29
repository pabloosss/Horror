namespace Winda
{
    // Keep the guest in the corridor while the doors open. The final second of
    // the walk carries her away from the threshold while the doors close.
    public sealed class HelenaCue
    {
        public enum Phase { Quiet, Reserved, Boarding, Riding, Exiting, Farewell }
        public const float BoardingSeconds = 3.6f, ExitSeconds = 3.6f;
        public int Destination { get; private set; }
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        double time;
        public float Time => (float)time;

        internal void Dispatch(int destination)
        {
            Destination = destination;
            Enter(Phase.Reserved);
        }

        void Enter(Phase phase)
        {
            State = phase;
            time = 0;
        }

        internal void Tick(float dt, LiftMotion ride)
        {
            if (dt > 0) time += dt;
            bool open = ride.State == LiftMotion.Phase.Open;
            switch (State)
            {
                case Phase.Reserved:
                    if (open) Enter(Phase.Boarding);
                    break;
                case Phase.Boarding:
                    if (Time >= BoardingSeconds) Enter(Phase.Riding);
                    break;
                case Phase.Riding:
                    if (open && ride.Current == Destination) Enter(Phase.Exiting);
                    break;
                case Phase.Exiting:
                    if (Time >= ExitSeconds && ride.CloseAtStop()) Enter(Phase.Farewell);
                    break;
                case Phase.Farewell:
                    if (ride.State == LiftMotion.Phase.Closed) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
