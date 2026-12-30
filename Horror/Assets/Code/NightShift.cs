using System;
using Door = Winda.LiftMotion.Phase;
using Man = Winda.BusinessCue.Phase;
using Woman = Winda.HelenaCue.Phase;

namespace Winda
{
    // One guest per trip. Only an actual drop-off advances the shift.
    public sealed class NightShift
    {
        enum Stage { Pickup, Boarding, Riding, Exiting, Pause }
        public const float MarianDuration = 152f / 30f;
        readonly LiftMotion lift;
        readonly BusinessCue man;
        readonly HelenaCue woman;
        readonly PassengerRoster roster;
        readonly Random random;
        readonly bool rehearsal;
        readonly TestEvent trial;
        Stage stage;
        bool wrong;
        float age, delay, requestTime;
        float travelTime;
        string marianRequest, marianCorrection, marianThanks, conversation;

        public LiftMotion Lift => lift;
        public MirrorFlicker Flicker { get; } = new MirrorFlicker();
        public SpiderDirector Spider { get; } = new SpiderDirector(new Random());
        public RideScares Scare { get; } = new RideScares(new Random());
        public int Destination { get; private set; }
        public int Completed { get; private set; }
        // Stops at a floor nobody asked for.
        public int Mistakes { get; private set; }
        public PassengerProfile Passenger => roster.Current.Profile;
        public BusinessCue Marian { get; }
        public MarianState MarianState { get; }
        BusinessCue Male => Passenger.Id == GuestId.Marian ? Marian : man;
        bool IsHelena => Passenger.Id == GuestId.Helena;
        bool Opening => stage == Stage.Pickup && lift.State == Door.Opening;
        public bool WaitingMan => Opening && Passenger.Id == GuestId.Businessman;
        public bool WaitingMarian => Opening && Passenger.Id == GuestId.Marian;
        const float HeadStart = 1.3f;
        bool YieldsToSpider => Spider.Kind == TestEvent.SpiderPassenger && Spider.Departed &&
            Spider.Active && stage == Stage.Riding && lift.Current == Destination;
        // Settle into the exit clip only once. The shared ride holds his
        // reaction through the opening, then blends as the spider steps out.
        public float ExitBlend => YieldsToSpider ? SpiderHeadStart / HeadStart :
            lift.State == Door.Opening && lift.Current == Destination ? lift.DoorOpen : 0f;
        // In the shared ride Marian refuses to cross the threshold until
        // the other passenger starts to leave. Never unlock another selection.
        internal float SpiderHeadStart { get; private set; }
        public bool Requesting => stage == Stage.Riding && lift.State == Door.Open && lift.Current != Destination;
        public float WaitingSeconds => Requesting ? requestTime : 0f;
        public string SmallTalk => Scare.Is(TestEvent.BehindYou)
            ? (Scare.Progress < RideScares.SilenceAt ? PassengerLines.Interrupted : null)
            : stage == Stage.Riding && lift.State == Door.Moving &&
            travelTime >= 3.1f && travelTime < 6.9f ? conversation : null;
        const float DefaultRequestSeconds = 2.8f;
        float requestSeconds = DefaultRequestSeconds;
        public bool Speaking => Requesting && requestTime < requestSeconds;
        internal void HoldRequest(float seconds) => requestSeconds = Math.Max(requestSeconds, seconds);
        public bool WrongStop => Requesting && wrong;
        public bool CanSelect => Requesting;
        public bool AnsweringCall => stage == Stage.Pickup;
        public bool Boarding => stage == Stage.Boarding;
        public bool Aboard => stage == Stage.Riding;
        public bool Leaving => stage == Stage.Exiting;
        public bool Drives(GuestId id) => roster.Find(id) != null;
        // The lamp of this floor on the ride card.
        public bool Called(int floor) => !(rehearsal && Completed > 0) &&
            roster.Calls(floor, stage != Stage.Pickup && stage != Stage.Pause);
        public bool SayingThanks => stage == Stage.Exiting && age < 1.8f;
        bool Photographer => Passenger.Id == GuestId.Marian;
        public bool WaitingReminder => Photographer && Requesting && !wrong &&
            requestTime >= 10f && requestTime < 12.8f;
        public string WaitingLine => PassengerLines.MarianWait;
        public string Request(bool wrongStop) => Photographer
            ? (wrongStop ? marianCorrection : marianRequest)
            : PassengerLines.Request(Destination, Line, wrongStop);
        public string Thanks => Photographer ? marianThanks : PassengerLines.Thanks(Line);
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
            if (guest == null) return "Dziś nie jeździ windą";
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

        public NightShift(LiftMotion lift, BusinessCue man, HelenaCue woman,
                          Random random, TestEvent rehearsal = TestEvent.None,
                          bool hasMarian = false)
        {
            roster = new PassengerRoster(man != null, woman != null, hasMarian);
            if (lift.Count < 2) throw new ArgumentException("Potrzebne są co najmniej dwa piętra.");
            this.lift = lift;
            this.man = man;
            this.woman = woman;
            this.random = random;
            if (hasMarian) Marian = new BusinessCue(MarianDuration);
            this.rehearsal = rehearsal != TestEvent.None;
            trial = rehearsal;
            // Reuse the initial boarding roll as an independent dialogue seed.
            // Extra conversations never consume a roll from the hotel schedule.
            double firstDelay = random.NextDouble();
            MarianState = new MarianState((int)(firstDelay * int.MaxValue));
            Board(firstDelay);
        }

        void Enter(Stage value)
        {
            stage = value;
            age = 0;
        }

        void Board(double? firstDelay = null)
        {
            Destination = roster.Destination;
            // Small development scenes can omit the upper floors. Never
            // ask the operator for the current floor or a non-existent button.
            if (Destination >= lift.Count || Destination == lift.Current)
                Destination = lift.Current == 0 ? Math.Min(lift.Count - 1, Passenger.Home) : 0;
            roster.Current.Line = Completed == 0 ? 0 : roster.NewLine(random);
            wrong = false;
            requestTime = SpiderHeadStart = 0;
            requestSeconds = DefaultRequestSeconds;
            delay = .24f + .38f * (float)(firstDelay ?? random.NextDouble());
            conversation = null;
            if (Photographer)
            {
                // Preloading, subtitles and playback must use the same wording.
                marianRequest = PassengerLines.MarianRequest(Destination, MarianState, false);
                marianCorrection = PassengerLines.MarianRequest(Destination, MarianState, true);
                marianThanks = PassengerLines.MarianThanks(MarianState);
            }
            if (IsHelena)
            {
                woman.Dispatch(Destination);
                woman.Tick(0, lift);
            }
            else Male.Board(Destination);
            Enter(Stage.Boarding);
        }

        public bool Select(int floor, int flickerChance = 0, int scareChance = 0, bool mirror = true)
        {
            if (!CanSelect || !lift.Select(floor)) return false;
            wrong = floor != Destination;
            Spider.Selected(this,floor,requestTime);
            if (Spider.Reserved) flickerChance = scareChance = 0;
            if (wrong) ++Mistakes;
            else
                Scare.Plan(lift, Flicker, trial, Completed, flickerChance, Photographer ? scareChance : 0, mirror);
            if (Photographer)
            {
                if (wrong)
                {
                    MarianState.WrongFloor();
                    marianCorrection = PassengerLines.MarianRequest(Destination, MarianState, true);
                }
                travelTime = 0f;
                // Leave room for a longer replacement recording before any aside.
                conversation = wrong || Spider.Reserved || Scare.Kind != TestEvent.None || requestSeconds - requestTime > 3.8f
                    ? null : MarianState.Conversation(lift.Current, floor);
                marianThanks = PassengerLines.MarianThanks(MarianState);
            }
            requestTime = 0;
            requestSeconds = DefaultRequestSeconds;
            return true;
        }

        void Finish()
        {
            if (Photographer) MarianState.Arrive();
            roster.Arrive(lift.Current);
            ++Completed;
            if (rehearsal) { Enter(Stage.Pause); return; }
            roster.Next(random);
            delay = .8f + 1.35f * (float)random.NextDouble();
            Enter(Stage.Pause);
        }

        public void Tick(float dt, bool previewGesture = false)
        {
            Flicker.Sample(lift);
            Scare.Sample(lift);
            if (!rehearsal || Completed == 0) roster.Tick(dt);
            age += dt;
            if (woman != null && woman.Active) woman.Tick(dt, lift);
            if (YieldsToSpider && lift.State == Door.Open && SpiderHeadStart < HeadStart)
                SpiderHeadStart = Math.Min(HeadStart,SpiderHeadStart + dt);
            else if (!IsHelena && Male.Active) Male.Tick(dt, lift);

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
                    // A manually requested rehearsal should not trigger a late
                    // reminder while the hands are busy. Let any current line finish.
                    if (Requesting && (!Spider.Active || Speaking) && (!previewGesture || !Photographer || Speaking || WaitingReminder))
                        requestTime += dt;
                    if (conversation != null && lift.State == Door.Moving) travelTime += dt;
                    if (IsHelena ? woman.State == Woman.Exiting : Male.State == Man.Exiting) Enter(Stage.Exiting);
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
            MarianState.UpdateClock(roster.Minute);
        }
    }
}
