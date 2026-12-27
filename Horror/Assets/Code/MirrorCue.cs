namespace Winda
{
    // A single cue is armed by departure, never by passing the trigger floor.
    public sealed class MirrorCue
    {
        public enum Phase { Quiet, Knocking, Distant, Close, Fading }
        public Phase State { get; private set; }
        public float TimeInState { get; private set; }
        public bool Seen { get; private set; }
        readonly int floor;
        bool moving;
        float attention, away;

        public MirrorCue(int floor) { this.floor = floor; }

        void Enter(Phase phase)
        {
            State = phase;
            TimeInState = attention = away = 0f;
            if (phase == Phase.Quiet || phase == Phase.Knocking) Seen = false;
        }

        public void Tick(float dt, LiftMotion.Phase ride, int target, bool watching)
        {
            bool inMotion = ride == LiftMotion.Phase.Moving;
            bool departure = inMotion && !moving;
            moving = inMotion;
            if (ride == LiftMotion.Phase.Closing || target != floor)
            {
                if (State != Phase.Quiet) Enter(Phase.Quiet);
                return;
            }
            if (departure) Enter(Phase.Knocking);
            if (State == Phase.Quiet || dt <= 0f) return;
            TimeInState += dt;
            switch (State)
            {
                case Phase.Knocking:
                    if (TimeInState >= 1.26f) Enter(Phase.Distant);
                    break;
                case Phase.Distant:
                case Phase.Close:
                    if (watching)
                    {
                        attention += dt;
                        away = 0f;
                        if (attention >= .18f) Seen = true;
                    }
                    else
                    {
                        attention = 0f;
                        away += dt;
                    }
                    if ((Seen && away >= .15f) ||
                        (State == Phase.Close && TimeInState >= 2.4f) || TimeInState >= 18f)
                        Enter(Phase.Fading);
                    else if (State == Phase.Distant && attention >= 1.65f)
                        Enter(Phase.Close);
                    break;
                case Phase.Fading:
                    if (TimeInState >= .6f) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
