# Rozwój gry

[Start](../README.md) · [Katalog zdarzeń](Zdarzenia.md) · [Postacie](Postacie.md) · [Testy w Unity](README.md#kontrola-projektu)

## Najnowsza zmiana

**[Odnóże](Postacie.md#odnóże)** dostało sześć nowych scen **90–95**. W **K → Wszystkie próby → Odnóże** znajdziesz [dziewięć spotkań](Zdarzenia.md#spotkania-z-odnóżem). Łapy przenoszą ciężar między chwytami, drżenie przebiega wzdłuż karku, a przy skoku widać dwa rzędy zębów i gardziel. W 91 rytm ruchu wyznaczają drzwi, w 94 czas jazdy, a w 95 ruch kamery.

## Przed kolejnym wydaniem

| Priorytet | Co sprawdzić w Play | Kryterium |
| --- | --- | --- |
| 1 | **87 i 88** na drugim piętrze i spotkanie na siódmym w zwykłej zmianie | Dłonie opierają się o ściany, szyja i żebra omijają tablicę na piętrze 2 i przejście na piętrze 7. Sprawdź położenie głowy w świetle z kabiny. |
| 1 | **89** z krótkimi spojrzeniami w lustro, potem **Backspace** i odjazd przez **0** | Podczas obserwacji potwór przerywa marsz. Po powrocie z lustra widać, ile przeszedł. Dźwięki milkną po odjeździe i przy powtórce. |
| 1 | **90, 92 i 93** przy otwartych drzwiach | W 90 głowa nagle obraca się z trzaskiem. W 92 najpierw słychać pazur nad progiem. W 93 jest chwila ciszy przed powrotem. |
| 1 | **91 i 94** po wybraniu **0** | Palce w 91 podążają za krawędziami drzwi. W 94 potwora widać tylko w lustrze i tylko podczas jazdy. Sprawdź oba widoki po powtórce. |
| 1 | **95** z przytrzymanym **PPM** | Głowa reaguje na obroty i pochylenie kamery, a dłonie zachowują podparcie. |
| 1 | Zwykła zmiana z Marianem przez 15 kursów | Straszne i spokojne kursy przeplatają się. Decyzje reżysera w konsoli Unity zgadzają się z tym, co widać. |
| 1 | **24, 25, 26** i **00** z całą obsadą | Goście wchodzą, mówią, wysiadają i brzmią tak jak przed przebudową. Drzwi czekają na zwolnienie progu. |
| 1 | **40, 55, 75, 78 i 82** z fotela operatora | Przy zmianie powierzchni dłonie utrzymują podparcie. Palce, szata i stopy nie przenikają podłogi ani sufitu. |
| 1 | **74, 81 i 85** z nieruchomym i obracanym widokiem | Chwyt trafia w ramię lub mundur. Rysy rosną pod dłonią. Po puszczeniu operator wraca na miejsce. |
| 1 | **Backspace** w 53, 80, 81 i 85, następnie **24** | Znikają pozostałości dźwięku, przyciemnienia, rys i przesunięcia kamery. Drzwi otwierają się w pełni. |
| 2 | **77, 80, 86** z obrotem i bez ruchu | Głowa reaguje z opóźnieniem. Ruch wpływa na nasłuch. Każdy etap polowania daje inną scenę. |
| 1 | Obciążenie karty graficznej w Menedżerze zadań, w menu i w próbie 24 | Z limitem 60 klatek karta ma wyraźny zapas i pracuje ciszej niż bez niego. |
| 2 | [Pomiar wydajności](README.md#pomiar-wydajności) w 24, 45, 54 i 82 | Porównaj czasy klatki i P95 przy tej samej rozdzielczości z lustrem i bez niego. Zmierz osobno pierwsze wczytanie. |
| 2 | Siedem składów pasażerów i powrót z próby 86 | Wybór w menu zostaje zachowany. Lista prób 24–26 pasuje do składu. Księga rozróżnia cztery etapy polowania. |
| 2 | Dźwięk i mowa w 61, 66, 78 i 80 | Kierunek jest czytelny na słuchawkach. Ostrzeżenie pozostawia czas na prośbę o piętro i nie wraca po powtórce. |

## Dalsze prace do decyzji

- Dać nocy zakończenie. Dziś zmiana trwa bez końca.
- Dodać skutki ataków. Dziś po **54** kurs toczy się dalej tak samo.
- Nagrać kolejne kwestie Mariana, zachowując istniejącą numerację i [nagranie 01](Assets/Resources/Audio/Marian/marian_01.mp3).
- Rozegrać pełną zmianę z Heleną i biznesmenem. Porównać częstotliwość spotkań z Pająkiem przy jednym i trzech gościach.
- Przy ewentualnym powrocie dawnych potworów odtwarzać wybrane sceny z [archiwum](Archiwum.md) oddzielnie. Pielęgniarka ma własny model i zachowania.

## Historia najważniejszych zmian

| Etap | Zakres |
| --- | --- |
| [Testy na GitHubie](https://github.com/pabloosss/Horror/commit/6df5658c868906c7bde44bfb540891fce0d47a94) | Po każdej zmianie [gra kompiluje się i rozgrywa próbne noce](../Testy/README.md) bez Unity. |
| [Reżyser nocy i pasażerowie](https://github.com/pabloosss/Horror/commit/b732de034788d861c0dfca32f939d0df4525a591) | [Reżyser](README.md#kiedy-straszy) pilnuje tempa i przerw między zdarzeniami. Menu, księga, konsola i rozkład korzystają ze wspólnej [karty pasażera](Postacie.md#nowy-pasażer). |
| [Limit 60 klatek](https://github.com/pabloosss/Horror/commit/61177d5fb0d694f1cab28478b5be9d614f3cbc50) | Gra nie obciąża już bez przerwy karty graficznej. Limit zmienisz w [opcjach](README.md#menu), a na czas [pomiaru](README.md#pomiar-wydajności) pod **K → Wydajność**. |
| [Pająk V2](https://github.com/pabloosss/Horror/commit/1ddeebfe1c94fd4dca51fae48825499c4af2c888) | [12 spotkań](Pajak.md#nowe-spotkania), poprawione podparcie kończyn, praca szyi, palców, szczęki i oczu oraz filtry w konsoli. |
| [Pasażerowie i zapiski](https://github.com/pabloosss/Horror/commit/be6f85050f6bd0fa4570054e2d22e6df13273b31) | Wybór gości w menu, karta kursu, zapiski w księdze i raport na pauzie. |
| [Pająk V1](https://github.com/pabloosss/Horror/commit/1cfb8a944346d20faef86693edc4cd5a95f8ca75) | Pierwsze 32 spotkania, 54 ruchy, 16 efektów i panel Pająka. |
| [Zmiennik V4](https://github.com/pabloosss/Horror/commit/11f95def65b0727753eea74f83a6b2432101a8c9) | Próby 30–37, kontrola mimiki, lustra i wydajności. |
| [Marian V3](MarianV3.md) | Gesty fotografa, rozmowy i pamięć zmiany. |
| [Marian V2](MarianV2.md) | Wspólny model Mariana i Negatywu, mimika, szkielet i głos. |
| [Dawne sceny](Archiwum.md) | Próby 01–23 sprzed przebudowy zmiany i korytarzy. |

[Pełna historia na GitHubie](https://github.com/pabloosss/Horror/commits/main/)
