# Zmiennik — winda

[Założenia projektu](../AGENTS.md) · [Stan animacji i testy w Unity](../ANIMACJE.md)

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.0.40f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play** i kliknij w okno **Game**.
3. Na parterze do kabiny wchodzi [biznesmen](#biznesmen). Poczekaj na słowa „Dobry wieczór. Na czwarte, proszę.” Kliknij przycisk w kabinie albo naciśnij odpowiednią cyfrę **0–7**. **0** oznacza parter. Możesz patrzeć w lustro przez **F** i wrócić do drzwi przez **R**.
4. Jeśli się pomylisz, pasażer zostanie i przypomni cel. Po dotarciu na właściwe piętro podziękuje i sam wysiądzie. Drzwi zamkną się po zwolnieniu progu. Pusta winda sama pojedzie po kolejnego gościa.

## Nocna zmiana

Zmiana zaczyna się o **22:00**. Najpierw biznesmen wraca z parteru na czwarte piętro. O **22:12** Marian wzywa windę na drugie piętro, a o **22:25** Helena na trzecie. W kolejnych kursach liczą się rzeczywiste godziny wysiadania i czas pobytu każdego gościa. Pusta winda wraca po każdego z nich na piętro, na którym ostatnio wysiadł. Gość wchodzi, zajmuje miejsce, zerka na operatora i prosi o piętro. Po chwili znika napis z kwestią, a na ekranie zostaje małe przypomnienie celu. Przyciski działają od chwili prośby. Po błędnym wyborze pasażer przypomina, dokąd jedzie.

**Pierwsze trzy kursy są spokojne.** W lustrze widać dokładnie ruchy pasażerów. Biznesmen mruga, oddycha, rozgląda się i sprawdza godzinę. Helena zerka na panel i lekko przenosi ciężar ciała przy ruszaniu. Marian poprawia postawę, patrzy na wskaźnik pięter i na aparat. Goście korzystają z ośmiu zestawów kwestii i czasem wspominają o celu wizyty na wyższych piętrach. Pierwsza prośba biznesmena pochodzi z nagrania. Pozostałe wypowiedzi Windows odczytuje lokalnie, jeśli ma odpowiedni polski głos. Helena korzysta z głosu kobiecego. Bez głosu pozostają napisy.

**Między anomaliami jest 3–6 spokojnych kursów.** Dwa pierwsze zdarzenia są subtelne. Może spóźnić się gest w lustrze lub winda może zatrzymać się bez wezwania. Później w grę wchodzą przemiana Heleny, pozostawione odbicie, Nasłuchujący i Negatyw Mariana. Podczas tej ostatniej anomalii człowiek pozostaje w kabinie, a jego spaczona postać pojawia się wyłącznie w lustrze przez cały kurs. Zmiana piętra lub odwrócenie wzroku nie losują nowego odbicia. Dopiero po wcześniejszym pustym przystanku winda może też otworzyć się na korytarz z potworem. Pasażer jedzie dalej do swojego celu. Za przeoczenie zdarzenia nie ma kary.

**LiftStation → Nocna zmiana → Anomaly Chance** ustala szansę pierwszego losowania po spokojnych kursach. Na początku są trzy takie kursy, po każdym zdarzeniu trzy lub cztery. Domyślna szansa wynosi 30% i przy kolejnych próbach rośnie o 20 punktów procentowych. Po sześciu spokojnych kursach kolejny zawiera anomalię. **0** wyłącza zdarzenia, a **100** uruchamia je przy pierwszym dopuszczonym losowaniu. Pomyłki gracza nie zmieniają harmonogramu.

## Księga gości

Wciśnij **G** podczas nocnej zmiany. Wybierz portret myszą albo strzałkami. **G** lub **Esc** zamyka księgę. Czytanie zatrzymuje ruch, zegar zmiany i dźwięk. **K** przechodzi wprost do konsoli.

Lewa strona zawiera spis według piętra zamieszkania. Przy nazwisku lub określeniu gościa widać aktualne miejsce pobytu i termin wezwania albo stan kursu. Na prawej stronie znajdziesz portret, opis zachowania i zwykłe trasy.

| Gość | Mieszka na piętrze | Jeździ też na | Powód wyjazdu |
| --- | --- | --- | --- |
| Marian | 2 | 0 i 7 | Odbiera klucze w recepcji, z góry fotografuje miasto. |
| Helena | 3 | 0 i 5 | Pyta w recepcji o listy i odwiedza siostrę. |
| Biznesmen | 4 | 0 i 6 | Dzwoni z recepcji i jeździ na spotkania. |

Każdy gość wraca po wizycie na swoje piętro. Kolejny termin liczy się od chwili, gdy wysiądzie i zamkną się drzwi. Pobyt w recepcji trwa 10 minut czasu gry. Marian spędza w pokoju 31 minut i na górze 16, Helena odpowiednio 38 i 22, a biznesmen 27 i 19. Minuta na zegarze to dwie sekundy gry. Pusta winda skraca przerwę do kolejnego wezwania.

Goście czekają na ostatnim piętrze, na którym wysiedli. Winda wybiera najstarsze dostępne wezwanie i unika zabierania tej samej osoby dwa razy z rzędu. Gdy po pustym przystanku ma nastąpić subtelny gest, pierwszeństwo ma Helena lub biznesmen. Odłożone wezwanie Mariana zachowuje swoją godzinę.

## Konsola administratora

**K** zatrzymuje grę i dźwięk. Kliknij nazwę zdarzenia albo użyj strzałek i **Enter**. **K**, **Esc** lub **Wznów** zamyka menu i zachowuje bieżący kurs. Uruchomienie testu czyści kurs, ustawia postacie i wycisza poprzednie zdarzenie. W górnym rogu pojawia się nazwa próby i krótka instrukcja. **Backspace** powtarza próbę. Aby wrócić do zwykłej gry od parteru, wybierz **Nowa zwykła zmiana**.

| Grupa | Co można uruchomić |
| --- | --- |
| Helena | Pierwsze spojrzenie, Pukanie z drugiej strony, Dwie na raz, Odbicie zostaje, Nie ta ręka |
| Biznesmen | Nie mruga, Za dużo palców, Zegarek, Wsiadanie i wyjście |
| Korytarze i lustro | Zszyty między pokojami, Szarża Zmiennika, Pajęczak w korytarzu, Pielęgniarka w korytarzu, Zmiennik podchodzi, Zjawa za ramieniem, Trzy stuknięcia w taflę, [Nasłuchujący](#nasłuchujący), [Echo przycisków](#echo-przycisków) |
| 19 Spóźniony zegarek | **F** pokazuje, jak ludzkie odbicie biznesmena sprawdza godzinę 0,88 s później. **T** powtarza gest. |
| 20 Jeszcze nie wysiadła | Po wejściu Heleny wybierz **0**. Przy wysiadaniu jej odbicie spogląda na gracza i rusza 0,95 s później. |
| 21 Pusty przystanek | Wybierz **4**. Na **2** drzwi otworzą się na 2,4 s. Przycisk **4** nadal świeci. Nikt nie wsiada. |
| 22 Ktoś tam jest | Powtórz tę samą trasę. Tym razem na piętrze **2** porównaj korytarz z odbiciem. Ponownie wybierz **4**, by zamknąć drzwi, albo poczekaj 4,8 s na odjazd. |
| 23 Marian — Negatyw | Po prośbie o piętro porównaj **F** i **R**. Wybierz **2**. Tylko odbicie Mariana ma zmienioną twarz i dłonie. |
| 24–26 Zwykłe kursy | Na parterze wsiada Marian (24), Helena (25) lub biznesmen (26). Wybierz odpowiednio **2**, **3** lub **4**. Błędny przystanek wywoła przypomnienie. |

W próbach 1–5 Heleny oraz korytarzy na piętrach 1, 2 i 4 winda zaczyna tuż przed dojazdem. W próbach dłoni, spojrzenia i zegarka biznesmen już stoi na swoim miejscu. **Wsiadanie i wyjście** odtwarza cały kurs **0 → 4**. Stałe trasy poniżej dotyczą prób pod **K**.

## Echo przycisków

Ten wariant uruchomisz wyłącznie przez **K → 18 Echo przycisków**. Próba zaczyna się na parterze w pustej kabinie. Kiedy drzwi uchylą się na szczelinę, w głębi korytarza widać Nasłuchującego.

1. Gdy zobaczysz szczelinę, naciśnij dwa razy **2**, zrób krótką pauzę i naciśnij **4**. Możesz również klikać przyciski w kabinie.
2. Patrz przez szczelinę. Nasłuchujący podejdzie do drzwi i powtórzy Twój rytm, pukając w blachę. Na panelu kolejno zapalą się te same cyfry. Winda ruszy na czwarte piętro.
3. Naciśnij **Backspace** i poczekaj bez dotykania przycisków. Potwór zostanie w oddali. Drzwi zamkną się i winda sama ruszy dalej.

Gra zapamiętuje do pięciu naciśnięć w ciągu 1,65 s od pierwszego. O celu przejazdu decyduje ostatnie wybrane piętro inne niż bieżące. Domyślny cel to pierwsze piętro.

## Nasłuchujący

1. Naciśnij **K** i wybierz **17 Nasłuchujący** w prawej kolumnie. Patrz w głąb korytarza, gdy biznesmen wsiada na parterze.
2. Poczekaj z wyborem piętra. Gdy pasażer poprosi o czwarte piętro, potwór przechyli głowę, ruszy w stronę windy i wyciągnie rękę przy progu. Na chwilę zgasną światła w korytarzu.
3. Naciśnij **Backspace** i tym razem wybierz **4** od razu po prośbie, żeby zamknąć drzwi przed potworem.

Podczas zwykłej zmiany Nasłuchujący może pojawić się za biznesmenem dopiero po co najmniej dwóch subtelnych anomaliach. Na pierwszą prośbę pasażera reaguje również przy samych napisach. Przypomnienie po pomyłce nie powtarza szarży. [Klipy i testy w Unity](../ANIMACJE.md#nasłuchujący).

## Helena

W testach Helena czeka na **3** i wysiada na **0**. „Dwie na raz”, „Pukanie z drugiej strony” oraz „Nie ta ręka” są dostępne przez **K**. W zwykłej grze pasażerka wsiada sama.

| Spotkanie | Jak je sprawdzić |
| --- | --- |
| Pierwsze spojrzenie | Po wejściu kobiety naciśnij **F** i obserwuj ją przez 3,5 s. Tylko odbicie blednie, uśmiecha się i podchodzi. **R** przerywa przemianę. Przy zamykaniu drzwi na parterze widać ostatnie spojrzenie. |
| Pukanie z drugiej strony | Drzwi pozostają zamknięte przez 5 s. Podczas pukania naciśnij **F**. Tylko w odbiciu pojawia się wizjer, za którym stoi demon. Po otwarciu drzwi korytarz jest pusty. |
| Dwie na raz | Przed windą stoi jedna kobieta. **F** pokazuje dwie. **E** wpuszcza pasażerkę. Demon idzie za nią tylko w lustrze i staje bliżej. **Q** zamyka drzwi. Po odmowie wybierz **0**, potem **3**. Przy następnym spotkaniu zobaczysz tylko demona w lustrze. |
| Odbicie zostaje | Wróć na **0** i poczekaj na wyjście kobiety. Spójrz w lustro, wybierz inne piętro i obserwuj odbicie aż do przyjazdu. |
| Nie ta ręka | Po wejściu Heleny przyjrzyj się dłoni w lustrze. Wydłużona ręka powoli się unosi przez około 5 s. **R** przywraca widok kabiny. |

W próbach Heleny podczas przejścia przez drzwi winda zapamiętuje ostatni wybór piętra. Po jej wyjściu możesz ponownie otworzyć drzwi klawiszem **0**.

## Gdzie pojawia się potwór

Pełne sceny uruchomisz przez **K**. W zwykłej grze na późnym, niezamówionym postoju możesz zobaczyć fragment sceny z piętra 0, 1, 2 lub 4. Po 4,8 s winda rusza dalej. Zjawa na trzecim piętrze pozostaje w konsoli.

| Piętro | Co zrobić | Co zobaczysz |
| --- | --- | --- |
| **0** | Wróć z dowolnego piętra na parter, poczekaj na otwarcie drzwi i popatrz na korytarz przez około 0,6 s. | Słychać klamkę. Zszyty wybiega z pokoju 01, odwraca głowę w stronę windy i wpada do pokoju 02. Drzwi trzaskają. Przy kolejnym spotkaniu biegnie w drugą stronę. |
| **1** | Po otwarciu drzwi patrz w głąb korytarza przez około 1,7 s. | Zmiennik pochyla się, przyspiesza środkiem przejścia i wyciąga ręce przy progu. Gasną kolejne lampy w korytarzu. Przy powtórce może ruszyć szybciej. |
| **2** | Popatrz na korytarz przez sekundę. Naciśnij **F**, po kroku wróć klawiszem **R**. Wróć na piętro drugi raz. | Pielęgniarka podnosi rękę w lustrze. W drzwiach pajęczak obniża tułów i doskakuje do kabiny. Przy powrocie zamieniają się rolami. Pielęgniarka zaczyna od dwóch wolnych kroków i przyspiesza. Jeśli cały czas patrzysz na korytarz, po około 6 s potwór też ruszy. |
| **K → próby Heleny** | Po zatrzymaniu na trzecim piętrze porównaj drzwi i odbicie. | Jeden z [pięciu wariantów kursu Heleny](#helena). |
| **Pusty kurs na 3** | W trakcie jazdy po stuknięciach naciśnij **F**. Patrz dalej albo po zauważeniu twarzy wróć na chwilę do drzwi i znów naciśnij **F**. | Zjawa za ramieniem podnosi głowę. Na chwilę znika, po czym przykłada dłoń do tafli. Przy kolejnym pełnym spotkaniu odpowiada trzema stuknięciami. |
| **4** | Spójrz na postać. Naciśnij **F**, po kroku wróć klawiszem **R**. Powtórz. Gdy postać jest przy progu, patrz na nią albo po pół sekundy naciśnij **F**. | Zmiennik podchodzi, gdy odwracasz wzrok. Na końcu sięga po Ciebie albo pojawia się za Tobą w odbiciu. |

Do powtórek biegu użyj **K → Zszyty między pokojami**, a następnie **B**. Nie ma walki ani śmierci gracza.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Kliknięcie przycisku w kabinie lub cyfry 0–7 | Po prośbie pasażera wybierz piętro. Na dodatkowym postoju z potworem ponowne wybranie celu przyspiesza odjazd |
| K | Otwórz konsolę lub wróć bez przerywania kursu |
| Backspace | Powtórz aktywny test |
| E lub Q | W próbie „Dwie na raz” pod **K** wpuść pasażerkę albo zamknij drzwi |
| F lub kliknięcie tafli | Spójrz w lustro lub wróć do drzwi |
| B | W teście Zszytego na parterze powtórz bieg między pokojami |
| G | Podczas zmiany i prób kursu pasażera otwórz księgę gości. W teście korytarza przy otwartych drzwiach wywołaj szarżę |
| T | Wywołaj gest z zegarkiem, gdy pasażer odpoczywa i nie trwa spotkanie ze Zmiennikiem |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi i panel |

## Edycja sceny

W hierarchii są dwie główne grupy. **Winda** zawiera kabinę, kamerę, wskaźnik i panel. **Piętra** zawierają osiem przystanków oddalonych od siebie o 3,2 m. Każdy ma własny korytarz i drzwi szybowe. Panel ma dwa przyciski w rzędzie. Od dołu są to pary 0/1, 2/3, 4/5 i 6/7. Na piętrze 5 korytarz jest w kolorze ochry, na 6 ma chłodne światło, a na 7 ciemniejszą okładzinę.

W komponencie `LiftStation` można zmienić czas otwierania drzwi, prędkość jazdy i pole widzenia przy zaglądaniu w lustro. Na obiekcie **Winda → Kabina → Zmiennik** ustawiasz cztery różne piętra. W komponencie `CorridorEncounter` pola **Charge Floor** i **Stalk Floor** odpowiadają za szarżę i podejścia. **Pair Floor** wybiera piętro pielęgniarki i pajęczaka. W `MirrorEncounter` pole **Event Floor** określa piętro zdarzenia w lustrze.

Na parterze obiekty `Pokoj01` i `Pokoj02` są dziećmi korytarza. `RoomPassage` obraca ich skrzydła `Drzwi` i steruje światłami `Wnętrze/Światło`. `RoomPassageCue` wyznacza czasy, kierunek oraz tor biegu. `RoomRunner` próbkuje oba klipy z `Assets/Resources/Monsters/Zszyty.fbx`. Zachowaj import Legacy i nazwy klipów zawierające `Do01` oraz `Do02`.

Korytarz korzysta z modelu `Assets/Resources/Runner/Bellhop.fbx` i tekstury `Bellhop01.jpg`. Plik zawiera animację biegu w miejscu z oryginalnego FBX. Pozostaw włączone **Import Animation**, **Read/Write Enabled** i tryb **Legacy**. `BellhopModel` dobiera fazę kroku do przebytej drogi, a `CorridorCue` steruje czasem, ruchem i reakcją na spojrzenie. Postać za drzwiami pojawia się już w trakcie ich otwierania. Przy wyjeździe znika, a korytarz odzyskuje pierwotne światło.

## Biznesmen

Biznesmen wchodzi z korytarza, staje przy lustrze i wychodzi za prawą framugę na wskazanym piętrze. W zwykłej grze w obu widokach zachowuje ludzką twarz, również gdy w lustrze spóźnia gest. Demoniczne odbicie od pierwszego kroku do wyjścia możesz obejrzeć w próbach **6–9** pod **K**.

**Pierwszy kurs biznesmena** · Po wejściu na parterze pasażer mówi „Dobry wieczór. Na czwarte, proszę”. Gra odtwarza [biz_01.mp3](Assets/Resources/Audio/biz_01.mp3) z oryginalną pauzą. Ta kwestia działa również bez zainstalowanego głosu Windows. Aby jej posłuchać, wybierz **K → 26 Biznesmen** i poczekaj, aż pasażer zajmie miejsce. **Backspace** powtarza próbę.

**Pozostałe kwestie biznesmena i Mariana** · Po wejściu usłyszysz prośbę o piętro. Po błędnym przystanku biznesmen powtórzy cel, a przy wyjściu pożegna się. Gra czyta ten sam tekst, który widzisz w napisach. Głos pochodzi od pasażera w kabinie, również podczas anomalii. Otwarcie konsoli zatrzymuje dźwięk.

Do odczytu potrzebny jest zainstalowany polski głos systemowy. Gra preferuje męski. Jeśli dostępny jest tylko żeński, obniża jego brzmienie. Przy braku polskiego głosu lub na innych platformach pozostają napisy. Synteza odbywa się w pamięci, bez zapisywania głosu i plików audio.

Do szybkiej próby wybierz **K → Wsiadanie i wyjście**. Biznesmen powinien poprosić o czwarte piętro. Wybierz **K → Nowa zwykła zmiana**, a następnie zatrzymaj windę na błędnym piętrze i sprawdź, czy powtórzy pierwotny cel.

W demonicznych próbach pod **K** naciśnij **F** i obserwuj odbicie przez około 3,5 s.

- **Nie mruga** — człowiek mruga, demon utrzymuje otwarte oczy. Złote punkty w oczach gasną. Odbicie powoli obraca głowę w stronę gracza.
- **Za dużo palców** — palce wydłużają się, dłoń unosi się w stronę tafli, a palce zginają się jeden po drugim. Ręka w kabinie zachowuje zwykłe proporcje.

W spokojnej chwili naciśnij **T**. W próbie **8 Zegarek** człowiek sprawdza godzinę, a demon w odbiciu patrzy na gracza. W **Winda → Kabina → Biznesmen** zmienisz opóźnienie pierwszego gestu (**First Delay**), odstępy (**Interval**) oraz długość gestu w próbie z demonem (**Hold**).

[Modele z animacjami](Assets/Resources/Guests) korzystają z dwóch kopii tego samego szkieletu. [Instrukcja eksportu i testy](../ANIMACJE.md#biznesmen).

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

**Hotel → Sprawdź scenę windy** sprawdza powiązania, materiały, shadery, model oraz ruch i przebieg zdarzenia. **Hotel → Sprawdź animacje szkieletowe** mierzy wzrost i tor biegu Zmiennika, drogę obu postaci na drugim piętrze oraz zmianę kształtu siatki podczas ataku. W przypadku Nasłuchującego kontroluje też ruch głowy, podparcie stopy i miejsce zatrzymania. Pojedyncze testy uruchomisz z menu **Hotel**. Wybierz **Sprawdź echo przycisków**, **Sprawdź Nasłuchującego**, **Sprawdź przebieg na parterze**, **Sprawdź potwora w korytarzu**, **Sprawdź gest biznesmena**, **Sprawdź model gracza**, **Sprawdź ruch windy** lub **Sprawdź zdarzenie w lustrze**. Wybierz **Sprawdź nocną zmianę**, **Sprawdź kurs biznesmena** i **Sprawdź scenariusze panelu testowego**, aby sprawdzić pasażerów oraz ustawienia konsoli. W Play sprawdź odbicia, dźwięk i powrót oświetlenia do normalnego poziomu po wyjeździe.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.
