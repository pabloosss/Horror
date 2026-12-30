# Zmiennik — winda

[Założenia projektu](../AGENTS.md) · [Stan animacji i testy w Unity](../ANIMACJE.md)

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.2.5f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play**, kliknij w okno **Game** i wybierz w menu **3 Rozpocznij zmianę**.
3. Na parterze do kabiny wchodzi Marian. Poczekaj na słowa „Dobry wieczór. Na drugie piętro, proszę”. Kliknij przycisk w kabinie albo naciśnij odpowiednią cyfrę **0–7**. **0** oznacza parter. Możesz patrzeć w lustro przez **F** i wrócić do drzwi przez **R**.
4. Jeśli się pomylisz, pasażer zostanie i przypomni cel. Po dotarciu na właściwe piętro podziękuje i sam wysiądzie. Drzwi zamkną się po zwolnieniu progu. Marian wróci na kolejne kursy. Trasa **0 → 2 → 7 → 2 → 0** powtarza się.

## Menu

Po uruchomieniu za menu jeździ pusta winda i otwiera drzwi na kolejnych piętrach. Pozycje mają numery jak przyciski w kabinie. Wybierasz je myszą, strzałkami i **Enter** albo cyframi **0–3**. **K** z menu otwiera konsolę i od razu uruchamia wybraną próbę.

**Opcje** · Głośność, czułość myszy, jasność i pełny ekran. **Ogranicz migotanie** zamienia błyski w powolne zmiany światła, także w próbach 27 i 29. Unity zapamiętuje ustawienia.

**Pauza** · **Esc** w trakcie zmiany zatrzymuje grę i dźwięk. Stąd wrócisz do windy, opcji lub menu głównego.

Żeby Play od razu zaczynał zmianę, w Inspektorze komponentu `LiftStation` wyłącz **Start With Menu**.

## Nocna zmiana

**Teraz jeździ tylko Marian.** Gra uruchamia próbę 24. Księga i konsola pokazują tylko jego. Aby wrócić do pełnej obsady, w [TestEvent.cs](Assets/Code/TestEvent.cs) ustaw `MarianOnly = false` i ponownie uruchom Play.

Przy pełnej obsadzie zmiana zaczyna się o **22:00**. Najpierw biznesmen wraca z parteru na czwarte piętro. O **22:12** Marian wzywa windę na drugie piętro, a o **22:25** Helena na trzecie. W kolejnych kursach liczą się rzeczywiste godziny wysiadania i czas pobytu każdego gościa. Pusta winda wraca po każdego z nich na piętro, na którym ostatnio wysiadł. Gość wchodzi, zajmuje miejsce, zerka na operatora i prosi o piętro. Po chwili znika napis z kwestią, a na ekranie zostaje małe przypomnienie celu. Przyciski działają od chwili prośby. Po błędnym wyborze pasażer przypomina, dokąd jedzie.

Podczas jazdy z Marianem może wystąpić [migotanie światła](#27-migotanie-światła). Na postoju czasem [ożywa obraz](#28-żywe-obrazy) albo [gaśnie korytarz](#29-gasnący-korytarz). [Poprzednie zdarzenia](https://github.com/pabloosss/Horror/tree/archiwum/eventy-windy) mają osobną gałąź.

## Marian V3

Marian zapamiętuje wspólne kursy i pomyłki. Po 10 sekundach czekania raz przypomina o sobie. Kiedy już zna operatora, czasem zagaduje w drodze na siódme piętro i kończy opowieść przy powrocie. Nastrój i narastające zmęczenie wpływają na gesty, postawę i dobór słów. Marian rozgląda się, wita i żegna, odpowiada na długie spojrzenia i [boi się tego, co dzieje się w hotelu](Marian.md#zachowanie-w-kabinie).

[Karta Mariana](Marian.md) · [30 kwestii do ElevenLabs](Marian.md#kwestie-do-elevenlabs) · [Próba w grze](Marian.md#próba-w-windzie) · [Animacje V3](MarianV3.md)

## Księga gości

Wciśnij **G**, aby otworzyć kartę Mariana. Przy pełnej obsadzie możesz wybrać inny portret myszą albo strzałkami. **G** lub **Esc** zamyka księgę. Czytanie zatrzymuje ruch, zegar zmiany i dźwięk. **K** przechodzi wprost do konsoli.

Lewa strona zawiera spis według piętra zamieszkania. Przy nazwisku lub określeniu gościa widać aktualne miejsce pobytu i termin wezwania albo stan kursu. Na prawej stronie znajdziesz portret, opis zachowania i zwykłe trasy. **G → Marian** pokazuje też nastrój, zmęczenie i liczbę zakończonych wspólnych kursów tej nocy.

| Gość | Mieszka na piętrze | Jeździ też na | Powód wyjazdu |
| --- | --- | --- | --- |
| Marian | 2 | 0 i 7 | Odbiera klucze w recepcji, z góry fotografuje miasto. |
| Helena | 3 | 0 i 5 | Pyta w recepcji o listy i odwiedza siostrę. |
| Biznesmen | 4 | 0 i 6 | Dzwoni z recepcji i jeździ na spotkania. |

Każdy gość wraca po wizycie na swoje piętro. Kolejny termin liczy się od chwili, gdy wysiądzie i zamkną się drzwi. Pobyt w recepcji trwa 10 minut czasu gry. Marian spędza w pokoju 31 minut i na górze 16, Helena odpowiednio 38 i 22, a biznesmen 27 i 19. Minuta na zegarze to dwie sekundy gry. Pusta winda skraca przerwę do kolejnego wezwania.

Goście czekają na ostatnim piętrze, na którym wysiedli. Winda wybiera najstarsze dostępne wezwanie i unika zabierania tej samej osoby dwa razy z rzędu.

## Konsola administratora

**K** zatrzymuje grę i dźwięk. W próbie 24 otwiera panel Mariana, z którego przycisk **Wszystkie próby** prowadzi do listy. W próbach 27, 28 i 29 otwiera listę bezpośrednio. Próby 25, 26 i 00 wracają po włączeniu pełnej obsady. **K**, **Esc** lub **Wznów** zamyka menu. **Backspace** rozpoczyna aktywną próbę od nowa.

| Próba | Przebieg |
| --- | --- |
| 24 Marian | Seria z jednym gościem. Marian jedzie na 2, później na 7, wraca na 2 i jedzie do recepcji. Cykl powtarza się. |
| 27 Migotanie światła | Jeden kurs z Marianem z parteru na 2. Światło na pewno zamigocze. |
| 28 Żywe obrazy | Kursy Mariana. Na każdym postoju obraz zmienia się i rusza. |
| 29 Gasnący korytarz | Kursy Mariana. Na każdym postoju gasną lampy i ktoś podchodzi do windy. |
| 25 Helena | Jeden kurs z parteru na 3. |
| 26 Biznesmen | Jeden kurs z parteru na 4. |
| 00 Nowa nocna zmiana | Powrót do zwykłego harmonogramu trzech gości. |

### 24 Marian · panel ręczny

Po prośbie o piętro naciśnij **K**. Gra zatrzyma się na podglądzie Mariana.

- **R** pokazuje kabinę, **F** lustro. Użyj **Oddal**, żeby zobaczyć sylwetkę. Kliknij **Rozdziel**, a następnie **F**, żeby zmieniać tylko odbicie.
- Zakładki **Twarz**, **Usta** i **Przemiana** mają suwaki. **Auto** przywraca animację wybranego ruchu. **Reset obu widoków** przywraca automatyczną mimikę, nastrój i zmęczenie oraz łączy oba widoki.
- W zakładce **Nastrój** wybierz jeden z sześciu nastrojów i ustaw zmęczenie suwakiem. Zmiany dotyczą obu widoków. **Przywróć nastrój i zmęczenie z gry** zachowuje historię kursów i pomyłek.
- Wybierz miejsce **1–3** i kliknij **Zapisz zestaw** lub **Wczytaj zestaw**. Zestaw przechowuje suwaki mimiki i przemiany oraz połączenie widoków. Nastrój i zmęczenie ustawiasz osobno.
- **Gesty** zawierają na dwóch stronach [26 gestów i 7 postaw](Marian.md#gesty-i-postawy), w tym czyszczenie obiektywu, odbitkę, klucz do pokoju i zdjęcie operatora. Wybór gestu, postawy lub **Zrób zdjęcie** wznawia kurs.
- **Usta → Auto dla tej zakładki → Sprawdź głos** powtarza pierwsze nagranie w wybranym kadrze. Kurs rusza dalej po powtórce.

**K** wraca do gry z bieżącymi ustawieniami. Przy zamkniętym panelu **Backspace** powtarza wejście i pierwszą kwestię.

### 27 Migotanie światła

1. Wybierz **K → Wszystkie próby → 27 Migotanie światła** lub skorzystaj ze skrótu **K → Przemiana → Uruchom próbę 27**. Marian wsiądzie na parterze.
2. Kiedy poprosi o drugie piętro, naciśnij **2**, następnie **F**. Przy błędnym wyborze próba poczeka, aż wybierzesz właściwe piętro.
3. Podczas jazdy plafon przygaśnie 3 lub 4 razy. Każdemu przygaszeniu towarzyszy trzask. Marian w kabinie wzdryga się, patrzy na plafon, a potem na operatora. W lustrze coraz dłużej widać Negatyw, który za ostatnim razem patrzy prosto na operatora. Między mignięciami i przed otwarciem drzwi wraca zwykłe odbicie.
4. **Backspace** powtarza próbę z nowym rytmem mignięć. **K → 24 Marian** przywraca zwykłą serię kursów.

W zwykłej serii szansa wynosi **20%** przy wyborze właściwego piętra. W Inspektorze komponentu `LiftStation` można zmienić **Flicker Chance** w zakresie 0–100. Przy 0 działa tylko próba wymuszona. Losowanie omija puste przejazdy, ręczne pokazy gestów i zdjęć, osobne odbicie z panelu oraz ręcznie włączoną przemianę.

### 28 Żywe obrazy

1. Wybierz **K → Wszystkie próby → 28 Żywe obrazy**. Zaczekaj, aż Marian wsiądzie i poprosi o piętro.
2. Patrz na obrazy w korytarzu i w lustrze. Jeden z nich zmieni się, zacznie się ruszać i przekrzywi ramę. Po chwili znów jest zwyczajny, a za moment ożywa następny.
3. Naciśnij **F**. W zbliżeniu ożywają tylko obrazy, które wiszą za plecami operatora.
4. Wpatruj się w ruszający się obraz. Po chwili Marian też się obejrzy, a obraz natychmiast znieruchomieje.
5. Wybierz dowolne piętro. Zdarzenie działa na wszystkich ośmiu, także po pomyłce. **Backspace** powtarza próbę.

W zwykłej grze szansa wynosi **35%** na postój. Zmienisz ją w `LiftStation` jako **Painting Chance**.

### 29 Gasnący korytarz

1. Wybierz **K → Wszystkie próby → 29 Gasnący korytarz**. Zaczekaj, aż Marian poprosi o piętro, i patrz w głąb korytarza.
2. Lampy gasną po kolei w stronę windy. W ciemności zapalają się oczy ▲▼. Przy każdym błysku postać stoi bliżej, aż dojdzie do progu. Potem gaśnie kabina, a gdy światło wraca, korytarz jest pusty. Marian ogląda się przez ramię, chwyta aparat i zastyga ze strachu.
3. Powtórz próbę klawiszem **Backspace** i wybierz piętro, gdy zgaśnie pierwsza lampa. Postać dobiegnie do zamykających się drzwi i zastuka.

W zwykłej grze szansa wynosi **12%** na postój (**Dark Chance**), a między takimi zdarzeniami mijają co najmniej trzy postoje.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Cyfry 0–7 lub kliknięcie przycisku | Wybierz piętro po prośbie pasażera. |
| F lub kliknięcie tafli | Przełącz widok lustra. |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie. |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi. |
| T | Sprawdź gest z zegarkiem w trakcie kursu biznesmena. |
| G | Otwórz księgę gości. |
| Esc | Zatrzymaj grę i otwórz pauzę. |

## Głosy gości

**Pierwszy kurs próby 24** · Marian odtwarza [nagranie ElevenLabs](Assets/Resources/Audio/Marian/marian_01.mp3) z ręcznie dopasowaną mimiką. Działa również bez głosu systemowego. To jedyne nagranie Mariana. V3 dodaje 18 tekstów z numerami **13–30**.

**Pierwszy kurs biznesmena przy pełnej obsadzie** · Po wejściu na parterze pasażer mówi „Dobry wieczór. Na czwarte, proszę”. Gra odtwarza [biz_01.mp3](Assets/Resources/Audio/biz_01.mp3) z oryginalną pauzą. Ta kwestia działa również bez zainstalowanego głosu Windows. Aby jej posłuchać, wybierz **K → 26 Biznesmen** i poczekaj, aż pasażer zajmie miejsce. **Backspace** powtarza próbę.

**Kwestie bez własnych nagrań** · Po wejściu usłyszysz prośbę o piętro. Po błędnym przystanku biznesmen powtórzy cel, a przy wyjściu pożegna się. Gra czyta ten sam tekst, który widzisz w napisach. Głos pochodzi od pasażera w kabinie. Otwarcie konsoli zatrzymuje dźwięk.

Do odczytu potrzebny jest zainstalowany polski głos systemowy. Gra preferuje męski. Jeśli dostępny jest tylko żeński, obniża jego brzmienie. Przy braku polskiego głosu lub na innych platformach pozostają napisy. Synteza odbywa się w pamięci, bez zapisywania głosu i plików audio.

## Jak działa lustro

Kamera operatora i kamera odbicia widzą jedną kabinę. Ta druga powstaje w trybie Play. Jej pozycja jest symetryczna do pozycji oczu względem tafli. Drzwi, korytarze i zwykłe obiekty odbijają się bez dodatkowych kopii. Gdy tafla znajdzie się poza kadrem, kamera odbicia pomija renderowanie. W zbliżeniu kamera przeznacza teksturę odbicia na widoczny fragment tafli. Krawędzie ramy pozostają w tym samym miejscu.

**Próba obrazu** · Ustaw okno Game na 1920 × 1080 przy skali 1×. Obserwuj wąsy i powieki podczas wejścia Mariana. Po prośbie o piętro otwórz **K**, wybierz **R → Sprawdź głos**, potem powtórz z **F**. Sprawdź też **Oddal** i obrót głowy. W lustrze porównaj położenie twarzy względem ramy podczas zmiany kadru.

| Warstwa | Widok z kabiny | Widok w lustrze |
| --- | --- | --- |
| 0  Default | Tak | Tak |
| 8  Tafla | Tak | Nie |
| 9  Tylko lustro | Nie | Tak |
| 10  Tylko kabina | Tak | Nie |

## Winda i korytarze

| Piętro | Wygląd |
| --- | --- |
| 0 | Recepcja z ladą, kluczami, żyrandolem i oknem na ulicę. |
| 1 | Zielona tapeta, długi korytarz i okno w świetle księżyca. |
| 2 | Tapeta w pasy, zdjęcia Mariana i światło pod drzwiami jego pokoju. |
| 3 | Niebieska tapeta, białe boazerie i korytarz skręcający w lewo. |
| 4 | Oliwkowa tapeta, uchylone drzwi i buty na dywanie. |
| 5 | Żółta tapeta, obrazy w złotych ramach i wózek na bagaże. |
| 6 | Lata siedemdziesiąte: jesion, jarzeniówki i oszklone drzwi sal. |
| 7 | Lamperia, goły parkiet, zgaszona lampa i okno na nocną Warszawę. |

Światło i cienie są policzone wcześniej w Blenderze i zapisane w [Korytarze/Swiatlo](Assets/Korytarze/Swiatlo). Komponent `BakedRoom` podaje je ścianom i meblom także poza trybem Play. `Corridor` przechowuje obrazy, kolejność gaśnięcia lamp i drogę postaci z próby 29. Światła w scenie oświetlają tylko pasażerów.

Modele, tekstury i światło zmieniaj w [Modele/Korytarze](../Modele/Korytarze/README.md). Eksport nadpisuje w scenie obiekty **Wystrój**, **Obrazy**, **Poświata** i **Tablica**. Szybkie poprawki kolorów zrobisz w [materiałach](Assets/Korytarze/Materialy), a jasność pomieszczenia zmienisz przez **Exposure** w `BakedRoom`.

## Kontrola projektu

**Hotel → Sprawdź scenę windy** sprawdza powiązania, shadery, postacie i rozkład jazdy. **Hotel → Sprawdź animacje szkieletowe** kontroluje wejście, wyjście i gesty na szkieletach. **Hotel → Sprawdź scenariusze panelu testowego** sprawdza także serię kursów tylko z Marianem. **Hotel → Sprawdź zdarzenia w korytarzu** kontroluje przebieg prób 28 i 29. W Play sprawdź gest prawej dłoni przy aparacie, głos przy głowie i zgodność odbicia.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.
