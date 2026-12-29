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
            "O, tutaj. Dziękuję."
        };

        public static string MarianWait => Marian[9];
        public static string MarianThanks(int trips) => Marian[10 + trips % 2];

        public static string MarianRequest(int floor, int trips, bool wrong)
        {
            // His first trip may start in the lobby (test) or in his room (shift).
            // At home he alternates reception and the rooftop every other outing.
            int route = floor == 2 ? 0 : floor == 0 ? 1 : floor == 7 ? 2 : -1;
            if (route < 0) return Request(floor, 0, wrong);
            if (wrong) return Marian[6 + route];
            int visit = floor == 2 ? (trips + 1) / 2 : trips / 4;
            return Marian[route + (visit % 2) * 3];
        }

        public static string MarianClip(string text)
        {
            int index = System.Array.IndexOf(Marian, text);
            return index < 0 ? null : "Audio/Marian/marian_" + (index + 1).ToString("00");
        }

        public static int Count => Lines.Length;

        public static string Request(int floor, int line, bool wrong)
        {
            // The same wording reaches the subtitle and the speech preloader.
            if (!wrong && line % 2 == 0)
                foreach (var guest in PassengerRoster.Sorted)
                    if (guest.Visit == floor) return string.Format(guest.VisitLine, Floors[floor]);
            return string.Format(wrong ? Lines[line].reminder : Lines[line].request, Floors[floor]);
        }

        public static string Thanks(int line) => Lines[line].thanks;
    }
}
