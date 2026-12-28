namespace Winda
{
    // One source of text for subtitles and the local speech synthesizer.
    public static class PassengerLines
    {
        static readonly string[] Floors = { "parter", "pierwsze", "drugie", "trzecie", "czwarte" };
        static readonly string[] Requests = {
            "Dobry wieczór. Na {0}, proszę.", "Na {0}, jeśli można.",
            "Poproszę na {0}.", "Na {0}, proszę."
        };
        static readonly string[] Farewells = {
            "Dziękuję. Dobrej nocy.", "Dziękuję.", "Dobranoc.", "To tutaj. Dziękuję."
        };

        public static string Request(int floor, int line, bool wrong) =>
            string.Format(wrong ? "To nie tutaj. Na {0}, proszę." : Requests[line], Floors[floor]);

        public static string Thanks(int line) => Farewells[line];
    }
}
