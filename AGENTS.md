# Zmiennik — przewodnik po projekcie

Tworzymy pierwszoosobowy horror psychologiczny w Unity 6. Gracz pracuje na nocnej zmianie jako operator windy w polskim hotelu z lat 90. Wybiera piętra, przewozi gości i obserwuje, co dzieje się w kabinie, w korytarzu i w lustrze.

**Aktualny etap** · Długoręki Zmiennik ma wyznaczoną oś biegu i wzrost 2,14 m w wyproście. Pielęgniarka i pajęczak mają po cztery klipy na dotychczasowych szkieletach. Po powrocie na parter Zszyty przebiega między pokojami 01 i 02. Na starcie użyj **B**, żeby go zobaczyć. Piętra 1–4 zachowują własne zdarzenia. Przed kolejną zmianą przejdź [testy w Unity](ANIMACJE.md#testy-w-unity). W tej wersji sprawdzono dane w Blenderze i logikę w C#. Odbiór z kamery gracza w Play jest jeszcze otwarty.

## Jak ma wyglądać nocna zmiana

- Większość kursów ma być zwyczajna. Daj graczowi czas przywyknąć do zachowania pasażerów. Dopiero wtedy drobna różnica w odbiciu staje się niepokojąca.
- Lustro ma znaczenie dla rozgrywki. W kabinie biznesmen zerka na zegarek. W tej samej chwili jego odbicie patrzy graczowi w oczy. To wzorzec dla kolejnych anomalii.
- Gracz decyduje, gdzie patrzy. Kiedy obserwuje lustro, może przeoczyć zmianę w korytarzu. Dźwięk kroku lub pukanie daje mu powód, by się odwrócić.
- Na tym etapie nie ma walki, śmierci gracza ani kar za przegapienie zdarzenia. Można wybrać następne piętro i przerwać spotkanie.
- Docelowo anomalie mają zaskakiwać podczas różnych kursów. W prototypie przypisujemy je do stałych pięter, żeby dało się powtarzać testy. Losowy jest m.in. moment gestu biznesmena.

## Gdzie pracować

Otwórz w Unity Hub katalog [Horror](Horror) w wersji **6000.0.40f1**. Używamy wbudowanego renderera. Wybierz **Hotel → Otwórz windę** lub [Winda.unity](Horror/Assets/Scenes/Winda.unity). Sterowanie, edycję i budowanie wersji Windows opisuje [instrukcja gry](Horror/README.md).

| Obszar | Gdzie zacząć w [Horror/Assets/Code](Horror/Assets/Code) |
| --- | --- |
| Jazda, drzwi, panel i kamera gracza | `LiftMotion` oblicza przebieg kursu. `LiftStation` obsługuje scenę i wejście gracza. `OperatorAvatar` ustawia głowę i tułów. |
| Lustro | `CabinMirror` renderuje tę samą kabinę drugą kamerą. `MirrorActor` rozdziela widoczność modeli. |
| Pasażer | `WatchGesture` wyznacza przebieg gestu. `BusinessPassenger` ustawia kości pasażera i jego odbicia. |
| Parter | `RoomPassageCue` wyznacza moment startu i fazę biegu. `RoomPassage` prowadzi scenę i obsługuje pokoje. `RoomRunner` próbkuje dwa klipy Legacy w [Zszyty.fbx](Horror/Assets/Resources/Monsters/Zszyty.fbx). |
| Korytarze i drugie piętro | `CorridorCue` steruje czasem, spojrzeniem i odległością. `CorridorEncounter` ustawia postacie, światło i dźwięk. `BellhopModel` i `MonsterRig` odpowiadają za pozy. |
| Klipy piętra 2 | [Generator w Blenderze](Modele/Animacje/bake.py) zapisuje dwa pliki ruchu. `SkeletalMotion` odtwarza je w grze, `SpiderLimbs` zgina dodatkowe odnóża. |
| Zjawa w lustrze | `MirrorCue`, `MirrorEncounter` i `PorterModel`. Zdarzenie uruchamia się podczas jazdy na piętro 3. |

## Zasady przy zmianach

1. Zachowaj **jedną kabinę i dwie kamery**. Warstwa 8 to tafla, 9 jest widoczna tylko w odbiciu, 10 tylko w kabinie, a 0 w obu widokach. Przy innym zachowaniu odbicia rozdziel widoki postaci i zachowaj wspólne sterowanie.
2. Zasoby wczytywane przez grę są w [Horror/Assets/Resources](Horror/Assets/Resources). [Modele](Modele/README.md) zawierają źródła poza projektem Unity. Zachowaj oryginały, istniejące pliki `.meta` i powiązania w scenie. [Archiwum/Hotel](Archiwum/Hotel) to poprzedni prototyp.
3. Przy zmianach ruchu najpierw sprawdź dostępne modele, szkielety, klipy i sposób ich odtwarzania. Nie zlecaj ponownie płatnego generowania w ramach diagnostyki.
4. Po zmianach w grze uruchom poza trybem Play **Hotel → Sprawdź scenę windy**, potem odtwórz właściwe [scenariusze w Play](ANIMACJE.md#testy-w-unity). W podsumowaniu oddziel weryfikację plików i kodu od obserwacji w grze. Jeśli Unity było niedostępne, wskaż, czego jeszcze nie potwierdzono.
5. Gdy zmienisz działanie zdarzenia lub podmienisz model, uaktualnij odpowiedni opis i sposób odtworzenia. Oznacz usterkę jako usuniętą po sprawdzeniu efektu z kamery gracza.
