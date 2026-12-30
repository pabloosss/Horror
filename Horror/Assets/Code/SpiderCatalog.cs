using System;

namespace Winda
{
    // One ordered list for both K menus. 41–43 are reserved for other actors.
    public static class SpiderCatalog
    {
        public const int Count = 32;
        static readonly (string title, string hint)[] entries =
        {
            ("Po ścianie",       "Przytrzymaj PPM i śledź ruch po ścianie.\nSpójrz na sufit. Po próbie wybierz 0."),
            ("Nad drzwiami",     "Zostań na postoju. Przytrzymaj PPM\ni spójrz nad wejście do windy."),
            ("Za plecami",       "Naciśnij F i obserwuj odbicie za sobą.\nWróć do kabiny przez R."),
            ("Między skrzydłami","Gdy Marian poprosi, wybierz 2.\nPatrz w szczelinę między drzwiami."),
            ("Szarża",           "Patrz w głąb korytarza.\nObserwuj pokój po lewej. Odjazd na 0."),
            ("Nie spuszczaj oka","Patrz na Pająka, potem naciśnij F.\nWróć do drzwi przez R. Powtórz kilka razy."),
            ("Przebieg",         "Spójrz na drzwi pokoi na drugim piętrze.\nPo przebiegnięciu Pająka wybierz 0."),
            ("Za Marianem",      "Patrz za ramię Mariana.\nObserwuj, skąd wychodzi Pająk."),
            ("Udaje martwego",   "Zostań na postoju i patrz na podłogę.\nNie trać z oczu leżącej postaci."),
            ("Sufit kabiny",     "Wybierz 2, potem R. Podczas jazdy\nprzytrzymaj PPM i spójrz w górę."),
            ("Coraz bliżej",     "Patrz na korytarz przy otwartych drzwiach.\nPorównaj odległość po każdym przygaszeniu."),
            ("Wtargnięcie",      "Patrz przed siebie przy otwartych drzwiach.\nObserwuj próg kabiny."),
            ("Palce",            "Przytrzymaj PPM i spójrz pod drzwi pokoju.\nGdy zobaczysz palce, wybierz 0."),
            ("Czekający",        "Zostań przy otwartych drzwiach.\nPrzyjrzyj się postawie czekającego gościa."),
            ("Za rogiem",        "Obserwuj koniec korytarza.\nPoczekaj, aż głowa znów się wychyli."),
            ("Naśladowca",       "Spójrz na ręce Mariana, potem na Pająka.\nPorównaj kolejność gestów."),
            ("Drugie piętro",    "Obserwuj rękę Pająka przy przyciskach.\nPoczekaj z wyborem piętra."),
            ("Fałszywy alarm",   "Patrz na korytarz i zaczekaj do końca szarży.\nZwróć uwagę, gdzie zatrzyma się Pająk."),
            ("Drapanie",         "Wybierz 2. Słuchaj, jak odgłos pazurów\nprzesuwa się wzdłuż ścian kabiny."),
            ("Złamany kark",     "Zostań przy otwartych drzwiach.\nObserwuj głowę odwróconej postaci."),
            ("Obserwator",       "Na kolejnych postojach szukaj Pająka.\nWoź Mariana na piętra 2, 7, 2 i 0."),
            ("Puste ubranie",    "Zaczekaj przy otwartych drzwiach.\nSpójrz, jak Pająk poprawia ubranie."),
            ("Wyścig",           "Gdy Marian poprosi, naciśnij 2.\nPodczas jazdy nasłuchuj kroków w szybie."),
            ("Ostatni krok",     "Wybierz 2 i obserwuj drzwi.\nPosłuchaj, skąd dobiegnie ostatni krok."),
            ("Wpuść mnie",       "Poczekaj z wyborem piętra.\nGdy usłyszysz pukanie, spójrz na drzwi."),
            ("Lustrzany dotyk",  "Naciśnij F i śledź dłoń po drugiej stronie.\nWróć do kabiny przez R."),
            ("Zasłonięte oczy",  "Zaczekaj przy otwartych drzwiach.\nObserwuj palce zakrywające twarz."),
            ("Podglądacz",       "Spójrz pod ławkę bagażową w korytarzu.\nDo obracania widoku użyj PPM."),
            ("Za późno",         "Wybierz 2 i obserwuj zamykające się drzwi.\nZaraz potem naciśnij F."),
            ("Wspólny kurs",     "Pozwól Pająkowi wsiąść, następnie wybierz 2.\nObserwuj go po przyjeździe."),
            ("Ukłon",            "Poczekaj na ukłon przy otwartych drzwiach.\nPatrz, co zrobi Pająk po wyprostowaniu."),
            ("Nie odchodź",      "Wybierz 2. Po przyjeździe patrz na Mariana,\ngdy będzie przechodził przez próg.")
        };

        public static TestEvent Event(int index)
        {
            if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            return index == 0 ? TestEvent.SpiderClimb : TestEvent.SpiderHang + (index - 1);
        }

        public static int Index(TestEvent id) => id == TestEvent.SpiderClimb ? 0 :
            id >= TestEvent.SpiderHang && id <= TestEvent.SpiderTake ? 1 + (id - TestEvent.SpiderHang) : -1;
        public static string Title(TestEvent id) => entries[Index(id)].title;
        public static string Hint(TestEvent id) => entries[Index(id)].hint;
    }
}
