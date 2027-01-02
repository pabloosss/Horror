using System;
using System.Collections.Generic;
using Door = Winda.LiftMotion.Phase;
using Phase = Winda.GuestCue.Phase;

namespace Winda
{
    // One guest per trip. Only an actual drop-off advances the shift.
    public sealed class NightShift
    {
        enum Stage { Pickup, Boarding, Riding, Exiting, Pause }
        public const float MarianDuration = 152f / 30f;
        readonly LiftMotion lift;
        readonly Dictionary<GuestId, GuestCue> cues = new Dictionary<GuestId, GuestCue>();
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
        internal TestEvent Trial => trial;
        // The director decides when to frighten, the individual scenes carry it out.
        public ScareDirector Director { get; }
        public MirrorFlicker Flicker { get; }
        public SpiderDirector Spider { get; }
        public OdnozeEvent Odnoze { get; }
        public RideScares Scare { get; }
        public int Destination { get; private set; }
        public int Completed { get; private set; }
        // Stops at a floor nobody asked for.
        public int Mistakes { get; private set; }
        public PassengerProfile Passenger => roster.Current.Profile;
        // The clock of the guest who rides now and the clock of any other, null when he stays in his room.
        public GuestCue PassengerCue => cues[Passenger.Id];
        public GuestCue Cue(GuestId id) => cues.TryGetValue(id, out var cue) ? cue : null;
        // The spider and cabin scares know only Marian.
        public GuestCue Marian => Cue(GuestId.Marian);
        public MarianState MarianState { get; }
        // He has called the lift and stands at the opening door.
        public bool Waits(GuestId id) => stage == Stage.Pickup && lift.State == Door.Opening && Passenger.Id == id;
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
            : PassengerLines.Request(Passenger, Destination, Line, wrongStop);
        public string Thanks => Photographer ? marianThanks : PassengerLines.Thanks(Passenger, Line);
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

        // Always the same scares, for the checks and for the guest behind the menu.
        public NightShift(LiftMotion lift, Random random, TestEvent rehearsal, params GuestId[] guests)
            : this(lift, random, rehearsal, guests, 0) { }

        // random leads the guests, seed the scares. K24 has the same guests every time, but not the same events.
        public NightShift(LiftMotion lift, Random random, TestEvent rehearsal, GuestId[] guests, int seed)
        {
            Director = new ScareDirector(seed);
            Flicker = new MirrorFlicker(Director.Fork());
            Spider = new SpiderDirector(Director.Fork());
            Scare = new RideScares(Director.Fork());
            Odnoze = new OdnozeEvent(Director.Fork());
            roster = new PassengerRoster(guests);
            if (lift.Count < 2) throw new ArgumentException("Potrzebne są co najmniej dwa piętra.");
            this.lift = lift;
            this.random = random;
            foreach (var id in guests) cues[id] = new GuestCue(PassengerRoster.Profile(id).Walk);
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
            PassengerCue.Board(Destination, lift);
            Enter(Stage.Boarding);
        }

        // The passenger has just named his floor, so the director has to choose the event of this ride.
        public bool NeedsDirection => Requesting && Director.Trip != Completed;

        // possible: everything that could happen here and with this passenger.
        public void Direct(Beat possible)
        {
            if (NeedsDirection) Director.Plan(Completed, Minute, possible, Spider.Pursuing);
        }

        public bool Select(int floor, Beat possible = Beat.Calm, bool mirror = true)
        {
            if (!CanSelect || !lift.Select(floor)) return false;
            wrong = floor != Destination;
            Spider.Selected(this,floor,requestTime);
            bool reserved = Odnoze.Selected(this, !wrong, mirror);
            if (wrong) ++Mistakes;
            else
            {
                // A pending encounter needs the doors or the journey for itself.
                if (reserved || Spider.Reserved && !Spider.Missed) possible = Beat.Calm;
                Scare.Plan(lift, Flicker, trial, Director.Depart(possible, requestTime), mirror);
            }
            if (Photographer)
            {
                if (wrong)
                {
                    MarianState.WrongFloor();
                    marianCorrection = PassengerLines.MarianRequest(Destination, MarianState, true);
                }
                travelTime = 0f;
                // Leave room for a longer replacement recording before any aside.
                conversation = wrong || reserved || Spider.Reserved || Scare.Kind != TestEvent.None || requestSeconds - requestTime > 3.8f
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
            if (Flicker.Visible || Scare.Active || Spider.Active) Director.Happened(Spider.Active && Spider.Violent);
            if (!rehearsal || Completed == 0) roster.Tick(dt);
            age += dt;
            var cue = PassengerCue;
            if (YieldsToSpider && lift.State == Door.Open && SpiderHeadStart < HeadStart)
                SpiderHeadStart = Math.Min(HeadStart,SpiderHeadStart + dt);
            else if (cue.Active) cue.Tick(dt, lift);

            switch (stage)
            {
                case Stage.Pickup:
                    if (lift.State == Door.Open || cue.EntersWithDoors && lift.State == Door.Opening) Board();
                    break;
                case Stage.Boarding:
                    // Give the guest time to settle before speaking.
                    if (cue.State == Phase.Riding && cue.Time >= delay) Enter(Stage.Riding);
                    break;
                case Stage.Riding:
                    // A manually requested rehearsal should not trigger a late
                    // reminder while the hands are busy. Let any current line finish.
                    if (Requesting && (!(Spider.Active || Odnoze.Active) || Speaking) && (!previewGesture || !Photographer || Speaking || WaitingReminder))
                        requestTime += dt;
                    if (conversation != null && lift.State == Door.Moving) travelTime += dt;
                    if (cue.State == Phase.Exiting) Enter(Stage.Exiting);
                    break;
                case Stage.Exiting:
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
