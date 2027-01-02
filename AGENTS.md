# Zmiennik — przewodnik po projekcie

Tworzymy pierwszoosobowy horror psychologiczny w Unity 6. Gracz pracuje na nocnej zmianie jako operator windy w polskim hotelu z lat 90. Wybiera piętra, przewozi gości i obserwuje, co dzieje się w kabinie, w korytarzu i w lustrze.

## Jak pracujemy nad poprawkami

1. Zacznij od aktualnego `main` w [pabloosss/Horror](https://github.com/pabloosss/Horror). Wykorzystaj istniejącą kopię i zachowaj lokalne zmiany. Przy pierwszym pobraniu wystarczy [sam projekt Unity](README.md#pobieranie-i-aktualizacje).
2. Zmień tylko potrzebne pliki. Korzystaj z [gotowych modeli, szkieletów i klipów](ANIMACJE.md). Przy zmianie czasu, trasy lub wyzwalacza zdarzenia zwykle wystarczy odpowiedni skrypt w `Horror/Assets/Code`. Sięgaj po źródła z `Modele` tylko wtedy, gdy ich potrzebujesz.
3. Uruchom test zmienionego elementu i sprawdź jego zachowanie w grze, gdy Unity jest dostępne. Pełną kontrolę sceny wykonuj przy zmianach wspólnych mechanizmów, importu, powiązań sceny oraz przed wydaniem. Bez Unity uruchom `dotnet run --project Testy/Sprawdzian` ([opis testów](Testy/README.md)) i zaznacz, co pozostaje do sprawdzenia w Unity.
4. Zapisz poprawkę na GitHubie, sprawdź zdalny commit i wynik testów w zakładce **Actions**. Podaj krótko, co się zmieniło oraz jak to zobaczyć. **Film, pełny ZIP, osobny eksport modelu i kompilację do wydania przygotuj tylko na prośbę użytkownika.**

**Aktualny etap** · [Odnóże](Horror/Postacie.md#odnóże), [Pająk V2](Horror/Pajak.md), [Marian V3](Horror/MarianV3.md) i [katalog zdarzeń](Horror/Zdarzenia.md). Domyślnie jeździ Marian na trasie **0 → 2 → 7 → 2 → 0**. W tym składzie pod **K** jest 65 pozycji, w tym 44 spotkania z Pająkiem i 9 z Odnóżem. Filtry **Postać** i **Typ** ułatwiają wybór. **Backspace** powtarza próbę, a **G** otwiera [księgę z zapiskami](Horror/README.md#księga-gości). Gości wybierasz w **menu → 3 Pasażerowie**. Wybór przechowuje [Cast.cs](Horror/Assets/Code/Cast.cs). [Pielęgniarka i Pająk](Horror/Postacie.md) są osobnymi potworami.

[Historia i kolejne testy](Horror/Rozwoj.md) · [Archiwum 01–23](Horror/Archiwum.md) · [Pomiar wydajności](Horror/README.md#pomiar-wydajności)

## Gdzie pracować

Otwórz w Unity Hub katalog [Horror](Horror) w wersji **6000.2.5f1**. Używamy wbudowanego renderera. Wybierz **Hotel → Otwórz windę** lub [Winda.unity](Horror/Assets/Scenes/Winda.unity). [Instrukcja gry](Horror/README.md).

| Obszar | Gdzie zacząć w [Horror/Assets/Code](Horror/Assets/Code) |
| --- | --- |
| Marian | `MarianState` przechowuje pamięć zmiany, `MarianBehaviour` wybiera gesty i postawy, a `MarianPassenger` łączy klipy, ciało, dłonie, aparat i mimikę. `MarianArms` układa obie ręce, `MarianGaze` prowadzi wzrok, a `MarianAlarm` pamięta, co go przestraszyło. `Gesture.At` łączy je z reakcjami na ruszenie, prośbę, długie czekanie i błędne piętro. [Jak dodać gest](Horror/MarianV3.md#gdzie-edytować). Zachowaj synchronizację gestów i dialogu. |
| Głos | [30 kwestii i instrukcja ElevenLabs](Horror/Marian.md#kwestie-do-elevenlabs). `PassengerLines` przypisuje numer pliku, `PassengerVoice` odtwarza nagranie lub korzysta z lokalnej syntezy Windows. Dla pierwszego nagrania Mariana z ElevenLabs zachowaj [marian_01.mp3](Horror/Assets/Resources/Audio/Marian/marian_01.mp3) i ręczne czasy w `MarianSpeech`. Zachowaj numerację. Dla biznesmena zachowaj [biz_01.mp3](Horror/Assets/Resources/Audio/biz_01.mp3). |
| Reżyser nocy | `ScareDirector` raz na kurs decyduje, czy i czym straszyć. Wagi, godziny i przerwy są w tabeli `Rules`. Obrazy, lampy, kabina, Pająk i Odnóże tylko wykonują decyzję. Nowe losowe zdarzenie dodaj jako `Beat` w tej tabeli, bez osobnego losowania. Wszystko, co losowe, bierz z `Director.Fork()`, żeby noc o tym samym numerze dała się powtórzyć. Sprawdź **Hotel → Sprawdź tempo straszenia**. |
| Pasażerowie | `PassengerRoster` zawiera karty gości: pokoje, terminy wezwań, teksty, głos i model. Nowy gość to [karta, model i zdjęcie](Horror/Postacie.md#nowy-pasażer). `GuestCue` jest zegarem jednego gościa, `WalkingGuest` porusza każdym, kto nie ma własnego skryptu. `MarianPassenger`, `BusinessPassenger` i `WalkingGuest` mają wspólny interfejs `IGuestView`, a `LiftStation` obsługuje ich w jednej pętli. Zamiast warunku na konkretnego gościa dodaj pole w karcie. |
| Księga i zmiana | `Cast` przechowuje, kto dziś jeździ. `NightShift` steruje odbiorem, celem i zakończeniem kursu. `GuestBook` wyświetla te same dane pod G, a `NightLog` zapisuje, co operator zobaczył lub usłyszał. Zdania o Pająku są w `SpiderNotes`. |
| Kabina | `LiftMotion` oblicza przebieg jazdy, `LiftStation` obsługuje scenę i wejście gracza. `OperatorAvatar` ustawia głowę i tułów. `CabinMirror` renderuje tę samą kabinę drugą kamerą. |
| Odnóże | [Kod](Horror/Assets/Code/Odnoze) i [próby 87–95](Horror/Zdarzenia.md#spotkania-z-odnóżem). `OdnozeEvent` prowadzi spotkanie. W 91 i 94 korzysta z zegara windy. `OdnozeMotion` wyznacza przebieg ruchu, `OdnozePose` ustawia kości, a `OdnozeScene` łączy ruch z dźwiękiem. Sprawdź chwyty na piętrach 2 i 7, drzwi w 91, warstwę 9 w 94 i reakcję na obrót kamery w 95. |
| Pająk | [Skrypty Pająka](Horror/Assets/Code/Pajak) i [próby 40 i 44–86](Horror/Pajak.md). `SpiderCatalog` przechowuje nazwy, podpowiedzi i czasy. `SpiderDirector` prowadzi pamięć i zegary. `SpiderStaging` i `SpiderPredator` wyznaczają ruchy. `SpiderRig` steruje szkieletem, `SpiderScene` obrazem i dźwiękiem. `MarianSpider` odpowiada za reakcje pasażera. Sprawdź `LiftChecks.CheckSpider`. |
| Zdarzenia w kabinie | `RideScares` wybiera zdarzenie i odczytuje zegar windy. `CabinScares` steruje dźwiękiem i światłem, `MarianScares` reakcjami i opóźnieniem, a `CabinMirror` dodatkowymi efektami na tafli. `LiftMotion.Current` zawsze wskazuje prawdziwe piętro. Wartość −1 istnieje tylko na wskaźniku i w obliczeniach ruchu. |
| Korytarze | `BakedRoom` podaje ścianom światło policzone w Blenderze, `Corridor` opisuje obrazy, lampy i drogę postaci. `HallEvents` prowadzi zdarzenia na postoju, `PictureHaunt` i `DarkHall` liczą ich przebieg. Geometrię, światło i scenę generuje [Modele/Korytarze](Modele/Korytarze/README.md). |
| Menu | `GameMenu` rysuje menu, stronę pasażerów, opcje i pauzę. `GameSettings` przechowuje ustawienia, `TitleRide` prowadzi pustą windę w tle, a `GuestStage` stawia w niej wybranego gościa. `ShiftSheet` to raport zmiany na pauzie. |
| Ekran gry | `RideCard` to karta kursu w rogu, `RidePrompt` napisy i podpowiedzi. `Ui` zawiera wspólne kolory, kroje pisma i rysowanie w pikselach. Dane czytaj z `NightShift`, bez drugiego źródła. Sprawdź `CastChecks` (**Hotel → Sprawdź pasażerów i zapiski**). |
| Konsola K | `AdminConsole` wstrzymuje grę i wybiera próbę. `TestEvent` i `TestPlan` przechowują numery i konfiguracje. `LiftStation.BeginTest` czyści stan. Sprawdź `LiftChecks.CheckTestPlans`. |
| Testy | [Testy](Testy/README.md) uruchamiają się na GitHubie po każdej zmianie. Kompilują grę, otwierają prawdziwą scenę w zastępniku Unity i rozgrywają próbne noce. Nowe sprawdzenie z menu **Hotel → Sprawdź…** dołącza do nich samo. |

## Zasady przy zmianach

1. Zachowaj **jedną kabinę i dwie kamery**. Warstwa 8 to tafla, 9 jest widoczna tylko w odbiciu, 10 tylko w kabinie, a 0 w obu widokach. Przy innym zachowaniu odbicia rozdziel widoki postaci i zachowaj wspólne sterowanie.
2. Zasoby wczytywane przez grę są w [Horror/Assets/Resources](Horror/Assets/Resources). [Modele](Modele/README.md) zawierają źródła poza projektem Unity. Zachowaj oryginały, istniejące pliki `.meta` i powiązania w scenie. [Archiwum/Hotel](Archiwum/Hotel) to poprzedni prototyp.
3. Przy diagnostyce ruchu sprawdź sposób odtwarzania istniejącego klipu. Nie zlecaj ponownie płatnego generowania w ramach diagnostyki.
4. Gdy zmienisz działanie zdarzenia lub podmienisz model, uaktualnij odpowiedni opis i sposób odtworzenia. Oznacz usterkę jako usuniętą po sprawdzeniu efektu z kamery gracza.
5. Obiekty **Wystrój**, **Obrazy**, **Poświata** i **Tablica** w scenie zapisuje [eksport.py](Modele/Korytarze/eksport.py). Zmieniaj je w źródłach, bo kolejny eksport je zastąpi. Migotanie uzależnij od `GameSettings.CalmFlicker`.
6. Aktualizuj [katalog prób](Horror/Zdarzenia.md), odpowiednią [kartę postaci](Horror/Postacie.md) i [opis zmian](Horror/Rozwoj.md). Dla nowej sceny Pająka sprawdź też kategorię w `AdminConsole.TypeOf`, indeks w `SpiderCatalog`, wyzwalacz i ewentualną kontynuację w `SpiderDirector`. Zachowaj dotychczasowe numery.
7. Każde nowe zdarzenie dodaj do konsoli **K → Wszystkie próby** z osobnym numerem, krótką instrukcją i możliwością wymuszenia bez losowania. Dopisz też zdanie do `NightLog.Say`, a dla Pająka do `SpiderNotes`. Sprawdź powtórkę przez **Backspace**, reset efektów oraz dostępność przy samym Marianie (`TestPlan.MarianOnly`) i przy innym składzie.
8. Gdy kod używa elementu Unity, którego testy jeszcze nie znają, dopisz go w [Testy/Unity](Testy/README.md#gdy-testy-nie-znają-elementu-unity). Po podmianie modelu lub klipu uruchom [eksport.py](Testy/Dane/eksport.py). Testu, który wykrył błąd, nie wyłączaj ani nie łagodź. Popraw grę albo, po świadomej zmianie zasad, oczekiwaną wartość.
