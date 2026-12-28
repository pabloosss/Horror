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
        const int MinimumQuiet = 3;
        const float EmptyStopSeconds = 2.4f, CorridorSeconds = 4.8f;
        readonly LiftMotion lift;
        readonly BusinessCue man;
        readonly HelenaCue woman;
        readonly Random random;
        readonly int chance, mirrorFloor;
        readonly bool rehearsal;
        Stage stage;
        bool businessman, wrong;
        float age, delay, requestTime;
        int otherGuest, hisLine = -1, herLine = -1, quiet, subtle;
        int rest = MinimumQuiet;
        bool hadEmptyStop;
        TestEvent previous;

        public int Destination { get; private set; }
        public int Completed { get; private set; }
        public int Events { get; private set; }
        public TestEvent Variant { get; private set; }
        public bool WaitingMan => stage == Stage.Pickup && businessman && lift.State == Door.Opening;
        public bool Requesting => stage == Stage.Riding && lift.State == Door.Open;
        public bool Speaking => Requesting && requestTime < 2.8f;
        public bool WrongStop => Requesting && wrong;
        public bool CanSelect => Requesting || CorridorStop && lift.State == Door.Open;
        public bool AnsweringCall => stage == Stage.Pickup;
        public bool SayingThanks => stage == Stage.Exiting && age < 1.8f;
        public bool UncalledStop => stage == Stage.Uncalled;
        public bool CorridorStop => UncalledStop && Variant == TestEvent.Occupied;
        public int Line => businessman ? hisLine : herLine;

        public NightShift(LiftMotion lift, BusinessCue man, HelenaCue woman, int chancePercent,
                          Random random, int mirrorFloor = 3, TestEvent rehearsal = TestEvent.None)
        {
            if (man == null && woman == null) throw new ArgumentException("Brak pasażerów.");
            if (lift.Count < 2) throw new ArgumentException("Potrzebne są co najmniej dwa piętra.");
            this.lift = lift;
            this.man = man;
            this.woman = woman;
            this.random = random;
            chance = chancePercent;
            this.mirrorFloor = mirrorFloor;
            businessman = man != null;
            otherGuest = woman != null && man != null ? random.Next(1, lift.Count) : -1;
            this.rehearsal = rehearsal != TestEvent.None;
            Variant = rehearsal;
            Board();
        }

        // Hotel traffic favours the lobby. Keep the two guests at different
        // landings so we never drop one off in front of an invisible second guest.
        int PickFloor(bool longerTrip)
        {
            int from = lift.Current;
            bool Eligible(int floor) => floor != from && floor != otherGuest &&
                (!longerTrip || Math.Abs(floor - from) > 1);
            if (Eligible(0) && random.Next(2) == 0) return 0;
            int choice = -1, count = 0;
            for (int i = 0; i < lift.Count; ++i)
                if (Eligible(i) && random.Next(++count) == 0) choice = i;
            // Small test buildings can have just two floors.
            return choice < 0 ? otherGuest : choice;
        }

        void Enter(Stage value)
        {
            stage = value;
            age = 0;
        }

        void Board()
        {
            Destination = rehearsal ? lift.Count - 1 : PickFloor(Variant == TestEvent.Uncalled);
            // Keep each guest's last phrase out of the rotation.
            int line = 0;
            if (Completed != 0)
            {
                line = random.Next(PassengerLines.Count);
                while (line == hisLine || line == herLine) line = (line + 1) % PassengerLines.Count;
            }
            wrong = false;
            requestTime = 0;
            delay = .24f + .38f * (float)random.NextDouble();
            if (businessman)
            {
                hisLine = line;
                man.Board(Destination);
            }
            else
            {
                herLine = line;
                woman.Dispatch(Destination, Variant);
                woman.Tick(0, lift, false);
            }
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
            return true;
        }

        TestEvent NextVariant()
        {
            // A short, variable rest avoids synchronising every event with
            // the same guest. At six quiet fares the next one is guaranteed.
            if (chance <= 0 || quiet < rest) return TestEvent.None;
            if (quiet < 6 && random.Next(100) >= chance + 20 * (quiet - rest)) return TestEvent.None;

            // Establish a familiar routine before showing anything monstrous.
            if (subtle >= 2 && random.Next(3) == 0)
            {
                subtle = 0;
                if (hadEmptyStop && random.Next(3) == 0) return TestEvent.Occupied;
                if (businessman) return TestEvent.Listener;
                return random.Next(2) == 0 ? TestEvent.Helena : TestEvent.Remains;
            }
            ++subtle;
            var gesture = businessman ? TestEvent.LateWatch : TestEvent.LateExit;
            if (lift.Count >= 5 && previous != TestEvent.Uncalled &&
                (previous == gesture || random.Next(3) == 0)) return TestEvent.Uncalled;
            return gesture;
        }

        void Finish()
        {
            ++Completed;
            if (rehearsal) { Enter(Stage.Pause); return; }
            quiet = Variant == TestEvent.None ? quiet + 1 : 0;
            // The other guest calls from the floor we last left them on.
            if (man != null && woman != null) businessman = !businessman;
            Variant = NextVariant();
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
            age += dt;
            if (woman != null && woman.Active) woman.Tick(dt, lift, watching);
            if (man != null && man.Active) man.Tick(dt, lift, null);

            switch (stage)
            {
                case Stage.Pickup:
                    if (lift.State == Door.Open || !businessman && lift.State == Door.Opening) Board();
                    break;
                case Stage.Boarding:
                    // Give the guest time to settle before speaking.
                    if (businessman ? man.State == Man.Riding && man.Time >= delay :
                        woman.State == Woman.Riding && woman.Time >= delay) Enter(Stage.Riding);
                    break;
                case Stage.Riding:
                    if (Requesting) requestTime += dt;
                    if (man?.State == Man.Exiting || woman?.State == Woman.Exiting) Enter(Stage.Exiting);
                    break;
                case Stage.Uncalled:
                    if (lift.State != Door.Open) age = 0f;
                    else if (age >= (CorridorStop ? CorridorSeconds : EmptyStopSeconds) && lift.Select(Destination))
                        Enter(Stage.Riding);
                    break;
                case Stage.Exiting:
                    if (businessman && !man.Active && lift.State == Door.Open) lift.CloseAtStop();
                    if (lift.State == Door.Closed) Finish();
                    break;
                case Stage.Pause:
                    if (rehearsal || age < delay) break;
                    int stop = otherGuest < 0 ? PickFloor(false) : otherGuest;
                    if (otherGuest >= 0) otherGuest = lift.Current;
                    lift.Select(stop);
                    Enter(Stage.Pickup);
                    break;
            }
        }
    }
}
