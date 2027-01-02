# Zmiennik — winda

[Start](../README.md) · [Wszystkie zdarzenia](Zdarzenia.md) · [Postacie](Postacie.md) · [Pająk V2](Pajak.md) · [Założenia projektu](../AGENTS.md) · [Stan animacji i testy w Unity](../ANIMACJE.md)

## Pierwszy kurs

1. W Unity Hub dodaj katalog `Horror` z folderami `Assets`, `Packages` i `ProjectSettings`. Projekt korzysta z Unity 6 (6000.2.5f1) i wbudowanego renderera.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`. Włącz **Play**, kliknij w okno **Game** i wybierz w menu **4 Rozpocznij zmianę**.
3. Przy domyślnym składzie na parterze do kabiny wchodzi Marian. Poczekaj na słowa „Dobry wieczór. Na drugie piętro, proszę”. Kliknij przycisk w kabinie albo naciśnij odpowiednią cyfrę **0–7**. **0** oznacza parter. Możesz patrzeć w lustro przez **F** i wrócić do drzwi przez **R**. Kto jedzie i na które piętro, przypomina [karta kursu](#karta-kursu) w lewym dolnym rogu.
4. Jeśli się pomylisz, pasażer zostanie i przypomni cel. Po dotarciu na właściwe piętro podziękuje i sam wysiądzie. Drzwi zamkną się po zwolnieniu progu. Marian wróci na kolejne kursy. Trasa **0 → 2 → 7 → 2 → 0** powtarza się.

## Menu

Po uruchomieniu za menu jeździ pusta winda i otwiera drzwi na kolejnych piętrach. Pozycje mają numery jak przyciski w kabinie. Wybierasz je myszą, strzałkami i **Enter** albo cyframi **0–4**. **K** z menu otwiera konsolę i od razu uruchamia wybraną próbę.

**Pasażerowie** · Wybrany gość stoi w otwartej windzie na swoim piętrze, odzywa się jednym zdaniem i dalej zachowuje się jak w czasie zmiany. Obok widać, jak jeździ i co robi tej nocy. Przełącznik **dziś jeździ / w pokoju** (**Enter**, klik lub strzałki w bok) decyduje, kto wejdzie do windy. Przynajmniej jedna osoba musi jeździć. Cyfry **2**, **3** i **4** wołają gościa z tego piętra. Unity zapamiętuje wybór.

**Opcje** · Głośność, wielkość napisów, czułość myszy, jasność, [karta kursu](#karta-kursu) i pełny ekran. **Limit 60 klatek** jest włączony od początku i odciąża kartę graficzną. Po wyłączeniu gra rysuje tyle klatek na sekundę, ile pokazuje monitor. **Ogranicz migotanie** wyłącza błysk aparatu Mariana i łagodzi zmiany światła w próbach 27, 29, 30 i 34. W próbie 34 ekran nadal dwukrotnie ciemnieje. Unity zapamiętuje ustawienia.

**Pauza** · **Esc** w trakcie zmiany zatrzymuje grę i dźwięk. Stąd wrócisz do windy, opcji lub menu głównego. Obok leży raport zmiany: godzina, kursy, pomyłki, miejsce pobytu każdego gościa i ostatnie zapiski.

Żeby Play od razu zaczynał zmianę, w Inspektorze komponentu `LiftStation` wyłącz **Start With Menu**.

## Nocna zmiana

**Na początku jeździ tylko Marian.** Gra uruchamia wtedy próbę 24. Helenę i biznesmena włączysz w **menu → Pasażerowie**. Dowolny inny skład to zwykła nocna zmiana. Przy kursach Mariana można też spotkać [Pająka](Pajak.md) i [Odnóże](Postacie.md#odnóże).

Zmiana zaczyna się o **22:00**. Na parterze czeka biznesmen, a jeśli dziś nie jeździ, pierwsza osoba z księgi. Przy pełnej obsadzie o **22:12** Marian wzywa windę na drugie piętro, a o **22:25** Helena na trzecie. W kolejnych kursach liczą się rzeczywiste godziny wysiadania i czas pobytu każdego gościa. Pusta winda wraca po każdego z nich na piętro, na którym ostatnio wysiadł. Gość wchodzi, zajmuje miejsce, zerka na operatora i prosi o piętro. Po chwili znika napis z kwestią, a cel zostaje na karcie kursu. Przyciski działają od chwili prośby. Po błędnym wyborze pasażer przypomina, dokąd jedzie.

Podczas jazdy z Marianem może wystąpić [migotanie światła](#27-migotanie-światła) lub jedno z [ośmiu zdarzeń w kabinie](#zdarzenia-w-kabinie). Na postoju czasem [ożywa obraz](#28-żywe-obrazy) albo [gaśnie korytarz](#29-gasnący-korytarz). [Poprzednie zdarzenia](https://github.com/pabloosss/Horror/tree/archiwum/eventy-windy) mają osobną gałąź.

## Kiedy straszy

O tym, czy w kursie coś się wydarzy, decyduje jedno miejsce: [ScareDirector](Assets/Code/ScareDirector.cs), nazywany tu reżyserem nocy. Wybiera raz na kurs, w chwili gdy pasażer prosi o piętro. Obrazy, lampy, kabina, Pająk i Odnóże wykonują jego decyzję.

- **Spokojny początek** · W pierwszym kursie nic się nie dzieje.
- **Równe tempo** · Z samym Marianem coś dzieje się w mniej więcej czterech kursach na dziesięć, niezależnie od tego, jak szybko wybierasz piętro.
- **Bez serii i bez nudy** · Zdarzają się najwyżej dwa straszne kursy z rzędu i najwyżej trzy spokojne. Wyjątkiem są spotkania **63** i **86**, które zajmują cztery postoje.
- **Jedno zdarzenie na kurs** · Jeśli odjedziesz z Marianem, zanim na postoju coś się zacznie, reżyser może przenieść zdarzenie do jazdy. W 91 i 94 odjazd jest częścią spotkania.
- **Im później, tym gorzej** · Pająk może przyjść od 22:30. Od 23:00 może zgasnąć światło w korytarzu. Od tej samej godziny na piętrach 2 i 7 można spotkać [Odnóże](Postacie.md#odnóże). Najmocniejsze zdarzenia w kabinie (31, 32 i 34) są możliwe od 23:30. Po mocnym zdarzeniu następują dwa spokojne kursy.
- **Inni goście** · Na trasach Heleny i biznesmena mogą poruszyć się obrazy lub zgasnąć lampy w korytarzu. Spośród obecnych gości tylko Marian odwiedza piętra 2 i 7.

Tempo ustawisz w Inspektorze komponentu `LiftStation`. **Scares** równe 0 wyłącza zdarzenia, 1 to zwykła noc, a przy 2 straszna jest około połowa kursów. Wagi, godziny i przerwy poszczególnych zdarzeń są w tabeli `Rules` w `ScareDirector`.

**Powtórzenie nocy** · Przy każdej prośbie konsola Unity wypisuje decyzję, na przykład „Reżyser nocy 48213, kurs 3, 22:24: żywy obraz, wcześniej spokojnych kursów 1.” Wpisz ten numer w polu **Night**, a gra powtórzy te same losowania. Przebieg zależy też od tego, jak szybko wybierasz piętra. Wartość 0 losuje każdą noc od nowa.

## Karta kursu

Lewy dolny róg ekranu przypomina to, co operator i tak wie.

- **Zdjęcie, imię i cel** · Karta podaje, o jakie piętro prosi pasażer, dokąd jedzie winda i czy przystanek był pomyłką. Przy wezwaniu zdjęcie jest niewywołane, bo do otwarcia drzwi nie wiadomo, kto czeka.
- **Przyciski 0–7** · Świeci piętro, które trzeba wybrać, a potem cel jazdy. Strzałka pod spodem pokazuje położenie windy, czerwona lampka nad przyciskiem wezwanie.
- **Zegar zmiany** · Minuta trwa dwie sekundy gry.

W spokojnej jeździe karta przygasa. Przy lustrze znika, w czasie zdarzeń prawie jej nie widać. Przy otwartych drzwiach cel zostaje czytelny, żeby dało się szybko odjechać. W próbie 32 strzałka zjeżdża poza skalę, w 37 przyciski na karcie zapalają się razem z prawdziwymi, a w 72 zza zdjęcia Mariana wysuwa się drugie, niewywołane. Kartę wyłączysz w opcjach. Wtedy piętro przypomina krótki napis na dole.

Napisy podają imię mówiącego. Podpowiedzi z klawiszami znikają po pierwszym kursie.

## Marian V3

Marian zapamiętuje wspólne kursy i pomyłki. Po 10 sekundach czekania raz przypomina o sobie. Kiedy już zna operatora, czasem zagaduje w drodze na siódme piętro i kończy opowieść przy powrocie. Nastrój i narastające zmęczenie wpływają na gesty, postawę i dobór słów. Marian rozgląda się, wita i żegna, odpowiada na długie spojrzenia i [boi się tego, co dzieje się w hotelu](Marian.md#zachowanie-w-kabinie).

[Karta Mariana](Marian.md) · [30 kwestii do ElevenLabs](Marian.md#kwestie-do-elevenlabs) · [Próba w grze](Marian.md#próba-w-windzie) · [Animacje V3](MarianV3.md)

## Księga gości

Wciśnij **G**, aby otworzyć księgę. Gościa lub **Zapiski z tej nocy** wybierzesz myszą albo strzałkami. **G** lub **Esc** zamyka księgę. Czytanie zatrzymuje ruch, zegar zmiany i dźwięk. **K** przechodzi wprost do konsoli.

Lewa strona zawiera spis według piętra zamieszkania i numery pokoi. Przy nazwisku lub określeniu gościa widać aktualne miejsce pobytu i termin wezwania albo stan kursu. Kto dziś nie jeździ, jest wyblakły. Na prawej stronie znajdziesz portret, opis zachowania i zwykłe trasy. **G → Marian** pokazuje też nastrój, zmęczenie i liczbę zakończonych wspólnych kursów tej nocy.

**Zapiski** · Operator zapisuje odręcznie, co go zaskoczyło i co opowiedział pasażer. Wiersz pojawia się dopiero, gdy naprawdę to zobaczył lub usłyszał: przy zdarzeniach w lustrze trzeba stać przy tafli, przy obrazach, lampach i spotkaniach z [Pająkiem](Pajak.md) albo [Odnóżem](Postacie.md#odnóże) patrzeć w ich stronę. Drapanie, kroki i pukanie słychać zawsze. Kto odjechał w połowie sceny, zapisze tylko jej początek. O nowym wpisie przypomina nad kartą kursu **Nowy zapisek w księdze**, a **G** otwiera wtedy od razu tę stronę. Zapiski dotyczą jednej zmiany.

| Gość | Pokój i piętro | Jeździ też na | Powód wyjazdu |
| --- | --- | --- | --- |
| Marian | 212, piętro 2 | 0 i 7 | Odbiera klucze w recepcji, z góry fotografuje miasto. |
| Helena | 302, piętro 3 | 0 i 5 | Pyta w recepcji o listy i odwiedza siostrę. |
| Biznesmen | 404, piętro 4 | 0 i 6 | Dzwoni z recepcji i jeździ na spotkania. |

Każdy gość wraca po wizycie na swoje piętro. Kolejny termin liczy się od chwili, gdy wysiądzie i zamkną się drzwi. Pobyt w recepcji trwa 10 minut czasu gry. Marian spędza w pokoju 31 minut i na górze 16, Helena odpowiednio 38 i 22, a biznesmen 27 i 19. Minuta na zegarze to dwie sekundy gry. Pusta winda skraca przerwę do kolejnego wezwania.

Goście czekają na ostatnim piętrze, na którym wysiedli. Winda wybiera najstarsze dostępne wezwanie i unika zabierania tej samej osoby dwa razy z rzędu.

## Konsola administratora

**[K → Pająk](Pajak.md)** otwiera 44 spotkania, 54 animacje, 16 efektów dźwiękowych i podgląd zachowania. Wejście do tego panelu znajdziesz u Mariana oraz w widoku wszystkich prób.

**Wszystkie próby** mają dwie grupy filtrów. **Tab** zmienia postać, **Spacja** typ, a **← →** stronę. **↑ ↓** wybiera wiersz, **Enter** go uruchamia. Filtr **Odnóże** obejmuje [próby 87–95](Zdarzenia.md#spotkania-z-odnóżem). **Wszyscy → Nowe 75–86** pokazuje [12 spotkań z Pająkiem](Pajak.md#nowe-spotkania). **Wszyscy → Wszystkie** przywraca pełną listę.

**K** zatrzymuje grę i dźwięk. W próbie 24 otwiera panel Mariana, z którego przycisk **Wszystkie próby** prowadzi do listy. W próbach 27–37 otwiera listę bezpośrednio. W obu widokach jest przycisk **Wydajność**. Lista pokazuje próby 24–26 tych gości, którzy dziś jeżdżą, a **00** przy każdym składzie poza samym Marianem. Zmienisz go w **menu → Pasażerowie**. Opis próby w lewym górnym rogu widać tylko po wybraniu jej z konsoli. **K**, **Esc** lub **Wznów** zamyka menu. **Backspace** rozpoczyna aktywną próbę od nowa.

| Próba | Przebieg |
| --- | --- |
| 24 Marian | Seria z jednym gościem. Marian jedzie na 2, później na 7, wraca na 2 i jedzie do recepcji. Cykl powtarza się. |
| 27 Migotanie światła | Jeden kurs z Marianem z parteru na 2. Światło na pewno zamigocze. |
| 28 Żywe obrazy | Kursy Mariana. Na każdym postoju obraz zmienia się i rusza. |
| 29 Gasnący korytarz | Kursy Mariana. Na każdym postoju gasną lampy i ktoś podchodzi do windy. |
| 30–37 Zdarzenia w kabinie | [Osiem osobnych prób](#zdarzenia-w-kabinie) z Marianem na trasie 0 → 2. |
| 40, 44–86 Pająk | [Lista spotkań z instrukcjami](Pajak.md). W 48 sprawdź reakcję na spojrzenie, w 58 naśladowanie Mariana, w 77 ruchy operatora, a w 86 polowanie przez cztery postoje. |
| 87–95 Odnóże | [Dziewięć spotkań](Zdarzenia.md#spotkania-z-odnóżem) na trasie 2 → 0. W 91 wybierz **0** i patrz na drzwi, w 94 wybierz **0** i naciśnij **F**. W pozostałych poczekaj z odjazdem. |
| 25 Helena | Jeden kurs z parteru na 3. |
| 26 Biznesmen | Jeden kurs z parteru na 4. |
| 00 Nowa nocna zmiana | Zwykła zmiana z gośćmi wybranymi w menu. |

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

W zwykłej zmianie światło migocze, gdy wybierze to [reżyser nocy](#kiedy-straszy) i lustro jest włączone. Losowanie omija puste przejazdy, ręczne pokazy gestów i zdjęć, osobne odbicie z panelu oraz ręcznie włączoną przemianę.

### 28 Żywe obrazy

1. Wybierz **K → Wszystkie próby → 28 Żywe obrazy**. Zaczekaj, aż Marian wsiądzie i poprosi o piętro.
2. Patrz na obrazy w korytarzu i w lustrze. Jeden z nich zmieni się, zacznie się ruszać i przekrzywi ramę. Po chwili znów jest zwyczajny, a za moment ożywa następny.
3. Naciśnij **F**. W zbliżeniu ożywają tylko obrazy, które wiszą za plecami operatora.
4. Wpatruj się w ruszający się obraz. Po chwili Marian też się obejrzy, a obraz natychmiast znieruchomieje.
5. Wybierz dowolne piętro. Zdarzenie działa na wszystkich ośmiu, także po pomyłce. **Backspace** powtarza próbę.

W zwykłej zmianie obraz ożywa, gdy wybierze to [reżyser nocy](#kiedy-straszy).

### 29 Gasnący korytarz

1. Wybierz **K → Wszystkie próby → 29 Gasnący korytarz**. Zaczekaj, aż Marian poprosi o piętro, i patrz w głąb korytarza.
2. Lampy gasną po kolei w stronę windy. W ciemności zapalają się oczy ▲▼. Przy każdym błysku postać stoi bliżej, aż dojdzie do progu. Potem gaśnie kabina, a gdy światło wraca, korytarz jest pusty. Marian ogląda się przez ramię, chwyta aparat i zastyga ze strachu.
3. Powtórz próbę klawiszem **Backspace** i wybierz piętro, gdy zgaśnie pierwsza lampa. Postać dobiegnie do zamykających się drzwi i zastuka.

W zwykłej zmianie korytarz gaśnie, gdy wybierze to [reżyser nocy](#kiedy-straszy), najwcześniej o 23:00. Potem wraca najszybciej po sześciu kursach.

## Zdarzenia w kabinie

W **K → Wszystkie próby** wybierz numer. Zaczekaj na prośbę Mariana i naciśnij **2**. Każda próba gwarantuje jedno zdarzenie i kończy się po wyjściu pasażera. Jeśli pomylisz piętro, zdarzenie poczeka na właściwy wybór. **Backspace** powtarza próbę, a **K → 24 Marian** wraca do zwykłej zmiany.

| Próba | Jak ją zobaczyć |
| --- | --- |
| 30 · Coś na dachu | Spójrz na sufit. Kroki przesuwają się od drzwi ku tylnej ścianie. Po ostatnim uderzeniu kabina drży, a Marian podnosi głowę. |
| 31 · Dodatkowy pasażer | Naciśnij **F**. Zza ramienia Mariana wychyla się postać ze świecącymi oczami. Po **R** w kabinie jej nie ma. |
| 32 · Piętro −1 | Obserwuj wskaźnik nad drzwiami. Winda zjeżdża poniżej parteru. Słychać rygiel i dwa stuknięcia. Drzwi pozostają zamknięte, a winda sama wraca na trasę. |
| 33 · Oddech na szkle | Naciśnij **F**. Wraz z oddechem tafla paruje. Na szkle pojawia się ślad dłoni, który zsuwa się i zanika. |
| 34 · Zgasło światło | Naciśnij **R** i zapamiętaj położenie Mariana. Gdy światło wraca, jego twarz jest tuż przed operatorem. Drugie zaciemnienie kończy zbliżenie. |
| 35 · Nie patrz za siebie | Posłuchaj Mariana. Stuknięcie przerywa mu w połowie zdania. Marian patrzy za twoje ramię, skąd dobiega oddech. Na Windows nowa kwestia korzysta z lokalnej syntezy, poza nim z napisów i ruchu ust. |
| 36 · Usterka odbicia | Naciśnij **F**. Odbicie powtarza gest, spojrzenie i ruch ust z opóźnieniem około 0,58 s. Pod koniec dogania Mariana. |
| 37 · Nieproszone piętro | Patrz na przyciski. Przez 3,1 s przed odjazdem zapalają się kolejno i gasną w odwrotnej kolejności. Wybrany cel jest zablokowany i pozostaje prawidłowy. |

W zwykłej zmianie o tych zdarzeniach decyduje [reżyser nocy](#kiedy-straszy). Zdarzenia 31, 32 i 34 traktuje jako mocne: przychodzą najwcześniej o 23:30 i dają potem dwa spokojne kursy. Pusty kurs, pomyłka, pokaz ręczny i spotkanie na postoju wykluczają zdarzenie w kabinie. Dwa ostatnie zdarzenia się nie powtarzają, dopóki jest z czego wybierać. Automat może wybrać −1 tylko przy odjeździe z piętra 0–2. Zdarzenia 31, 33 i 36 wymagają włączonego lustra.

## Pomiar wydajności

1. Włącz **K → Wydajność → Pokaż licznik** i na czas pomiaru wyłącz tam **Limit klatek**. Karta graficzna będzie wtedy pracować pełną mocą. Wróć przez **K**. Ustaw stały kadr i poczekaj kilka sekund na doczytanie efektów.
2. Otwórz **K → Wydajność** i wybierz **Zapamiętaj wynik**. Wyłącz samą mimikę, wróć przez **K**, po czym powtórz ten sam fragment. Następnie przywróć mimikę i sprawdź osobno lustro. Do porównania użyj tej samej rozdzielczości, kamery i próby, np. 30.
3. Po pomiarze wybierz **Przywróć wszystko**. Przełączniki działają do końca sesji, także po **Backspace**. Wyłączenie lustra ukrywa efekty na tafli. Uruchomienie 45, 68 i 71 lub podglądu Pająka w lustrze przywraca odbicie. Ręczny podgląd twarzy na pauzie pozostaje dostępny.

Licznik pokazuje średnią liczbę FPS, średni czas klatki i P95 za ostatnią pełną próbkę około sekundy gry. P95 to czas, w którym zmieściło się 95% klatek. Przy 144 FPS na jedną klatkę przypada 6,94 ms. Niżej widać wymiary bufora odbicia oraz liczbę klatek, w których kamera lustra wykonała render. Pomiar pomija pauzę, menu i pierwszą klatkę po wznowieniu. Obejmuje całą klatkę gry wraz z oczekiwaniem na synchronizację ekranu.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Cyfry 0–7 lub kliknięcie przycisku | Wybierz piętro po prośbie pasażera. |
| F lub kliknięcie tafli | Przełącz widok lustra. |
| Prawy przycisk myszy i ruch myszy | Rozejrzyj się po kabinie. |
| R lub środkowy przycisk myszy | Wróć do widoku na drzwi. |
| T | Sprawdź gest z zegarkiem w trakcie kursu biznesmena. |
| G | Otwórz księgę gości i zapiski. |
| K | Otwórz konsolę i wybierz próbę. |
| Backspace | Powtórz aktywną próbę w grze. |
| Esc | Zatrzymaj grę i otwórz pauzę. |

## Głosy gości

**Pierwszy kurs próby 24** · Marian odtwarza [nagranie ElevenLabs](Assets/Resources/Audio/Marian/marian_01.mp3) z ręcznie dopasowaną mimiką. Działa również bez głosu systemowego. To jedyne nagranie Mariana. V3 dodaje 18 tekstów z numerami **13–30**.

**Pierwszy kurs biznesmena** · Po wejściu na parterze pasażer mówi „Dobry wieczór. Na czwarte, proszę”. Gra odtwarza [biz_01.mp3](Assets/Resources/Audio/biz_01.mp3) z oryginalną pauzą. Ta kwestia działa również bez zainstalowanego głosu Windows. Aby jej posłuchać, włącz go w **menu → Pasażerowie**, wybierz **K → 26 Biznesmen** i poczekaj, aż pasażer zajmie miejsce. **Backspace** powtarza próbę.

**Kwestie bez własnych nagrań** · Po wejściu usłyszysz prośbę o piętro. Po błędnym przystanku biznesmen powtórzy cel, a przy wyjściu pożegna się. Gra czyta ten sam tekst, który widzisz w napisach. Głos pochodzi od pasażera w kabinie. Otwarcie konsoli zatrzymuje dźwięk.

Do odczytu potrzebny jest zainstalowany polski głos systemowy. Gra preferuje męski. Jeśli dostępny jest tylko żeński, obniża jego brzmienie. Przy braku polskiego głosu lub na innych platformach pozostają napisy. Synteza odbywa się w pamięci, bez zapisywania głosu i plików audio.

## Jak działa lustro

Kamera operatora i kamera odbicia widzą jedną kabinę. Ta druga powstaje w trybie Play. Jej pozycja jest symetryczna do pozycji oczu względem tafli. Drzwi, korytarze i zwykłe obiekty odbijają się bez dodatkowych kopii. Gdy tafla znajdzie się poza kadrem, kamera odbicia pomija renderowanie. W zbliżeniu kamera przeznacza teksturę odbicia na widoczny fragment tafli. Krawędzie ramy pozostają w tym samym miejscu. [MirrorFraming](Assets/Code/MirrorFraming.cs) przycina taflę do pola widzenia i dobiera jeden z trzech rozmiarów bufora. Na krawędzi kadru używa mniejszego bufora. Podgląd twarzy zachowuje wysoką rozdzielczość. Na pauzie kamera może ponownie pokazać ostatnią klatkę.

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

Światło i cienie są policzone wcześniej w Blenderze i zapisane w [Korytarze/Swiatlo](Assets/Korytarze/Swiatlo). Komponent `BakedRoom` podaje je ścianom i meblom także poza trybem Play. `Corridor` przechowuje obrazy, kolejność gaśnięcia lamp i drogę postaci z próby 29. Światła w scenie oświetlają tylko pasażerów. Po zamknięciu drzwi winda wyłącza powierzchnie i światła nieczynnego korytarza. W czasie jazdy przesuwa tylko kabinę.

Modele, tekstury i światło zmieniaj w [Modele/Korytarze](../Modele/Korytarze/README.md). Eksport nadpisuje w scenie obiekty **Wystrój**, **Obrazy**, **Poświata** i **Tablica**. Szybkie poprawki kolorów zrobisz w [materiałach](Assets/Korytarze/Materialy), a jasność pomieszczenia zmienisz przez **Exposure** w `BakedRoom`.

## Kontrola projektu

**Na GitHubie** wszystkie poniższe sprawdzenia uruchamiają się same po każdej zmianie, razem z próbnymi nocami w prawdziwej scenie. Wynik jest w zakładce **Actions**. [Jak działają testy](../Testy/README.md). W Unity sprawdzenia wybierasz z menu **Hotel**.

**Hotel → Sprawdź tempo straszenia** rozgrywa kilkaset nocy i sprawdza [reżysera](#kiedy-straszy): udział strasznych kursów dla szybkiego i wolnego operatora, przerwy, kolejność i powtarzalność nocy o tym samym numerze.

**Hotel → Sprawdź pasażerów i zapiski** sprawdza wszystkie składy, próbnego czwartego gościa, podgląd w menu oraz wpisy po obejrzeniu i pominięciu scen. W próbach 80 i 81 kontroluje też odjazd przed odgłosem zza drzwi lub drapaniem.

**Hotel → Sprawdź spotkania z Odnóżem** sprawdza próby 87–95 przy 24, 60 i 144 aktualizacjach na sekundę. Obejmuje zatrzymanie i powrót po odwróceniu wzroku, ponowne rozwarcie drzwi w 91, czas jazdy w 94, pauzę, pomyłkę piętra i wczesny odjazd.

**Hotel → Sprawdź spotkania z Pająkiem** symuluje 44 próby przy trzech częstotliwościach aktualizacji. [Lista kontroli w Play](Rozwoj.md#przed-kolejnym-wydaniem) obejmuje też wygląd sceny, sterowanie, dźwięk i wydajność.

**Hotel → Sprawdź scenę windy** sprawdza powiązania, shadery, postacie i rozkład jazdy. **Hotel → Sprawdź animacje szkieletowe** kontroluje wejście, wyjście i gesty na szkieletach. **Hotel → Sprawdź scenariusze panelu testowego** sprawdza też serię kursów tylko z Marianem, przerwy między zdarzeniami i próby 30–37 przy 24, 60 i 144 FPS, również po pomyłce piętra. **Hotel → Sprawdź zdarzenia w korytarzu** kontroluje przebieg prób 28 i 29. W Play sprawdź gest prawej dłoni przy aparacie, głos przy głowie i zgodność odbicia.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.
