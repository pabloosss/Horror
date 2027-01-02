using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;

namespace Winda.Testy
{
    // The whole game: the real scene, all scripts and somebody at the keyboard.
    static class Game
    {
        static readonly KeyCode[] Keyboard =
        {
            KeyCode.Escape, KeyCode.G, KeyCode.K, KeyCode.F, KeyCode.R, KeyCode.T, KeyCode.Tab, KeyCode.Backspace, KeyCode.Return, KeyCode.Space,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2,
            KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7
        };

        public static IEnumerable<(string name, Action run)> All(Project project)
        {
            yield return ("powiązania w scenie", () => Scene(project));
            yield return ("menu, opcje, pauza i księga", () => Menu(project));
            yield return ("strona pasażerów", () => Guests(project));
            yield return ("konsola uruchamia każdą próbę", () => Console(project));
            yield return ("każda próba pokazuje swoje zdarzenie", () => Trials(project));
            yield return ("Odnóże po zmianie obsady i odwróceniu wzroku", () => Ceiling(project));
            yield return ("Odnóże 90–95, drzwi, lustro i reakcja na spojrzenie", () => NewCeiling(project));
            yield return ("zwykłe noce z każdym składem gości", () => Nights(project));
            yield return ("nowy pasażer opisany samą kartą", () => Newcomer(project));
            yield return ("tempo straszenia w prawdziwej scenie", () => Pacing(project));
            yield return ("noc o tym samym numerze", () => SameNight(project));
            yield return ("powtórki nie zostawiają śladów", () => Repeats(project));
            yield return ("przypadkowe klawisze i kliknięcia", () => Monkey(project));
            yield return ("zasoby, których szukała gra", () => Resources(project));
        }

        // Every field that leads to another object or file has to reach it.
        static void Scene(Project project)
        {
            // The cabin has no light from beyond its door.
            var optional = new[] { "BakedRoom.rest", "BakedRoom.restReflection" };
            var empty = new Stage(project, play: false).Empty.Distinct().Except(optional).ToArray();
            if (empty.Length > 0) throw new InvalidOperationException("W scenie Winda.unity puste są pola: " + string.Join(", ", empty) + ".");
        }

        // Runs last: everything above has asked for its models, pictures and sounds.
        static void Resources(Project project)
        {
            // Sentences of Marian that wait for their recordings are spoken by Windows.
            var missing = project.Missing.Where(path => !path.StartsWith("Audio/Marian/marian_")).OrderBy(path => path).ToArray();
            if (missing.Length > 0) throw new InvalidOperationException("W Horror/Assets/Resources nie ma: " + string.Join(", ", missing) + ".");
        }

        static void Riding(int mask) => PlayerPrefs.SetInt("Zmiennik.Pasazerowie", mask);

        static bool Says(string part) => GUI.Texts.Any(text => text.Contains(part));

        // ---- menus ----------------------------------------------------------------
        static void Menu(Project project)
        {
            var play = new Player(project);
            void Expect(string text)
            {
                if (!Says(text)) throw play.Fail($"Na ekranie nie ma napisu „{text}”. Jest: {string.Join(" | ", GUI.Texts.Distinct())}.");
            }
            play.Wait(3f);
            Expect("Rozpocznij zmianę");
            foreach (var (key, text) in new[] { (KeyCode.Alpha2, "Karta kursu"), (KeyCode.Alpha1, "księga gości") })
            {
                play.Press(key);
                play.Wait(1f);
                Expect(text);
                // Every option goes there and back.
                for (int row = 0; row < 9; ++row)
                {
                    foreach (var side in new[] { KeyCode.RightArrow, KeyCode.LeftArrow }) { play.Press(side); play.Wait(.1f); }
                    play.Press(KeyCode.DownArrow);
                }
                play.Press(KeyCode.Escape);
                play.Wait(1f);
                Expect("Rozpocznij zmianę");
            }
            play.Begin();
            play.Until(() => play.Shift.Requesting, 30f, "pierwsza prośba");
            play.Wait(.5f);
            Expect("Prosi: piętro 2");

            play.Press(KeyCode.G);
            play.Wait(.5f);
            Expect("Księga gości");
            if (Time.timeScale != 0f) throw play.Fail("Księga nie zatrzymała gry.");
            for (int i = 0; i < 6; ++i) { play.Press(KeyCode.DownArrow); play.Wait(.1f); }
            play.Press(KeyCode.G);
            play.Press(KeyCode.Escape);
            play.Wait(1f);
            Expect("Raport nocnej zmiany");
            float clock = play.Shift.WaitingSeconds;
            play.Wait(3f);
            if (play.Shift.WaitingSeconds != clock) throw play.Fail("Zmiana trwa podczas pauzy.");
            play.Press(KeyCode.Alpha3);
            play.Wait(.5f);
            if (play.Lift.AdminOpen) throw play.Fail("Pauza się nie zamknęła.");
            play.Ride();
            play.Press(KeyCode.Escape);
            play.Wait(.6f);
            play.Press(KeyCode.Alpha1);
            play.Until(() => play.Shift == null && play.Lift.AdminOpen, 10f, "powrót do menu głównego");
            play.Wait(3f);
            Expect("Rozpocznij zmianę");

            // The switch in the inspector that skips the menu.
            play = new Player(project);
            Set(play.Lift, "startWithMenu", false);
            play.Frame();
            if (play.Lift.AdminOpen || play.Shift == null) throw play.Fail("Bez menu zmiana nie zaczyna się od razu.");
            play.Ride();
        }

        static void Guests(Project project)
        {
            var play = new Player(project);
            play.Wait(.5f);
            play.Press(KeyCode.Alpha3);
            play.Wait(1f);
            foreach (var guest in PassengerRoster.Sorted)
            {
                play.Press(KeyCode.Alpha0 + guest.Home);
                play.Wait(2.5f);
                Stands(play, guest);
            }
            // The last one cannot be sent back to his room.
            foreach (var guest in PassengerRoster.Sorted)
            {
                play.Press(KeyCode.Alpha0 + guest.Home);
                play.Press(KeyCode.LeftArrow);
            }
            play.Wait(.2f);
            if (Cast.Riding == 0 || !Says("Ktoś musi dziś jeździć")) throw play.Fail("Menu pozwoliło na noc bez pasażerów.");
        }

        static void Stands(Player play, PassengerProfile guest)
        {
            if (play.Shift?.Passenger != guest || play.Passengers.Length != 1) throw play.Fail($"Na stronie pasażerów nie stoi {guest.Name}.");
            if (!Says(guest.Habit)) throw play.Fail($"Brak opisu gościa {guest.Name}. {string.Join(" | ", GUI.Texts.Distinct())}");
        }

        // ---- trials ---------------------------------------------------------------
        // Walks through the list under K like a person: down, Enter, K.
        static void Console(Project project)
        {
            var play = new Player(project);
            Riding(Cast.Everyone);
            play.Begin();
            var started = new HashSet<TestEvent>();
            int count = Enum.GetValues(typeof(TestEvent)).Length;
            List(play);
            for (int i = 0; i < count; ++i)
            {
                play.Press(KeyCode.Return);
                play.Wait(.2f);
                if (play.Lift.AdminOpen) throw play.Fail("Konsola nie uruchomiła próby.");
                started.Add(play.Lift.TestEvent);
                List(play);
                play.Press(KeyCode.DownArrow);
            }
            var missing = Enum.GetValues(typeof(TestEvent)).Cast<TestEvent>().Where(id => !started.Contains(id)).ToArray();
            if (missing.Length > 0) throw play.Fail("W konsoli nie ma prób: " + string.Join(", ", missing.Select(id => $"{(int)id:00} {id}")) + ".");
        }

        // K opens the list of trials. During trial 24 the manual panel of Marian comes first.
        static AdminConsole List(Player play)
        {
            play.Press(KeyCode.K);
            var console = (AdminConsole)Peek(play.Lift, "console");
            if (!console.Open) throw play.Fail("Klawisz K nie otworzył konsoli.");
            if (console.MarianOpen) typeof(AdminConsole).GetProperty("MarianOpen").SetValue(console, false);
            return console;
        }

        // The only places where the tests look inside a class.
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static object Peek(object target, string name) => (target.GetType().GetField(name, Any) ?? throw Gone(target, name)).GetValue(target);

        static void Set(object target, string name, object value) => (target.GetType().GetField(name, Any) ?? throw Gone(target, name)).SetValue(target, value);

        static object Call(object target, string name, params object[] values) =>
            (target.GetType().GetMethod(name, Any) ?? throw Gone(target, name)).Invoke(target, values);

        static Exception Gone(object target, string name) =>
            new MissingMemberException($"W klasie {target.GetType().Name} nie ma już elementu {name}. Popraw Testy/Sprawdzian/Game.cs.");

        // Chooses a trial from the list, so that Backspace repeats it.
        static void Start(Player play, TestEvent id)
        {
            var console = List(play);
            Call(console, "ShowAll");
            int row = (int)Call(console, "IndexOf", id);
            if (row < 0) throw play.Fail($"W konsoli nie ma próby {(int)id}.");
            Set(console, "selected", row);
            play.Press(KeyCode.Return);
            if (play.Lift.AdminOpen || play.Lift.TestEvent != id) throw play.Fail($"Zamiast próby {(int)id} działa inna.");
        }

        static bool Happens(Player play, TestEvent id)
        {
            var shift = play.Shift;
            if (SpiderDirector.Supports(id)) return shift.Spider.Active && shift.Spider.Kind == id;
            if (OdnozeEvent.Supports(id)) return shift.Odnoze.Active && shift.Odnoze.Kind == id;
            if (RideScares.Supports(id)) return shift.Scare.Is(id);
            if (id == TestEvent.MirrorFlicker) return shift.Flicker.Visible;
            if (id == TestEvent.HauntedPaintings) return play.Lift.Omen.Painting > 0f;
            if (id == TestEvent.DarkCorridor) return play.Lift.Omen.Dark;
            return shift.Leaving;
        }

        // The same console is rebuilt after a cast change. Run the first three trials
        // through their character tab, including when Marian stayed in his room.
        static void Ceiling(Project project)
        {
            var play = new Player(project) { Step = 1f / 30f };
            int skins() => play.Visible(s => s.enabled && s.sharedMesh.name == "Monsters/Odnoze").Length;
            int dim = Shader.PropertyToID("_CabinDim");
            bool dark() => Shader.Global.TryGetValue(dim, out var value) && (float)value > 0f;
            play.Begin();
            int before = Cast.Riding;
            bool calm = GameSettings.CalmFlicker;
            try
            {
                for (Cast.Riding = 1; Cast.Riding <= Cast.Everyone; ++Cast.Riding)
                {
                    var tab = List(play);
                    Call(tab, "ShowAll");
                    for (int i = 0; i < 3; ++i) play.Press(KeyCode.Tab);
                    int row = (Cast.Riding - 1) % 3;
                    for (int i = 0; i < row; ++i) play.Press(KeyCode.DownArrow);
                    var id = TestEvent.OdnozeCeiling + row;
                    play.Press(KeyCode.Return);
                    if (play.Lift.TestEvent != id || play.Shift.Passenger.Id != GuestId.Marian ||
                        play.Lift.Motion.Current != 2 || play.Shift.Destination != 0)
                        throw play.Fail($"Po zmianie obsady na {Cast.Names} zniknęła próba {(int)id}.");
                    if (skins() != 0) throw play.Fail("Odnóże czekało w windzie przed rozpoczęciem spotkania.");
                    play.Until(() => Happens(play, id) && play.Shift.Odnoze.Progress > .1f, 20f, "Odnóże na drugim piętrze");
                    if (skins() != 1) throw play.Fail("W czasie spotkania musi być widoczny jeden model Odnóża.");
                    var log = (NightLog)Peek(play.Lift, "log");
                    int notes = log.Count;
                    if (id == TestEvent.OdnozeBlind)
                    {
                        var encounter = play.Shift.Odnoze;
                        play.Wait(3f);
                        if (encounter.Progress != OdnozeEvent.StopAt) throw play.Fail("Odnóże podeszło na oczach operatora.");
                        play.Press(KeyCode.F);
                        play.Wait(4f);
                        if (encounter.Progress != OdnozeEvent.RevealAt || encounter.Watching) throw play.Fail("Odnóże nie zaczekało na powrót z lustra.");
                        play.Press(KeyCode.R);
                        play.Wait(.6f);
                        if (encounter.Progress <= OdnozeEvent.RevealAt) throw play.Fail("Odnóże nie ruszyło po powrocie do drzwi.");
                        play.Until(() => !encounter.Active, 5f, "koniec spotkania");
                        if (log.Count != notes + 1 || !log[notes].Text.StartsWith(NightLog.Say(id)) || log[notes].Text == NightLog.Say(id))
                            throw play.Fail("Księga nie odnotowała powrotu do drzwi.");
                    }
                    else if (id == TestEvent.OdnozeRush)
                    {
                        // Leave halfway through the dip in brightness, then try with reduced flicker.
                        bool reduced = Cast.Riding > 3;
                        GameSettings.SetCalmFlicker(reduced);
                        play.Until(() => play.Shift.Odnoze.Progress >= .49f, 5f, "skok do drzwi");
                        if (dark() == reduced) throw play.Fail("Światło przy skoku nie odpowiada ustawieniu migotania.");
                        play.Floor(0);
                        if (dark()) throw play.Fail("Przyciemnienie nie zniknęło po odjeździe.");
                        if (log.Count != notes + 1 || log[notes].Text != NightLog.Say(id))
                            throw play.Fail("Zapisek zdradził skok przerwany odjazdem.");
                        GameSettings.SetCalmFlicker(calm);
                    }
                    else
                    {
                        play.Floor(0);
                        if (play.Shift.Odnoze.Active || log.Count != notes) throw play.Fail("Przedwczesny zapisek po szybkim odjeździe.");
                    }
                    if (skins() != 0) throw play.Fail("Model Odnóża nie zniknął po spotkaniu.");
                }
            }
            finally
            {
                Cast.Riding = before;
                GameSettings.SetCalmFlicker(calm);
            }
        }

        static void NewCeiling(Project project)
        {
            var play = new Player(project) { Step = 1f / 30f };
            play.Begin();
            int before = Cast.Riding;
            try
            {
                for (var id = TestEvent.OdnozeDead; id <= TestEvent.OdnozeWatcher; ++id)
                {
                    Cast.Riding = (int)id % 2 == 0 ? Cast.MarianAlone : Cast.Everyone & ~Cast.MarianAlone;
                    Start(play, id);
                    play.Until(() => play.Shift.Requesting, 20f, "prośba o parter");
                    var log = (NightLog)Peek(play.Lift, "log");
                    int notes = log.Count;
                    var encounter = play.Shift.Odnoze;
                    bool glass = id == TestEvent.OdnozeMirror;
                    if (OdnozeEvent.OnDeparture(id))
                    {
                        play.Wait(3f);
                        if (encounter.Active || log.Count != notes) throw play.Fail("Odnóże nie zaczekało na wybór piętra.");
                        play.Floor(0);
                        if (glass) play.Press(KeyCode.F);
                    }
                    play.Until(() => Happens(play, id) && encounter.Progress >= .60f, 15f, "połowa spotkania z Odnóżem");
                    var skins = play.Visible(s => s.enabled && s.sharedMesh.name == "Monsters/Odnoze");
                    if (skins.Length != 1 || skins[0].gameObject.layer != (glass ? CabinMirror.ReflectionOnly : 0))
                        throw play.Fail("Odnóże trafiło do niewłaściwego widoku.");
                    var stage = play.Lift.Motion;
                    float progress = encounter.Progress, opening = stage.DoorOpen, height = stage.Height;
                    play.Press(KeyCode.K);
                    play.Wait(.4f);
                    if (encounter.Progress != progress || opening != stage.DoorOpen || height != stage.Height)
                        throw play.Fail("Ruch trwa mimo pauzy.");
                    play.Press(KeyCode.K);
                    if (id == TestEvent.OdnozeWatcher)
                    {
                        var head = skins[0].bones[OdnozePose.Skull];
                        Set(play.Lift, "yaw", -27f);
                        Set(play.Lift, "pitch", -18f);
                        play.Wait(.45f);
                        // Compare the same instant with a stationary operator to
                        // exclude the skull's independent swaying and breathing.
                        var still = new OdnozePose();
                        still.Sample(id, encounter.Progress, encounter.Time, encounter.Landing, encounter.Watching);
                        if (Quaternion.Angle(still.Turn[OdnozePose.Skull], head.localRotation) < 5f)
                            throw play.Fail("Obserwator nie zareagował na obrót kamery.");
                    }
                    play.Until(() => !encounter.Active, 8f, "koniec spotkania z Odnóżem");
                    if (play.Visible(s => s.enabled && s.sharedMesh.name == "Monsters/Odnoze").Length != 0)
                        throw play.Fail("Po spotkaniu pozostał model Odnóża.");
                    if (log.Count != notes + 1 || !log[notes].Text.StartsWith(NightLog.Say(id)))
                        throw play.Fail("Brak zapisku o widzianym spotkaniu.");
                    if (!glass) continue;

                    // A second ride, this time without looking at the glass.
                    play.Press(KeyCode.Backspace);
                    if (play.Shift.Odnoze.Active) throw play.Fail("Odbicie zostało po powtórce.");
                    play.Ride();
                    if (((NightLog)Peek(play.Lift, "log")).Count != notes)
                        throw play.Fail("Zapisek zdradził potwora, którego nikt nie widział w lustrze.");
                }
            }
            finally { Cast.Riding = before; }
        }

        static void Trials(Project project)
        {
            var play = new Player(project) { Step = 1f / 30f };
            Riding(Cast.Everyone);
            play.Wait(.5f);
            foreach (TestEvent id in Enum.GetValues(typeof(TestEvent)))
            {
                if (id == TestEvent.None) continue;
                Start(play, id);
                bool seen = false;
                play.Watch = () => seen |= Happens(play, id);
                int rides = SpiderDirector.Series(id) ? 4 : 1;
                for (int ride = 0; ride < rides; ++ride)
                {
                    seen = false;
                    // A mirror trial is watched in the glass, the others from the seat.
                    play.Until(() => play.Shift.Requesting, 60f, "prośba pasażera");
                    if (SpiderDirector.Mirror(id) || id == TestEvent.OdnozeMirror) play.Press(KeyCode.F);
                    play.Ride(id == TestEvent.SpiderPassenger ? 3f : 11f);
                    if (!seen) throw play.Fail($"Próba {(int)id} {id} nie pokazała zdarzenia w kursie {ride + 1}.");
                }
                play.Watch = () => { };
                play.Wait(1.5f);
                play.Press(KeyCode.Backspace);
                play.Wait(.3f);
                if (play.Lift.TestEvent != id || play.Shift.Completed != 0) throw play.Fail("Backspace nie powtórzył próby.");
            }
        }

        // ---- nights ---------------------------------------------------------------
        // An operator who makes mistakes, looks into the mirror, opens the book and stops the game.
        static void Night(Player play, int seed, int rides)
        {
            var random = new System.Random(seed);
            int wrong = play.Shift.Mistakes;
            for (rides += play.Shift.Completed; play.Shift.Completed < rides;)
            {
                int trip = play.Shift.Completed;
                play.Until(() => play.Shift.Requesting, 90f, "prośba pasażera");
                for (float left = random.Next(4) == 0 ? .3f : 1f + 9f * (float)random.NextDouble(); left > 0f; left -= play.Step)
                {
                    if (random.Next(150) == 0) play.Press(KeyCode.F);
                    if (random.Next(500) == 0) { play.Press(KeyCode.G); play.Wait(.3f); play.Press(KeyCode.DownArrow); play.Press(KeyCode.G); }
                    if (random.Next(500) == 0) { play.Press(KeyCode.Escape); play.Wait(.4f); play.Press(KeyCode.Alpha3); play.Wait(.4f); }
                    play.Frame();
                }
                int floor = random.Next(4) == 0 ? random.Next(8) : play.Shift.Destination;
                if (floor == play.Lift.Motion.Current) continue;
                if (floor != play.Shift.Destination) ++wrong;
                play.Floor(floor);
                play.Until(() => play.Shift.Requesting || play.Shift.Completed > trip, 90f, "koniec jazdy");
            }
            if (play.Shift.Mistakes != wrong) throw play.Fail($"Gra naliczyła {play.Shift.Mistakes} pomyłek, a było ich {wrong}.");
        }

        static void Nights(Project project)
        {
            for (int mask = 1; mask <= Cast.Everyone; ++mask)
            {
                var play = new Player(project, mask, voices: mask % 3 != 0) { Step = 1f / (mask % 2 == 0 ? 24f : 40f) };
                Riding(mask);
                play.Begin();
                Belongs(play);
                Night(play, mask, 14);
                Quiet(play);
            }
        }

        // Only the guest from the ride card may be seen.
        static void Belongs(Player play) => play.Watch = () =>
        {
            foreach (var skin in play.Passengers)
            {
                var guest = play.Shift.Passenger;
                string model = guest.Figure != null ? guest.Figure.Model : guest.Id == GuestId.Marian ? "Marian/MarianV2" : "Guests/BiznesmenRuch";
                if (!play.Lift.AdminOpen && skin.sharedMesh.name != model) throw play.Fail($"Jedzie {skin.sharedMesh.name} zamiast gościa {guest.Name}.");
            }
        };

        static void Quiet(Player play)
        {
            if (play.Warnings.Count > 0) throw play.Fail("Gra ostrzega: " + string.Join(" ", play.Warnings.Distinct()));
        }

        // Somebody who has only a card, with Helena's model for the test. No other file knows him.
        static void Newcomer(Project project)
        {
            var guest = new PassengerProfile
            {
                Id = (GuestId)PassengerRoster.Sorted.Count, Name = "Próbny gość", Room = 305, Home = 3, Visit = 6, Test = (TestEvent)999,
                FirstCall = 5, RoomMinutes = 20, VisitMinutes = 15, Description = "Opis próbnego gościa.", Habit = "Zwyczaj próbnego gościa.",
                Routine = "Trasa próbnego gościa.", VisitLine = "Do znajomych, na {0}.", Lines = new[] { ("Na {0}.", "Nie tu, na {0}.", "Do widzenia.") },
                Walk = new Walk(3.6f, 3.6f, 1f), Voice = new GuestVoice(false, 1f, .9f),
                Figure = new GuestFigure { Model = "Helena/Helena", Mark = new Vector3(-.37f, 0f, .02f) }
            };
            PassengerRoster.Rehearse(guest);
            try
            {
                // He lives next to Helena, so the same key calls both of them in turn.
                var play = new Player(project);
                play.Wait(.5f);
                play.Press(KeyCode.Alpha3);
                play.Wait(1f);
                play.Press(KeyCode.Alpha3);
                play.Wait(.3f);
                play.Press(KeyCode.Alpha3);
                play.Wait(3f);
                Stands(play, guest);
                if (!Says("Strona 2 z 2")) throw play.Fail("Czwarty gość nie ma swojej strony w menu.");

                foreach (int mask in new[] { 1 << (int)guest.Id, Cast.Everyone })
                {
                    play = new Player(project, mask) { Step = 1f / 30f };
                    Riding(mask);
                    play.Begin();
                    var seen = new HashSet<string>();
                    Belongs(play);
                    play.Watch += () => { if (play.Shift.Aboard) seen.Add(play.Shift.Passenger.Name); };
                    Night(play, mask, 12);
                    if (!seen.Contains(guest.Name)) throw play.Fail("Nowy gość nie wsiadł do windy.");
                    play.Press(KeyCode.Escape);
                    play.Wait(1f);
                    if (!Says(guest.Name)) throw play.Fail("Raport zmiany nie zna nowego gościa.");
                }
                play.Press(KeyCode.Alpha3);
                play.Wait(.5f);
                Start(play, guest.Test);
                play.Ride(3f);
                play.Press(KeyCode.K);
                if (!Says(guest.Name)) throw play.Fail("Konsola nie zna nowego gościa.");
            }
            finally
            {
                PassengerRoster.Rehearse(null);
                project.Missing.Remove("Ksiega/" + guest.Name);
            }
        }

        // ---- the director ---------------------------------------------------------
        static void Pacing(Project project)
        {
            foreach (float patience in new[] { .7f, 5f })
            {
                int rides = 0, events = 0, row = 0, calm = 0;
                for (int night = 1; night <= 6; ++night)
                {
                    var play = new Player(project, night) { Step = 1f / 24f };
                    play.Begin();
                    row = calm = 0;
                    for (int ride = 0; ride < 14; ++ride)
                    {
                        bool painting = false, dark = false, spider = false, ceiling = false, cabin = false, flicker = false, series = false;
                        play.Watch = () =>
                        {
                            painting |= play.Lift.Omen.Change > 0f;
                            dark |= play.Lift.Omen.Dark;
                            spider |= play.Shift.Spider.Active;
                            ceiling |= play.Shift.Odnoze.Active;
                            // Four stops in a row belong together.
                            series |= play.Shift.Spider.Active && SpiderDirector.Series(play.Shift.Spider.Kind);
                            cabin |= play.Shift.Scare.Active;
                            flicker |= play.Shift.Flicker.Visible;
                        };
                        play.Ride(patience);
                        play.Watch = () => { };
                        int kinds = new[] { painting, dark, spider, ceiling, cabin, flicker }.Count(seen => seen);
                        if (kinds > 1) throw play.Fail("Dwa różne zdarzenia w jednym kursie.");
                        ++rides;
                        events += kinds;
                        row = kinds > 0 ? row + 1 : 0;
                        calm = kinds > 0 ? 0 : calm + 1;
                        if (ride == 0 && kinds > 0) throw play.Fail("Zdarzenie w pierwszym kursie.");
                        if (row > ScareDirector.LongestRow && !series) throw play.Fail($"{row} straszne kursy z rzędu.");
                        if (calm > ScareDirector.LongestCalm) throw play.Fail($"{calm} spokojne kursy z rzędu.");
                    }
                    Quiet(play);
                }
                if (events < .27f * rides || events > .6f * rides)
                    throw new InvalidOperationException($"Przy postoju {patience} s straszne są {events} z {rides} kursów.");
            }
        }

        // The number from the Unity console, written in the inspector, brings the same night again.
        static void SameNight(Project project)
        {
            string first = Story(project, number: 48213, luck: 1), again = Story(project, number: 48213, luck: 2), other = Story(project, number: 48214, luck: 1);
            if (first != again) throw new InvalidOperationException($"Noc o tym samym numerze przebiega inaczej.\n{first}\n{again}");
            if (first == other) throw new InvalidOperationException("Noce o różnych numerach są takie same.");
        }

        static string Story(Project project, int number, int luck)
        {
            var play = new Player(project, luck) { Step = 1f / 24f };
            Set(play.Lift, "night", number);
            Riding(Cast.Everyone);
            play.Begin();
            string story = "";
            for (int ride = 0; ride < 12; ++ride)
            {
                string scene = "";
                play.Watch = () =>
                {
                    if (play.Shift.Spider.Active) scene = play.Shift.Spider.Kind.ToString();
                    else if (play.Shift.Odnoze.Active) scene = play.Shift.Odnoze.Kind.ToString();
                    else if (play.Shift.Scare.Active) scene = play.Shift.Scare.Kind.ToString();
                };
                play.Until(() => play.Shift.Requesting, 60f, "prośba pasażera");
                story += $"{play.Shift.Passenger.Name} „{play.Shift.Request(false)}” {play.Shift.Director.Choice} ";
                play.Ride(4f);
                story += scene + "; ";
            }
            return story;
        }

        // ---- robustness -----------------------------------------------------------
        static void Repeats(Project project)
        {
            var play = new Player(project) { Step = 1f / 30f };
            play.Wait(.5f);
            var random = new System.Random(3);
            foreach (var id in new[] { TestEvent.MarianRide, TestEvent.MirrorFlicker, TestEvent.DarkCorridor, TestEvent.ExtraPassenger, TestEvent.MirrorDelay, TestEvent.SpiderPassenger, TestEvent.SpiderScars, TestEvent.OdnozeRush, TestEvent.OdnozePry, TestEvent.OdnozeMirror })
            {
                Start(play, id);
                // The first two runs may build models that stay for the rest of the game.
                int scripts = 0, sources = 0, things = 0, made = 0;
                for (int run = 0; run < 8; ++run)
                {
                    if (run == 2)
                    {
                        scripts = Engine.Scripts;
                        sources = Engine.Sources;
                        things = Things(play);
                        made = UnityEngine.Object.Made;
                    }
                    if (run < 2)
                    {
                        play.Until(() => play.Shift.Requesting, 60f, "prośba pasażera");
                        play.Wait(9f);
                        play.Floor(play.Shift.Destination);
                        play.Wait(9f);
                    }
                    else
                    {
                        play.Wait(11f * (float)random.NextDouble());
                        if (play.Shift.Requesting) play.Floor(play.Shift.Destination);
                        play.Wait(5f * (float)random.NextDouble());
                    }
                    play.Press(KeyCode.Backspace);
                    play.Frame();
                }
                if (Engine.Scripts > scripts || Engine.Sources > sources || Things(play) > things || UnityEngine.Object.Made > made)
                    throw play.Fail($"Po powtórkach próby {(int)id} przybyło obiektów: skrypty {scripts} → {Engine.Scripts}, głośniki {sources} → {Engine.Sources}, " +
                        $"obiekty w kabinie {things} → {Things(play)}, obrazy, dźwięki i materiały {made} → {UnityEngine.Object.Made}.");
            }
        }

        static int Things(Player play) => play.Stage.Cabin.GetComponentsInChildren<Transform>(true).Length;

        static void Monkey(Project project)
        {
            for (int seed = 1; seed <= 4; ++seed)
            {
                var random = new System.Random(seed);
                var play = new Player(project, seed, voices: seed != 2);
                Riding(seed % 2 == 0 ? Cast.Everyone : Cast.MarianAlone);
                Screen.width = seed == 3 ? 1280 : 1920;
                Screen.height = seed == 3 ? 960 : 1080;
                int wait = 0;
                for (int i = 0; i < 12000; ++i)
                {
                    play.Step = random.Next(40) == 0 ? .25f : 1f / (24 + random.Next(120));
                    if (--wait <= 0)
                    {
                        Input.Press(Keyboard[random.Next(Keyboard.Length)]);
                        if (random.Next(9) == 0) Input.Press(Keyboard[random.Next(Keyboard.Length)]);
                        wait = random.Next(6) == 0 ? random.Next(400) : random.Next(30);
                    }
                    if (random.Next(50) == 0) Input.mousePosition = new Vector3(random.Next(Screen.width), random.Next(Screen.height));
                    if (random.Next(120) == 0) Input.Click();
                    if (random.Next(200) == 0) Input.Hold(random.Next(2));
                    else if (random.Next(20) == 0) { Input.Let(0); Input.Let(1); }
                    play.Frame();
                }
            }
        }
    }
}
