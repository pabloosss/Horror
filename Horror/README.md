# Zmiennik — winda

[Założenia projektu](../AGENTS.md) · [Stan animacji i testy w Unity](../ANIMACJE.md)

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.0.40f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play** i kliknij w okno **Game**.
3. Na parterze wciśnij **B**, aby zobaczyć przebieg Zszytego między pokojami. Po zakończeniu zdarzenia możesz wcisnąć **B** ponownie, żeby sprawdzić drugi kierunek. **G** wywołuje szarżę Zmiennika. Możesz też wybrać **1** i patrzeć na korytarz po otwarciu drzwi.

## Helena

1. **0 → 3.** Wyrusz z parteru. Po otwarciu drzwi na trzecim piętrze Helena wchodzi, obraca się i staje obok operatora. Spogląda w dół. Możesz wybrać **0** jeszcze w trakcie jej wsiadania. Przycisk pozostanie podświetlony.
2. **F.** Naciśnij raz albo kliknij taflę. W lustrze blednie twarz, ciemnieją oczy i głowa obraca się w Twoją stronę. Po chwili pojawia się uśmiech. W kabinie kobieta nadal oddycha spokojnie.
3. **3,5 s.** Patrz bez przerwy. Tylko odbicie robi krok. **R**, ponowne **F**, środkowy przycisk myszy lub odwrócenie kamery poza widok twarzy przerywają przemianę. Kolejne spojrzenie zaczyna ją od początku.
4. **Parter.** Helena idzie dalej korytarzem. W czasie zamykania drzwi jej drugie oblicze jeszcze przez sekundę patrzy z lustra. Wybierz następne piętro albo **0**, żeby ponownie otworzyć drzwi.

Możesz zrobić przystanek po drodze. Dopóki Helena jedzie windą, pozostałe zdarzenia czekają. Po jej wyjściu otwórz drzwi przyciskiem **0**, żeby zobaczyć przebieg Zszytego. Zjawa stukająca w lustro nadal pojawia się podczas jazdy na **3** z piętra **1**, **2** lub **4** bez Heleny.

## Gdzie pojawia się potwór

| Piętro | Co zrobić | Co zobaczysz |
| --- | --- | --- |
| **0** | Wróć z dowolnego piętra na parter, poczekaj na otwarcie drzwi i popatrz na korytarz przez około 0,6 s. | Słychać klamkę. Zszyty wybiega z pokoju 01, odwraca głowę w stronę windy i wpada do pokoju 02. Drzwi trzaskają. Przy kolejnym spotkaniu biegnie w drugą stronę. |
| **1** | Po otwarciu drzwi patrz w głąb korytarza przez około 1,7 s. | Zmiennik pochyla się, przyspiesza środkiem przejścia i wyciąga ręce przy progu. Gasną kolejne lampy w korytarzu. Przy powtórce może ruszyć szybciej. |
| **2** | Popatrz na korytarz przez sekundę. Naciśnij **F**, po kroku wróć klawiszem **R**. Wróć na piętro drugi raz. | Pielęgniarka podnosi rękę w lustrze. W drzwiach pajęczak obniża tułów i doskakuje do kabiny. Przy powrocie zamieniają się rolami. Pielęgniarka zaczyna od dwóch wolnych kroków i przyspiesza. Jeśli cały czas patrzysz na korytarz, po około 6 s potwór też ruszy. |
| **0 → 3 → 0** | Po wejściu Heleny wciśnij **F** i obserwuj przez 3,5 s. | Zmiana twarzy i krok w lustrze. Powrót na parter kończy [kurs Heleny](#helena). |
| **1, 2 lub 4 → 3** | W trakcie jazdy po stuknięciach naciśnij **F**. Patrz dalej albo po zauważeniu twarzy wróć na chwilę do drzwi i znów naciśnij **F**. | Zjawa za ramieniem podnosi głowę. Na chwilę znika, po czym przykłada dłoń do tafli. Przy kolejnym pełnym spotkaniu odpowiada trzema stuknięciami. |
| **4** | Spójrz na postać. Naciśnij **F**, po kroku wróć klawiszem **R**. Powtórz. Gdy postać jest przy progu, patrz na nią albo po pół sekundy naciśnij **F**. | Zmiennik podchodzi, gdy odwracasz wzrok. Na końcu sięga po Ciebie albo pojawia się za Tobą w odbiciu. |

Na początku gry parter jest spokojny. Przy powrocie na parter zdarzenie można przegapić, jeśli przez 18 s patrzy się poza korytarz. Zdarzenie powtórzysz, wybierając inne piętro i wracając. Sam przejazd obok piętra nie wystarczy. Możesz w każdej chwili po otwarciu drzwi wybrać kolejne piętro. Nie ma walki ani śmierci gracza.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Kliknięcie przycisku w kabinie lub cyfry 0–4 | Wybierz piętro na postoju. Gdy Helena przekracza próg, winda zapamiętuje ostatni wybór |
| F lub kliknięcie tafli | Spójrz w lustro lub wróć do drzwi |
| B | Odtwórz przebieg między pokojami na parterze przy otwartych drzwiach, poza innym zdarzeniem |
| G | Przy otwartych drzwiach i poza innym zdarzeniem wywołaj szarżę w korytarzu |
| T | Wywołaj gest z zegarkiem, gdy pasażer odpoczywa i nie trwa spotkanie ze Zmiennikiem |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi i panel |

## Edycja sceny

W hierarchii są dwie główne grupy. **Winda** zawiera kabinę, kamerę, wskaźnik i panel. **Piętra** zawierają pięć przystanków oddalonych od siebie o 3,2 m. Każdy ma własny korytarz i drzwi szybowe.

W komponencie `LiftStation` można zmienić czas otwierania drzwi, prędkość jazdy i pole widzenia przy zaglądaniu w lustro. Na obiekcie **Winda → Kabina → Zmiennik** ustawiasz cztery różne piętra. W komponencie `CorridorEncounter` pola **Charge Floor** i **Stalk Floor** odpowiadają za szarżę i podejścia. **Pair Floor** wybiera piętro pielęgniarki i pajęczaka. W `MirrorEncounter` pole **Event Floor** określa piętro zdarzenia w lustrze.

Na parterze obiekty `Pokoj01` i `Pokoj02` są dziećmi korytarza. `RoomPassage` obraca ich skrzydła `Drzwi` i steruje światłami `Wnętrze/Światło`. `RoomPassageCue` wyznacza czasy, kierunek oraz tor biegu. `RoomRunner` próbkuje oba klipy z `Assets/Resources/Monsters/Zszyty.fbx`. Zachowaj import Legacy i nazwy klipów zawierające `Do01` oraz `Do02`.

Korytarz korzysta z modelu `Assets/Resources/Runner/Bellhop.fbx` i tekstury `Bellhop01.jpg`. Plik zawiera animację biegu w miejscu z oryginalnego FBX. Pozostaw włączone **Import Animation**, **Read/Write Enabled** i tryb **Legacy**. `BellhopModel` dobiera fazę kroku do przebytej drogi, a `CorridorCue` steruje czasem, ruchem i reakcją na spojrzenie. Postać za drzwiami pojawia się już w trakcie ich otwierania. Przy wyjeździe znika, a korytarz odzyskuje pierwotne światło.

## Biznesmen

Biznesmen jedzie z Tobą od parteru. Pierwszy raz zerka na zegarek po 4–7 sekundach od startu. Po zakończeniu gestu czeka losowo od 16 do 35 sekund. Może sprawdzać godzinę także na postoju. Gdy wybierzesz kurs Heleny lub piętro ze Zmiennikiem, pasażer spokojnie opuszcza rękę. Kolejny gest będzie możliwy po zakończeniu spotkania.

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

Dla kolejnego pasażera o innym zachowaniu w odbiciu dodaj komponent `MirrorActor` do wspólnego obiektu postaci. Podepnij do niego dwa modele jako bezpośrednie dzieci, **In Cabin** i **In Mirror**. Przemieszczaj wspólny obiekt, a każdy model może niezależnie obracać głowę lub odtwarzać własną animację. Kolizje i sterowanie ruchem trzymaj na wspólnym obiekcie. Zjawa w lustrze korzysta z warstwy 9. Biegnącego potwora widać w obu kamerach, a przy skradaniu na piętrze 4 używa warstwy 10 aż do ewentualnego finału w lustrze na warstwie 9.

## Kontrola projektu

**Hotel → Sprawdź scenę windy** sprawdza powiązania, materiały, shadery, model oraz ruch i przebieg zdarzenia. **Hotel → Sprawdź animacje szkieletowe** mierzy wzrost i tor biegu Zmiennika, drogę obu postaci na drugim piętrze oraz zmianę kształtu siatki podczas ataku. Pojedyncze testy uruchomisz z menu **Hotel**. Wybierz **Sprawdź przebieg na parterze**, **Sprawdź potwora w korytarzu**, **Sprawdź gest biznesmena**, **Sprawdź model gracza**, **Sprawdź ruch windy** lub **Sprawdź zdarzenie w lustrze**. W trybie Play sprawdź wszystkie cztery spotkania oraz powrót oświetlenia do normalnego poziomu po wyjeździe.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.
