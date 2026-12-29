using System;
using Door = Winda.LiftMotion.Phase;
using Man = Winda.BusinessCue.Phase;
using Woman = Winda.HelenaCue.Phase;

namespace Winda
{
    // One guest per trip. Only an actual drop-off advances the shift.
    public sealed class NightShift
    {
        enum Stage { Pickup, Boarding, Riding, Uncalled, Exiting, Pause }
        public const float MarianDuration = 152f / 30f;
        const int MinimumQuiet = 3;
        const float EmptyStopSeconds = 2.4f, CorridorSeconds = 4.8f;
        readonly LiftMotion lift;
        readonly BusinessCue man;
        readonly HelenaCue woman;
        readonly PassengerRoster roster;
        readonly Random random;
        readonly int chance, mirrorFloor;
        readonly bool rehearsal;
        Stage stage;
        bool wrong;
        float age, delay, requestTime;
        int quiet, subtle;
        int rest = MinimumQuiet;
        bool hadEmptyStop;
        TestEvent previous;

        public int Destination { get; private set; }
        public int Completed { get; private set; }
        public int Events { get; private set; }
        public TestEvent Variant { get; private set; }
        public PassengerProfile Passenger => roster.Current.Profile;
        public BusinessCue Marian { get; }
        BusinessCue Male => Passenger.Id == GuestId.Marian ? Marian : man;
        bool IsHelena => Passenger.Id == GuestId.Helena;
        bool Opening => stage == Stage.Pickup && lift.State == Door.Opening;
        public bool WaitingMan => Opening && Passenger.Id == GuestId.Businessman;
        public bool WaitingMarian => Opening && Passenger.Id == GuestId.Marian;
        public float ExitBlend => lift.State == Door.Opening && lift.Current == Destination ? lift.DoorOpen : 0f;
        public bool Requesting => stage == Stage.Riding && lift.State == Door.Open;
        const float DefaultRequestSeconds = 2.8f;
        float requestSeconds = DefaultRequestSeconds;
        public bool Speaking => Requesting && requestTime < requestSeconds;
        internal void HoldRequest(float seconds) => requestSeconds = Math.Max(requestSeconds, seconds);
        public bool WrongStop => Requesting && wrong;
        public bool CanSelect => Requesting || CorridorStop && lift.State == Door.Open;
        public bool AnsweringCall => stage == Stage.Pickup;
        public bool SayingThanks => stage == Stage.Exiting && age < 1.8f;
        public bool UncalledStop => stage == Stage.Uncalled;
        public bool CorridorStop => UncalledStop && Variant == TestEvent.Occupied;
        public int Line => roster.Current.Line;
        public int Minute => roster.Minute;
        public static string Clock(int minutes)
        {
            int value = (22 * 60 + minutes) % (24 * 60);
            return $"{value / 60:00}:{value % 60:00}";
        }

        public string Note(GuestId id)
        {
            var guest = roster.Find(id);
            if (guest == null) return "Poza zmianą";
            string at = guest.Landing == 0 ? "Parter" : $"Piętro {guest.Landing}";
            if (guest != roster.Current || stage == Stage.Pause)
            {
                if (rehearsal && Completed > 0) return at + "   ·   koniec kursu";
                return at + (guest.Due <= Minute ? "   ·   czeka na windę" : "   ·   wezwanie o " + Clock(guest.Due));
            }
            if (stage == Stage.Pickup) return at + "   ·   winda w drodze";
            if (stage == Stage.Boarding) return at + "   ·   wsiada";
            if (stage == Stage.Exiting) return "Wysiada";
            return Destination == 0 ? "W kabinie   ·   na parter" : $"W kabinie   ·   na piętro {Destination}";
        }

        public NightShift(LiftMotion lift, BusinessCue man, HelenaCue woman, int chancePercent,
                          Random random, int mirrorFloor = 3, TestEvent rehearsal = TestEvent.None,
                          bool hasMarian = false)
        {
            roster = new PassengerRoster(man != null, woman != null, hasMarian);
            if (lift.Count < 2) throw new ArgumentException("Potrzebne są co najmniej dwa piętra.");
            this.lift = lift;
            this.man = man;
            this.woman = woman;
            this.random = random;
            chance = chancePercent;
            this.mirrorFloor = mirrorFloor;
            if (hasMarian) Marian = new BusinessCue(MarianDuration);
            this.rehearsal = rehearsal != TestEvent.None;
            Variant = rehearsal == Passenger.Test ? TestEvent.None : rehearsal;
            Board();
        }

        void Enter(Stage value)
        {
            stage = value;
            age = 0;
        }

        void Board()
        {
            Destination = roster.Destination;
            // Small development scenes can omit the upper floors. Never
            // ask the operator for the current floor or a non-existent button.
            if (Destination >= lift.Count || Destination == lift.Current)
                Destination = lift.Current == 0 ? Math.Min(lift.Count - 1, Passenger.Home) : 0;
            roster.Current.Line = Completed == 0 ? 0 : roster.NewLine(random);
            wrong = false;
            requestTime = 0;
            requestSeconds = DefaultRequestSeconds;
            delay = .24f + .38f * (float)random.NextDouble();
            if (IsHelena)
            {
                woman.Dispatch(Destination, Variant);
                woman.Tick(0, lift, false);
            }
            else Male.Board(Destination);
            Enter(Stage.Boarding);
        }

        int ExtraFloor()
        {
            int middle = (Destination + lift.Current) / 2;
            if ((rehearsal || Variant == TestEvent.Uncalled) && Math.Abs(Destination - lift.Current) > 1) return middle;
            // A late detour can go in the wrong direction. Keep it clear of
            // the porter's landing, where there is no corridor encounter.
            int choice = -1, count = 0;
            for (int i = 0; i < lift.Count; ++i)
                if (i != lift.Current && i != Destination && i != mirrorFloor &&
                    (Variant != TestEvent.Occupied || i <= 4) &&
                    random.Next(++count) == 0) choice = i;
            return choice;
        }

        public bool Select(int floor)
        {
            if (!CanSelect) return false;
            if (CorridorStop)
            {
                if (floor != Destination || !lift.Select(floor)) return false;
                Enter(Stage.Riding);
                return true;
            }
            // Keep the requested button lit. At the extra stop nobody calls,
            // boards or asks again. The car resumes the same journey by itself.
            if (floor == Destination && (Variant == TestEvent.Uncalled || Variant == TestEvent.Occupied))
            {
                if (!lift.Select(ExtraFloor())) return false;
                Enter(Stage.Uncalled);
            }
            else if (!lift.Select(floor)) return false;
            wrong = floor != Destination;
            requestTime = 0;
            requestSeconds = DefaultRequestSeconds;
            return true;
        }

        bool EventDue()
        {
            if (chance <= 0 || quiet < rest) return false;
            return quiet >= 6 || random.Next(100) < chance + 20 * (quiet - rest);
        }

        TestEvent NextVariant()
        {
            // The first two anomalies of a shift are always subtle. The
            // negative never gets a separate random roll on quiet journeys.
            bool photographer = Passenger.Id == GuestId.Marian;
            if (subtle >= 2 && (photographer || random.Next(3) == 0))
            {
                subtle = 0;
                if (photographer) return TestEvent.Negative;
                if (hadEmptyStop && random.Next(3) == 0) return TestEvent.Occupied;
                if (!IsHelena) return TestEvent.Listener;
                // The remnant lasts until the car moves to a different floor.
                // Two guests can now be waiting in the same lobby.
                return roster.Count > 1 && roster.Destination == Passenger.Home && random.Next(2) == 0
                    ? TestEvent.Remains : TestEvent.Helena;
            }
            ++subtle;
            if (photographer) return TestEvent.Uncalled;
            var gesture = IsHelena ? TestEvent.LateExit : TestEvent.LateWatch;
            if (lift.Count >= 5 && previous != TestEvent.Uncalled &&
                (previous == gesture || random.Next(3) == 0)) return TestEvent.Uncalled;
            return gesture;
        }

        void Finish()
        {
            roster.Arrive(lift.Current);
            ++Completed;
            if (rehearsal) { Enter(Stage.Pause); return; }
            quiet = Variant == TestEvent.None ? quiet + 1 : 0;
            bool due = EventDue();
            roster.Next(random, due && subtle < 2 && previous == TestEvent.Uncalled);
            Variant = due ? NextVariant() : TestEvent.None;
            if (Variant != TestEvent.None)
            {
                previous = Variant;
                rest = MinimumQuiet + random.Next(2);
                hadEmptyStop |= Variant == TestEvent.Uncalled;
                ++Events;
            }
            delay = .8f + 1.35f * (float)random.NextDouble();
            Enter(Stage.Pause);
        }

        public void Tick(float dt, bool watching)
        {
            if (!rehearsal || Completed == 0) roster.Tick(dt);
            age += dt;
            if (woman != null && woman.Active) woman.Tick(dt, lift, watching);
            if (!IsHelena && Male.Active) Male.Tick(dt, lift, null);

            switch (stage)
            {
                case Stage.Pickup:
                    if (lift.State == Door.Open || IsHelena && lift.State == Door.Opening) Board();
                    break;
                case Stage.Boarding:
                    // Give the guest time to settle before speaking.
                    if (IsHelena ? woman.State == Woman.Riding && woman.Time >= delay :
                        Male.State == Man.Riding && Male.Time >= delay) Enter(Stage.Riding);
                    break;
                case Stage.Riding:
                    if (Requesting) requestTime += dt;
                    if (IsHelena ? woman.State == Woman.Exiting : Male.State == Man.Exiting) Enter(Stage.Exiting);
                    break;
                case Stage.Uncalled:
                    if (lift.State != Door.Open) age = 0f;
                    else if (age >= (CorridorStop ? CorridorSeconds : EmptyStopSeconds) && lift.Select(Destination))
                        Enter(Stage.Riding);
                    break;
                case Stage.Exiting:
                    if (!IsHelena && !Male.Active && lift.State == Door.Open) lift.CloseAtStop();
                    if (lift.State == Door.Closed) Finish();
                    break;
                case Stage.Pause:
                    if (rehearsal || age < delay) break;
                    roster.SkipIdle();
                    lift.Select(Math.Min(lift.Count - 1, roster.Current.Landing));
                    Enter(Stage.Pickup);
                    break;
            }
        }
    }
}
