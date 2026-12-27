namespace Winda
{
    // One encounter per departure. Losing sight of the first figure leaves an empty
    // reflection. The second appearance waits for the player to look back.
    public sealed class MirrorCue
    {
        public enum Phase { Quiet, Knocking, Distant, Missing, Close, Fading }
        public Phase State { get; private set; }
        public float TimeInState { get; private set; }
        public bool Seen { get; private set; }
        public bool AnswerKnocks { get; private set; }
        public float Recognition { get; private set; }
        public const float FadeSeconds = .86f;
        readonly int floor;
        bool moving, nextAnswer;
        float attention, away;

        public MirrorCue(int floor, bool answerFirst = false)
        {
            this.floor = floor;
            nextAnswer = answerFirst;
        }

        void Enter(Phase phase)
        {
            State = phase;
            TimeInState = attention = away = 0f;
            if (phase == Phase.Quiet || phase == Phase.Knocking)
            {
                Seen = false;
                Recognition = 0f;
            }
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
            if (departure)
            {
                AnswerKnocks = nextAnswer;
                Enter(Phase.Knocking);
            }
            if (State == Phase.Quiet || dt <= 0f) return;
            TimeInState += dt;
            if (watching)
            {
                attention += dt;
                away = 0f;
            }
            else
            {
                away += dt;
                if (away >= .1f) attention = 0f;
            }
            switch (State)
            {
                case Phase.Knocking:
                    if (TimeInState >= 1.32f) Enter(Phase.Distant);
                    break;
                case Phase.Distant:
                    if (attention >= .22f) Seen = true;
                    if (Seen) Recognition += dt;
                    if (TimeInState >= 18f) Enter(Phase.Fading);
                    else if (Seen && (away >= .22f || attention >= (AnswerKnocks ? 2.45f : 1.85f)))
                        Enter(Phase.Missing);
                    break;
                case Phase.Missing:
                    // A glance during the camera turn does not count as a return.
                    if (TimeInState >= 8f) Enter(Phase.Fading);
                    else if (watching && attention >= .22f && TimeInState >= (AnswerKnocks ? 1.1f : .58f))
                    {
                        nextAnswer = !AnswerKnocks;
                        Enter(Phase.Close);
                    }
                    break;
                case Phase.Close:
                    if (away >= .2f || TimeInState >= (AnswerKnocks ? 2.7f : 2.15f))
                        Enter(Phase.Fading);
                    break;
                case Phase.Fading:
                    if (TimeInState >= FadeSeconds) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
