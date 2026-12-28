namespace Winda
{
    // One source of text for subtitles and the local speech synthesizer.
    public static class PassengerLines
    {
        static readonly string[] Floors = { "parter", "pierwsze", "drugie", "trzecie", "czwarte" };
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

        public static int Count => Lines.Length;

        public static string Request(int floor, int line, bool wrong) =>
            string.Format(wrong ? Lines[line].reminder : Lines[line].request, Floors[floor]);

        public static string Thanks(int line) => Lines[line].thanks;
    }
}
