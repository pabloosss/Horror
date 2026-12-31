namespace Winda
{
    // Seconds of the walk, the same as in the clips of this guest.
    public readonly struct Walk
    {
        public readonly float Boarding, Exiting;
        // The rest of the exit clip, played while the doors already close behind him. Such a guest
        // also stands at the door before it opens. Zero means that the doors wait for the whole walk.
        public readonly float Farewell;
        public Walk(float boarding, float exiting, float farewell = 0f)
        {
            Boarding = boarding;
            Exiting = exiting;
            Farewell = farewell;
        }
    }

    // The clock of one guest: he walks in, rides and walks out. The shift, the model and the voice
    // read the same clock.
    public sealed class GuestCue
    {
        public enum Phase { Quiet, Reserved, Boarding, Riding, Exiting, Farewell }
        readonly Walk walk;
        public GuestCue(Walk walk) => this.walk = walk;
        public Phase State { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Crossing => State == Phase.Boarding || State == Phase.Exiting;
        // Nobody talks from the landing.
        public bool CanTalk => Crossing || State == Phase.Riding;
        public bool EntersWithDoors => walk.Farewell > 0f;
        public int Destination { get; private set; }
        public bool Asked { get; private set; }
        bool spoke, reminded, chatted;
        double elapsed;
        public float Time => (float)elapsed;
        public bool ReservesHall(LiftMotion ride) => Crossing ||
            (State == Phase.Riding && ride.Current == Destination && ride.State == LiftMotion.Phase.Opening);

        internal void Board(int destination, LiftMotion ride)
        {
            Destination = destination;
            Asked = spoke = reminded = chatted = false;
            Enter(EntersWithDoors && ride.State != LiftMotion.Phase.Open ? Phase.Reserved : Phase.Boarding);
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
            if (chatted || this != shift.PassengerCue || State != Phase.Riding) return null;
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
            bool open = ride.State == LiftMotion.Phase.Open;
            switch (State)
            {
                case Phase.Reserved:
                    if (open) Enter(Phase.Boarding);
                    break;
                case Phase.Boarding:
                    if (Time >= walk.Boarding) Enter(Phase.Riding);
                    break;
                case Phase.Riding:
                    if (open && ride.Current == Destination) Enter(Phase.Exiting);
                    break;
                case Phase.Exiting:
                    if (Time >= walk.Exiting && ride.CloseAtStop()) Enter(EntersWithDoors ? Phase.Farewell : Phase.Quiet);
                    break;
                case Phase.Farewell:
                    if (ride.State == LiftMotion.Phase.Closed) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
