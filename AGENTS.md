# Zmiennik — przewodnik po projekcie

Tworzymy pierwszoosobowy horror psychologiczny w Unity 6. Gracz pracuje na nocnej zmianie jako operator windy w polskim hotelu z lat 90. Wybiera piętra, przewozi gości i obserwuje, co dzieje się w kabinie, w korytarzu i w lustrze.

## Jak pracujemy nad poprawkami

1. Zacznij od aktualnego `main` w [pabloosss/Horror](https://github.com/pabloosss/Horror). Wykorzystaj istniejącą kopię i zachowaj lokalne zmiany. Przy pierwszym pobraniu wystarczy [sam projekt Unity](README.md#pobieranie-i-aktualizacje).
2. Zmień tylko potrzebne pliki. Korzystaj z [gotowych modeli, szkieletów i klipów](ANIMACJE.md). Przy zmianie czasu, trasy lub wyzwalacza zdarzenia zwykle wystarczy odpowiedni skrypt w `Horror/Assets/Code`. Sięgaj po źródła z `Modele` tylko wtedy, gdy ich potrzebujesz.
3. Uruchom test zmienionego elementu i sprawdź jego zachowanie w grze, gdy Unity jest dostępne. Pełną kontrolę sceny wykonuj przy zmianach wspólnych mechanizmów, importu, powiązań sceny oraz przed wydaniem. Jeśli brakuje Unity, przetestuj dostępną część i zaznacz, co pozostaje do sprawdzenia.
4. Zapisz poprawkę na GitHubie, sprawdź zdalny commit i podaj krótko, co się zmieniło oraz jak to zobaczyć. **Film, pełny ZIP, osobny eksport modelu i kompilację do wydania przygotuj tylko na prośbę użytkownika.**

**Aktualny etap** · Testujemy [Mariana V3](Horror/MarianV3.md). Domyślnie jest zwykłym gościem. Przemianę i rozdzielenie odbicia uruchamiamy ręcznie w próbie 24. [Karta postaci](Horror/Marian.md) opisuje reakcje, nastrój i rozmowy Mariana. Od **Play** działa tylko próba Mariana na trasie **0 → 2 → 7 → 2 → 0**. **K** otwiera jego panel, **G** jego kartę, a **Backspace** rozpoczyna serię od nowa. Pełną obsadę, księgę i listę prób przywraca ustawienie `MarianOnly = false` w [TestEvent.cs](Horror/Assets/Code/TestEvent.cs). [Archiwum 23 dawnych zdarzeń](https://github.com/pabloosss/Horror/tree/archiwum/eventy-windy) zachowuje działanie poprzedniej wersji, instrukcje, modele, scenę i testy. Na `main` nie ma losowania ani przycisków straszaków.

## Gdzie pracować

Otwórz w Unity Hub katalog [Horror](Horror) w wersji **6000.2.5f1**. Używamy wbudowanego renderera. Wybierz **Hotel → Otwórz windę** lub [Winda.unity](Horror/Assets/Scenes/Winda.unity). [Instrukcja gry](Horror/README.md).

| Obszar | Gdzie zacząć w [Horror/Assets/Code](Horror/Assets/Code) |
| --- | --- |
| Marian | `MarianState` przechowuje pamięć zmiany, `MarianBehaviour` wybiera gesty, a `MarianPassenger` łączy klipy, ciało, dłonie, aparat i mimikę. `Gesture.At` łączy je z reakcjami na ruszenie, prośbę, długie czekanie i błędne piętro. Zachowaj synchronizację gestów i dialogu. |
| Głos | [30 kwestii i instrukcja ElevenLabs](Horror/Marian.md#kwestie-do-elevenlabs). `PassengerLines` przypisuje numer pliku, `PassengerVoice` odtwarza nagranie lub korzysta z lokalnej syntezy Windows. Dla pierwszego nagrania Mariana z ElevenLabs zachowaj [marian_01.mp3](Horror/Assets/Resources/Audio/Marian/marian_01.mp3) i ręczne czasy w `MarianSpeech`. Zachowaj numerację. Dla biznesmena zachowaj [biz_01.mp3](Horror/Assets/Resources/Audio/biz_01.mp3). |
| Księga i zmiana | `PassengerRoster` zawiera profile, piętra zamieszkania i terminy wezwań. `NightShift` steruje odbiorem, celem i zakończeniem kursu. `GuestBook` wyświetla te same dane pod G. `BusinessCue` steruje zegarem Mariana oraz biznesmena, `HelenaCue` odpowiada za Helenę. |
| Kabina | `LiftMotion` oblicza przebieg jazdy, `LiftStation` obsługuje scenę i wejście gracza. `OperatorAvatar` ustawia głowę i tułów. `CabinMirror` renderuje tę samą kabinę drugą kamerą. |
| Konsola K | `AdminConsole` wstrzymuje grę i wybiera próbę. `TestEvent` i `TestPlan` przechowują numery i konfiguracje. `LiftStation.BeginTest` czyści stan. Sprawdź `LiftChecks.CheckTestPlans`. |

## Zasady przy zmianach

1. Zachowaj **jedną kabinę i dwie kamery**. Warstwa 8 to tafla, 9 jest widoczna tylko w odbiciu, 10 tylko w kabinie, a 0 w obu widokach. Przy innym zachowaniu odbicia rozdziel widoki postaci i zachowaj wspólne sterowanie.
2. Zasoby wczytywane przez grę są w [Horror/Assets/Resources](Horror/Assets/Resources). [Modele](Modele/README.md) zawierają źródła poza projektem Unity. Zachowaj oryginały, istniejące pliki `.meta` i powiązania w scenie. [Archiwum/Hotel](Archiwum/Hotel) to poprzedni prototyp.
3. Przy diagnostyce ruchu sprawdź sposób odtwarzania istniejącego klipu. Nie zlecaj ponownie płatnego generowania w ramach diagnostyki.
4. Gdy zmienisz działanie zdarzenia lub podmienisz model, uaktualnij odpowiedni opis i sposób odtworzenia. Oznacz usterkę jako usuniętą po sprawdzeniu efektu z kamery gracza.
