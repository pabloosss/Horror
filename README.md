# Zmiennik • Pasażer w lustrze

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.0.40f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play** i kliknij w okno **Game**.
3. Naciśnij **F**, a następnie **T**. Biznesmen podniesie rękę i zerknie na zegarek. Jego odbicie odwróci głowę w Twoją stronę. **R** przywraca widok na drzwi.
4. Wróć do drzwi klawiszem **R**. Na parterze wybierz **3**. Po trzech stuknięciach naciśnij **F** i przez dwie sekundy patrz na odbicie. Wróć do widoku drzwi klawiszem **R**.

Zmiennik pojawia się za lewym ramieniem operatora. Widać go tylko w lustrze. Jeśli przytrzymasz spojrzenie przez 1,65 s, światło na moment przygaśnie i postać pojawi się przy samej tafli. Jeśli odwrócisz wzrok wcześniej, zniknie. Potem można spokojnie jechać dalej.

Żeby powtórzyć spotkanie, pojedź na inne piętro i ponownie wybierz **3**. Sam przejazd obok trzeciego piętra w drodze na czwarte nie uruchamia zdarzenia. W tej wersji nie ma walki ani śmierci.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Kliknięcie przycisku w kabinie lub cyfry 0–4 | Wybierz piętro przy otwartych drzwiach |
| F lub kliknięcie tafli | Spójrz w lustro lub wróć do drzwi |
| T | Wywołaj gest z zegarkiem, gdy pasażer odpoczywa i nie trwa spotkanie ze Zmiennikiem |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi i panel |

## Edycja sceny

W hierarchii są dwie główne grupy. **Winda** zawiera kabinę, kamerę, wskaźnik i panel. **Piętra** zawierają pięć przystanków oddalonych od siebie o 3,2 m. Każdy ma własny korytarz i drzwi szybowe.

W komponencie `LiftStation` można zmienić czas otwierania drzwi, prędkość jazdy i pole widzenia przy zaglądaniu w lustro. W obiekcie **Winda → Kabina → Zmiennik** są dwa znaczniki pozycji potwora. Pole **Event Floor** w komponencie `MirrorEncounter` ustala piętro zdarzenia. Model 3D jest nieruchomy, obrócony w stronę widza w odbiciu.

## Biznesmen

Biznesmen jedzie z Tobą od parteru. Pierwszy raz zerka na zegarek po 4–7 sekundach od startu. Po zakończeniu gestu czeka losowo od 16 do 35 sekund. Może sprawdzać godzinę także na postoju. Gdy wybierzesz piętro ze Zmiennikiem, pasażer spokojnie opuszcza rękę. Kolejny gest będzie możliwy po zakończeniu spotkania.

Wybierz **Winda → Kabina → Biznesmen**. Parametry **First Delay**, **Interval** i **Hold** to zakresy czasów w sekundach. **Hold** określa, jak długo pasażer trzyma rękę w górze. Wartości X i Y oznaczają dolną i górną granicę.

Komponent `BusinessPassenger` wczytuje `Assets/Resources/Guests/Biznesmen.fbx` i tworzy w trybie Play dwa widoki postaci. Oba korzystają z jednej siatki i materiału, a `WatchGesture` synchronizuje ruch ramion. Głowa i szyja odbicia podążają za pozycją oczu gracza odbitą względem lustra. Odbicie utrzymuje kontakt wzrokowy odrobinę dłużej, kiedy biznesmen już opuszcza rękę.

Model ma 52 kości i 7823 trójkąty. Tarcza stanowi część modelu. Ruch nakłada kod na szkielet w pozie spoczynkowej. W ustawieniach importu pozostaw wyłączone **Optimize Game Objects**, aby zachować dostęp do kości. Tekstura 2048 × 2048 znajduje się w osobnym pliku JPG obok FBX.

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

Dla kolejnego pasażera o innym zachowaniu w odbiciu dodaj komponent `MirrorActor` do wspólnego obiektu postaci. Podepnij do niego dwa modele jako bezpośrednie dzieci, **In Cabin** i **In Mirror**. Przemieszczaj wspólny obiekt, a każdy model może niezależnie obracać głowę lub odtwarzać własną animację. Kolizje i sterowanie ruchem trzymaj na wspólnym obiekcie. Zmiennik korzysta wyłącznie z warstwy 9.

## Kontrola projektu

**Hotel → Sprawdź scenę windy** sprawdza powiązania, materiały, shadery, model oraz ruch i przebieg zdarzenia. Pojedyncze testy uruchomisz z menu **Hotel**. Wybierz **Sprawdź gest biznesmena**, **Sprawdź model gracza**, **Sprawdź ruch windy** lub **Sprawdź zdarzenie w lustrze**. W trybie Play sprawdź oba warianty spotkania i powrót oświetlenia do normalnego poziomu.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.

## Zawartość repozytorium

Projekt Unity znajduje się w katalogu **Horror**. W ustawieniach kompilacji aktywna jest tylko scena **Winda**.

Poprzedni prototyp pozostaje w `Assets/Scenes/Hotel.unity`. Jego narzędzia znajdziesz w menu **Hotel → Poprzedni prototyp**. Import dodatkowego modelu gościa dotyczy tylko starszego prototypu. Wcześniejsza wersja przeglądarkowa jest zachowana w katalogu `Browser`.
