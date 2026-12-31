namespace Winda
{
    // One source of text for subtitles and the local speech synthesizer.
    public static class PassengerLines
    {
        public const int FloorCount = 8;
        static readonly string[] Floors = { "parter", "pierwsze", "drugie", "trzecie", "czwarte", "piąte", "szóste", "siódme" };
        static readonly (string request, string reminder, string thanks)[] Lines = {
            ("Dobry wieczór. Na {0}, proszę.", "To nie tutaj. Na {0}, proszę.", "Dziękuję. Dobrej nocy."),
            ("Na {0}, jeśli można.", "Przepraszam, ja na {0}.", "Dziękuję."),
            ("Poproszę na {0}.", "Nie, nie tu. Na {0}.", "Dobranoc."),
            ("Na {0}, proszę.", "Miało być na {0}.", "To tutaj. Dziękuję."),
            ("Można na {0}?", "Oj, to nie tu. Na {0}, proszę.", "Dzięki. Dobranoc."),
            ("Dobry wieczór. Ja na {0}.", "Nie, ja jadę na {0}.", "Spokojnej zmiany."),
            ("Przepraszam, na {0} poproszę.", "To chyba pomyłka. Na {0}, proszę.", "Bardzo dziękuję."),
            ("Proszę mnie zawieźć na {0}.", "To nie to piętro. Poproszę na {0}.", "Miłego wieczoru.")
        };

        // Clip numbers are permanent. A missing recording falls back to local Polish speech.
        static readonly string[] Marian =
        {
            "Dobry wieczór. Na drugie piętro, proszę.",
            "Na parter, proszę. Klucz zostawiłem w recepcji.",
            "Na siódme. Z góry lepiej widać miasto.",
            "O, znowu pan. Na drugie poproszę.",
            "Na dół, do recepcji. Na parter.",
            "Znowu na siódme. Może dziś złapię księżyc.",
            "To jeszcze nie tu. Ja na drugie.",
            "Chyba się nie zrozumieliśmy. Na parter.",
            "Nie tutaj, proszę pana. Na siódme.",
            "Przepraszam… możemy już jechać?",
            "Dziękuję. Spokojnej zmiany.",
            "O, tutaj. Dziękuję.",
            // 13–15. A second wrong stop on this ride.
            "Drugie, proszę.",
            "Na parter, proszę.",
            "Siódme, proszę.",
            // 16–18. Only on the ride after a detour.
            "Na drugie. Tym razem prosto do pokoju, dobrze?",
            "Na parter. Tym razem bez przystanków, dobrze?",
            "Na siódme. Od razu na samą górę, dobrze?",
            // 19–21. Familiar requests.
            "To znowu ja. Na drugie.",
            "Teraz na parter, jak zwykle.",
            "Na siódme. Jeszcze jedno zdjęcie.",
            // 22–24. Farewells.
            "Do zobaczenia za chwilę.",
            "Dziękuję panu.",
            "No, jesteśmy.",
            // 25–30. An observation going up and its answer coming down.
            "Chyba się przejaśnia. Oby starczyło filmu.",
            "Chmury się rozeszły. A mnie się skończył film.",
            "Wie pan, o tej porze świeci się tylko dworzec.",
            "Dziś i na dworcu pogasili światła.",
            "Została mi już tylko jedna klatka.",
            "I akurat wtedy drgnęła mi ręka."
        };

        // Short unscripted warnings use local speech. Keep the 30 permanent
        // recording IDs untouched so no existing take changes its meaning.
        internal static string SpiderWarning(TestEvent id, int completed) => id switch
        {
            TestEvent.SpiderPry or TestEvent.SpiderCharge or TestEvent.SpiderAttack or
            TestEvent.SpiderFeint or TestEvent.SpiderTooLate or TestEvent.SpiderBow or
            TestEvent.SpiderTake => "Niech pan zamknie drzwi. Szybko.",
            TestEvent.SpiderReflection or TestEvent.SpiderTouch or TestEvent.SpiderEyes or
            TestEvent.SpiderNeck or TestEvent.SpiderHang => "Pan też go widzi?",
            TestEvent.SpiderFreeze or TestEvent.SpiderShoulder => "Niech pan na niego nie patrzy.",
            TestEvent.SpiderCloser when completed >= 2 => "Przecież zostawiliśmy go na drugim piętrze…",
            TestEvent.SpiderCloser or TestEvent.SpiderPassenger => "On już tu kiedyś był.",
            TestEvent.SpiderMimic or TestEvent.SpiderCoat => "On próbuje mnie naśladować.",
            TestEvent.SpiderKnock => "Niech pan nie otwiera. Nawet jak będzie pukał.",
            TestEvent.SpiderThreshold => "Tam, pod progiem. Widzi pan palce?",
            TestEvent.SpiderEcho => "Niech pan spróbuje kiwnąć głową.",
            TestEvent.SpiderLimp => "Przecież on przed chwilą nie mógł iść.",
            TestEvent.SpiderHide => "Za mną coś stoi, prawda?",
            TestEvent.SpiderEavesdrop => "Cicho. On słucha.",
            TestEvent.SpiderScars => "Tych rys tu wcześniej nie było.",
            TestEvent.SpiderInverted => "Niech pan nie podnosi głowy.",
            TestEvent.SpiderFlee => "Światła. Niech pan nie gasi światła.",
            TestEvent.SpiderBackwards => "Jak on nas widzi?",
            TestEvent.SpiderPull => "Proszę trzymać się fotela!",
            TestEvent.SpiderHunt => "On wie, gdzie się zatrzymamy.",
            _ => null
        };

        // Spoken with the same fallback as his other asides. Stop mid-sentence.
        public const string Interrupted = "Wie pan, ja chyba już kiedyś pana fotografowałem.";
        public static string MarianWait => Marian[9];
        public static string MarianThanks(int trips) => Marian[10 + trips % 2];

        internal static string MarianStory(int topic, bool returning) => Marian[24 + 2 * topic + (returning ? 1 : 0)];

        internal static string MarianThanks(MarianState state)
        {
            if (state.RideMistakes > 1) return Marian[23];
            if (state.Trips < 2) return MarianThanks(state.Trips);
            if (state.Mood == MarianMood.Cheerful && state.Trips % 2 == 0 && state.RideMistakes == 0)
                return Marian[21];
            bool quiet = state.Fatigue >= .6f || state.Mood == MarianMood.Irritated || state.Mood == MarianMood.Sad;
            return quiet && state.Trips % 3 != 1
                ? Marian[22] : MarianThanks(state.Trips);
        }

        internal static string MarianRequest(int floor, MarianState state, bool wrong)
        {
            int route = Route(floor);
            if (route < 0) return Request(PassengerRoster.Profile(GuestId.Marian), floor, 0, wrong);
            if (wrong) return Marian[(state.RideMistakes > 1 ? 12 : 6) + route];
            if (state.LastRideWrong) return Marian[15 + route];
            if (state.Trips >= 2)
            {
                bool terse = state.Fatigue >= .7f || state.Mood == MarianMood.Irritated;
                if (terse && state.Trips % 3 != 1) return Marian[12 + route];
                if (state.Trips % 3 == 2 || floor == 2 && state.Trips % 4 == 0) return Marian[18 + route];
            }
            return MarianRequest(floor, state.Trips, false);
        }

        static int Route(int floor) => floor == 2 ? 0 : floor == 0 ? 1 : floor == 7 ? 2 : -1;

        public static string MarianRequest(int floor, int trips, bool wrong)
        {
            // His first trip may start in the lobby (test) or in his room (shift).
            // At home he alternates reception and the rooftop every other outing.
            int route = Route(floor);
            if (route < 0) return Request(PassengerRoster.Profile(GuestId.Marian), floor, 0, wrong);
            if (wrong) return Marian[6 + route];
            int visit = floor == 2 ? (trips + 1) / 2 : trips / 4;
            return Marian[route + (visit % 2) * 3];
        }

        public static string MarianClip(string text)
        {
            int index = System.Array.IndexOf(Marian, text);
            return index < 0 ? null : "Audio/Marian/marian_" + (index + 1).ToString("00");
        }

        internal static string InWords(int floor) => Floors[floor];

        // The recording of this sentence in Resources, null when nobody has recorded it.
        internal static string Recording(PassengerProfile guest, string text)
        {
            if (text == null) return null;
            if (guest.Id == GuestId.Marian) return MarianClip(text);
            foreach (var (line, clip) in guest.Recordings)
                if (line == text) return clip;
            return null;
        }

        public static int Count => Lines.Length;

        // Sentences of this guest or the common ones. The number was drawn from Count.
        static (string request, string reminder, string thanks) Set(PassengerProfile guest, int line) =>
            guest.Lines != null ? guest.Lines[line % guest.Lines.Length] : Lines[line];

        public static string Request(PassengerProfile guest, int floor, int line, bool wrong)
        {
            // The same wording reaches the subtitle and the speech preloader.
            if (!wrong && line % 2 == 0 && guest.Visit == floor) return string.Format(guest.VisitLine, Floors[floor]);
            var set = Set(guest, line);
            return string.Format(wrong ? set.reminder : set.request, Floors[floor]);
        }

        public static string Thanks(PassengerProfile guest, int line) => Set(guest, line).thanks;
    }
}
