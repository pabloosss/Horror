using System;

namespace Winda
{
    // One ordered list for both K menus. 41–43 are reserved for other actors.
    public static class SpiderCatalog
    {
        // Shared by playback and the operator's notes. Fractions of the scene, not seconds.
        public const float BreathAtDoor = .33f, ClawsOnWall = .39f;
        public static int Count => entries.Length;
        static readonly (string title, string hint, float seconds)[] entries =
        {
            ("Po ścianie",       "Przytrzymaj PPM i śledź ruch po ścianie.\nSpójrz na sufit. Po próbie wybierz 0.", 7.8f),
            ("Nad drzwiami",     "Zostań na postoju. Przytrzymaj PPM\ni spójrz nad wejście do windy.", 6.9f),
            ("Za plecami",       "Naciśnij F i obserwuj odbicie za sobą.\nWróć do kabiny przez R.", 7.7f),
            ("Między skrzydłami","Gdy Marian poprosi, wybierz 2.\nPatrz w szczelinę między drzwiami.", 2.6f),
            ("Szarża",           "Patrz w głąb korytarza.\nObserwuj pokój po lewej. Odjazd na 0.", 5.2f),
            ("Nie spuszczaj oka","Patrz na Pająka, potem naciśnij F.\nWróć do drzwi przez R. Powtórz kilka razy.", 7f),
            ("Przebieg",         "Spójrz na drzwi pokoi na drugim piętrze.\nPo przebiegnięciu Pająka wybierz 0.", 4.3f),
            ("Za Marianem",      "Patrz za ramię Mariana.\nObserwuj, skąd wychodzi Pająk.", 6.6f),
            ("Udaje martwego",   "Zostań na postoju i patrz na podłogę.\nNie trać z oczu leżącej postaci.", 7.2f),
            ("Sufit kabiny",     "Wybierz 2, potem R. Podczas jazdy\nprzytrzymaj PPM i spójrz w górę.", 4f),
            ("Coraz bliżej",     "Patrz na korytarz przy otwartych drzwiach.\nPorównaj odległość po każdym przygaszeniu.", 7.9f),
            ("Wtargnięcie",      "Patrz przed siebie przy otwartych drzwiach.\nObserwuj próg kabiny.", 5.6f),
            ("Palce",            "Przytrzymaj PPM i spójrz pod drzwi pokoju.\nGdy zobaczysz palce, wybierz 0.", 7.4f),
            ("Czekający",        "Zostań przy otwartych drzwiach.\nPrzyjrzyj się postawie czekającego gościa.", 8.6f),
            ("Za rogiem",        "Obserwuj koniec korytarza.\nPoczekaj, aż głowa znów się wychyli.", 7.9f),
            ("Naśladowca",       "Spójrz na ręce Mariana, potem na Pająka.\nPorównaj kolejność gestów.", 8.9f),
            ("Drugie piętro",    "Obserwuj rękę Pająka przy przyciskach.\nPoczekaj z wyborem piętra.", 7.1f),
            ("Fałszywy alarm",   "Patrz na korytarz i zaczekaj do końca szarży.\nZwróć uwagę, gdzie zatrzyma się Pająk.", 5.9f),
            ("Drapanie",         "Wybierz 2. Słuchaj, jak odgłos pazurów\nprzesuwa się wzdłuż ścian kabiny.", 4f),
            ("Złamany kark",     "Zostań przy otwartych drzwiach.\nObserwuj głowę odwróconej postaci.", 7f),
            ("Obserwator",       "Na kolejnych postojach szukaj Pająka.\nWoź Mariana na piętra 2, 7, 2 i 0.", 10f),
            ("Puste ubranie",    "Zaczekaj przy otwartych drzwiach.\nSpójrz, jak Pająk poprawia ubranie.", 8.3f),
            ("Wyścig",           "Gdy Marian poprosi, naciśnij 2.\nPodczas jazdy nasłuchuj kroków w szybie.", 4f),
            ("Ostatni krok",     "Wybierz 2 i obserwuj drzwi.\nPosłuchaj, skąd dobiegnie ostatni krok.", 4f),
            ("Wpuść mnie",       "Poczekaj z wyborem piętra.\nGdy usłyszysz pukanie, spójrz na drzwi.", 7.4f),
            ("Lustrzany dotyk",  "Naciśnij F i śledź dłoń po drugiej stronie.\nWróć do kabiny przez R.", 7.6f),
            ("Zasłonięte oczy",  "Zaczekaj przy otwartych drzwiach.\nObserwuj palce zakrywające twarz.", 7.5f),
            ("Podglądacz",       "Spójrz pod ławkę bagażową w korytarzu.\nDo obracania widoku użyj PPM.", 7.8f),
            ("Za późno",         "Wybierz 2 i obserwuj zamykające się drzwi.\nZaraz potem naciśnij F.", 5f),
            ("Wspólny kurs",     "Pozwól Pająkowi wsiąść, następnie wybierz 2.\nObserwuj go po przyjeździe.", 12f),
            ("Ukłon",            "Poczekaj na ukłon przy otwartych drzwiach.\nPatrz, co zrobi Pająk po wyprostowaniu.", 7.2f),
            ("Nie odchodź",      "Wybierz 2. Po przyjeździe patrz na Mariana,\ngdy będzie przechodził przez próg.", NightShift.MarianDuration),
            ("Spod windy", "Popatrz na próg przy otwartych drzwiach.\nNajpierw pojawią się palce.", 6.7f),
            ("Cień na suficie", "Wybierz 2. Przy wysiadaniu Mariana\nprzytrzymaj PPM i patrz nad jego głowę.", NightShift.MarianDuration),
            ("Żywe lustro", "Przytrzymaj PPM. Obróć głowę w bok,\npotem przytaknij. Obserwuj Pająka.", 10f),
            ("Złamana noga", "Patrz na nogę wleczoną po podłodze.\nZaczekaj, aż Pająk stanie na nogach.", 7.9f),
            ("Za pasażerem", "Spójrz na Mariana, potem w stronę drzwi.\nSprawdź, co chowa się za jego ramieniem.", 8.8f),
            ("Nasłuch", "Gdy drzwi się przymkną, porusz widokiem\nprzez PPM. Potem na chwilę zastygnij.", 8.2f),
            ("Ślady pazurów", "Spójrz na lewą ścianę kabiny.\nPo odejściu Pająka obejrzyj rysy.", 7.2f),
            ("Twarzą w twarz", "Przytrzymaj PPM i spójrz nad fotel.\nŚledź twarz zwisającą z sufitu.", 7.7f),
            ("Ucieczka przed światłem", "Zostań na postoju. Zobacz, co zrobi Pająk,\nkiedy lampa znów się rozjaśni.", 7.8f),
            ("Tyłem do windy", "Patrz na plecy wchodzącej postaci.\nObserwuj, w którą stronę patrzy.", 8.4f),
            ("Z fotela", "Patrz na ręce przy otwartych drzwiach.\nPoczekaj na szarpnięcie i puszczenie.", 6.6f),
            ("Polowanie", "Jedź na 2, 7, 2 i 0. Na każdym postoju\npoczekaj. Zmieniaj kierunek patrzenia.", 8.4f)
        };

        public static TestEvent Event(int index)
        {
            if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            return index == 0 ? TestEvent.SpiderClimb : TestEvent.SpiderHang + (index - 1);
        }

        public static int Index(TestEvent id) => id == TestEvent.SpiderClimb ? 0 :
            id >= TestEvent.SpiderHang && id <= TestEvent.SpiderHunt ? 1 + (id - TestEvent.SpiderHang) : -1;
        public static string Title(TestEvent id) => entries[Index(id)].title;
        public static float Duration(TestEvent id) => entries[Index(id)].seconds;
        public static string Hint(TestEvent id) => entries[Index(id)].hint;
    }
}
