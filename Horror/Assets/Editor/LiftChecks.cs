using System;
using UnityEditor;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;
using Cue = Winda.MirrorCue.Phase;
using Hall = Winda.CorridorCue.Phase;
using Guest = Winda.HelenaCue.Phase;
using Business = Winda.BusinessCue.Phase;

namespace Winda
{
    public static class LiftChecks
    {
        const int Count = PassengerLines.FloorCount;
        const float Spacing = 3.2f, Epsilon = .0001f;

        [MenuItem("Hotel/Sprawdź nocną zmianę")]
        public static void CheckShift()
        {
            var profiles = PassengerRoster.Sorted;
            if (profiles.Count != 3 || profiles[0].Id != GuestId.Marian || profiles[0].Home != 2 ||
                profiles[1].Id != GuestId.Helena || profiles[1].Home != 3 ||
                profiles[2].Id != GuestId.Businessman || profiles[2].Home != 4)
                throw new InvalidOperationException("Sprawdź kolejność i piętra w księdze gości.");
            var destinations = new bool[Count];
            foreach (var profile in profiles)
            {
                if (profile.Visit <= profiles[profiles.Count - 1].Home || profile.Visit >= Count || destinations[profile.Visit])
                    throw new InvalidOperationException($"Sprawdź dodatkowe piętro gościa {profile.Name}.");
                destinations[profile.Visit] = true;
            }
            CheckSchedule();
            bool sawNegative = false;
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (int chance in new[] { 0, 30, 100 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var man = new BusinessCue();
                var woman = new HelenaCue();
                var shift = new NightShift(lift, man, woman, chance, new System.Random(1989), hasMarian: true);
                var marian = shift.Marian;
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Nocna zmiana, {fps} FPS, {chance}%, kurs {shift.Completed + 1}. " +
                        $"{lift.Current} → {lift.Target}, {lift.State}, {shift.Passenger.Name}, " +
                        $"{man.State}, {woman.State}, {marian.State}, {shift.Variant}.");
                }
                void CheckLine(BusinessCue passenger, bool asking, bool exiting)
                {
                    string expected = null;
                    if (!asking && shift.Requesting && passenger.State == Business.Riding)
                        expected = PassengerLines.Request(shift.Destination, shift.Line, shift.WrongStop);
                    if (!exiting && passenger.State == Business.Exiting)
                        expected = PassengerLines.Thanks(shift.Line);
                    Check(passenger.TakeLine(shift, TestEvent.None) == expected);
                    Check(passenger.TakeLine(shift, TestEvent.None) == null);
                }
                void Frame()
                {
                    bool asking = shift.Requesting;
                    bool suitExit = man.State == Business.Exiting, marianExit = marian.State == Business.Exiting;
                    lift.Tick(dt);
                    shift.Tick(dt, true);
                    CheckLine(man, asking, suitExit);
                    CheckLine(marian, asking, marianExit);
                    Check((man.Active ? 1 : 0) + (woman.Active ? 1 : 0) + (marian.Active ? 1 : 0) <= 1);
                    Check(!shift.WaitingMan || shift.Passenger.Id == GuestId.Businessman);
                    Check(!shift.WaitingMarian || shift.Passenger.Id == GuestId.Marian);
                    Check(!lift.Echo.Active && lift.State != Phase.Held && woman.State != Guest.Choice);
                    if (man.Crossing || marian.Crossing || woman.State == Guest.Boarding || woman.State == Guest.Exiting)
                        Check(lift.State == Phase.Open && !shift.CanSelect && !shift.Select((lift.Current + 1) % Count));
                    if (shift.UncalledStop)
                        Check(shift.CanSelect == (shift.CorridorStop && lift.State == Phase.Open) &&
                            !shift.Requesting && !shift.SayingThanks && !shift.WrongStop);
                    if (chance == 0) Check(shift.Variant == TestEvent.None && woman.Variant == TestEvent.None);
                }
                void Until(Func<bool> done)
                {
                    for (int i = 0; i < fps * 60 && !done(); ++i) Frame();
                    Check(done());
                }

                Check(lift.Current == 0 && man.State == Business.Boarding && shift.Variant == TestEvent.None);
                int quiet = 0, subtle = 0, events = 0;
                bool hadEmptyStop = false;
                var previous = TestEvent.None;
                // Track guests independently of the order in which the queue calls them.
                int[] floors = new int[Count], lines = new int[Count];
                bool[] visited = new bool[Count];
                Array.Fill(lines, -1);
                foreach (var profile in profiles)
                    floors[profile.Home] = profile.Id == GuestId.Businessman ? 0 : profile.Home;
                int previousHome = -1;
                for (int trip = 0; trip < 48; ++trip)
                {
                    Until(() => shift.Requesting);
                    int from = lift.Current, to = shift.Destination;
                    var passenger = shift.Passenger;
                    var who = passenger.Id;
                    int home = passenger.Home;
                    var male = who == GuestId.Marian ? marian : who == GuestId.Businessman ? man : null;
                    Check(male != null ? male.State == Business.Riding && male.Asked : woman.State == Guest.Riding);
                    Check(home != previousHome && from == floors[home]);
                    Check(from == home ? to == 0 || to == passenger.Visit : to == home);
                    if (trip == 0) Check(who == GuestId.Businessman && to == home);
                    foreach (var other in profiles)
                    {
                        if (other.Id == who) continue;
                        int floor = floors[other.Home];
                        Check(shift.Note(other.Id).StartsWith(floor == 0 ? "Parter" : $"Piętro {floor}"));
                    }
                    Check(to >= 0 && to < Count && to != from);
                    Check(shift.Line >= 0 && shift.Line < PassengerLines.Count && Array.IndexOf(lines, shift.Line) < 0);
                    Check(!shift.WrongStop && shift.Speaking);
                    previousHome = home;
                    floors[home] = to;
                    lines[home] = shift.Line;
                    visited[home] |= to == passenger.Visit;

                    var variant = shift.Variant;
                    if (variant == TestEvent.None)
                    {
                        ++quiet;
                        if (chance > 0) Check(quiet <= (chance == 100 ? 4 : 6));
                    }
                    else
                    {
                        Check(quiet >= 3 && variant != previous);
                        if (variant == TestEvent.Occupied) Check(hadEmptyStop);
                        if (variant == TestEvent.Uncalled) hadEmptyStop = true;
                        bool soft = variant == TestEvent.Uncalled ||
                            (who == GuestId.Businessman && variant == TestEvent.LateWatch) ||
                            (who == GuestId.Helena && variant == TestEvent.LateExit);
                        if (!soft)
                        {
                            Check(subtle >= 2 && (variant == TestEvent.Occupied ||
                                (who == GuestId.Businessman && variant == TestEvent.Listener) ||
                                (who == GuestId.Helena && (variant == TestEvent.Remains || variant == TestEvent.Helena)) ||
                                (who == GuestId.Marian && variant == TestEvent.Negative)));
                            sawNegative |= variant == TestEvent.Negative;
                            subtle = 0;
                        }
                        else ++subtle;
                        previous = variant;
                        quiet = 0;
                        ++events;
                    }
                    Check(shift.Events == events);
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
                        Check(shift.Select(wrong));
                        Until(() => shift.Requesting && lift.Current == wrong);
                        Check(shift.WrongStop && shift.Speaking && shift.Destination == to);
                        Check(shift.Completed == trip && shift.Events == events && shift.Variant == variant);
                        Check(male != null ? male.State == Business.Riding : woman.State == Guest.Riding);
                        Check(shift.Passenger == passenger && shift.Line == lines[home]);
                        Check(shift.Select(from));
                        Until(() => shift.Requesting && lift.Current == from);
                        Check(shift.WrongStop && shift.Destination == to);
                    }
                    Check(shift.Select(to));
                    if (variant == TestEvent.Uncalled || variant == TestEvent.Occupied)
                    {
                        Until(() => lift.State == Phase.Open);
                        Check(shift.UncalledStop && lift.Current != to && lift.Current != from);
                        Check(shift.Destination == to);
                        if (shift.CorridorStop) Check(lift.Current != 3 && !shift.Select(from) && shift.Select(to));
                        else Check(!shift.Select(to));
                    }
                    Until(() => male != null ? male.State == Business.Exiting : woman.State == Guest.Exiting);
                    Check(shift.SayingThanks && lift.Current == to && shift.Completed == trip && shift.Events == events);
                    Until(() => shift.Completed > trip);
                    Check(shift.Completed == trip + 1 && lift.DoorOpen == 0f);
                }
                Check(chance == 0 ? events == 0 : events > 0);
                foreach (var profile in profiles) Check(visited[profile.Home]);
            }
            if (!sawNegative) throw new InvalidOperationException("Negatyw nie pojawił się na nocnej zmianie.");
            Debug.Log("Sprawdzono zegar, kolejkę, trasy i kwestie trojga gości, pomyłki oraz rytm anomalii przy 24, 60 i 144 FPS.");
        }

        static void CheckSchedule()
        {
            foreach (bool late in new[] { false, true })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var shift = new NightShift(lift, new BusinessCue(), new HelenaCue(), 0, new System.Random(12),
                    hasMarian: true);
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
                        shift.Tick(.1f, false);
                    }
                    Check(done());
                }

                Check(shift.Minute == 0 && NightShift.Clock(0) == "22:00" &&
                    NightShift.Clock(119) == "23:59" && NightShift.Clock(120) == "00:00");
                Check(shift.Note(GuestId.Marian).Contains("22:12") && shift.Note(GuestId.Helena).Contains("22:25"));
                shift.Tick(2f, false);
                Check(shift.Minute == 1);
                Until(() => shift.Requesting);
                if (late)
                {
                    // Both calls become due while the operator waits at the lobby.
                    int before = shift.Minute;
                    shift.Tick(50f, false);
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

        [MenuItem("Hotel/Sprawdź Nasłuchującego")]
        public static void CheckListener()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            // Depart during the head turn, during the sprint, or with a hand in the doorway.
            foreach (float leaveAfter in new[] { -1f, 0f, 1.15f, 1.50f, 1.85f })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var man = new BusinessCue();
                var woman = new HelenaCue(TestEvent.Listener);
                var actor = new ListenerCue();
                TestPlan.Begin(TestEvent.Listener,lift,man,woman,true);
                float dt = 1f/fps;
                int requests = 0, turns = 0, steps = 0;
                bool reached = false, cutShort = false;
                void Frame()
                {
                    lift.Tick(dt);
                    man.Tick(dt,lift,woman);
                    var state = actor.State;
                    actor.Tick(dt,true,false,man,lift);
                    if (actor.State == ListenerCue.Phase.Turning && actor.State != state) turns++;
                    if (actor.State == ListenerCue.Phase.Rushing && actor.Time >= .93f && lift.DoorOpen <= .80f)
                        throw new InvalidOperationException("Nasłuchujący przecina zamykające się drzwi.");
                    if (actor.State == ListenerCue.Phase.Fading && state == ListenerCue.Phase.Rushing &&
                        lift.State == Phase.Closing) cutShort = true;
                    if (actor.Active && (lift.State == Phase.Moving || !man.Asked && actor.State != ListenerCue.Phase.Listening))
                        throw new InvalidOperationException("Nasłuchujący ruszył przed prośbą lub po odjeździe.");
                    if (man.TakeLine(null,TestEvent.Listener) != null) requests++;
                    steps = Math.Max(steps, actor.Contacts);
                    reached |= actor.Reaching;
                }
                for (int i=0; i<fps*5; i++) Frame();
                if (requests != 1 || actor.State != ListenerCue.Phase.Turning)
                    throw new InvalidOperationException("Brak reakcji na pierwszą prośbę.");
                if (leaveAfter >= 0f)
                {
                    for (int i=0; i<fps*leaveAfter; ++i) Frame();
                    if (!lift.Select(1)) throw new InvalidOperationException("Nie można przerwać próby odjazdem.");
                }
                for (int i=0; i<fps*6; i++) Frame();
                if (turns != 1 || actor.Active || leaveAfter < 0f && (!reached || steps != 5) ||
                    leaveAfter == 0f && reached || leaveAfter > 0f && !cutShort)
                    throw new InvalidOperationException($"Sprawdź szarżę i przerwanie przy {fps} FPS.");
            }
            Debug.Log("Sprawdzono reakcję na głos, pięć kroków i przerwanie szarży odjazdem.");
        }

        [MenuItem("Hotel/Sprawdź echo przycisków")]
        public static void CheckButtonEcho()
        {
            foreach (int fps in new[] {24,60,144})
            foreach (int presses in new[] {0,1,3,5})
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var echo = lift.Echo;
                var keys = new[] {2,2,4,0,3};
                var offsets = new[] {0f,.24f,.85f,1.08f,1.36f};
                var times = new float[keys.Length];
                float dt = 1f/fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Echo przycisków, {fps} FPS, {presses} naciśnięć, {echo.Knocks} odpowiedzi, {echo.Time:F3} s.");
                }
                TestPlan.Begin(TestEvent.ButtonEcho,lift,new BusinessCue(),null,false);
                Check(!lift.Select(2));
                for (int i=0; i<fps*2 && !lift.EchoPlaying; ++i) lift.Tick(dt);
                Check(lift.EchoPlaying && lift.DoorOpen == 0f && !lift.Select(-1) && !lift.Select(Count));
                int heard = 0;
                float gap = 0f;
                for (int i=0; i<fps*12 && lift.EchoPlaying; ++i)
                {
                    int next = echo.Count;
                    if (next < presses && echo.Time >= 1.2f + offsets[next])
                    {
                        times[next] = echo.Time;
                        Check(lift.Select(keys[next]) && !lift.Select(1));
                        Check(echo.Button(next) == keys[next]);
                    }
                    float before = echo.Time;
                    lift.Tick(0f);
                    Check(before == echo.Time);
                    lift.Tick(dt);
                    gap = Math.Max(gap,lift.DoorOpen);
                    Check(lift.Height == 0f && lift.DoorOpen >= 0f && lift.DoorOpen < .27f);
                    if (echo.Knocks != heard)
                    {
                        Check(echo.Knocks == heard+1 && echo.Steps == 4 && !lift.Select(2));
                        Check(Math.Abs(echo.Time - times[heard] - ButtonEchoCue.Answer) <= dt+.0001f);
                        ++heard;
                    }
                }
                int target = presses == 0 ? 1 : keys[presses-1];
                Check(heard == presses && !echo.Active && lift.State == Phase.Moving && lift.Target == target);
                Check(lift.DoorOpen == 0f && (presses == 0 ? gap > .15f && gap < .18f && echo.Steps == 0 : gap > .24f));
                lift.Tick(15f);
                Check(lift.State == Phase.Open && lift.Current == target);
            }
            Debug.Log("Sprawdzono ciszę, rytm, limit przycisków i odjazd przy 24, 60 i 144 FPS.");
        }

        [MenuItem("Hotel/Sprawdź scenariusze panelu testowego")]
        public static void CheckTestPlans()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (TestEvent id in Enum.GetValues(typeof(TestEvent)))
            {
                if (id == TestEvent.None) continue; // Covered by CheckShift.
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var woman = new HelenaCue(id);
                var man = new BusinessCue();
                var hall = new CorridorCue(1, 4, nurseFirst: id == TestEvent.Nurse);
                var mirror = new MirrorCue(3, answerFirst: id == TestEvent.Answer);
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Panel testowy, {id}, {fps} FPS. Piętro {lift.Current}, cel {lift.Target}, drzwi {lift.State}.");
                }
                void Advance(float seconds)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); ++i)
                    {
                        lift.Tick(dt);
                        woman.Tick(dt, lift, false);
                        if (TestPlan.Business(id)) man.Tick(dt, lift, woman);
                        if (TestPlan.Porter(id) && !woman.Active) mirror.Tick(dt, lift.State, lift.Target, true);
                        if (TestPlan.Corridor(id))
                        {
                            var state = woman.Active || man.ReservesHall(lift) ? Phase.Closed : lift.State;
                            hall.Tick(dt, state, lift.Current, true, false);
                        }
                    }
                }

                var shift = TestPlan.Begin(id, lift, man, woman, true);
                bool lobby = lift.State == Phase.Open && lift.Current == 0;
                switch (id)
                {
                    case TestEvent.Negative:
                    case TestEvent.MarianRide:
                    case TestEvent.HelenaRide:
                    case TestEvent.SuitRide:
                    {
                        var guest = id == TestEvent.SuitRide ? GuestId.Businessman :
                            id == TestEvent.HelenaRide ? GuestId.Helena : GuestId.Marian;
                        var variant = id == TestEvent.Negative ? TestEvent.Negative : TestEvent.None;
                        Check(lobby && shift != null && shift.Passenger.Id == guest);
                        int floor = shift.Passenger.Home;
                        Check(shift.Destination == floor && !TestPlan.Porter(id) && !TestPlan.Corridor(id));
                        Check(TestPlan.Business(id) == (guest == GuestId.Businessman));
                        Check(id == TestEvent.Negative || id == shift.Passenger.Test);
                        var male = guest == GuestId.Businessman ? man : shift.Marian;
                        Check(guest == GuestId.Helena ? woman.State == Guest.Boarding : male?.State == Business.Boarding);
                        Check(!shift.Select(floor));
                        int asks = 0;
                        bool thanked = false;
                        for (int i = 0; i < fps * 40 && shift.Completed == 0; ++i)
                        {
                            lift.Tick(dt);
                            shift.Tick(dt, true);
                            Check(shift.Variant == variant && shift.Destination == floor);
                            Check((guest == GuestId.Businessman || !man.Active) && (guest == GuestId.Helena || !woman.Active));
                            string line = male?.TakeLine(shift, id);
                            if (shift.Requesting)
                            {
                                // Stop at 1 first. The same guest must repeat the original request.
                                Check(asks < 2 && lift.Current == asks && shift.WrongStop == (asks == 1));
                                if (male != null) Check(line == PassengerLines.Request(floor, 0, asks == 1));
                                Check(shift.Select(asks == 0 ? 1 : floor));
                                ++asks;
                            }
                            else if (shift.SayingThanks && !thanked)
                            {
                                Check(lift.Current == floor && (male != null ?
                                    male.State == Business.Exiting && line == PassengerLines.Thanks(0) :
                                    woman.State == Guest.Exiting));
                                thanked = true;
                            }
                            else Check(line == null);
                        }
                        Check(asks == 2 && thanked && shift.Completed == 1 && lift.State == Phase.Closed);
                        Check(!man.Active && !woman.Active && shift.Marian?.Active != true);
                        shift.Tick(10f, false);
                        Check(!shift.AnsweringCall && !shift.CanSelect && lift.State == Phase.Closed);
                        break;
                    }
                    case TestEvent.Occupied:
                    case TestEvent.Uncalled:
                        Check(lobby && TestPlan.Business(id) && shift != null && man.State == Business.Boarding);
                        for (int i = 0; i < fps * 30 && shift.Completed == 0; ++i)
                        {
                            lift.Tick(dt);
                            shift.Tick(dt, false);
                            if (shift.Requesting)
                            {
                                Check(lift.Current == 0 && shift.Destination == 4);
                                Check(man.TakeLine(shift,id) == PassengerLines.Request(4,0,false));
                                Check(shift.Select(4) && shift.UncalledStop && lift.Target != 4);
                                Check(lift.Target == 2 && shift.CorridorStop == (id == TestEvent.Occupied));
                            }
                            if (shift.CorridorStop || hall.Active)
                                hall.Tick(dt, lift.State, lift.Current, true, false);
                            if (shift.UncalledStop && lift.State == Phase.Open)
                            {
                                Check(man.State == Business.Riding && shift.CanSelect == shift.CorridorStop);
                                if (shift.CorridorStop) Check(hall.Active || hall.Elapsed > 0f);
                            }
                        }
                        Check(shift.Completed == 1 && lift.Current == 4 && !man.Active);
                        break;
                    case TestEvent.ButtonEcho:
                        Check(lift.State == Phase.Closing && !man.Active && !woman.Active);
                        Check(!TestPlan.Business(id) && !TestPlan.Corridor(id) && !TestPlan.Porter(id));
                        Advance(2.5f);
                        Check(lift.EchoPlaying && lift.DoorOpen > .1f && lift.Select(3));
                        Advance(3f);
                        Check(lift.EchoPlaying && lift.Echo.Knocks == 1 && lift.Target == 0);
                        Advance(2f);
                        Check(lift.State == Phase.Moving && lift.Target == 3 && lift.DoorOpen == 0f);
                        break;
                    case TestEvent.Listener:
                        Check(lobby && man.State == Business.Boarding && !man.Asked && man.Queued < 0);
                        Check(!TestPlan.Corridor(id) && !TestPlan.Porter(id) && !woman.Active);
                        Advance(4.5f);
                        Check(man.State == Business.Riding && man.TakeLine(null,id) == PassengerLines.Request(4,0,false));
                        Advance(5f);
                        Check(man.Asked && lift.State == Phase.Open && lift.Current == 0 && man.TakeLine(null,id) == null);
                        Check(man.Select(lift,woman,1));
                        Advance(4.5f);
                        Check(man.Asked && lift.Current == 1 && man.TakeLine(null,id) == null);
                        Check(man.Select(lift,woman,4));
                        Advance(7.5f);
                        Check(man.State == Business.Exiting && man.Asked && man.TakeLine(null,id) == PassengerLines.Thanks(0));
                        Advance(4.5f);
                        Check(!man.Active && !man.Asked);
                        break;
                    case TestEvent.BusinessRide:
                        Check(lobby && man.State == Business.Boarding && !woman.Active);
                        Check(man.TakeLine(null, id) == null);
                        Advance(4.5f);
                        Check(man.State == Business.Riding);
                        Check(lift.State == Phase.Closing && lift.Target == 4);
                        Check(man.TakeLine(null, id) == PassengerLines.Request(4, 0, false));
                        Check(man.TakeLine(null, id) == null);
                        Advance(9f);
                        Check(man.State == Business.Exiting && lift.State == Phase.Open && !hall.Active);
                        Check(man.TakeLine(null, id) == PassengerLines.Thanks(0));
                        Check(man.TakeLine(null, id) == null);
                        break;
                    case TestEvent.LateWatch:
                    case TestEvent.Watch:
                    case TestEvent.Unblinking:
                    case TestEvent.Fingers:
                        Check(lobby && man.State == Business.Riding && man.Queued < 0 && !woman.Active);
                        Check(man.TakeLine(null, id) == null);
                        break;
                    case TestEvent.Passage:
                        Check(lobby && TestPlan.Corridor(id) && !woman.Active && !man.Active);
                        var passage = new RoomPassageCue();
                        passage.Tick(dt, lift.State, lift.Current, false, true, false);
                        Check(passage.Active);
                        break;
                    case TestEvent.Porter:
                    case TestEvent.Answer:
                        Check(lift.State == Phase.Closing && lift.Target == 3 && !woman.Active && !man.Active);
                        Advance(1.2f);
                        Check(mirror.State == Cue.Knocking && mirror.AnswerKnocks == (id == TestEvent.Answer));
                        Advance(5f);
                        Check(mirror.State == Cue.Close);
                        break;
                    case TestEvent.Charge:
                    case TestEvent.Stalker:
                    case TestEvent.Spider:
                    case TestEvent.Nurse:
                        Check(lift.State == Phase.Moving && !woman.Active && !man.Active && lift.DoorOpen == 0f);
                        Advance(.6f);
                        Check(lift.State == Phase.Opening && hall.Active);
                        if (id == TestEvent.Charge) Check(lift.Current == 1 && hall.State == Hall.Waiting);
                        else if (id == TestEvent.Stalker) Check(lift.Current == 4 && hall.State == Hall.Stalking);
                        else Check(lift.Current == 2 && hall.State == Hall.Pair && hall.SpiderInHall == (id == TestEvent.Spider));
                        break;
                    default:
                        Check(lift.State == Phase.Moving && lift.Target == 3 && !man.Active &&
                            woman.State == Guest.Reserved && woman.Variant == id);
                        Advance(.6f);
                        if (id == TestEvent.Knock)
                            Check(lift.State == Phase.Held && woman.State == Guest.Knocking && lift.DoorOpen == 0f);
                        else
                        {
                            Check(lift.State == Phase.Opening);
                            Advance(1f);
                            Check(woman.State == (id == TestEvent.Twins ? Guest.Choice : Guest.Boarding));
                        }
                        break;
                }
            }
            Debug.Log("Sprawdzono start wszystkich zdarzeń panelu przy 24, 60 i 144 FPS.");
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
                    if (watch.Playing || watch.Arm != 0f || watch.Glance != 0f || watch.Stare != 0f)
                        throw new InvalidOperationException($"Biznesmen nie wrócił do pozycji spoczynkowej przy {fps} FPS.");
                }
                AtRest();
                watch.Start(3f);
                Advance(1.5f);
                if (watch.Arm < .99f || watch.Glance < .99f || watch.Stare < .99f)
                    throw new InvalidOperationException("Sprawdź synchronizację ręki i spojrzeń.");
                Advance(2.85f);
                if (watch.Stare <= watch.Glance || watch.Arm >= 1f)
                    throw new InvalidOperationException("Odbicie za wcześnie odwraca wzrok.");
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
            Debug.Log("Sprawdzono gest, spojrzenie w lustrze i przerwanie gestu przez Zmiennika.");
        }

        [MenuItem("Hotel/Sprawdź kurs biznesmena")]
        public static void CheckBusiness()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var guest = new BusinessCue();
                var helena = new HelenaCue();
                var hall = new CorridorCue(1, 4);
                var rooms = new RoomPassageCue();
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Biznesmen, {fps} FPS, {lift.Current} → {lift.Target}, {lift.State}, {guest.State}, {guest.Time:F3} s.");
                }
                void Frame()
                {
                    lift.Tick(dt);
                    helena.Tick(dt, lift, false);
                    guest.Tick(dt, lift, helena);
                    var state = helena.Active || guest.ReservesHall(lift) ? Phase.Closed : lift.State;
                    hall.Tick(dt, state, lift.Current, true, false);
                    if (!guest.Crossing) rooms.Tick(dt, lift.State, lift.Current, true, false, helena.Active);
                    if (guest.Crossing)
                    {
                        Check(lift.State == Phase.Open && lift.DoorOpen == 1f && !hall.Active && !rooms.Active);
                        Check(!helena.Active || helena.State == Guest.Riding);
                    }
                }
                void Arrive(int floor, Business expected)
                {
                    for (int i = 0; i < fps * 12 && lift.State != Phase.Open; ++i) Frame();
                    Check(lift.State == Phase.Open && lift.Current == floor && guest.State == expected);
                }
                void Cross()
                {
                    int frames = 0;
                    while (guest.Crossing && frames < fps * 5) { Frame(); ++frames; }
                    Check(!guest.Crossing && guest.Queued == -1 && Math.Abs(frames * dt - 4.4f) <= dt + Epsilon);
                }
                bool Select(int floor) => guest.Select(lift, helena, floor);

                guest.Tick(0f, lift, helena);
                Check(guest.State == Business.Boarding && Select(1) && Select(2));
                Check(!Select(0) && !Select(Count) && guest.Queued == 2);
                Cross();
                Arrive(2, Business.Riding);
                Check(Select(0));
                Arrive(0, Business.Riding);
                Check(Select(4));
                Arrive(4, Business.Exiting);
                Cross();
                Check(!guest.Active && hall.State == Hall.Stalking);
                Check(Select(1));
                Arrive(1, Business.Quiet);
                Check(Select(0));
                Arrive(0, Business.Boarding);
                Cross();
                for (int i = 0; i < fps; i++) Frame();
                Check(guest.State == Business.Riding && rooms.Active);

                // Queue a departure during each crossing. Helena still gets the
                // complete 0→3 reservation and an unobstructed exit at the lobby.
                Check(Select(4));
                Arrive(4, Business.Exiting);
                Check(Select(0));
                Cross();
                Arrive(0, Business.Boarding);
                Check(Select(3));
                Cross();
                Check(helena.State == Guest.Reserved);
                Arrive(3, Business.Riding);
                Check(helena.State == Guest.Boarding && Select(4));
                for (int i = 0; i < fps * 5 && helena.State == Guest.Boarding; ++i) Frame();
                Arrive(4, Business.Exiting);
                Check(Select(0));
                Cross();
                Arrive(0, Business.Quiet);
                Check(helena.State == Guest.Exiting);
                for (int i = 0; i < fps * 6 && helena.Active; ++i) Frame();
                Check(!guest.Active && lift.State == Phase.Closed && Select(0));
                Arrive(0, Business.Boarding);
                Cross();
                Check(guest.State == Business.Riding);
            }
            Debug.Log("Sprawdzono wejście, wyjście i powrót biznesmena, wybór pięter, korytarz i kurs z Heleną.");
        }

        [MenuItem("Hotel/Sprawdź zdarzenie w lustrze")]
        public static void CheckMirror()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new MirrorCue(3);
                void Expect(Cue wanted)
                {
                    if (cue.State != wanted)
                        throw new InvalidOperationException($"Lustro, {fps} FPS. Oczekiwano {wanted}, otrzymano {cue.State}.");
                }
                void Hold(Phase ride, int target, bool watching, float seconds)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); i++)
                        cue.Tick(1f / fps, ride, target, watching);
                }
                Hold(Phase.Moving, 4, true, 6f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, true, 1f);
                Expect(Cue.Quiet);
                Hold(Phase.Moving, 3, false, .6f);
                Expect(Cue.Knocking);
                Hold(Phase.Moving, 3, false, 1f);
                Hold(Phase.Open, 3, false, 2f);
                Expect(Cue.Distant);
                Hold(Phase.Open, 3, true, .1f);
                Hold(Phase.Open, 3, false, .5f);
                Expect(Cue.Distant);
                if (cue.Seen) throw new InvalidOperationException("Przelotne spojrzenie nie powinno wystarczyć.");
                Hold(Phase.Open, 3, true, .8f);
                Hold(Phase.Open, 3, false, .12f);
                Expect(Cue.Distant);
                Hold(Phase.Open, 3, false, 1.5f);
                Expect(Cue.Missing);
                Hold(Phase.Open, 3, true, .1f);
                Expect(Cue.Missing);
                Hold(Phase.Open, 3, true, .3f);
                Expect(Cue.Close);
                if (cue.AnswerKnocks) throw new InvalidOperationException("Pierwsze spotkanie ma pokazać dłoń na tafli.");
                Hold(Phase.Open, 3, false, .3f);
                Expect(Cue.Fading);
                Hold(Phase.Open, 3, false, 1f);
                Expect(Cue.Quiet);

                // A full second ride with uninterrupted eye contact has a longer empty beat.
                Hold(Phase.Moving, 0, true, 4f);
                Hold(Phase.Closing, 3, true, 1f);
                Hold(Phase.Moving, 3, true, 3.4f);
                Expect(Cue.Distant);
                Hold(Phase.Moving, 3, true, .8f);
                Expect(Cue.Missing);
                Hold(Phase.Opening, 3, true, 1f);
                Expect(Cue.Close);
                if (!cue.AnswerKnocks) throw new InvalidOperationException("Przy powrocie zjawa powinna odpowiedzieć pukaniem.");
                Hold(Phase.Open, 3, true, 4f);
                Expect(Cue.Quiet);

                // Ignore the knock entirely, then refuse to look back, then interrupt the close-up.
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, false, 2f);
                Hold(Phase.Open, 3, false, 20f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, true, 2f);
                Hold(Phase.Open, 3, false, 10f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, true, 2f);
                Hold(Phase.Open, 3, true, 2.2f);
                Expect(Cue.Close);
                Hold(Phase.Closing, 1, false, .1f);
                Expect(Cue.Quiet);
            }
            Debug.Log("Sprawdzono dwa warianty lustra, powrót spojrzenia, pominięcie i przerwanie przy 24, 60 i 144 FPS.");
        }

        [MenuItem("Hotel/Sprawdź kurs Heleny")]
        public static void CheckHelena()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var cue = new HelenaCue(TestEvent.Helena);
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Helena, {fps} FPS, {lift.Current} → {lift.Target}, {lift.State}, {cue.State}, {cue.Time:F3} s.");
                }
                void Frame(bool watch = true)
                {
                    lift.Tick(dt);
                    cue.Tick(dt, lift, watch);
                    if (cue.State == Guest.Boarding || cue.State == Guest.Exiting)
                        Check(lift.State == Phase.Open && lift.DoorOpen == 1f);
                    if (cue.State == Guest.Farewell)
                        Check(lift.State == Phase.Closing && lift.Height == 0f);
                    if (cue.State != Guest.Riding) Check(cue.Gaze == 0f);
                }
                void Arrive(int floor, Guest state)
                {
                    for (int i = 0; i < fps * 12 && lift.State != Phase.Open; ++i) Frame();
                    Check(lift.State == Phase.Open && lift.Current == floor && cue.State == state);
                }
                void Wait(Guest phase, float seconds)
                {
                    int frames = 0;
                    while (cue.State == phase && frames < fps * 6) { Frame(); ++frames; }
                    Check(cue.State != phase && Math.Abs(frames * dt - seconds) <= dt + Epsilon);
                }

                // Passing floor 3 or arriving from upstairs must leave the porter available.
                foreach (int floor in new[] { 4, 3, 0 })
                {
                    Check(cue.Select(lift, floor) && !cue.Active);
                    Arrive(floor, Guest.Quiet);
                }
                Check(cue.Select(lift, 3) && cue.State == Guest.Reserved);
                Arrive(3, Guest.Boarding);
                Wait(Guest.Boarding, HelenaCue.BoardingSeconds);
                Check(cue.State == Guest.Riding && lift.State == Phase.Open);
                for (int i = 0; i < fps * 3; ++i) Frame();
                Check(cue.Gaze < HelenaCue.Threshold);
                Frame(false);
                Check(cue.Gaze == 0f && cue.Select(lift, 0));
                for (int i = 1; i < fps * HelenaCue.Threshold; ++i) Frame();
                Check(cue.Gaze < HelenaCue.Threshold);
                Frame();
                Check(cue.Gaze >= HelenaCue.Threshold && lift.State == Phase.Moving);
                Frame(false);
                Check(cue.Gaze == 0f);
                Arrive(0, Guest.Exiting);
                Wait(Guest.Exiting, HelenaCue.ExitSeconds);
                Wait(Guest.Farewell, 1f);
                Check(!cue.Active && lift.State == Phase.Closed && lift.DoorOpen == 0f);
                Check(cue.Select(lift, 0) && lift.State == Phase.Opening);
                Arrive(0, Guest.Quiet);

                // A quick selection waits for the passenger. The last valid request wins.
                Check(cue.Select(lift, 3) && cue.State == Guest.Reserved);
                Arrive(3, Guest.Boarding);
                Check(cue.Select(lift, 1) && cue.Select(lift, 2));
                Check(!cue.Select(lift, 3) && !cue.Select(lift, Count) && cue.Queued == 2);
                Wait(Guest.Boarding, HelenaCue.BoardingSeconds);
                Check(cue.Queued == -1 && lift.Target == 2 && lift.State == Phase.Closing);
                Arrive(2, Guest.Riding);
                Check(cue.Select(lift, 0));
                Arrive(0, Guest.Exiting);
                Check(cue.Select(lift, 4));
                Wait(Guest.Exiting, HelenaCue.ExitSeconds);
                Check(!cue.Select(lift, 0) && cue.Queued == 4 && cue.Select(lift, 3));
                Wait(Guest.Farewell, 1f);
                Check(cue.State == Guest.Reserved && lift.State == Phase.Moving &&
                    lift.DoorOpen == 0f && cue.Queued == -1);
                Arrive(3, Guest.Boarding);
            }
            CheckHelenaVariants();
            Debug.Log("Sprawdzono pięć wariantów kursu Heleny, próg spojrzenia, kolejkę pięter i oba wybory przy drzwiach.");
        }

        static void CheckHelenaVariants()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var cue = new HelenaCue();
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Wariant Heleny, {fps} FPS, {lift.Current} → {lift.Target}, {lift.State}, {cue.Variant}, {cue.State}.");
                }
                void Frame()
                {
                    lift.Tick(dt);
                    cue.Tick(dt, lift, true);
                    if (cue.State == Guest.Knocking)
                        Check(lift.State == Phase.Held && lift.DoorOpen == 0f && Math.Abs(lift.Height - 3 * Spacing) < Epsilon);
                }
                void Until(Func<bool> done)
                {
                    for (int i = 0; i < fps * 16 && !done(); ++i) Frame();
                    Check(done());
                }
                void Go(int floor)
                {
                    Check(cue.Select(lift, floor));
                    Until(() => lift.Current == floor && lift.State == Phase.Open);
                }

                // Play a full rotation. A refused passenger adds a solo visit
                // without consuming the next regular encounter.
                Go(3);
                Check(cue.Variant == TestEvent.Helena);
                Go(0);
                Until(() => lift.State == Phase.Closed);
                Check(cue.Select(lift, 3) && cue.Variant == TestEvent.Knock);
                Until(() => cue.State == Guest.Knocking);
                Check(!cue.Select(lift, 2));
                for (int i = 1; i < 5 * fps; ++i) Frame();
                Check(cue.State == Guest.Knocking);
                Frame();
                Check(!cue.Active && lift.State == Phase.Opening && lift.DoorOpen == 0f);
                Until(() => lift.State == Phase.Open);
                Go(0);
                Go(3);
                Check(cue.State == Guest.Choice && !cue.Solo && cue.Decide(false) && !cue.Decide(true));
                Until(() => lift.State == Phase.Closed);
                Go(0);
                Check(cue.Select(lift, 3) && cue.Solo && cue.Variant == TestEvent.Twins);
                Until(() => lift.State == Phase.Open);
                Check(cue.State == Guest.Echo && !cue.Decide(true));
                Go(0);
                Check(!cue.Active);
                Go(3);
                Check(cue.Variant == TestEvent.Remains);
                Go(0);
                Check(cue.Select(lift, 3));
                Until(() => cue.State == Guest.Remnant);
                Until(() => lift.Current == 3);
                Check(cue.State == Guest.Remnant && lift.State == Phase.Moving);
                Until(() => cue.State == Guest.Riding);
                Check(cue.Variant == TestEvent.Arm);
                Until(() => cue.Gaze >= HelenaCue.Threshold);
                cue.Tick(dt, lift, false);
                Check(cue.Gaze == 0f);
                Go(0);
                Until(() => lift.State == Phase.Closed);
                Go(3);
                Check(cue.Variant == TestEvent.Helena);

                lift = new LiftMotion(Count, Spacing, 1f, 2f);
                cue = new HelenaCue(TestEvent.Twins);
                Go(3);
                Check(cue.Select(lift, 0) && lift.State == Phase.Open && cue.Decide(true));
                Check(cue.State == Guest.Boarding && cue.Queued == 0);
                Until(() => cue.State == Guest.Riding);
                Check(lift.State == Phase.Closing && !cue.Solo && cue.Variant == TestEvent.Twins);
                Until(() => lift.State == Phase.Closed);
                cue = new HelenaCue(TestEvent.Remains);
                Go(3);
                Go(0);
                Until(() => lift.State == Phase.Closed);
                Go(0);
                Check(cue.State == Guest.Remnant);
                Go(1);
                Check(!cue.Active);
                cue = new HelenaCue(TestEvent.Porter);
                Go(0);
                Go(3);
                Check(!cue.Active);
            }
        }

        [MenuItem("Hotel/Sprawdź przebieg na parterze")]
        public static void CheckPassage()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new RoomPassageCue();
                const Phase open = Phase.Open;
                float dt = 1f/fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException($"Przebieg 01–02, {fps} FPS, czas {cue.Time:F3} s.");
                }
                void Advance(float seconds, bool watch)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds*fps); ++i)
                        cue.Tick(dt,open,0,watch,false,false);
                }
                Advance(5f,true);
                Check(!cue.Active);
                foreach (bool right in new[] { true, false })
                {
                    cue.Tick(dt,Phase.Moving,0,true,false,false);
                    cue.Tick(dt,Phase.Opening,0,true,false,false);
                    Advance(2f,false);
                    Advance(.42f,true);
                    Check(!cue.Active);
                    Advance(.23f,true);
                    Check(cue.Active && cue.ToRight == right);
                    float last = cue.X;
                    int count = 0, contacts = 0;
                    while (cue.Active && count++ < fps*5)
                    {
                        cue.Tick(dt,open,0,false,false,false);
                        if (!cue.Visible) continue;
                        Check((cue.X-last)*(right ? 1f : -1f) > 0);
                        last = cue.X;
                        if (Math.Abs(cue.X + 1.57f) < .74f) Check(cue.Opening(false) > .99f);
                        if (Math.Abs(cue.X - 1.17f) < .74f) Check(cue.Opening(true) > .99f);
                        Check(cue.Contacts >= contacts && cue.Contacts <= contacts+1);
                        contacts = cue.Contacts;
                    }
                    Check(!cue.Active && contacts == 6 && (right ? last > 2.85f : last < -3.25f));
                    Advance(8f,true);
                    Check(!cue.Active && cue.Opening(false) == 0 && cue.Opening(true) == 0);
                }
                cue.Tick(dt,open,0,true,true,true);
                Check(!cue.Active);
                cue.Tick(dt,open,0,true,true,false);
                Advance(1.6f,true);
                Check(cue.Visible);
                cue.Tick(dt,Phase.Closing,0,true,false,false);
                Check(!cue.Active && !cue.Visible && cue.Opening(true) == 0 && cue.Opening(false) == 0);
                cue.Tick(dt,open,1,true,true,false);
                Check(!cue.Active);
                cue.Tick(dt,Phase.Moving,0,true,false,false);
                Advance(20f,false);
                Advance(2f,true);
                Check(!cue.Active);
            }
            Debug.Log("Sprawdzono obie strony przebiegu, otwieranie drzwi, sześć kroków, przerwanie i pominięcie.");
        }

        [MenuItem("Hotel/Sprawdź potwora w korytarzu")]
        public static void CheckCorridor()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new CorridorCue(1, 4);
                float dt = 1f / fps;
                void Hold(Phase ride, int floor, bool looking, float seconds, bool mirror = false)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); i++)
                        cue.Tick(dt, ride, floor, looking, false, mirror);
                }
                void Expect(Hall state, int steps = -1)
                {
                    if (cue.State != state || (steps >= 0 && cue.Steps != steps))
                        throw new InvalidOperationException($"Korytarz przy {fps} FPS. Oczekiwano {state}/{steps}, jest {cue.State}/{cue.Steps}.");
                }
                void Arrive(int floor)
                {
                    Hold(Phase.Closing, floor, false, .2f);
                    Hold(Phase.Moving, floor, true, 1f);
                    Expect(Hall.Quiet);
                    Hold(Phase.Opening, floor, true, 1f);
                }
                Hold(Phase.Open, 0, true, 1f);
                Expect(Hall.Quiet);
                cue.Tick(dt, Phase.Open, 0, true, true);
                Expect(Hall.Waiting);
                Arrive(1);
                Hold(Phase.Open, 1, false, 3f);
                Expect(Hall.Waiting);
                Hold(Phase.Open, 1, true, 1.8f);
                Expect(Hall.Running);
                float previous = cue.Depth;
                for (int frame = 0; frame < 2*fps && cue.State == Hall.Running; frame++)
                {
                    cue.Tick(dt, Phase.Open, 1, true, false);
                    if (cue.Depth > previous || cue.Depth < CorridorCue.Threshold)
                        throw new InvalidOperationException("Błędny kierunek szarży.");
                    previous = cue.Depth;
                }
                Expect(Hall.Reach);
                Hold(Phase.Open, 1, true, .34f);
                if (cue.Strike < .99f) throw new InvalidOperationException("Brak sięgnięcia nad progiem.");
                Hold(Phase.Open, 1, true, 2f);
                Expect(Hall.Quiet);

                foreach (bool spider in new[] { true, false })
                {
                    Arrive(2);
                    Expect(Hall.Pair, 0);
                    if (cue.SpiderInHall != spider) throw new InvalidOperationException("Brak zamiany ról.");
                    Hold(Phase.Open, 2, true, .9f);
                    Expect(Hall.Pair, 1);
                    Hold(Phase.Open, 2, false, 2.1f, true);
                    Expect(Hall.Pair, 2);
                    Hold(Phase.Open, 2, true, .31f);
                    Expect(Hall.Approach);
                    int contacts = 0;
                    for (int i = 0; i < 3*fps && cue.State == Hall.Approach; i++)
                    {
                        if (cue.PlantCount != contacts)
                        {
                            if (cue.PlantCount != contacts + 1) throw new InvalidOperationException("Pominięty krok.");
                            ++contacts;
                        }
                        cue.Tick(dt, Phase.Open, 2, true, false);
                    }
                    Expect(Hall.Reach);
                    if (contacts != 6) throw new InvalidOperationException("Niewłaściwa liczba kroków przed progiem.");
                    Hold(Phase.Open, 2, true, 2f);
                    Expect(Hall.Quiet);
                }
                Arrive(2);
                Hold(Phase.Open, 2, true, 6.5f);
                Expect(Hall.Approach);
                Arrive(2);
                Hold(Phase.Open, 2, true, 1f);
                Hold(Phase.Open, 2, false, .76f, true);
                Hold(Phase.Open, 2, true, .62f);
                Expect(Hall.Approach);

                foreach (bool turn in new[] { false, true })
                {
                    Arrive(4);
                    for (int step = 1; step <= 2; step++)
                    {
                        Hold(Phase.Open, 4, true, .6f);
                        Hold(Phase.Open, 4, false, 2f, true);
                        Expect(Hall.Stalking, step);
                    }
                    Hold(Phase.Open, 4, true, .55f);
                    Hold(Phase.Open, 4, !turn, .41f, turn);
                    if (cue.Reflected != turn) throw new InvalidOperationException("Nieprawidłowy finał przy lustrze.");
                    Hold(Phase.Open, 4, !turn, 3f, turn);
                    Expect(Hall.Quiet);
                }
            }
            Debug.Log("Sprawdzono szarżę, zamianę postaci, siedem kroków i oba finały na piętrze 4.");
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
