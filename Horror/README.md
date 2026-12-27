# Zmiennik — winda

[Założenia projektu](../AGENTS.md) · [Stan animacji i testy w Unity](../ANIMACJE.md)

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.0.40f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play** i kliknij w okno **Game**.
3. Na parterze wciśnij **G**, aby od razu sprawdzić szarżę. Możesz też wybrać **1** i patrzeć na korytarz po otwarciu drzwi.

## Gdzie pojawia się potwór

| Piętro | Co zrobić | Co zobaczysz |
| --- | --- | --- |
| **1** | Po otwarciu drzwi patrz w głąb korytarza przez 1,25 s. | Zmiennik rusza w stronę windy. Przy progu obraz na chwilę ciemnieje i postać znika. |
| **2** | Patrz na korytarz przez sekundę. Naciśnij **F**, po odgłosie kroku naciśnij **R**. | Pajęczak stoi w głębi korytarza. W lustrze pielęgniarka przechyla głowę i znika. Gdy znów patrzysz na drzwi, pajęczak jest przy progu i przesuwa się w Twoją stronę. Brakuje animacji ataku całym ciałem. Przy następnym powrocie postacie zamieniają się rolami. |
| **3** | Po trzech stuknięciach naciśnij **F** i obserwuj lustro przez około 2 s. | Postać za ramieniem operatora pojawia się tuż przy tafli. Jeśli odwrócisz wzrok wcześniej, zniknie. |
| **4** | Popatrz na postać przez sekundę. Naciśnij **F**, po kroku wróć klawiszem **R**. Powtórz tę sekwencję. | Przy każdym odwróceniu wzroku potwór podchodzi o jeden odcinek. Nie ma go w lustrze. Na końcu stoi tuż przy drzwiach. |

Na parterze potwór nie pojawia się sam. Zdarzenie powtórzysz, wybierając inne piętro i wracając. Sam przejazd obok piętra nie wystarczy. Możesz w każdej chwili po otwarciu drzwi wybrać kolejne piętro. Nie ma walki ani śmierci gracza.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Kliknięcie przycisku w kabinie lub cyfry 0–4 | Wybierz piętro przy otwartych drzwiach |
| F lub kliknięcie tafli | Spójrz w lustro lub wróć do drzwi |
| G | Przy otwartych drzwiach i poza innym zdarzeniem wywołaj szarżę w korytarzu |
| T | Wywołaj gest z zegarkiem, gdy pasażer odpoczywa i nie trwa spotkanie ze Zmiennikiem |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi i panel |

## Edycja sceny

W hierarchii są dwie główne grupy. **Winda** zawiera kabinę, kamerę, wskaźnik i panel. **Piętra** zawierają pięć przystanków oddalonych od siebie o 3,2 m. Każdy ma własny korytarz i drzwi szybowe.

W komponencie `LiftStation` można zmienić czas otwierania drzwi, prędkość jazdy i pole widzenia przy zaglądaniu w lustro. Na obiekcie **Winda → Kabina → Zmiennik** ustawiasz cztery różne piętra. W komponencie `CorridorEncounter` pola **Charge Floor** i **Stalk Floor** odpowiadają za szarżę i podejścia. **Pair Floor** wybiera piętro pielęgniarki i pajęczaka. W `MirrorEncounter` pole **Event Floor** określa piętro zdarzenia w lustrze.

Korytarz korzysta z modelu `Assets/Resources/Runner/Bellhop.fbx` i tekstury `Bellhop01.jpg`. Plik zawiera animację biegu w miejscu z oryginalnego FBX. Pozostaw włączone **Import Animation** i tryb **Legacy**. `BellhopModel` dobiera fazę kroku do przebytej drogi, a `CorridorCue` steruje czasem, ruchem i reakcją na spojrzenie. Postać za drzwiami pojawia się już w trakcie ich otwierania. Przy wyjeździe znika, a korytarz odzyskuje pierwotne światło.

## Biznesmen

Biznesmen jedzie z Tobą od parteru. Pierwszy raz zerka na zegarek po 4–7 sekundach od startu. Po zakończeniu gestu czeka losowo od 16 do 35 sekund. Może sprawdzać godzinę także na postoju. Gdy wybierzesz piętro ze Zmiennikiem, pasażer spokojnie opuszcza rękę. Kolejny gest będzie możliwy po zakończeniu spotkania.

Wybierz **Winda → Kabina → Biznesmen**. Parametry **First Delay**, **Interval** i **Hold** to zakresy czasów w sekundach. **Hold** określa, jak długo pasażer trzyma rękę w górze. Wartości X i Y oznaczają dolną i górną granicę.

Komponent `BusinessPassenger` wczytuje `Assets/Resources/Guests/Biznesmen.fbx` i tworzy w trybie Play dwa widoki postaci. Oba korzystają z jednej siatki i materiału, a `WatchGesture` synchronizuje ruch ramion. Głowa i szyja odbicia podążają za pozycją oczu gracza odbitą względem lustra. Odbicie utrzymuje kontakt wzrokowy odrobinę dłużej, kiedy biznesmen już opuszcza rękę.

Biznesmen ma 52 kości i 7823 trójkąty. Tarcza stanowi część modelu. Ruch nakłada kod na szkielet w pozie spoczynkowej. W ustawieniach importu pozostaw wyłączone **Optimize Game Objects**, aby zachować dostęp do kości. Tekstura 2048 × 2048 znajduje się w osobnym pliku JPG obok FBX.

## Model gracza

**Winda → Kabina → Gracz** ma komponent `OperatorAvatar`. W trybie Play powstają dwa elementy modelu. Tułów jest widoczny z perspektywy gracza oraz w odbiciu. Kamera gracza znajduje się na wysokości oczu, dlatego głowę widać tylko w lustrze.

Głowa podąża za myszą, a ramiona obracają się w mniejszym zakresie przy spojrzeniu w bok. Przy dużym pochyleniu kamery głowa zatrzymuje się na 24°. Model ma około 1,70 m wysokości. Obie części korzystają z jednego materiału `Operator`. Siatki i tekstura są w `Assets/Resources/Operator`. Ruch szyi jest sterowany kodem. Model nie ma pełnego szkieletu, animacji rąk ani chodu.

## Jak działa lustro

Kamera operatora i kamera odbicia widzą jedną kabinę. Ta druga powstaje w trybie Play. Jej pozycja jest symetryczna do pozycji oczu względem tafli. Drzwi, korytarze i zwykłe obiekty odbijają się bez dodatkowych kopii. Gdy tafla znajdzie się poza kadrem, kamera odbicia pomija renderowanie.

| Warstwa | Widok z kabiny | Widok w lustrze |
| --- | --- | --- |
| 0  Default | Tak | Tak |
| 8  Tafla | Tak | Nie |
| 9  Tylko lustro | Nie | Tak |
| 10  Tylko kabina | Tak | Nie |

Dla kolejnego pasażera o innym zachowaniu w odbiciu dodaj komponent `MirrorActor` do wspólnego obiektu postaci. Podepnij do niego dwa modele jako bezpośrednie dzieci, **In Cabin** i **In Mirror**. Przemieszczaj wspólny obiekt, a każdy model może niezależnie obracać głowę lub odtwarzać własną animację. Kolizje i sterowanie ruchem trzymaj na wspólnym obiekcie. Zjawa w lustrze korzysta z warstwy 9. Biegnącego potwora widać w obu kamerach, a podczas skradania używa tylko warstwy 10.

## Kontrola projektu

**Hotel → Sprawdź scenę windy** sprawdza powiązania, materiały, shadery, model oraz ruch i przebieg zdarzenia. Pojedyncze testy uruchomisz z menu **Hotel**. Wybierz **Sprawdź potwora w korytarzu**, **Sprawdź gest biznesmena**, **Sprawdź model gracza**, **Sprawdź ruch windy** lub **Sprawdź zdarzenie w lustrze**. W trybie Play sprawdź wszystkie cztery spotkania oraz powrót oświetlenia do normalnego poziomu po wyjeździe.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.
