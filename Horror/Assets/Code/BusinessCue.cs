namespace Winda
{
    // The businessman and Marian share a sequence, with different walk durations.
    public sealed class BusinessCue
    {
        public enum Phase { Quiet, Boarding, Riding, Exiting }
        public const float Duration = 4.4f;
        readonly float crossingSeconds;
        public BusinessCue(float crossingSeconds = Duration) => this.crossingSeconds = crossingSeconds;
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Crossing => State == Phase.Boarding || State == Phase.Exiting;
        public int Destination { get; private set; }
        public bool Asked { get; private set; }
        bool spoke, reminded, chatted;
        double elapsed;
        public float Time => (float)elapsed;
        public bool ReservesHall(LiftMotion ride) => Crossing ||
            (State == Phase.Riding && ride.Current == Destination && ride.State == LiftMotion.Phase.Opening);

        internal void Board(int destination)
        {
            Destination = destination;
            Asked = spoke = reminded = chatted = false;
            Enter(Phase.Boarding);
        }

        // Latch the request once per stop and the impatient remark once per fare.
        public string TakeLine(NightShift shift)
        {
            bool ask = State == Phase.Riding && shift.Requesting;
            bool thanks = State == Phase.Exiting;
            if (!ask && !thanks) { spoke = false; return null; }
            if (ask && shift.WaitingReminder && !reminded)
            {
                reminded = true;
                return shift.WaitingLine;
            }
            if (spoke) return null;
            spoke = true;
            if (thanks) return shift.Thanks;
            Asked = true;
            return shift.Request(shift.WrongStop);
        }

        public string TakeSmallTalk(NightShift shift)
        {
            if (chatted || this != shift.Marian || State != Phase.Riding) return null;
            string line = shift.SmallTalk;
            if (line != null) chatted = true;
            return line;
        }

        void Enter(Phase phase)
        {
            State = phase;
            if (phase == Phase.Quiet) Asked = false;
            spoke = false;
            elapsed = 0;
        }

        internal void Tick(float dt, LiftMotion ride)
        {
            if (dt > 0f) elapsed += dt;
            if (Crossing)
            {
                if (Time >= crossingSeconds) Enter(State == Phase.Boarding ? Phase.Riding : Phase.Quiet);
            }
            else if (State == Phase.Riding && ride.State == LiftMotion.Phase.Open && ride.Current == Destination)
                Enter(Phase.Exiting);
        }
    }
}
