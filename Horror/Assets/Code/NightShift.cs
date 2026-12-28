using System;
using Door = Winda.LiftMotion.Phase;
using Man = Winda.BusinessCue.Phase;
using Woman = Winda.HelenaCue.Phase;

namespace Winda
{
    // One fare at a time. Only a completed drop-off can book a strange encounter.
    // The operator drives the occupied leg. Empty cars answer calls on their own.
    public sealed class NightShift
    {
        enum Stage { Pickup, Boarding, Riding, Exiting, Pause, Hall, Porter, Knock, Echo }
        static readonly TestEvent[] His = { TestEvent.Watch, TestEvent.Unblinking, TestEvent.Fingers, TestEvent.Listener };
        static readonly TestEvent[] Hers = { TestEvent.Helena, TestEvent.Arm, TestEvent.Remains, TestEvent.Twins };
        readonly LiftMotion lift;
        readonly BusinessCue man;
        readonly HelenaCue woman;
        readonly Random random;
        readonly int chance, mirrorFloor;
        Stage stage, next;
        bool businessman, wrong, sawEvent;
        float age;
        int line;

        public int Destination { get; private set; }
        public int Completed { get; private set; }
        public int Events { get; private set; }
        public TestEvent Variant { get; private set; }
        public bool HallEnabled => stage == Stage.Hall;
        public bool PorterEnabled => stage == Stage.Porter;
        public bool Knocking => stage == Stage.Knock && woman?.State == Woman.Knocking;
        public bool WaitingMan => stage == Stage.Pickup && businessman && lift.State == Door.Opening;
        public bool Requesting => stage == Stage.Riding && lift.State == Door.Open;
        public bool WrongStop => Requesting && wrong;
        public bool CanSkip => lift.State == Door.Open && (HallEnabled || PorterEnabled || stage == Stage.Knock);
        public bool CanSelect => Requesting || CanSkip || (stage == Stage.Echo && lift.EchoPlaying && lift.Echo.Accepting);
        public bool SuggestSkip => CanSkip && age > 5f;
        public bool AnsweringCall => stage == Stage.Pickup || PorterEnabled || stage == Stage.Knock;
        public bool SayingThanks => stage == Stage.Exiting && age < 1.8f;
        public int Line => line;

        public NightShift(LiftMotion lift, BusinessCue man, HelenaCue woman, int chancePercent,
                          Random random, int mirrorFloor = 3)
        {
            if (man == null && woman == null) throw new ArgumentException("Brak pasażerów.");
            if (lift.Count < 2) throw new ArgumentException("Potrzebne są co najmniej dwa piętra.");
            this.lift = lift;
            this.man = man;
            this.woman = woman;
            this.random = random;
            this.mirrorFloor = mirrorFloor;
            chance = chancePercent;
            businessman = man != null;
            Board();
        }

        int OtherFloor(int from)
        {
            int n = random.Next(lift.Count - 1);
            return n >= from ? n + 1 : n;
        }

        void Enter(Stage value)
        {
            stage = value;
            age = 0;
            sawEvent = false;
        }

        void Board()
        {
            Destination = OtherFloor(lift.Current);
            // Vary the wording as well as the destination.
            line = Completed == 0 ? 0 : (line + random.Next(1, 4)) % 4;
            wrong = false;
            if (businessman) man.Board(Destination);
            else
            {
                woman.Dispatch(Destination, Variant);
                woman.Tick(0, lift, false);
            }
            Enter(Stage.Boarding);
        }

        public bool Select(int floor)
        {
            if (!CanSelect || !lift.Select(floor)) return false;
            if (stage == Stage.Echo) return true;
            if (stage == Stage.Riding) wrong = floor != Destination;
            else Enter(Stage.Pickup); // Collect the next guest at the chosen landing.
            return true;
        }

        void Finish()
        {
            ++Completed;
            // Prefer a new face. If only one model loaded, it can serve the entire shift.
            if (man != null && woman != null && random.Next(4) != 0) businessman = !businessman;
            Variant = TestEvent.None;
            next = Stage.Pickup;
            if (random.Next(100) < chance)
            {
                ++Events;
                // Let a lingering reflection ride to the next landing undisturbed.
                // A new passenger can be unusual only after it has left the glass.
                if (woman?.State == Woman.Remnant || random.Next(5) < 2)
                {
                    var choices = businessman ? His : Hers;
                    Variant = choices[random.Next(choices.Length)];
                }
                else if (random.Next(5) == 0)
                    next = Stage.Echo;
                else if (woman != null && (lift.Current == mirrorFloor || random.Next(5) == 0))
                    next = Stage.Knock;
                else if (lift.Current != mirrorFloor && random.Next(4) == 0)
                    next = Stage.Porter;
                else if (lift.Current != mirrorFloor)
                    next = Stage.Hall;
                else
                    Variant = His[random.Next(His.Length)];
            }
            Enter(Stage.Pause);
        }

        void Dispatch()
        {
            Enter(next);
            if (stage == Stage.Echo) lift.StartEcho(OtherFloor(lift.Current));
            else if (HallEnabled) lift.Select(lift.Current);
            else if (PorterEnabled) lift.Select(mirrorFloor);
            else
            {
                int stop = OtherFloor(lift.Current);
                bool knock = stage == Stage.Knock;
                if (knock) woman.Dispatch(stop, TestEvent.Knock);
                lift.Select(stop, knock);
            }
        }

        // Called after the lift clock, before the two encounter cameras update.
        public void Tick(float dt, bool watching, bool hallActive, bool porterActive)
        {
            age += dt;
            if (woman != null && woman.Active) woman.Tick(dt, lift, watching);
            if (man != null && man.Active) man.Tick(dt, lift, null);

            switch (stage)
            {
                case Stage.Pickup:
                    if (lift.State == Door.Open || !businessman && lift.State == Door.Opening) Board();
                    break;
                case Stage.Boarding:
                    if (man?.State == Man.Riding || woman?.State == Woman.Riding)
                        Enter(Stage.Riding);
                    break;
                case Stage.Riding:
                    if (man?.State == Man.Exiting || woman?.State == Woman.Exiting) Enter(Stage.Exiting);
                    break;
                case Stage.Exiting:
                    // Helena closes during the final second of her exit clip.
                    if (businessman && !man.Active && lift.State == Door.Open) lift.CloseAtStop();
                    if (lift.State == Door.Closed) Finish();
                    break;
                case Stage.Pause:
                    if (age >= .85f) Dispatch();
                    break;
                case Stage.Echo:
                    if (!lift.Echo.Active) Enter(Stage.Pickup);
                    break;
                default:
                    // Empty stops can be skipped. Give LateUpdate time to start the
                    // encounter and allow a glance towards the rooms at the lobby.
                    if (lift.State != Door.Open) { age = 0; break; }
                    bool active = HallEnabled ? hallActive : PorterEnabled && porterActive;
                    sawEvent |= active;
                    float grace = HallEnabled && lift.Current == 0 ? 4f : 1.5f;
                    if (!active && (sawEvent || age >= grace))
                    {
                        lift.Select(OtherFloor(lift.Current));
                        Enter(Stage.Pickup);
                    }
                    break;
            }
        }
    }
}
