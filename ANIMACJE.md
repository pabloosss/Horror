# Zmiennik — modele i animacje

Stan projektu z [29c64d4](https://github.com/pabloosss/Horror/commit/29c64d4a46ff9c573196d167fcdc1b71216dbaf7). Sprawdzono pliki FBX w Blenderze 4.3.2, ustawienia importu, skrypty i scenę. **Test w trybie Play pozostaje do wykonania.**

## Co faktycznie zapisano w repozytorium

| Postać i zasób w grze | Dane w pliku | Co robi gra |
| --- | --- | --- |
| Długoręki Zmiennik · [Bellhop.fbx](Horror/Assets/Resources/Runner/Bellhop.fbx) | 56 kości, klip biegu w miejscu `Running`, 60 kl./s | Na piętrze 1 i po wciśnięciu G kod odtwarza bieg według przebytej drogi. Na 4 postać zmienia pozycję poza kadrem i przechyla głowę. |
| [Pielęgniarka](Horror/Assets/Resources/Monsters/Pielegniarka.fbx) | 89 kości, wagi wierzchołków, tylko poza `rest` | Kod ustawia ramiona przy tworzeniu postaci. W trakcie spotkania zmienia położenie, obrót całego modelu i przechył głowy. |
| [Pajęczak](Horror/Assets/Resources/Monsters/Pajeczak.fbx) | 52 kości, wagi wierzchołków, tylko poza `rest`. Dodatkowe odnóża nie mają osobnych kości. | Ten sam mechanizm co u pielęgniarki. Po zakończeniu spotkania postacie zamieniają się rolami. |
| Zjawa z piętra 3 · [PorterMesh.bytes](Horror/Assets/Resources/Porter/PorterMesh.bytes) | Statyczna siatka bez szkieletu | Osobny model w lustrze. Zmienia pozycję między dwoma punktami i obraca się ku odbitemu obserwatorowi. |
| [Biznesmen](Horror/Assets/Resources/Guests/Biznesmen.fbx) | 52 kości, tylko poza `rest` | Skrypty animują ramię, szyję i głowę. Ruch ręki jest wspólny dla obu widoków, kierunek spojrzenia może się różnić. |
| [Operator](Horror/Assets/Resources/Operator) | Oddzielne siatki głowy i tułowia bez pełnego szkieletu | Obrót zależy od kamery gracza. Głowę widać tylko w lustrze. |

[Źródła Meshy](Modele/Meshy) leżą poza katalogiem gry. Dla pielęgniarki i pajęczaka ZIP zawiera pierwotną siatkę bez szkieletu oraz tekstury. Szkielety są w plikach `*_Unity.fbx`. Każdy z nich ma identyczną zawartość jak odpowiedni FBX w `Resources/Monsters`. W obu wersjach kości zachowują tę samą pozę przez cały klip `rest`. [Animacje w formacie Unreal](Modele/Unreal/Monster/Content/Monster/Animations) dotyczą osobnego projektu. Scena windy ich nie używa.

## Otwarte problemy

### Zmiennik biegnie krzywo i wygląda na zbyt małego

[Źródło biegu](Modele/Meshy/Zmiennik) i kopia w grze dały w Blenderze takie same krzywe i pozycje wszystkich 4508 wierzchołków w każdej z 39 klatek. Cykl trwa 38/60 s. Przy wyborze klipu kod wymaga trybu Legacy i toleruje odchylenie czasu poniżej 0,05 s. Klip przetrwał przygotowanie wersji do gry.

[BellhopModel](Horror/Assets/Code/BellhopModel.cs) wyłącza automatyczne odtwarzanie i sam wywołuje `SampleAnimation` dla klipu Legacy w stanach `Running` i `Reach`. [CorridorCue](Horror/Assets/Code/CorridorCue.cs) ustala fazę kroku na podstawie odległości do progu. W `Reach` odległość jest stała, więc poza zatrzymuje się. Sam wyłączony Animator nie rozstrzyga, czy bieg działa.

**Do sprawdzenia w Unity**

Konstruktor wylicza skalę jako `0.296875 / odległość między kostkami`, a kierunek z wektora między nimi. W Blenderze rozstaw wynosi ok. 0,297 m w spoczynku i 0,482 m w pierwszej klatce biegu. Gdyby Unity pobrało tę drugą pozę, wzór dałby ok. **62% skali i odchylenie o 59°**. Oba objawy mogłyby mieć jedną przyczynę.

Po `Instantiate`, przed wyliczeniem skali i pierwszym próbkowaniem, odczytaj pozycje `LeftFoot` i `RightFoot`, kierunek tułowia oraz skalę rodzica. Porównaj je z pozą spoczynkową. Sprawdź wysokość względem otworu drzwiowego i zgodność kierunku ciała z torem ruchu. Jeśli wynik zależy od fazy kroku, wyznacz skalę i kierunek ze stałych danych modelu. Po zmianie skali ponownie sprawdź długość kroku i dźwięk kontaktu z podłogą.

### Piętro 2 wygląda jak przesuwanie figur

[MonsterRig](Horror/Assets/Code/MonsterRig.cs) i [CorridorEncounter.PosePair](Horror/Assets/Code/CorridorEncounter.cs) nie odtwarzają ruchu całego ciała. Zryw przy progu przesuwa postać o 0,33 m w 0,14 s. Nogi pozostają w tej samej pozie. Oba modele są zaimportowane jako Generic z `importAnimation: 0`. Samo włączenie importu nie doda brakujących ruchów.

**Jak ocenić przyszłą poprawkę**

Wykorzystaj istniejące szkielety. Kiedy postać czeka, powinien być widoczny subtelny ruch tułowia. Przy rzucie do przodu nogi powinny odepchnąć ciało od podłoża, a tułów i ręce zareagować na przyspieszenie. Sprawdź to dla obu postaci również po zamianie ról. Ruch dodatkowych odnóży pajęczaka wymaga osobnego rozwiązania.

## Testy w Unity

Uruchom [scenę windy](Horror/Assets/Scenes/Winda.unity) zgodnie z [instrukcją](Horror/README.md). [LiftChecks.CheckCorridor](Horror/Assets/Editor/LiftChecks.cs) sprawdza przebieg stanów na piętrach 1 i 4 przy 24, 60 i 144 FPS. Nie sprawdza pary na piętrze 2, deformacji siatki, skali ani kierunku ciała.

| Miejsce i czynność | Co sprawdzić w trybie Play |
| --- | --- |
| Parter, otwarte drzwi, **G**. Następnie piętro **1** i 1,25 s patrzenia w korytarz. | Porównaj krótki i długi rozbieg. Z kamery operatora sprawdź wielkość i kierunek. Z boku w widoku Scene sprawdź biodra, stopy, ręce, poślizg i zgranie kroków z dźwiękiem. |
| Piętro **2**, patrz przez sekundę w korytarz, **F**, po kroku **R**. Odjedź i wróć. | Sprawdź osobno obie postacie w korytarzu i w odbiciu. Porównaj pozy przed zrywem i w jego trakcie. Oceń ruch kończyn względem tułowia. |
| Kurs na **3**, po pukaniu **F**. Powtórz z wcześniejszym odwróceniem wzroku. | Zjawa powinna być widoczna tylko w lustrze. Sprawdź zbliżenie i zniknięcie po odwróceniu wzroku. |
| Piętro **4**, spójrz na postać, dwukrotnie wykonaj **F** i **R** z przerwą na krok. | Jedno podejście na każde odwrócenie wzroku. Postać nie powinna pojawiać się w lustrze. |
| Spokojny postój, **T**. Potem wywołaj spotkanie na piętrze 1 i przerwij je wyborem innego piętra. | Sprawdź gest z zegarkiem i odmienne spojrzenie w odbiciu. Po wyjeździe sprawdź światła, dźwięk, ukrycie postaci i możliwość ponownego wywołania zdarzeń. |
