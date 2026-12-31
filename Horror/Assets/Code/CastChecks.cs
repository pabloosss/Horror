#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;

namespace Winda
{
    // Logic of the passenger page, the ride card and the notes. Hotel → Sprawdź pasażerów i zapiski.
    public static class CastChecks
    {
        const int Count = PassengerLines.FloorCount;
        const float Spacing = 3.2f;

        // Every set of passengers that the menu allows, the guest on its page and the notes in the book.
        public static void Run()
        {
            CheckCast();
            // The same with somebody new. His card is all that the game may need.
            PassengerRoster.Rehearse(Newcomer);
            try { CheckCast(); }
            finally { PassengerRoster.Rehearse(null); }
            foreach (bool mirror in new[] { false, true })
            {
                CheckNote(TestEvent.MirrorFlicker, mirror);
                for (int number = 30; number < 30 + RideScares.Count; ++number) CheckNote((TestEvent)number, mirror);
            }
            for (int i = 0; i < SpiderCatalog.Count; ++i)
                foreach (bool watching in new[] { false, true }) CheckMeeting(SpiderCatalog.Event(i), watching);
            CheckEarlyDeparture(TestEvent.SpiderEavesdrop);
            CheckEarlyDeparture(TestEvent.SpiderScars);
            CheckReturn();
            Debug.Log("Sprawdzono składy nocnej zmiany, także z dodatkowym gościem, stronę pasażerów i zapiski operatora.");
        }

        // Lives next to Helena, visits the floor of the businessman and has his own sentences.
        static PassengerProfile Newcomer => new PassengerProfile
        {
            Id = (GuestId)PassengerRoster.Sorted.Count, Name = "Próbny gość", Room = 305, Home = 3, Visit = 6, Test = (TestEvent)999,
            FirstCall = 40, RoomMinutes = 20, VisitMinutes = 15, Description = "Opis.", Habit = "Zwyczaj.", Routine = "Trasa.",
            VisitLine = "Do znajomych, na {0}.", Lines = new[] { ("Na {0}.", "Nie tu, na {0}.", "Do widzenia.") },
            Walk = new Walk(3f, 2.8f, .8f), Voice = new GuestVoice(false, 1f, .9f)
        };

        static void CheckCast()
        {
            int before = Cast.Riding;
            try
            {
                for (Cast.Riding = 1; Cast.Riding <= Cast.Everyone; ++Cast.Riding) CheckNight();
            }
            finally { Cast.Riding = before; }
            foreach (var profile in PassengerRoster.Sorted) CheckStage(profile);
            foreach (int fps in new[] { 3, 24, 144 }) CheckLamp(fps);
        }

        static void CheckNight()
        {
            void Check(bool ok, string what)
            {
                if (!ok) throw new InvalidOperationException($"Obsada „{Cast.Names}”. {what}");
            }
            var guests = Cast.Guests;
            foreach (var profile in PassengerRoster.Sorted)
            {
                bool rides = Cast.Rides(profile.Id);
                Check(rides == guests.Contains(profile), "Lista gości nie zgadza się z wyborem.");
                Check((Cast.With(Cast.Riding, profile.Id, false) == 0) == (rides && guests.Count == 1), "Menu pozwala na pustą noc.");
                Check(Cast.With(Cast.With(Cast.Riding, profile.Id, !rides), profile.Id, rides) == Cast.Riding, "Przełącznik zmienia też inną osobę.");
            }
            Check(TestPlan.MarianOnly == (guests.Count == 1 && guests[0].Id == GuestId.Marian), "Nieprawidłowa próba 24.");
            foreach (TestEvent id in Enum.GetValues(typeof(TestEvent)))
            {
                bool route = id == TestEvent.None || PassengerRoster.Sorted.Any(guest => guest.Test == id);
                Check(TestPlan.ForStation(id) == (TestPlan.MarianOnly && route ? TestEvent.MarianRide : id), $"Niedozwolony wybór próby {id}.");
            }

            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = new NightShift(lift, new System.Random(7), TestEvent.None, guests.Select(guest => guest.Id).ToArray());
            Check(shift.Passenger == PassengerRoster.First(Cast.Rides) && lift.Current == 0, "Zły pierwszy pasażer.");
            var seen = new HashSet<GuestId>();
            int wrong = 0;
            const int trips = 12;
            for (int i = 0; i < 24 * 1200 && shift.Completed < trips; ++i)
            {
                lift.Tick(1f / 24f);
                shift.Tick(1f / 24f);
                var id = shift.Passenger.Id;
                Check(Cast.Rides(id) && shift.Drives(id), "Jedzie ktoś, kto został w pokoju.");
                Check(PassengerRoster.Sorted.Count(guest => shift.Cue(guest.Id)?.Active == true) <= 1, "Dwie osoby jadą naraz.");
                if (shift.AnsweringCall) Check(shift.Called(lift.Target), "Karta nie pokazuje wezwania.");
                else if (shift.Boarding || shift.Aboard) seen.Add(id);
                if (!shift.Requesting) continue;
                bool astray = shift.Completed % 4 == 3 && !shift.WrongStop;
                int floor = shift.Destination;
                while (astray && (floor == shift.Destination || floor == lift.Current)) floor = (floor + 1) % Count;
                Check(shift.Select(floor), "Winda nie przyjęła piętra.");
                if (astray) ++wrong;
            }
            Check(shift.Completed == trips && seen.Count == guests.Count, "Ktoś nie doczekał się windy.");
            Check(wrong == trips / 4 && shift.Mistakes == wrong, "Zła liczba pomyłek.");
            foreach (var profile in PassengerRoster.Sorted)
                Check(shift.Drives(profile.Id) == Cast.Rides(profile.Id) &&
                    shift.Note(profile.Id).StartsWith("Dziś nie jeździ") != Cast.Rides(profile.Id), "Błędny wpis w księdze.");
        }

        // The guest on the passenger page stands at home and asks for the floor from his profile.
        static void CheckStage(PassengerProfile profile)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = GuestStage.Ahead(lift, profile.Id);
            string line = shift.Request(false);
            bool own = profile.Id == GuestId.Marian ? PassengerLines.MarianClip(line) == "Audio/Marian/marian_03" :
                line == string.Format(profile.VisitLine, PassengerLines.InWords(profile.Visit));
            if (shift.Passenger != profile || !shift.Requesting || !shift.Speaking || shift.WrongStop || lift.State != Phase.Open ||
                lift.Current != profile.Home || shift.Destination != profile.Visit || !own)
                throw new InvalidOperationException($"Strona pasażerów, {profile.Name}, piętro {lift.Current}, „{line}”.");
        }

        // Guests change only in full darkness, once per choice, even after a long frame.
        static void CheckLamp(int fps)
        {
            var stage = new GuestStage();
            var people = PassengerRoster.Sorted;
            float dt = 1f / fps;
            int changes = 0;
            void Run(PassengerProfile who, float seconds)
            {
                for (float t = 0f; t < seconds; t += dt)
                {
                    if (!stage.Tick(who, dt)) continue;
                    ++changes;
                    if (stage.Dark < 1f || stage.Guest != who) throw new InvalidOperationException($"Gość zmienił się na widoku przy {fps} FPS.");
                }
            }
            void Expect(PassengerProfile who, int count)
            {
                if (stage.Guest != who || stage.Dark != 0f || changes != count)
                    throw new InvalidOperationException($"Zła osoba na stronie pasażerów przy {fps} FPS, zmian {changes}.");
            }
            Run(null, 1f); Expect(null, 0);
            Run(people[0], 9f); Expect(people[0], 1);
            // A quick look through the list loads only the last one.
            Run(people[1], .06f); Run(people[2], 9f); Expect(people[2], 2);
            Run(people[1], .06f); Run(people[2], 9f); Expect(people[2], 2);
            Run(null, 9f); Expect(null, 3);
        }

        // Every event leaves one line, but the ones in the glass only when somebody was looking.
        static void CheckNote(TestEvent id, bool mirror)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            var shift = TestPlan.Begin(id, lift);
            var log = new NightLog();
            log.Begin(shift);
            for (int i = 0; i < 60 * 60 && shift.Completed == 0; ++i)
            {
                lift.Tick(1f / 60f);
                shift.Tick(1f / 60f);
                log.Tick(shift, new Omen { Place = -1 }, mirror, false, false, 1f / 60f);
                if (shift.Requesting) shift.Select(shift.Destination, (Beat)~0);
            }
            int expected = mirror || !RideScares.MirrorOnly(id) ? 2 : 1;
            if (shift.Completed != 1 || log.Count != expected || expected == 2 && log[1].Text != NightLog.Say(id))
                throw new InvalidOperationException($"Zapiski po próbie {(int)id}, przy lustrze {mirror}, wierszy {log.Count}.");
        }

        // One ride with the spider. Test 48 moves only behind the operator's back, so he keeps looking away.
        static void Meet(NightShift shift, NightLog log, TestEvent id, bool watching, int trips, Func<bool> enough = null)
        {
            const float dt = 1f / 60f;
            var brain = shift.Spider;
            float wait = 0f;
            for (int i = 0; i < 60 * 240 && shift.Completed < trips && enough?.Invoke() != true; ++i)
            {
                shift.Lift.Tick(dt);
                shift.Tick(dt);
                bool looking = watching && !(id == TestEvent.SpiderFreeze && wait % 3f > 1.5f);
                brain.Tick(dt, shift, id, true, true, false, looking, false, true, 0f, 0f, null);
                log.Tick(shift, new Omen { Place = -1 }, false, false, looking, dt);
                wait = shift.Requesting ? wait + dt : 0f;
                if (wait > (id == TestEvent.SpiderPassenger ? 4f : 14f)) shift.Select(shift.Destination);
            }
        }

        // Every meeting leaves its own lines, but only when somebody saw it or it could be heard.
        static void CheckMeeting(TestEvent id, bool watching)
        {
            int trips = SpiderDirector.Series(id) ? 4 : 1;
            var shift = TestPlan.Begin(id, new LiftMotion(Count, Spacing, 1f, 2f));
            var log = new NightLog();
            log.Begin(shift);
            Meet(shift, log, id, watching, trips);
            bool noticed = watching || SpiderDirector.SoundOnly(id) || SpiderNotes.Heard(id);
            bool ok = shift.Completed == trips && log.Count == (noticed ? 1 + trips : 1);
            for (int i = 1; ok && i < log.Count; ++i)
                ok = !string.IsNullOrWhiteSpace(log[i].Text) &&
                    log[i].Text == (watching ? SpiderNotes.Write(id, i - 1, float.MaxValue) : SpiderNotes.First(id, i - 1));
            if (!ok) throw new InvalidOperationException($"Zapiski po spotkaniu {(int)id}, operator patrzy {watching}, wierszy {log.Count}.");
        }

        // The first notes in 80 and 81 describe cues that occur after the approach.
        static void CheckEarlyDeparture(TestEvent id)
        {
            var shift = TestPlan.Begin(id, new LiftMotion(Count, Spacing, 1f, 2f));
            var log = new NightLog();
            log.Begin(shift);
            Meet(shift, log, id, true, 1, () => shift.Spider.Progress >= .22f);
            if (!shift.Requesting || !shift.Spider.Active)
                throw new InvalidOperationException($"Brak podejścia w próbie {(int)id}.");
            shift.Select(shift.Destination);
            Meet(shift, log, id, true, 1);
            if (shift.Completed != 1 || log.Count != 1)
                throw new InvalidOperationException($"Przedwczesny zapisek w próbie {(int)id}.");
        }

        // Marian dragged away by the spider comes back for his next ride.
        static void CheckReturn()
        {
            var shift = TestPlan.Begin(TestEvent.MarianRide, new LiftMotion(Count, Spacing, 1f, 2f));
            var log = new NightLog();
            log.Begin(shift);
            Meet(shift, log, TestEvent.SpiderTake, true, 2, () => shift.Completed == 1 && shift.Requesting);
            if (log.Count != 3 || log[1].Text != SpiderNotes.Write(TestEvent.SpiderTake, 0, float.MaxValue) || log[2].Text != SpiderNotes.Return)
                throw new InvalidOperationException($"Brak wzmianki o powrocie Mariana, wierszy {log.Count}.");
        }
    }
}
#endif
