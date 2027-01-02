using System;
using UnityEditor;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;
using Guest = Winda.GuestCue.Phase;

namespace Winda
{
    public static class LiftChecks
    {
        const int Count = PassengerLines.FloorCount;
        const float Spacing = 3.2f, Epsilon = .0001f;

        [MenuItem("Hotel/Sprawdź nocną zmianę")]
        public static void CheckShift()
        {
            CheckCards();
            CheckSchedule();
            CheckMarianLines();
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (int seed in new[] { 12, 31, 1989 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var profiles = PassengerRoster.Sorted;
                var shift = new NightShift(lift, new System.Random(seed), TestEvent.None, Everyone());
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Nocna zmiana, {fps} FPS, seria {seed}, kurs {shift.Completed + 1}. " +
                        $"{lift.Current} → {lift.Target}, {lift.State}, {shift.Passenger.Name}, {shift.PassengerCue.State}.");
                }
                void CheckLine(GuestCue passenger, bool asking, bool exiting)
                {
                    string expected = null;
                    if (!asking && shift.Requesting && passenger.State == Guest.Riding)
                        expected = shift.Request(shift.WrongStop);
                    if (!exiting && passenger.State == Guest.Exiting)
                        expected = shift.Thanks;
                    Check(passenger.TakeLine(shift) == expected);
                    Check(passenger.TakeLine(shift) == null);
                }
                var leaving = new bool[profiles.Count];
                void Frame()
                {
                    bool asking = shift.Requesting;
                    for (int i = 0; i < leaving.Length; ++i) leaving[i] = shift.Cue(profiles[i].Id).State == Guest.Exiting;
                    lift.Tick(dt);
                    shift.Tick(dt);
                    int active = 0;
                    bool crossing = false;
                    for (int i = 0; i < leaving.Length; ++i)
                    {
                        var cue = shift.Cue(profiles[i].Id);
                        CheckLine(cue, asking, leaving[i]);
                        if (cue.Active) ++active;
                        crossing |= cue.Crossing;
                        Check(!shift.Waits(profiles[i].Id) || shift.Passenger == profiles[i]);
                    }
                    Check(active <= 1);
                    Check(shift.CanSelect == shift.Requesting);
                    if (crossing)
                        Check(lift.State == Phase.Open && lift.DoorOpen == 1f &&
                            !shift.CanSelect && !shift.Select((lift.Current + 1) % Count));
                }
                void Until(Func<bool> done)
                {
                    for (int i = 0; i < fps * 60 && !done(); ++i) Frame();
                    Check(done());
                }
                void GoTo(int floor)
                {
                    Check(shift.Select(floor));
                    // The first open doors must be at the selected floor, even on a wrong choice.
                    Until(() =>
                    {
                        Check(lift.Target == floor);
                        return lift.State == Phase.Open;
                    });
                    Check(lift.Current == floor);
                }

                Check(lift.Current == 0 && shift.PassengerCue.State == Guest.Boarding);
                // Track guests independently of the order in which the queue calls them.
                int[] floors = new int[profiles.Count], lines = new int[profiles.Count];
                bool[] visited = new bool[profiles.Count], lobby = new bool[profiles.Count];
                Array.Fill(lines, -1);
                for (int i = 0; i < floors.Length; ++i) floors[i] = profiles[i] == shift.Passenger ? 0 : profiles[i].Home;
                int previous = -1;
                for (int trip = 0; trip < 48; ++trip)
                {
                    Until(() => shift.Requesting);
                    int from = lift.Current, to = shift.Destination;
                    var passenger = shift.Passenger;
                    int who = 0;
                    while (profiles[who] != passenger) ++who;
                    int home = passenger.Home;
                    var cue = shift.PassengerCue;
                    Check(cue == shift.Cue(passenger.Id) && cue.State == Guest.Riding && cue.Asked);
                    Check(who != previous && from == floors[who]);
                    Check(from == home ? to == 0 || to == passenger.Visit : to == home);
                    if (trip == 0) Check(passenger.Id == GuestId.Businessman && to == home);
                    for (int i = 0; i < floors.Length; ++i)
                        if (i != who)
                            Check(shift.Note(profiles[i].Id).StartsWith(floors[i] == 0 ? "Parter" : $"Piętro {floors[i]}"));
                    Check(to >= 0 && to < Count && to != from);
                    Check(shift.Line >= 0 && shift.Line < PassengerLines.Count && Array.IndexOf(lines, shift.Line) < 0);
                    Check(!shift.WrongStop && shift.Speaking);
                    previous = who;
                    floors[who] = to;
                    lines[who] = shift.Line;
                    visited[who] |= to == passenger.Visit;
                    lobby[who] |= to == 0;

                    Check(!shift.Select(-1) && !shift.Select(Count) && !shift.Select(from));
                    if (trip > 0)
                    {
                        for (int i = 0; i < fps * 3; ++i) Frame();
                        Check(shift.Requesting && !shift.Speaking && lift.Current == from && lift.State == Phase.Open);
                    }
                    if (trip % 2 == 0)
                    {
                        int wrong = (from + 1) % Count;
                        if (wrong == to) wrong = (from + 2) % Count;
                        GoTo(wrong);
                        Check(shift.WrongStop && shift.Speaking && shift.Destination == to && shift.Completed == trip);
                        Check(cue.State == Guest.Riding && shift.Passenger == passenger && shift.Line == lines[who]);
                        GoTo(from);
                        Check(shift.WrongStop && shift.Destination == to);
                    }
                    GoTo(to);
                    Check(cue.State == Guest.Exiting);
                    Check(shift.SayingThanks && !shift.WrongStop && shift.Completed == trip);
                    Until(() => shift.Completed > trip);
                    Check(shift.Completed == trip + 1 && lift.State == Phase.Closed && lift.DoorOpen == 0f);
                }
                for (int i = 0; i < floors.Length; ++i) Check(visited[i] && lobby[i]);
            }
            Debug.Log("Sprawdzono kolejkę, trasy bez dodatkowych postojów, pomyłki i kwestie gości przy 24, 60 i 144 FPS.");
        }

        static GuestId[] Everyone()
        {
            var ids = new GuestId[PassengerRoster.Sorted.Count];
            for (int i = 0; i < ids.Length; ++i) ids[i] = PassengerRoster.Sorted[i].Id;
            return ids;
        }

        // The cards in the book. A mistake in one of them would show up only in the middle of a night.
        static void CheckCards()
        {
            var profiles = PassengerRoster.Sorted;
            if (profiles.Count < 3 || profiles[0].Id != GuestId.Marian || profiles[0].Home != 2 || profiles[0].Visit != 7 ||
                profiles[1].Id != GuestId.Helena || profiles[1].Home != 3 ||
                profiles[2].Id != GuestId.Businessman || profiles[2].Home != 4)
                throw new InvalidOperationException("Sprawdź kolejność i piętra w księdze gości.");
            for (int i = 0; i < profiles.Count; ++i)
            {
                var guest = profiles[i];
                void Check(bool ok, string what)
                {
                    if (!ok) throw new InvalidOperationException($"Karta gościa {guest.Name}. {what}");
                }
                Check((int)guest.Id == i, "Ustaw gości w kolejności z GuestId.");
                Check(guest.Home > 0 && guest.Home < Count && guest.Visit > 0 && guest.Visit < Count && guest.Visit != guest.Home,
                    "Sprawdź piętro pokoju i dodatkowe piętro.");
                Check(guest.Room / 100 == guest.Home, "Numer pokoju nie pasuje do piętra.");
                Check(guest.Walk.Boarding > 1f && guest.Walk.Exiting > 1f && guest.Walk.Farewell >= 0f, "Wpisz czas wejścia i wyjścia z klipów.");
                Check(guest.VisitLine.Contains("{0}"), "W prośbie o dodatkowe piętro brakuje {0}.");
                foreach (string text in new[] { guest.Name, guest.Description, guest.Habit, guest.Routine })
                    Check(!string.IsNullOrWhiteSpace(text), "Uzupełnij nazwę, opis, zwyczaj i trasy.");
                Check((int)guest.Test > 0 && Enum.IsDefined(typeof(TestEvent), guest.Test), "Dodaj numer próby do TestEvent.");
                for (int j = 0; j < i; ++j)
                    Check(profiles[j].Name != guest.Name && profiles[j].Room != guest.Room && profiles[j].Test != guest.Test,
                        $"Nazwa, pokój lub numer próby powtarza się u gościa {profiles[j].Name}.");
            }
        }

        static void CheckMarianLines()
        {
            void Expect(string line, int number, string floor = null)
            {
                if (string.IsNullOrWhiteSpace(line) || (floor != null && !line.Contains(floor)) ||
                    PassengerLines.MarianClip(line) != $"Audio/Marian/marian_{number:00}")
                    throw new InvalidOperationException($"Sprawdź kwestię Mariana nr {number} i jej przypisanie do nagrania.");
            }

            // First ride from the lobby in the console, then the regular schedule
            // from his room to reception, the roof and back home.
            Expect(PassengerLines.MarianRequest(2, 0, false), 1, "drugie");
            Expect(PassengerLines.MarianRequest(0, 0, false), 2, "parter");
            Expect(PassengerLines.MarianRequest(7, 2, false), 3, "siódme");
            Expect(PassengerLines.MarianRequest(2, 1, false), 4, "drugie");
            Expect(PassengerLines.MarianRequest(0, 4, false), 5, "parter");
            Expect(PassengerLines.MarianRequest(7, 6, false), 6, "siódme");
            Expect(PassengerLines.MarianRequest(2, 1, true), 7, "drugie");
            Expect(PassengerLines.MarianRequest(0, 0, true), 8, "parter");
            Expect(PassengerLines.MarianRequest(7, 2, true), 9, "siódme");
            Expect(PassengerLines.MarianWait, 10);
            Expect(PassengerLines.MarianThanks(0), 11);
            Expect(PassengerLines.MarianThanks(1), 12);
        }

        static void CheckSchedule()
        {
            foreach (bool late in new[] { false, true })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var shift = new NightShift(lift, new System.Random(12), TestEvent.None,
                    GuestId.Marian, GuestId.Helena, GuestId.Businessman);
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Kolejka gości, {NightShift.Clock(shift.Minute)}, opóźnienie {late}, kurs {shift.Completed + 1}.");
                }
                void Until(Func<bool> done)
                {
                    for (int i = 0; i < 600 && !done(); ++i)
                    {
                        lift.Tick(.1f);
                        shift.Tick(.1f);
                    }
                    Check(done());
                }

                Check(shift.Minute == 0 && NightShift.Clock(0) == "22:00" &&
                    NightShift.Clock(119) == "23:59" && NightShift.Clock(120) == "00:00");
                Check(shift.Note(GuestId.Marian).Contains("22:12") && shift.Note(GuestId.Helena).Contains("22:25"));
                shift.Tick(2f);
                Check(shift.Minute == 1);
                Until(() => shift.Requesting);
                if (late)
                {
                    // Both calls become due while the operator waits at the lobby.
                    int before = shift.Minute;
                    shift.Tick(50f);
                    Check(shift.Minute == before + 25 && shift.Requesting && shift.Completed == 0);
                    Check(shift.Note(GuestId.Marian).Contains("czeka") && shift.Note(GuestId.Helena).Contains("czeka"));
                }
                Check(shift.Select(shift.Destination));
                Until(() => shift.AnsweringCall);
                Check(shift.Passenger.Id == GuestId.Marian && lift.Target == shift.Passenger.Home);
                Check(late ? shift.Minute > 25 : shift.Minute == 12);
                Until(() => shift.Requesting);
                Check(shift.Destination == 0 && shift.Select(0));
                Until(() => shift.AnsweringCall);
                Check(shift.Passenger.Id == GuestId.Helena && lift.Target == shift.Passenger.Home);
                Check(shift.Note(GuestId.Marian).StartsWith("Parter"));
            }
        }

        [MenuItem("Hotel/Sprawdź zdarzenia w korytarzu")]
        public static void CheckHallEvents()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                CheckPainting(fps);
                foreach (int lamps in new[] { 1, 2, 5, 7 })
                foreach (bool calm in new[] { false, true })
                    CheckDarkHall(fps, lamps, calm);
                foreach (var id in new[] { TestEvent.HauntedPaintings, TestEvent.DarkCorridor })
                    CheckHallTest(fps, id);
            }
        }

        static void CheckPainting(int fps)
        {
            var random = new System.Random(28);
            var haunt = new PictureHaunt();
            for (int run = 0; run < 12; ++run)
            {
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException($"Żywy obraz, {fps} FPS, przebieg {run}, klatka {haunt.Frame}.");
                }
                haunt.Begin(random);
                Check(haunt.Active && haunt.Frame == 0f && haunt.Swing == 0f && haunt.Alive == 0f);
                int jerks = 0, looped = 0, steps = 0;
                for (; haunt.Active && steps < fps * 20; ++steps)
                {
                    haunt.Tick(1f / fps);
                    if (haunt.Jerk) ++jerks;
                    if (haunt.Frame >= PictureHaunt.LoopStart) ++looped;
                    Check(haunt.Frame >= 0f && haunt.Frame < PictureHaunt.LoopStart + PictureHaunt.LoopLength);
                    Check(haunt.Next >= 0f && haunt.Next < PictureHaunt.LoopStart + PictureHaunt.LoopLength);
                    // The two blended frames never mix the change with the loop.
                    Check(!haunt.Active || haunt.Frame >= PictureHaunt.LoopStart == haunt.Next >= PictureHaunt.LoopStart);
                    Check(haunt.Alive >= 0f && haunt.Alive <= 1f && Math.Abs(haunt.Swing) < 9f);
                }
                Check(!haunt.Active && jerks == 1 && looped > fps * 3);
                Check(haunt.Frame == 0f && haunt.Next == 0f && haunt.Alive == 0f && haunt.Swing == 0f);
            }
        }

        static void CheckDarkHall(int fps, int lamps, bool calm)
        {
            float dt = 1f / fps;
            var hall = new DarkHall();
            void Check(bool ok, string what)
            {
                if (!ok) throw new InvalidOperationException($"Gasnący korytarz, {what}. {fps} FPS, lampy {lamps}, spokojne światło {calm}.");
            }
            bool Normal() => !hall.Active && hall.LampsOut == 0 && hall.Lamps == 1f && hall.Place == -1 && hall.Eyes == 0f && hall.Cabin == 1f && !hall.Flash;
            var heard = new int[Enum.GetValues(typeof(DarkHall.Cue)).Length];

            hall.Begin(lamps, calm);
            int place = -1;
            for (int i = 0; hall.Active && i < fps * 60; ++i)
            {
                hall.Tick(dt, Phase.Open, 1f);
                foreach (var cue in hall.Sounds) ++heard[(int)cue];
                Check(hall.Place <= place + 1 || hall.Place == -1, "gość przeskoczył miejsce");
                if (hall.Place >= 0)
                {
                    Check(hall.Place >= place, "gość się cofnął");
                    place = hall.Place;
                    Check(hall.Flash || hall.LampsOut == lamps && hall.Lamps == 0f, "lampa świeci przy gościu");
                }
                Check(hall.LampsOut >= 0 && hall.LampsOut <= lamps && hall.Lamps >= 0f && hall.Lamps <= 1f, "zła liczba lamp");
                if (calm) Check(hall.Cabin >= .34f && (!hall.Flash || hall.Lamps <= .36f), "za silny błysk");
            }
            Check(Normal() && place == DarkHall.Places - 1, "zły koniec");
            Check(heard[(int)DarkHall.Cue.Lamp] == lamps && heard[(int)DarkHall.Cue.Step] == DarkHall.Places - 1 &&
                  heard[(int)DarkHall.Cue.Flash] == DarkHall.Places - 1 && heard[(int)DarkHall.Cue.Breath] == 1 &&
                  heard[(int)DarkHall.Cue.Blackout] == 1 && heard[(int)DarkHall.Cue.Tap] == 0, "złe dźwięki");

            // Pressing a button early cancels the event. Later the visitor reaches the closing doors.
            foreach (float moment in new[] { .5f, 3f, hall.Duration - 3f })
            {
                hall.Begin(lamps, calm);
                for (float t = 0f; t < moment; t += dt) hall.Tick(dt, Phase.Open, 1f);
                bool started = hall.LampsOut > 0;
                for (float open = 1f; open > 0f; open -= dt) hall.Tick(dt, Phase.Closing, open);
                Check(started == hall.Active && (!started || hall.Place == DarkHall.Places - 1 && hall.Eyes == 1f && hall.Cabin == 1f), "zła ucieczka");
                hall.Tick(dt, Phase.Moving, 0f);
                Check(hall.Sounds.Contains(DarkHall.Cue.Tap) == started && Normal(), "zdarzenie trwa w czasie jazdy");
            }
        }

        // Tests 28 and 29 keep the ordinary schedule, so every floor can be visited.
        static void CheckHallTest(int fps, TestEvent id)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = TestPlan.Begin(id, lift);
            int stops = 0;
            for (int i = 0; i < fps * 240 && stops < 4; ++i)
            {
                lift.Tick(1f / fps);
                shift.Tick(1f / fps);
                if (!shift.Requesting) continue;
                if (shift.Passenger.Id != GuestId.Marian || !shift.Select(shift.Destination))
                    throw new InvalidOperationException($"Próba {id} zatrzymała się na piętrze {lift.Current}.");
                ++stops;
            }
            if (stops < 4 || shift.Flicker.Planned) throw new InvalidOperationException($"Próba {id} nie prowadzi przez piętra.");
        }

        [MenuItem("Hotel/Sprawdź scenariusze panelu testowego")]
        public static void CheckTestPlans()
        {
            if (Enum.GetValues(typeof(TestEvent)).Length != PassengerRoster.Sorted.Count + 4 + RideScares.Count + SpiderDirector.Count + OdnozeEvent.Count ||
                (int)TestEvent.MirrorFlicker != 27 || (int)TestEvent.HauntedPaintings != 28 || (int)TestEvent.DarkCorridor != 29 ||
                (int)TestEvent.OdnozeCeiling != 87 || (int)TestEvent.OdnozeRush != 88 || (int)TestEvent.OdnozeBlind != 89 ||
                (int)TestEvent.OdnozeDead != 90 || (int)TestEvent.OdnozePry != 91 || (int)TestEvent.OdnozeDrop != 92 ||
                (int)TestEvent.OdnozeFlee != 93 || (int)TestEvent.OdnozeMirror != 94 || (int)TestEvent.OdnozeWatcher != 95)
                throw new InvalidOperationException("Sprawdź numery prób w pełnej obsadzie.");

            CheckSpider();
            CheckOdnoze();
            // Keep validating every route, even when the station only offers Marian.
            foreach (int fps in new[] { 24, 60, 144 })
            {
                for (int number = 30; number < 30 + RideScares.Count; ++number)
                {
                    CheckRide(fps,(TestEvent)number,false);
                    CheckRide(fps,(TestEvent)number,true);
                }
                CheckMarianWait(fps);
                CheckFlicker(fps, TestEvent.MirrorFlicker, false);
                CheckFlicker(fps, TestEvent.MirrorFlicker, true);
                foreach (var profile in PassengerRoster.Sorted) CheckFlicker(fps, profile.Test, false);
            }
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (var profile in PassengerRoster.Sorted)
            foreach (bool mistake in new[] { false, true })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var shift = TestPlan.Begin(profile.Test, lift);
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Panel testowy, {profile.Name}, {fps} FPS, pomyłka {mistake}. " +
                        $"Piętro {lift.Current}, cel {lift.Target}, drzwi {lift.State}.");
                }
                Check(lift.State == Phase.Open && lift.Current == 0 && shift != null && shift.Passenger == profile);
                int floor = profile.Home;
                Check(shift.Destination == floor && !shift.Select(floor));
                var cue = shift.PassengerCue;
                bool Boarding() => cue.State == Guest.Boarding;
                bool Exiting() => cue.State == Guest.Exiting;
                Check(cue == shift.Cue(profile.Id) && Boarding());
                foreach (var other in PassengerRoster.Sorted) Check((shift.Cue(other.Id) != null) == (other == profile));
                float dt = 1f / fps;
                int entryFrames = 0, exitFrames = 0, asks = 0;
                bool thanked = false;
                for (int i = 0; i < fps * 60 && shift.Completed == 0; ++i)
                {
                    if (Boarding()) ++entryFrames;
                    if (Exiting()) ++exitFrames;
                    lift.Tick(dt);
                    shift.Tick(dt);
                    Check(shift.Destination == floor && shift.Passenger == profile);
                    if (Boarding() || Exiting()) Check(lift.State == Phase.Open && !shift.CanSelect);
                    string line = cue.TakeLine(shift);
                    if (shift.Requesting)
                    {
                        bool reminder = asks == 1;
                        Check(!thanked && asks <= (mistake ? 1 : 0) && lift.Current == asks && shift.WrongStop == reminder);
                        Check(line == shift.Request(reminder));
                        int target = mistake && !reminder ? 1 : floor;
                        Check(shift.Select(target) && lift.Target == target);
                        ++asks;
                    }
                    else if (shift.SayingThanks && !thanked)
                    {
                        Check(lift.Current == floor && Exiting());
                        Check(line == shift.Thanks);
                        thanked = true;
                    }
                    else Check(line == null);
                }
                Check(Math.Abs(entryFrames * dt - profile.Walk.Boarding) <= dt + Epsilon);
                Check(Math.Abs(exitFrames * dt - profile.Walk.Exiting) <= dt + Epsilon);
                Check(asks == (mistake ? 2 : 1) && thanked && shift.Completed == 1 && lift.State == Phase.Closed);
                Check(!cue.Active);
                if (profile.Id != GuestId.Marian)
                {
                    shift.Tick(60f);
                    Check(!shift.AnsweringCall && !shift.CanSelect && lift.State == Phase.Closed);
                    continue;
                }

                // K24 repeats the same guest's routine, including a second trip to the roof.
                foreach (int next in new[] { 7, 2, 0, 2, 7, 2, 0 })
                {
                    int from = lift.Current, completed = shift.Completed;
                    for (int i = 0; i < fps * 40 && shift.Completed == completed; ++i)
                    {
                        lift.Tick(dt);
                        shift.Tick(dt);
                        Check(shift.Passenger == profile);
                        if (!shift.Requesting) continue;
                        Check(lift.Current == from && shift.Destination == next && shift.Select(next));
                    }
                    Check(shift.Completed == completed + 1 && lift.Current == next && lift.State == Phase.Closed);
                }
            }
            Debug.Log("Sprawdzono kursy trojga gości, przypomnienie Mariana, pomyłki, migotanie oraz próby 30–37.");
        }

        [MenuItem("Hotel/Sprawdź spotkania z Pająkiem")]
        public static void CheckSpider()
        {
            if (SpiderCatalog.Count > 64 || SpiderCatalog.Count != 2 + (TestEvent.SpiderHunt - TestEvent.SpiderHang)) throw new InvalidOperationException("Sprawdź liczbę prób Pająka.");
            for (int i = 0; i < SpiderCatalog.Count; ++i)
            {
                var id = SpiderCatalog.Event(i);
                if (!Enum.IsDefined(typeof(TestEvent),id) || SpiderCatalog.Index(id) != i ||
                    TestPlan.ForStation(id) != id || string.IsNullOrEmpty(SpiderCatalog.Title(id)) ||
                    string.IsNullOrEmpty(SpiderCatalog.Hint(id)) || !(SpiderCatalog.Duration(id) > 0f))
                    throw new InvalidOperationException($"Brak próby Pająka {(int)id} w konsoli.");
                foreach (int fps in new[] { 24, 60, 144 })
                {
                    SpiderTrip(id,fps,false);
                    SpiderTrip(id,fps,true);
                }
            }
            Debug.Log($"Sprawdzono spotkania z Pająkiem ({SpiderCatalog.Count}), pomyłki i powrót do jazdy przy 24, 60 i 144 FPS.");
        }

        static void SpiderTrip(TestEvent id, int fps, bool mistake)
        {
            var lift = new LiftMotion(Count,Spacing,1f,2f);
            var night = TestPlan.Begin(id,lift);
            var brain = night.Spider;
            int trips = SpiderDirector.Series(id) ? 4 : 1;
            float dt = 1f/fps, wait = 0, yielding = 0, settle = 0;
            int seen = 0;
            bool missed = false, caught = false, reopened = false, frozen = false, released = false;
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException(
                    $"Pająk {(int)id}, {fps} FPS, pomyłka {mistake}, piętro {lift.Current}, faza {lift.State}, czas {brain.Time:F2}.");
            }
            Check(night.Destination == (SpiderDirector.Rooms(id) ? 0 : 2));
            for (int i = 0; i < fps * 200 && night.Completed < trips; ++i)
            {
                lift.Tick(dt);
                night.Tick(dt);
                night.Direct((Beat)~0);
                wait = night.Requesting ? wait + dt : 0f;
                bool glass = wait > 2.4f;
                float previous = brain.Time;
                bool hunting = id == TestEvent.SpiderHunt;
                float turn = hunting && night.Requesting ? (night.Completed % 2 == 0 ? -31f : 31f) : 0f;
                bool turnTest = id == TestEvent.SpiderEcho || id == TestEvent.SpiderEavesdrop;
                if (turnTest && wait >= 3f) turn = -38f;
                brain.Tick(dt,night,id,true,true,false,!glass,glass && !hunting && !turnTest,true,turn,0f,null);
                if (brain.Active && hunting)
                    Check(brain.HuntSide == (night.Completed % 2 == 0 ? -1f : 1f));
                if (brain.Active && turnTest)
                {
                    if (wait >= 3f && wait < 3.25f) Check(brain.Noise > .70f);
                    if (wait > 5f) Check(brain.Noise == 0f && brain.EchoYaw < -35f);
                }
                Check(!night.Flicker.Planned && !night.Scare.Active && lift.Current >= 0 && lift.Current < Count);
                if (lift.State == Phase.Moving) Check(lift.DoorOpen == 0f && !night.CanSelect);
                if (brain.Active)
                {
                    Check(brain.Kind == id && brain.Progress >= 0f && brain.Progress <= 1f);
                    if (brain.Progress > .85f) seen |= 1 << night.Completed;
                    if (brain.Frozen) { Check(previous == brain.Time); frozen = true; }
                    else if (frozen && brain.Time > previous) released = true;
                    if (SpiderDirector.OnExit(id)) Check(night.Marian.State == Guest.Exiting);
                    if (id == TestEvent.SpiderPassenger && brain.Departed)
                    {
                        if (lift.State == Phase.Moving) Check(brain.Boarding == 1f);
                        if (lift.Current == night.Destination && night.Marian.State == Guest.Riding)
                        {
                            Check(!night.CanSelect && night.ExitBlend >= settle);
                            settle = night.ExitBlend;
                            if (lift.State == Phase.Open) { Check(brain.Leaving > 0f); yielding += dt; }
                        }
                    }
                    if (id == TestEvent.SpiderPry)
                    {
                        Check(lift.State == Phase.Closing);
                        if (lift.DoorOpen < .18f) caught = true;
                        if (caught && lift.DoorOpen > .43f) reopened = true;
                    }
                    if (SpiderDirector.Series(id)) Check(brain.Pass == night.Completed);
                    if (SpiderDirector.Ride(id)) Check(lift.State == Phase.Moving);
                    float before = brain.Time;
                    brain.Tick(0,night,id,true,true,false,false,false,false,0,0,null);
                    Check(brain.Time == before);
                }
                if (!night.Requesting) continue;
                if (mistake && !missed && wait > 1f)
                {
                    missed = true;
                    Check(night.Select(1,(Beat)~0) && !brain.Active);
                }
                else if (wait >= 13f || id == TestEvent.SpiderPassenger && !mistake)
                    Check(night.Select(night.Destination,(Beat)~0));
            }
            Check(night.Completed == trips && seen == (1 << trips)-1 && lift.State == Phase.Closed);
            Check(!brain.Active && !brain.Frozen && !night.Marian.Active && missed == mistake);
            if (id == TestEvent.SpiderFreeze) Check(frozen && released);
            if (id == TestEvent.SpiderPry) Check(caught && reopened);
            if (id == TestEvent.SpiderPassenger) Check(yielding >= 1.29f && yielding < 1.31f + dt && settle == 1f);
        }

        // Uses internal classes of the game, so the code lives in CastChecks.
        [MenuItem("Hotel/Sprawdź pasażerów i zapiski")]
        public static void CheckCast() => CastChecks.Run();

        [MenuItem("Hotel/Sprawdź spotkania z Odnóżem")]
        public static void CheckOdnoze()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            for (var id = TestEvent.OdnozeCeiling; id <= TestEvent.OdnozeWatcher; ++id)
            foreach (bool escape in new[] { true, false })
            {
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException($"Próba {(int)id}, {fps} FPS, odjazd w trakcie spotkania {escape}.");
                }
                float dt = 1f / fps;
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var night = TestPlan.Begin(id, lift);
                Check(!SpiderDirector.Supports(id) && OdnozeEvent.Supports(id));
                Check(lift.Current == 2 && night.Destination == 0);
                var encounter = night.Odnoze;
                bool departure = OdnozeEvent.OnDeparture(id);
                bool seen = false, ended = false, frozen = false, near = false, released = false;
                bool caught = false, opened = false;
                float waited = 0f, last = 0f;
                for (int i = 0; i < fps * 75 && night.Completed == 0; ++i)
                {
                    lift.Tick(dt);
                    night.Tick(dt);
                    if (night.NeedsDirection) night.Direct(Beat.Calm);
                    if (night.Requesting) waited += dt;
                    bool watching = waited < 3.6f || waited > 7.6f;
                    encounter.Tick(dt, night, watching, mirrorFocused: !watching);
                    if (encounter.Active)
                    {
                        Check(!ended && encounter.Kind == id && !night.WrongStop && encounter.Landing == 2);
                        Check(!night.Flicker.Planned && !night.Scare.Active && !night.Spider.Active);
                        Check(encounter.Progress >= last && encounter.Progress < 1f);
                        last = encounter.Progress;
                        float age = encounter.Time;
                        encounter.Tick(0f, night, !watching);
                        Check(encounter.Active && encounter.Progress == last && age == encounter.Time);
                        if (id == TestEvent.OdnozePry)
                        {
                            Check(!escape && lift.State == Phase.Closing);
                            caught |= lift.DoorOpen < .17f;
                            opened |= caught && lift.DoorOpen > .47f;
                        }
                        else if (id == TestEvent.OdnozeMirror)
                        {
                            Check(!escape && lift.State == Phase.Moving && lift.DoorOpen == 0f);
                            Check(encounter.Watching == !watching);
                        }
                        else Check(night.Requesting && lift.DoorOpen == 1f);
                        seen = true;
                        if (id == TestEvent.OdnozeBlind)
                        {
                            if (waited > 3f && waited < 3.5f) { Check(encounter.Progress == OdnozeEvent.StopAt); frozen = true; }
                            if (waited > 7f && waited < 7.5f) { Check(encounter.Progress == OdnozeEvent.RevealAt); near = true; }
                            released |= encounter.Progress > OdnozeEvent.RevealAt;
                        }
                    }
                    else if (seen) ended = true;
                    bool ready = departure ? waited >= 2f : escape ? encounter.Progress > .18f : ended;
                    if (night.Requesting && (night.WrongStop || ready))
                    {
                        Check(night.Select(escape && !night.WrongStop ? 1 : 0));
                        Check(!encounter.Active);
                    }
                }
                Check(night.Completed == 1 && lift.Current == 0 && night.Mistakes == (escape ? 1 : 0));
                if (departure && escape) Check(!seen);
                else Check(seen && ended);
                if (departure && !escape) Check(last > .97f);
                if (!escape && id == TestEvent.OdnozePry) Check(caught && opened);
                if (!escape && id == TestEvent.OdnozeBlind) Check(frozen && near && released);
            }
            Debug.Log("Sprawdzono spotkania z Odnóżem, zmianę kierunku patrzenia i wcześniejszy odjazd przy 24, 60 i 144 FPS.");
        }

        // How the director divides the night between calm and fear, for a quick and a slow operator.
        // The landings need the scene, so here only their clock runs, see HallEvents.
        [MenuItem("Hotel/Sprawdź tempo straszenia")]
        public static void CheckPacing()
        {
            var kinds = new int[Index(Beat.Odnoze) + 1];
            foreach (float stay in new[] { .6f, 1.5f, 3f, 6f, 12f })
            {
                int rides = 0, events = 0;
                for (int seed = 0; seed < 60; ++seed)
                {
                    var night = Night(seed, stay, 1f, Everything, kinds, GuestId.Marian);
                    rides += night.rides;
                    events += night.events;
                }
                float share = (float)events / rides;
                if (share < .38f || share > .56f)
                    throw new InvalidOperationException($"Reżyser straszy w {share:P0} kursów, gdy operator czeka {stay} s.");
            }
            foreach (Beat beat in new[] { Beat.Painting, Beat.DarkHall, Beat.Spider, Beat.Flicker, Beat.Cabin, Beat.Shock, Beat.Odnoze })
                if (kinds[Index(beat)] < 60) throw new InvalidOperationException($"Reżyser prawie nie wybiera zdarzenia {beat}.");

            for (int seed = 0; seed < 40; ++seed)
            {
                // Other guests meet only what happens on the landing. The whole hotel and Helena alone.
                Night(seed, 5f, 1f, Everything, null, Everyone());
                Night(seed, 5f, 1f, Beat.Landing, null, GuestId.Helena);
                if (Night(seed, 5f, 0f, Everything, null, GuestId.Marian).events != 0)
                    throw new InvalidOperationException("Noc bez straszenia nie jest spokojna.");
                // The number of the night repeats it.
                if (Night(seed, 4f, 1f, Everything, null, GuestId.Marian).story != Night(seed, 4f, 1f, Everything, null, GuestId.Marian).story)
                    throw new InvalidOperationException("Ta sama noc przebiega inaczej.");
            }
            if (Night(1, 4f, 1f, Everything, null, GuestId.Marian).story == Night(2, 4f, 1f, Everything, null, GuestId.Marian).story)
                throw new InvalidOperationException("Dwie różne noce są takie same.");
            Debug.Log("Sprawdzono spokojny początek, przerwy, liczbę zdarzeń z rzędu i udział wszystkich rodzajów straszenia.");
        }

        const Beat Everything = Beat.Landing | Beat.Journey | Beat.Spider | Beat.Odnoze;

        static int Index(Beat beat)
        {
            int index = 0;
            for (int bits = (int)beat; bits > 0; bits >>= 1) ++index;
            return index;
        }

        static (int rides, int events, string story) Night(int seed, float stay, float intensity, Beat possible, int[] kinds, params GuestId[] guests)
        {
            const float dt = .05f;
            const int trips = 24;
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var night = new NightShift(lift, new System.Random(24), TestEvent.None, guests, seed);
            var director = night.Director;
            director.Intensity = intensity;
            var luck = new System.Random(seed);
            string story = "";
            int calm = 0, row = 0, events = 0, rest = 0;
            int ceilingTrip = -6;
            TestEvent lastCeiling = TestEvent.None;
            void Check(bool ok, string what)
            {
                if (!ok) throw new InvalidOperationException($"Reżyser, noc {seed}, kurs {night.Completed + 1}, postój {stay} s. {what} Przebieg: {story}");
            }
            for (int trip = 0; trip < trips; ++trip)
            {
                bool pursued = false, seen = false, strong = false, begun = false;
                float wait = 0f, delay = .35f + .65f * (float)luck.NextDouble();
                float asked = 0f;
                var last = Beat.Calm;
                bool glass = (seed & 1) == 0;
                for (int i = 0; i < 20 * 200 && night.Completed == trip; ++i)
                {
                    lift.Tick(dt);
                    night.Tick(dt);
                    var here = night.Passenger.Id == GuestId.Marian ? possible : possible & (Beat.Landing | Beat.Odnoze);
                    if (!OdnozeEvent.Floor(lift.Current)) here &= ~Beat.Odnoze;
                    if (night.NeedsDirection)
                    {
                        pursued = night.Spider.Pursuing;
                        night.Direct(here);
                        Check(night.Director.Trip == trip && !director.Played, "Reżyser nie zaczął kursu od nowa.");
                    }
                    night.Spider.Tick(dt, night, TestEvent.None, director.Wants(Beat.Spider), true, false, true, false, true, 0f, 0f, null);
                    night.Odnoze.Tick(dt, night, asked < 2f || asked > 6f, mirror: glass);
                    if (!glass) Check(night.Odnoze.Kind != TestEvent.OdnozeMirror, "Wybrano Odnóże w wyłączonym lustrze.");
                    if (night.Odnoze.Active)
                    {
                        Check(director.Wants(Beat.Odnoze) && OdnozeEvent.Floor(night.Odnoze.Landing), "Odnóże bez zgody reżysera albo na niewłaściwym piętrze.");
                        if (night.Odnoze.Kind == TestEvent.OdnozeMirror)
                            Check(lift.State == Phase.Moving && lift.DoorOpen == 0f, "Odbicie Odnóża poza jazdą.");
                        else Check(lift.Current == night.Odnoze.Landing, "Odnóże opuściło swoje piętro.");
                        Check(!night.Spider.Active && !night.Scare.Active && !night.Flicker.Planned && !begun, "Odnóże i inne zdarzenie naraz.");
                        if (ceilingTrip != trip)
                        {
                            Check(night.Minute >= 60 && trip - ceilingTrip >= 6, "Odnóże przyszło za wcześnie.");
                            Check(lastCeiling != night.Odnoze.Kind, "Dwa takie same spotkania z Odnóżem.");
                            lastCeiling = night.Odnoze.Kind;
                            ceilingTrip = trip;
                        }
                        strong |= night.Odnoze.Attacked;
                    }
                    if (director.Landing != Beat.Calm && lift.DoorOpen > 0f)
                    {
                        if (night.Requesting && !begun && (wait += dt) > delay * director.Patience)
                        {
                            begun = true;
                            wait = director.Landing == Beat.Painting ? 0f : PictureHaunt.Hidden;
                        }
                        if (begun && (wait += dt) > PictureHaunt.Hidden) director.Happened();
                    }
                    if (night.Requesting && (asked += dt) > stay) Check(night.Select(night.Destination, here), "Winda nie ruszyła.");
                    if (director.Trip != trip) continue;
                    if (night.Scare.Active || night.Flicker.Visible || night.Spider.Active || director.Played) seen = true;
                    strong |= night.Spider.Active && night.Spider.Violent;
                    if (night.Scare.Active)
                    {
                        Check(!night.Spider.Active && !night.Flicker.Planned, "Dwa zdarzenia naraz.");
                        Check(director.Choice == (RideScares.Major(night.Scare.Kind) ? Beat.Shock : Beat.Cabin), "Zdarzenie w kabinie bez zgody reżysera.");
                    }
                    if (night.Flicker.Visible) Check(director.Choice == Beat.Flicker, "Migotanie bez zgody reżysera.");
                    if (night.Spider.Active) Check(director.Choice == Beat.Spider, "Pająk bez zgody reżysera.");
                    if (director.Choice != Beat.Calm) last = director.Choice;
                }
                Check(night.Completed == trip + 1, "Kurs się nie skończył.");
                strong |= last == Beat.Shock || last == Beat.DarkHall;
                story += seen ? (char)('a' + Index(last)) : '-';
                if (seen)
                {
                    Check(trip > 0, "Zdarzenie w pierwszym kursie.");
                    Check(pursued || rest == 0, "Brak odpoczynku po mocnym zdarzeniu.");
                    Check(pursued || row < ScareDirector.LongestRow, "Za dużo zdarzeń z rzędu.");
                    ++events;
                    ++row;
                    calm = 0;
                    rest = strong ? ScareDirector.StrongRest : 0;
                    if (kinds != null) ++kinds[Index(last)];
                }
                else
                {
                    row = 0;
                    ++calm;
                    if (rest > 0) --rest;
                    // With Marian something can always happen on the way. The others meet only the landings.
                    bool sure = guests.Length == 1 && guests[0] == GuestId.Marian;
                    if (intensity >= 1f && (sure || stay >= 3f)) Check(calm <= ScareDirector.LongestCalm + (sure ? 0 : 1), "Za długo spokojnie.");
                }
            }
            return (trips, events, story);
        }

        // A wrong floor delays the forced event. The normal shift, cutscenes
        // and test button all use these same public clocks.
        static void CheckRide(int fps, TestEvent id, bool mistake)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var night = TestPlan.Begin(TestPlan.ForStation(id), lift);
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException(
                    $"Próba {(int)id}, {fps} FPS, pomyłka {mistake}, piętro {lift.DisplayFloor}, faza {lift.State}.");
            }
            Check(night != null && night.Destination == 2 && night.Passenger.Id == GuestId.Marian);
            float dt = 1f / fps, last = -1f;
            bool accepted = false, missed = false, finished = false, basement = false, allLit = false;
            bool talking = false, silent = false;
            var scare = night.Scare;
            for (int tick = 0; tick < 60 * fps && night.Completed == 0; ++tick)
            {
                float height = lift.Height;
                lift.Tick(dt);
                night.Tick(dt);
                Check(lift.Current >= 0 && lift.Current < Count && Mathf.Abs(lift.Height - height) <= 2f * dt + Epsilon);
                if (lift.State == Phase.Moving) Check(lift.DoorOpen == 0f && !night.CanSelect);
                if (night.Requesting)
                {
                    if (mistake && !missed)
                    {
                        missed = true;
                        Check(night.Select(1,(Beat)~0) && scare.Kind == TestEvent.None);
                    }
                    else
                    {
                        Check(!accepted && night.WrongStop == missed && night.Select(2,(Beat)~0));
                        accepted = true;
                        Check(scare.Kind == id);
                    }
                }
                Check(!night.Flicker.Planned);
                if (!scare.Active)
                {
                    if (last >= 0f) finished = true;
                    continue;
                }
                Check(!finished && accepted && scare.Is(id) && scare.Progress >= last && scare.Progress <= 1f);
                last = scare.Progress;
                night.Tick(0f);
                Check(scare.Progress == last && !night.Select(5) && lift.Target == 2);
                if (id == TestEvent.RoguePanel)
                {
                    Check(lift.State == Phase.Closing && lift.DoorOpen == 1f && scare.FalseFloor >= 0 && scare.FalseFloor < Count);
                    allLit |= scare.FalseFloor == 7;
                }
                else Check(lift.State == Phase.Moving && scare.FalseFloor == -1);
                if (lift.DisplayFloor == -1 && lift.Direction == 0)
                {
                    Check(Mathf.Abs(lift.Height + Spacing) < Epsilon);
                    basement = true;
                }
                if (id == TestEvent.BehindYou)
                {
                    if (last < RideScares.SilenceAt) talking |= night.SmallTalk == PassengerLines.Interrupted;
                    else { Check(night.SmallTalk == null); silent = true; }
                }
            }
            Check(finished && missed == mistake && night.Completed == 1 && lift.Current == 2 && lift.State == Phase.Closed);
            Check(scare.Kind == TestEvent.None && !scare.Active && scare.FalseFloor == -1 && !night.Flicker.Visible);
            Check(basement == (id == TestEvent.Basement) && allLit == (id == TestEvent.RoguePanel));
            Check(id != TestEvent.BehindYou || talking && silent);
        }

        // Test 27 always flickers. An ordinary first ride never does, whatever could happen on it.
        static void CheckFlicker(int fps, TestEvent id, bool mistake)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = TestPlan.Begin(id, lift);
            bool forced = id == TestEvent.MirrorFlicker;
            bool expected = forced;
            float dt = 1f / fps;
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException(
                    $"Migotanie, próba {(int)id}, {fps} FPS, pomyłka {mistake}, faza {lift.State}.");
            }
            Check(shift != null && (!forced || shift.Passenger.Id == GuestId.Marian && shift.Destination == 2));
            var effect = shift.Flicker;
            int pulses = 0, last = 0, frames = 0, previousLength = 0;
            bool corrected = !mistake, stared = false;
            for (int i = 0; i < fps * 45 && shift.Completed == 0; ++i)
            {
                lift.Tick(dt);
                shift.Tick(dt);
                if (shift.Requesting)
                {
                    if (shift.WrongStop) corrected = true;
                    shift.Direct(Everything);
                    Check(shift.Select(corrected ? shift.Destination : 1, Everything));
                    Check(effect.Planned == (expected && corrected));
                }
                Check(effect.Visible == (effect.Brightness < 1f));
                if (effect.Visible)
                {
                    Check(expected && corrected && lift.State == Phase.Moving && lift.DoorOpen == 0f);
                    if (last == 0)
                    {
                        Check(!stared && effect.Pulse == ++pulses);
                        float light = effect.Brightness;
                        shift.Tick(0f);
                        Check(effect.Pulse == pulses && effect.Brightness == light);
                    }
                    Check(effect.Pulse == pulses);
                    ++frames;
                    if (effect.Staring) stared = true;
                }
                else if (last != 0)
                {
                    Check(frames >= previousLength && frames > 0);
                    previousLength = frames;
                    frames = 0;
                }
                last = effect.Pulse;
            }
            Check(shift.Completed == 1 && lift.State == Phase.Closed && !effect.Planned &&
                  !effect.Visible && !effect.Staring && effect.Brightness == 1f);
            Check(expected ? stared && pulses >= 3 && pulses <= 4 && previousLength >= fps * .31f : pulses == 0);
        }

        static void CheckMarianWait(int fps)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = TestPlan.Begin(TestEvent.MarianRide, lift);
            float dt = 1f / fps;
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException(
                    $"Marian, {fps} FPS, piętro {lift.Current}. Sprawdź prośbę o piętro i przypomnienie po 10 sekundach.");
            }
            void Frame()
            {
                lift.Tick(dt);
                shift.Tick(dt);
            }

            foreach (bool wrong in new[] { false, true })
            {
                for (int i = 0; i < fps * 20 && !shift.Requesting; ++i)
                {
                    Check(shift.Marian.TakeLine(shift) == null);
                    Frame();
                }
                Check(shift.Requesting && shift.WrongStop == wrong && shift.Destination == 2);
                Check(shift.Marian.TakeLine(shift) == shift.Request(wrong));
                int reminders = 0;
                for (int frame = 1; frame <= fps * 22; ++frame)
                {
                    Frame();
                    Check(shift.Requesting && shift.WrongStop == wrong && lift.State == Phase.Open);
                    string line = shift.Marian.TakeLine(shift);
                    if (line == null) continue;
                    Check(!wrong && shift.WaitingReminder && line == shift.WaitingLine);
                    Check(Math.Abs(frame * dt - 10f) <= dt + Epsilon);
                    Check(shift.Marian.TakeLine(shift) == null);
                    ++reminders;
                }
                Check(reminders == (wrong ? 0 : 1));
                Check(shift.Select(wrong ? 2 : 1));
            }
        }

        [MenuItem("Hotel/Sprawdź model gracza")]
        public static void CheckAvatar()
        {
            foreach (int pitch in new[] { -62, -24, -5, 0, 4, 24, 60 })
            for (int yaw = -180; yaw <= 180; yaw += 2)
            {
                Quaternion aim = Quaternion.Euler(pitch, yaw, 0f);
                OperatorAvatar.Solve(aim, out var body, out var face, out var eye);
                Quaternion rotation = Quaternion.Inverse(body) * face;
                Vector3 pivot = OperatorAvatar.Neck - rotation * OperatorAvatar.Neck;
                Vector3 point = body * (pivot + rotation * OperatorAvatar.Eyes);
                Vector3 forward = Quaternion.Euler(Mathf.Clamp(pitch, -24, 24), yaw, 0f) * Vector3.forward;
                if ((point - eye).sqrMagnitude > 1e-8f ||
                    Vector3.Dot(face * Vector3.back, forward) < .9999f ||
                    Vector3.Angle(body * Vector3.back, face * Vector3.back) > 40.1f)
                    throw new InvalidOperationException($"Błędna pozycja operatora przy obrocie {yaw} i pochyleniu {pitch}.");
            }
            Debug.Log("Sprawdzono oś obrotu głowy, kierunek spojrzenia i pozycję oczu.");
        }

        [MenuItem("Hotel/Sprawdź gest biznesmena")]
        public static void CheckWatch()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var watch = new WatchGesture();
                float dt = 1f / fps;
                void Advance(float seconds)
                {
                    for (int i = 0; i < Mathf.RoundToInt(seconds * fps); i++)
                        watch.Tick(dt, false);
                }
                void AtRest()
                {
                    if (watch.Playing || watch.Arm != 0f || watch.Glance != 0f)
                        throw new InvalidOperationException($"Biznesmen nie wrócił do pozycji spoczynkowej przy {fps} FPS.");
                }
                AtRest();
                watch.Start(3f);
                Advance(1.5f);
                if (watch.Arm < .99f || watch.Glance < .99f)
                    throw new InvalidOperationException("Sprawdź synchronizację ręki i spojrzenia.");
                Advance(2.85f);
                if (watch.Glance >= watch.Arm || watch.Arm >= 1f)
                    throw new InvalidOperationException("Sprawdź opuszczanie ręki po zerknięciu na zegarek.");
                Advance(1f);
                AtRest();
                foreach (float phase in new[] { .2f, .8f, 2f, 4.6f })
                {
                    watch.Start(3f);
                    Advance(phase);
                    watch.Tick(dt, true);
                    Advance(.8f);
                    AtRest();
                }
            }
            Debug.Log("Sprawdzono spojrzenie na zegarek i powrót do spoczynku przy wysiadaniu.");
        }

        [MenuItem("Hotel/Sprawdź ruch windy")]
        public static void CheckMotion()
        {
            for (int from = 0; from < Count; ++from)
            for (int to = 0; to < Count; ++to)
            {
                if (from == to) continue;
                float reference = Ride(from, to, 144);
                foreach (int fps in new[] { 24, 60 })
                    if (Math.Abs(Ride(from, to, fps) - reference) > 1f / fps + 1f / 144)
                        throw new InvalidOperationException($"Czas kursu {from} → {to} zależy od liczby klatek.");
            }
            Debug.Log($"Winda przeszła test {Count * (Count - 1)} tras przy 24, 60 i 144 FPS.");
        }

        static float Ride(int from, int to, int fps)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            void Check(bool ok, string issue)
            {
                if (!ok) throw new InvalidOperationException($"Winda {from} → {to}, {fps} FPS, {lift.State}. {issue}");
            }
            void At(int floor) => Check(lift.State == Phase.Open && lift.Current == floor &&
                lift.Target == floor && Math.Abs(lift.Height - floor * Spacing) < Epsilon &&
                lift.DoorOpen == 1, "Nieprawidłowy postój.");

            At(0);
            if (from != 0)
            {
                Check(lift.Select(from), "Nie przyjęto wezwania.");
                lift.Tick(30f);
            }
            At(from);
            Check(!lift.Select(-1) && !lift.Select(Count) && !lift.Select(from), "Przyjęto błędny wybór.");
            Check(lift.Select(to) && lift.State == Phase.Closing, "Drzwi nie rozpoczęły zamykania.");

            int frames = 0;
            bool moved = false, opened = false;
            while (lift.State != Phase.Open)
            {
                Check(++frames <= 30 * fps, "Przekroczony czas jazdy.");
                Check(!lift.Select((to + 1) % Count) && lift.Target == to, "Zmieniono cel podczas kursu.");
                float y = lift.Height, door = lift.DoorOpen;
                lift.Tick(1f / fps);
                Check(lift.DoorOpen >= 0 && lift.DoorOpen <= 1, "Drzwi poza zakresem.");
                Check(Math.Abs(lift.Height - lift.Current * Spacing) <= Spacing / 2 + Epsilon,
                    "Wskaźnik nie odpowiada położeniu kabiny.");
                Check((lift.Height - y) * Math.Sign(to - from) >= -Epsilon, "Kabina zmieniła kierunek.");
                if (lift.State == Phase.Moving)
                {
                    moved = true;
                    Check(!opened && lift.DoorOpen == 0, "Ruch przy otwartych drzwiach.");
                }
                else
                {
                    bool closing = lift.State == Phase.Closing;
                    opened |= !closing;
                    Check(closing ? !moved && lift.DoorOpen <= door : moved && lift.DoorOpen >= door,
                        "Nieprawidłowy cykl drzwi.");
                    Check(Math.Abs(lift.Height - (closing ? from : to) * Spacing) < Epsilon,
                        "Drzwi pracują poza przystankiem.");
                }
            }
            At(to);
            return (float)frames / fps;
        }
    }
}
