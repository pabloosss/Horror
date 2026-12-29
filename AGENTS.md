# Zmiennik — przewodnik po projekcie

Tworzymy pierwszoosobowy horror psychologiczny w Unity 6. Gracz pracuje na nocnej zmianie jako operator windy w polskim hotelu z lat 90. Wybiera piętra, przewozi gości i obserwuje, co dzieje się w kabinie, w korytarzu i w lustrze.

## Jak pracujemy nad poprawkami

1. Zacznij od aktualnego `main` w [pabloosss/Horror](https://github.com/pabloosss/Horror). Wykorzystaj istniejącą kopię i zachowaj lokalne zmiany. Przy pierwszym pobraniu wystarczy [sam projekt Unity](README.md#pobieranie-i-aktualizacje).
2. Zmień tylko potrzebne pliki. Korzystaj z [gotowych modeli, szkieletów i klipów](ANIMACJE.md). Przy zmianie czasu, trasy lub wyzwalacza zdarzenia zwykle wystarczy odpowiedni skrypt w `Horror/Assets/Code`. Sięgaj po źródła z `Modele` tylko wtedy, gdy ich potrzebujesz.
3. Uruchom test zmienionego elementu i sprawdź jego zachowanie w grze, gdy Unity jest dostępne. Pełną kontrolę sceny wykonuj przy zmianach wspólnych mechanizmów, importu, powiązań sceny oraz przed wydaniem. Jeśli brakuje Unity, przetestuj dostępną część i zaznacz, co pozostaje do sprawdzenia.
4. Zapisz poprawkę na GitHubie, sprawdź zdalny commit i podaj krótko, co się zmieniło oraz jak to zobaczyć. **Film, pełny ZIP, osobny eksport modelu i kompilację do wydania przygotuj tylko na prośbę użytkownika.**

**Aktualny etap** · Na [nocnej zmianie](Horror/README.md#nocna-zmiana) gracz obsługuje zwykłe kursy. Pierwsze trzy są spokojne. Potem anomalię od kolejnej oddziela 3–6 zwyczajnych kursów. Dwa pierwsze odstępstwa dotyczą czasu ruchu lub niezamówionego postoju. **G** otwiera [księgę gości](Horror/README.md#księga-gości). **K** otwiera [26 prób](Horror/README.md#konsola-administratora). [Ocena z kamery gracza w Play](ANIMACJE.md#testy-w-unity) pozostaje otwarta.

## Jak ma wyglądać nocna zmiana

- Większość kursów ma być zwyczajna. Daj graczowi czas przywyknąć do zachowania pasażerów. Dopiero wtedy drobna różnica w odbiciu staje się niepokojąca.
- Obserwacja jest dobrowolna. W kabinie biznesmen zerka na zegarek. Jego ludzkie odbicie spóźnia gest o 0,88 s. W innym kursie Helena już wychodzi, a jej odbicie jeszcze przez moment patrzy na operatora. W zwykłej grze żadna podpowiedź nie zapowiada anomalii.
- Gracz decyduje, gdzie patrzy. Kiedy obserwuje lustro, może przeoczyć zmianę w korytarzu. Dźwięk kroku lub pukanie daje mu powód, by się odwrócić.
- Na tym etapie nie ma walki, śmierci gracza ani kar za przegapienie zdarzenia. Winda sama wznawia kurs po dodatkowym postoju. Jeśli w korytarzu ktoś jest, gracz może ponownie nacisnąć podświetlone piętro i wcześniej odjechać.
- Na zwykłej zmianie losowanie następuje dopiero po wysiadaniu i zamknięciu drzwi. Błędne przystanki zachowują cel i pasażera. Zaproszenie Heleny przez E/Q służy do prób w konsoli.

## Gdzie pracować

Otwórz w Unity Hub katalog [Horror](Horror) w wersji **6000.0.40f1**. Używamy wbudowanego renderera. Wybierz **Hotel → Otwórz windę** lub [Winda.unity](Horror/Assets/Scenes/Winda.unity). Sterowanie, edycję i budowanie wersji Windows opisuje [instrukcja gry](Horror/README.md).

| Obszar | Gdzie zacząć w [Horror/Assets/Code](Horror/Assets/Code) |
| --- | --- |
| Nocna zmiana | `PassengerRoster` zawiera profile, piętra zamieszkania, plany wyjść i terminy wezwań. `NightShift` steruje odbiorem, celem i losowaniem anomalii. `GuestBook` wyświetla te same dane pod **G**. Warianty `LateWatch`, `LateExit`, `Uncalled` oraz późniejszy `Occupied` sprawdzisz przez **K → 19–22**. Przed zmianą rytmu uruchom **Hotel → Sprawdź nocną zmianę**. |
| Jazda, drzwi, panel i kamera gracza | `LiftMotion` oblicza przebieg kursu. `LiftStation` obsługuje scenę i wejście gracza. `OperatorAvatar` ustawia głowę i tułów. |
| Lustro | `CabinMirror` renderuje tę samą kabinę drugą kamerą. `MirrorActor` rozdziela widoczność modeli. |
| Biznesmen | `BusinessCue` steruje kursem. `BusinessPassenger` próbkuje oba FBX, `WatchGesture` synchronizuje zegarek, a `BusinessAnomalies` steruje oczami i palcami w lustrze. [Opis eksportu](ANIMACJE.md#biznesmen). |
| Marian | `MarianPassenger` próbkuje oba szkielety z jednego zegara. `NightShift.Marian` korzysta z osobnego `BusinessCue` o czasie przejścia 152/30 s. Porównaj **K → 23** (Negatyw) i **K → 24** (zwykły kurs). |
| Księga i piętra | `PassengerRoster.Sorted` to wspólna lista gości dla gry, księgi i prób 24–26. Portrety znajdują się w `Resources/Ksiega`. Winda ma 8 przystanków (0–7). Po zmianie przycisków sprawdź też tablice w `Winda.unity`, numery, drzwi i korytarze. |
| Głosy gości | `PassengerLines` dostarcza te same słowa do napisów i mowy. `PassengerVoice` odtwarza kwestie przy głowie pasażera. Pierwszą prośbę biznesmena o czwarte piętro odtwarza z [biz_01.mp3](Horror/Assets/Resources/Audio/biz_01.mp3). Sprawdź **K → 26 Biznesmen**. `PolishSpeech` korzysta z polskich głosów Windows w pamięci, bez zapisu wzorca i nagrań. Helena wymaga głosu kobiecego. Przy braku odpowiedniego głosu pozostają napisy. |
| [Nasłuchujący](ANIMACJE.md#nasłuchujący) | `ListenerCue` reaguje na pierwszą prośbę biznesmena (`BusinessCue.Asked`), także przy samych napisach. `ListenerModel` odtwarza klipy szarży, a `CorridorEncounter` steruje krokami i światłem. Wariant zachowuje zwykłe odbicie pasażera. Sprawdź przez **Hotel → Sprawdź Nasłuchującego** i **K → Nasłuchujący**. |
| [Echo przycisków](Horror/README.md#echo-przycisków) | Tylko w konsoli. `LiftMotion.Echo` zbiera rytm, `ListenerModel.AtDoor` łączy klip `Podejscie` z pukaniem, a `CorridorEncounter` steruje dźwiękiem i światłem. Sprawdź **K → 18 Echo przycisków** i **Hotel → Sprawdź echo przycisków**. |
| Konsola pod K | `AdminConsole` wstrzymuje grę i wybiera test, `TestEvent` i `TestPlan` określają ustawienia, a `LiftStation.BeginTest` czyści stan sceny. Przy dodawaniu wariantu uzupełnij też `LiftChecks.CheckTestPlans`. |
| Parter | `RoomPassageCue` wyznacza moment startu i fazę biegu. `RoomPassage` prowadzi scenę i obsługuje pokoje. `RoomRunner` próbkuje dwa klipy Legacy w [Zszyty.fbx](Horror/Assets/Resources/Monsters/Zszyty.fbx). |
| Korytarze i drugie piętro | `CorridorCue` steruje czasem, spojrzeniem i odległością. `CorridorEncounter` ustawia postacie, światło i dźwięk. `BellhopModel` i `MonsterRig` odpowiadają za pozy. |
| Klipy piętra 2 | [Generator w Blenderze](Modele/Animacje/bake.py) zapisuje dwa pliki ruchu. `SkeletalMotion` odtwarza je w grze, `SpiderLimbs` zgina dodatkowe odnóża. |
| Helena | `HelenaCue` steruje wejściem, obserwacją i wyjściem. `HelenaPassenger` korzysta z siedmiu klipów obu modeli i steruje wzrokiem. Modele, tekstury i shader są w [Resources/Helena](Horror/Assets/Resources/Helena). [Odtworzenie ruchu](ANIMACJE.md#helena). |
| Zjawa w lustrze | `MirrorCue`, `MirrorEncounter` i `PorterModel`. Sceny portiera są dostępne przez **K → 15–16**. Dodatkowy postój z potworem omija jego piętro. |

## Zasady przy zmianach

1. Zachowaj **jedną kabinę i dwie kamery**. Warstwa 8 to tafla, 9 jest widoczna tylko w odbiciu, 10 tylko w kabinie, a 0 w obu widokach. Przy innym zachowaniu odbicia rozdziel widoki postaci i zachowaj wspólne sterowanie.
2. Zasoby wczytywane przez grę są w [Horror/Assets/Resources](Horror/Assets/Resources). [Modele](Modele/README.md) zawierają źródła poza projektem Unity. Zachowaj oryginały, istniejące pliki `.meta` i powiązania w scenie. [Archiwum/Hotel](Archiwum/Hotel) to poprzedni prototyp.
3. Przy diagnostyce ruchu sprawdź sposób odtwarzania istniejącego klipu. Nie zlecaj ponownie płatnego generowania w ramach diagnostyki.
4. Gdy zmienisz działanie zdarzenia lub podmienisz model, uaktualnij odpowiedni opis i sposób odtworzenia. Oznacz usterkę jako usuniętą po sprawdzeniu efektu z kamery gracza.
