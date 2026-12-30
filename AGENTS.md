# Zmiennik — przewodnik po projekcie

Tworzymy pierwszoosobowy horror psychologiczny w Unity 6. Gracz pracuje na nocnej zmianie jako operator windy w polskim hotelu z lat 90. Wybiera piętra, przewozi gości i obserwuje, co dzieje się w kabinie, w korytarzu i w lustrze.

## Jak pracujemy nad poprawkami

1. Zacznij od aktualnego `main` w [pabloosss/Horror](https://github.com/pabloosss/Horror). Wykorzystaj istniejącą kopię i zachowaj lokalne zmiany. Przy pierwszym pobraniu wystarczy [sam projekt Unity](README.md#pobieranie-i-aktualizacje).
2. Zmień tylko potrzebne pliki. Korzystaj z [gotowych modeli, szkieletów i klipów](ANIMACJE.md). Przy zmianie czasu, trasy lub wyzwalacza zdarzenia zwykle wystarczy odpowiedni skrypt w `Horror/Assets/Code`. Sięgaj po źródła z `Modele` tylko wtedy, gdy ich potrzebujesz.
3. Uruchom test zmienionego elementu i sprawdź jego zachowanie w grze, gdy Unity jest dostępne. Pełną kontrolę sceny wykonuj przy zmianach wspólnych mechanizmów, importu, powiązań sceny oraz przed wydaniem. Jeśli brakuje Unity, przetestuj dostępną część i zaznacz, co pozostaje do sprawdzenia.
4. Zapisz poprawkę na GitHubie, sprawdź zdalny commit i podaj krótko, co się zmieniło oraz jak to zobaczyć. **Film, pełny ZIP, osobny eksport modelu i kompilację do wydania przygotuj tylko na prośbę użytkownika.**

**Aktualny etap** · Testujemy [Pająka i 32 spotkania pod K](Horror/Pajak.md) oraz [Mariana V3](Horror/MarianV3.md) z [próbami 30–37](Horror/README.md#zdarzenia-w-kabinie) i [pomiarem wydajności pod K](Horror/README.md#pomiar-wydajności). Domyślnie po wybraniu **Rozpocznij zmianę** jeździ tylko Marian na trasie **0 → 2 → 7 → 2 → 0**. Pozostałych gości gracz włącza w **menu → Pasażerowie**, a wybór przechowuje [Cast.cs](Horror/Assets/Code/Cast.cs). W próbie 24 światło może zamigotać podczas jazdy. **K → Wszystkie próby → 27** wymusza [migotanie z Negatywem w lustrze](Horror/README.md#27-migotanie-światła), **28** [żywe obrazy](Horror/README.md#28-żywe-obrazy), a **29** [gasnący korytarz](Horror/README.md#29-gasnący-korytarz). Gra zaczyna się od [menu](Horror/README.md#menu). **G** otwiera [księgę gości z zapiskami](Horror/README.md#księga-gości), a **Backspace** powtarza próbę. Pielęgniarka i Pająk są osobnymi potworami. [Archiwum 23 dawnych zdarzeń](https://github.com/pabloosss/Horror/tree/archiwum/eventy-windy) zachowuje poprzednią wersję.

## Gdzie pracować

Otwórz w Unity Hub katalog [Horror](Horror) w wersji **6000.2.5f1**. Używamy wbudowanego renderera. Wybierz **Hotel → Otwórz windę** lub [Winda.unity](Horror/Assets/Scenes/Winda.unity). [Instrukcja gry](Horror/README.md).

| Obszar | Gdzie zacząć w [Horror/Assets/Code](Horror/Assets/Code) |
| --- | --- |
| Marian | `MarianState` przechowuje pamięć zmiany, `MarianBehaviour` wybiera gesty i postawy, a `MarianPassenger` łączy klipy, ciało, dłonie, aparat i mimikę. `MarianArms` układa obie ręce, `MarianGaze` prowadzi wzrok, a `MarianAlarm` pamięta, co go przestraszyło. `Gesture.At` łączy je z reakcjami na ruszenie, prośbę, długie czekanie i błędne piętro. [Jak dodać gest](Horror/MarianV3.md#gdzie-edytować). Zachowaj synchronizację gestów i dialogu. |
| Głos | [30 kwestii i instrukcja ElevenLabs](Horror/Marian.md#kwestie-do-elevenlabs). `PassengerLines` przypisuje numer pliku, `PassengerVoice` odtwarza nagranie lub korzysta z lokalnej syntezy Windows. Dla pierwszego nagrania Mariana z ElevenLabs zachowaj [marian_01.mp3](Horror/Assets/Resources/Audio/Marian/marian_01.mp3) i ręczne czasy w `MarianSpeech`. Zachowaj numerację. Dla biznesmena zachowaj [biz_01.mp3](Horror/Assets/Resources/Audio/biz_01.mp3). |
| Księga i zmiana | `PassengerRoster` zawiera profile, pokoje i terminy wezwań. `Cast` przechowuje, kto dziś jeździ. `NightShift` steruje odbiorem, celem i zakończeniem kursu. `GuestBook` wyświetla te same dane pod G, a `NightLog` zapisuje, co operator zobaczył lub usłyszał. Zdania o Pająku są w `SpiderNotes`. `BusinessCue` steruje zegarem Mariana oraz biznesmena, `HelenaCue` odpowiada za Helenę. |
| Kabina | `LiftMotion` oblicza przebieg jazdy, `LiftStation` obsługuje scenę i wejście gracza. `OperatorAvatar` ustawia głowę i tułów. `CabinMirror` renderuje tę samą kabinę drugą kamerą. |
| Pająk | [Instrukcja 40 i 44–74](Horror/Pajak.md). `SpiderCatalog` łączy obie listy K. `SpiderDirector` przechowuje pamięć zmiany i zegary. `SpiderStaging` prowadzi postać, `SpiderRig` animuje szkielet, a `SpiderScene` łączy obraz i dźwięk. `MarianSpider` steruje reakcjami. Sprawdź `LiftChecks.CheckSpider`. |
| Zdarzenia w kabinie | `RideScares` wybiera zdarzenie i odczytuje zegar windy. `CabinScares` steruje dźwiękiem i światłem, `MarianScares` reakcjami i opóźnieniem, a `CabinMirror` dodatkowymi efektami na tafli. `LiftMotion.Current` zawsze wskazuje prawdziwe piętro. Wartość −1 istnieje tylko na wskaźniku i w obliczeniach ruchu. |
| Korytarze | `BakedRoom` podaje ścianom światło policzone w Blenderze, `Corridor` opisuje obrazy, lampy i drogę postaci. `HallEvents` losuje zdarzenia na postoju, `PictureHaunt` i `DarkHall` liczą ich przebieg. Geometrię, światło i scenę generuje [Modele/Korytarze](Modele/Korytarze/README.md). |
| Menu | `GameMenu` rysuje menu, stronę pasażerów, opcje i pauzę. `GameSettings` przechowuje ustawienia, `TitleRide` prowadzi pustą windę w tle, a `GuestStage` stawia w niej wybranego gościa. `ShiftSheet` to raport zmiany na pauzie. |
| Ekran gry | `RideCard` to karta kursu w rogu, `RidePrompt` napisy i podpowiedzi. `Ui` zawiera wspólne kolory, kroje pisma i rysowanie w pikselach. Dane czytaj z `NightShift`, bez drugiego źródła. Sprawdź `CastChecks` (**Hotel → Sprawdź pasażerów i zapiski**). |
| Konsola K | `AdminConsole` wstrzymuje grę i wybiera próbę. `TestEvent` i `TestPlan` przechowują numery i konfiguracje. `LiftStation.BeginTest` czyści stan. Sprawdź `LiftChecks.CheckTestPlans`. |

## Zasady przy zmianach

1. Zachowaj **jedną kabinę i dwie kamery**. Warstwa 8 to tafla, 9 jest widoczna tylko w odbiciu, 10 tylko w kabinie, a 0 w obu widokach. Przy innym zachowaniu odbicia rozdziel widoki postaci i zachowaj wspólne sterowanie.
2. Zasoby wczytywane przez grę są w [Horror/Assets/Resources](Horror/Assets/Resources). [Modele](Modele/README.md) zawierają źródła poza projektem Unity. Zachowaj oryginały, istniejące pliki `.meta` i powiązania w scenie. [Archiwum/Hotel](Archiwum/Hotel) to poprzedni prototyp.
3. Przy diagnostyce ruchu sprawdź sposób odtwarzania istniejącego klipu. Nie zlecaj ponownie płatnego generowania w ramach diagnostyki.
4. Gdy zmienisz działanie zdarzenia lub podmienisz model, uaktualnij odpowiedni opis i sposób odtworzenia. Oznacz usterkę jako usuniętą po sprawdzeniu efektu z kamery gracza.
5. Obiekty **Wystrój**, **Obrazy**, **Poświata** i **Tablica** w scenie zapisuje [eksport.py](Modele/Korytarze/eksport.py). Zmieniaj je w źródłach, bo kolejny eksport je zastąpi. Migotanie uzależnij od `GameSettings.CalmFlicker`.
6. Każde nowe zdarzenie dodaj do konsoli **K → Wszystkie próby** z osobnym numerem, krótką instrukcją i możliwością wymuszenia bez losowania. Dopisz też zdanie do `NightLog.Say`, a dla Pająka do `SpiderNotes`. Sprawdź powtórkę przez **Backspace**, reset efektów oraz dostępność przy samym Marianie (`TestPlan.MarianOnly`) i przy innym składzie.
