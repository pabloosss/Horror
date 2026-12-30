namespace Winda
{
    // What the operator writes down after meeting the spider, in the order of SpiderCatalog.
    // The second sentence belongs to a later part of the scene, see SpiderStaging. It appears
    // only when he was still watching then. He never learns what the thing is called.
    static class SpiderNotes
    {
        static readonly (string first, string later, float at)[] lines =
        {
            ("Coś pełzło po podłodze korytarza.", "Weszło po ścianie na sufit.", .82f),
            ("Nad drzwiami ktoś wisiał głową w dół.", "Wyciągnął do mnie rękę.", .5f),
            ("W lustrze ktoś stał tuż za mną.", null, 1f),
            ("Czyjeś dłonie wsunęły się między zamykane drzwi.", "Rozsunęły je.", .5f),
            ("Z pokoju po lewej wypadło coś na czworakach.", "Pobiegło prosto na windę.", .5f),
            ("W korytarzu ktoś stał bez ruchu.", "Gdy odwracałem wzrok, podchodził.", .25f),
            ("Ktoś wybiegł z pokoju po lewej.", "Zniknął w drzwiach naprzeciwko.", .68f),
            ("Zza pleców Mariana podniosła się druga głowa.", null, 1f),
            ("Przed windą ktoś leżał. Myślałem, że nie żyje.", "Wstał i rzucił się na nas.", .72f),
            ("Coś przeszło nad nami po suficie kabiny.", null, 1f),
            ("W głębi korytarza ktoś stał.", "Gdy przygasało światło, podchodził bliżej.", .5f),
            ("Coś przybiegło na czworakach pod samą windę.", "Skoczyło do kabiny.", .7f),
            ("Spod drzwi pokoju wysunęły się czyjeś palce.", null, 1f),
            ("Ktoś w szlafroku podszedł do windy i czekał jak zwykły gość.", "Skinął mi głową.", .68f),
            ("Ktoś wyglądał zza ściany przy windzie.", "Chował się i wracał.", .5f),
            ("Ktoś stał na korytarzu i przyglądał się Marianowi.", "Powtarzał jego gesty.", .3f),
            ("Ktoś wszedł do kabiny, prosto do przycisków.", "Nacisnął dwójkę.", .54f),
            ("Ktoś biegł prosto na nas.", "Cofnął się dopiero na progu.", .82f),
            ("Całą drogę coś drapało po ścianie kabiny.", null, 1f),
            ("Ktoś stał tyłem do windy.", "Odwrócił samą głowę.", .6f),
            (null, null, 1f),
            ("Ktoś wyprostował się przed windą.", "Poprawiał marynarkę, której nie miał.", .5f),
            ("Ktoś biegł w szybie obok kabiny. Był szybszy od windy.", null, 1f),
            ("Za drzwiami ktoś szedł. Ostatni krok usłyszałem w kabinie.", null, 1f),
            ("Drzwi same się zamknęły. Ktoś zapukał.", "Kiedy się otworzyły, stał tuż za progiem.", .86f),
            ("W lustrze ktoś położył dłoń na szkle.", "Potem przysunął twarz.", .76f),
            ("Ktoś stał przed windą i zasłaniał oczy.", "Potem spojrzał.", .84f),
            ("Pod ławką na bagaże ktoś leżał.", "Podpełzł bliżej.", .5f),
            ("Ktoś stał za drzwiami, kiedy się zamykały.", "W lustrze był już z nami w kabinie.", .3f),
            ("Z Marianem wsiadł ktoś jeszcze. Nie powiedział, na które piętro.", "Wysiadł pierwszy.", .75f),
            ("Ktoś ukłonił się przed windą.", "Potem ruszył na nas na czworakach.", .6f),
            ("Marian wysiadał, kiedy coś chwyciło go za ramię.", "Wciągnęło go w głąb korytarza.", .74f)
        };

        // Test 63 stretches over four stops, a step closer every time.
        static readonly string[] closer =
        {
            "W głębi korytarza stał ktoś w szlafroku.", "Ten sam szlafrok, inne piętro. Stał bliżej.",
            "Znowu on. Jeszcze bliżej.", "Stał już przy samych drzwiach windy."
        };

        // After test 74 Marian simply comes back for his next ride.
        public const string Return = "Marian znowu wsiadł, jak gdyby nigdy nic.";

        // Heard through the wall, the ceiling or the door, wherever the operator was looking.
        public static bool Heard(TestEvent id) => SpiderDirector.SoundOnly(id) ||
            id == TestEvent.SpiderCeiling || id == TestEvent.SpiderKnock;

        public static string First(TestEvent id, int pass) => id == TestEvent.SpiderCloser
            ? closer[UnityEngine.Mathf.Clamp(pass, 0, closer.Length - 1)] : lines[SpiderCatalog.Index(id)].first;

        // seen: how far the scene had got when he last had it in view.
        public static string Write(TestEvent id, int pass, float seen)
        {
            string first = First(id, pass);
            var line = lines[SpiderCatalog.Index(id)];
            return line.later != null && seen >= line.at ? first + " " + line.later : first;
        }
    }
}
