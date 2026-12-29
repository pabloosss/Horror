# Zmiennik — ruch postaci i spotkania

**Do sprawdzenia w Unity 6** · Ruch modeli przeliczono w Blenderze 4.3.2, a logikę spotkań przetestowano poza edytorem. Import w Unity, widok z kamery operatora, światło i dźwięk w trybie Play wymagają jeszcze oceny. [Instrukcja uruchomienia gry](Horror/README.md).

## Marian i Negatyw

[Zwykły pasażer i jego spaczona wersja](Horror/Assets/Resources/Marian) korzystają z jednego zegara w [MarianPassenger](Horror/Assets/Code/MarianPassenger.cs). Porównaj **K → 24 Marian** z **K → 23 Marian — Negatyw**. Pasażer wsiada na parterze i prosi o piętro 2. W drugim teście aparat i ręce poruszają się równocześnie, ale **F** pokazuje zmienioną twarz i dłonie. **R** przywraca widok kabiny. [Podgląd całych postaci](Modele/Meshy/Marian/Podglad.jpg) i zbliżenie poniżej powstały po ponownym wczytaniu obu FBX w Blenderze.

![Twarze Mariana i Negatywu w tej samej klatce postoju](Modele/Meshy/Marian/Twarze.jpg)

Każda postać ma 1,75 m w pozie T i 40 644 trójkąty. [Wspólny szkielet źródłowy](Modele/README.md#marian-i-negatyw) ma 56 kości. Eksport dodaje do głowy trzy znaczniki oczu, a do sceny znaczniki `Sole`, `Vertical` oraz `Forward`. Obie wersje korzystają z identycznego ruchu w 30 kl./s.

| Klip Legacy | Czas | Zastosowanie |
| --- | --- | --- |
| `Wejscie` | 5,07 s | Przejście z korytarza do miejsca przy lustrze i obrót |
| `Postoj` | 6 s | Pętla oddechu, spojrzenie na wskaźnik pięter, potem na aparat |
| `Wyjscie` | 5,07 s | Obrót w stronę drzwi i przejście na korytarz |
| `Chod` | 1 s | Pętla dwóch kroków w miejscu, do użycia przy prędkości 1 m/s |

W Unity zachowaj pliki `.meta` i hierarchię. Import materiałów jest wyłączony tak jak u Heleny. Przy tworzeniu postaci skrypt przypisuje do materiału teksturę `Marian/Marian_Kolor` lub `Marian/Negatyw_Kolor` o wymiarach 2048 × 2048. Trzy klipy kursu mają trasę zapisaną w biodrach w układzie kabiny. Na postoju środek rozstawu stóp wypada przy X = 0,80 m i Z = 0,19 m, z obrotem 173°. W zwykłym kursie obie kamery widzą człowieka. W wariancie `Negative` warstwa 10 pokazuje człowieka w kabinie, a 9 pokazuje Negatyw w lustrze. W obu widokach ten sam klip ma ten sam czas. Tylko człowiek mówi i wydaje dźwięk kroków. Sprawdź w trybie Play ustawienie przy lustrze oraz przejście przez drzwi z kamery operatora.

Z katalogu głównego repozytorium uruchom w Blenderze 4.3.2 poniższe polecenia. Pierwsze odbudowuje oba modele i tekstury z lokalnych źródeł. Drugie można uruchomić osobno, żeby sprawdzić gotowe FBX, wagi kości, kontakt stóp z podłożem, przejścia i synchronizację.

```bash
blender -b --factory-startup --python-exit-code 1 -t 4 -P Modele/Animacje/marian.py
blender -b --factory-startup --python-exit-code 1 -t 4 -P Modele/Animacje/marian_test.py
```

## Nasłuchujący

W korytarzu za biznesmenem stoi Nasłuchujący. Gdy pasażer pierwszy raz prosi o piętro, potwór przechyla głowę, ugina kolana i rusza w stronę gracza. Włącz **K → 17 Nasłuchujący** i poczekaj z wyborem piętra do końca szarży. Powtórz przez **Backspace**, a następnie zamknij drzwi podczas biegu, wybierając **4**.

![Cztery pozy z trzech klipów po ponownym imporcie FBX do Blendera](Modele/Meshy/Nasluchujacy/Podglad.jpg)

[Oryginalny model Meshy](Modele/Meshy/Nasluchujacy/Nasluchujacy.fbx) ma 59 kości i osadzoną teksturę. [Generator](Modele/Animacje/nasluchujacy.py) dopasowuje siłę wpływu kości przy palcach i rękawach, ustawia wysokość w pozie T na 1,96 m i zapisuje pozycje kości w 30 kl./s. W Blenderze 4.3.2 uruchom z katalogu repozytorium polecenie

```bash
blender -b --factory-startup --python-exit-code 1 -t 4 -P Modele/Animacje/nasluchujacy.py
```

W [katalogu gry](Horror/Assets/Resources/Monsters) zachowaj oba pliki `.meta`, import Legacy i znaczniki `Sole`, `Vertical` oraz `Forward`. [ListenerModel](Horror/Assets/Code/ListenerModel.cs) używa ich do ustawienia stóp, skali i kierunku względem kabiny.

| Klip | Czas | Ruch |
| --- | --- | --- |
| Nasluch | 4,4 s | Oddech i powolne kołysanie w czasie wsiadania biznesmena |
| Reakcja | 1 s | Szybkie przechylenie głowy po pierwszej prośbie o piętro i ugięcie kolan |
| Szarza | 1,8 s | Pięć kontaktów stóp z podłożem, wyhamowanie przed kabiną i wyciągnięcie dłoni |
| Podejscie | 2,4 s | Cztery nierówne kroki, pochylenie głowy nad progiem i podniesienie ręki do pukania |

[ListenerCue](Horror/Assets/Code/ListenerCue.cs) reaguje na pierwszą prośbę pasażera, również przy samych napisach. Przypomnienia po błędnym przystanku nie powtarzają szarży. Dźwięki kroków odpowiadają klatkom 8, 15, 22, 30 i 39. Po 0,9 s biegu postać może przekroczyć próg tylko przy rozwarciu drzwi powyżej 82%. W przeciwnym razie gaśnie światło w korytarzu i postać znika przed zetknięciem ze skrzydłem drzwi.

Po ponownym imporcie [FBX z gry](Horror/Assets/Resources/Monsters/Nasluchujacy.fbx) do Blendera porównano pozycje wszystkich wierzchołków na łączeniach klipów. Różnica nie przekroczyła 0,01 mm. Głowa obraca się o 58° względem pozy początkowej. Biodra pokonują 2,67 m w osi biegu. Nie przesuwaj dodatkowo rodzica w Unity.

### Echo przycisków

[ButtonEchoCue](Horror/Assets/Code/ButtonEchoCue.cs) odmierza 5 s na decyzję. Pierwsze naciśnięcie uruchamia klip `Podejscie`. Kroki wypadają w klatkach 18, 31, 51 i 65. W odpowiedzi na każdy [klik przycisku](Horror/Assets/Resources/Audio/button.ogg) postać po 2,68 s [puka w blachę](Horror/Assets/Resources/Audio/door_tap.ogg). W tej samej chwili zapala się przycisk i drgają drzwi. Zegar zbiera maksymalnie pięć naciśnięć, co najmniej 0,16 s od siebie. Podczas pauzy nie rejestruje wejścia ani nie odmierza czasu.

W tym zdarzeniu oba komplety drzwi poruszają się razem. `LiftMotion.EchoPlaying` utrzymuje postój, aż szczelina się zamknie. [ListenerModel.AtDoor](Horror/Assets/Code/ListenerModel.cs) ustawia trasę na linii wzroku operatora i po próbkowaniu klipu obraca prawe przedramię do każdego uderzenia. Przy zmianie położenia drzwi sprawdź pozycję ucha i dłoni przez **Hotel → Sprawdź animacje szkieletowe**.

## Co jest zapisane w repozytorium

| Postać | Źródło i odtwarzanie |
| --- | --- |
| [Helena](Horror/Assets/Resources/Helena/Helena.fbx) | 30 800 trójkątów. Wchodzi, obraca się, spokojnie oddycha i wychodzi. |
| [Uśmiech](Horror/Assets/Resources/Helena/Usmiech.fbx) | 22 612 trójkątów. W lustrze zmienia postawę, przenosi ciężar na prawą stopę i robi krok lewą. |
| [Nasłuchujący](Horror/Assets/Resources/Monsters/Nasluchujacy.fbx) | 31 227 trójkątów, 59 kości, cztery klipy Legacy i [tekstura 2048 × 2048](Horror/Assets/Resources/Monsters/Nasluchujacy_Kolor.png). |
| [Zszyty](Horror/Assets/Resources/Monsters/Zszyty.fbx) | 17 kości i dwa klipy Legacy, po 97 próbek przy 60 kl./s. Głowa skręca w stronę windy niezależnie od kierunku biegu. |
| [Długoręki Zmiennik](Horror/Assets/Resources/Runner/Bellhop.fbx) | 56 kości, oryginalny bieg w miejscu `Running` w trybie Legacy, 39 klatek przy 60 kl./s. [BellhopModel](Horror/Assets/Code/BellhopModel.cs) wyznacza rozmiar i kierunek z pozy wiązania szkieletu, następnie łączy bieg z przygotowaniem i sięgnięciem do kabiny. |
| [Pielęgniarka](Horror/Assets/Resources/Monsters/Pielegniarka.fbx) | 89 kości w FBX, 87 ścieżek obrotu w [PielegniarkaRuch.bytes](Horror/Assets/Resources/Monsters/PielegniarkaRuch.bytes). Nierówne obciążenie nóg, przechył głowy, dłoń przy twarzy, przyspieszenie i zamach. |
| [Pajęczak](Horror/Assets/Resources/Monsters/Pajeczak.fbx) | 52 kości w FBX i w [PajeczakRuch.bytes](Horror/Assets/Resources/Monsters/PajeczakRuch.bytes). Niskie podejście w dwóch zrywach i wyrzut tułowia. [SpiderLimbs](Horror/Assets/Code/SpiderLimbs.cs) dodaje 24 kości do kopii siatki w pamięci. Wszystkie 12 odnóży zgina się niezależnie. |
| [Zjawa za ramieniem](Horror/Assets/Resources/Porter/PorterMesh.bytes) | [PorterModel](Horror/Assets/Code/PorterModel.cs) przypisuje wagi i tworzy w grze szkielet z dziewięcioma węzłami. Postać podnosi głowę, dociska dłoń do tafli lub odpowiada pukaniem. |
| [Biznesmen](Horror/Assets/Resources/Guests/BiznesmenRuch.fbx) | 7823 trójkąty. Wchodzi, staje obok lustra, sprawdza godzinę i wychodzi za prawą framugę. |
| [Odbicie biznesmena](Horror/Assets/Resources/Guests/BiznesmenDemon.fbx) | 19 887 trójkątów. Wspólny ruch 52 kości, osobna geometria oczu, paszczy i pazurów oraz [tekstura 2048 × 2048](Horror/Assets/Resources/Guests/BiznesmenDemon_Kolor.png). |
| [Marian i Negatyw](Horror/Assets/Resources/Marian) | Po 40 644 trójkąty, 59 kości i znaczników, cztery klipy Legacy i osobna tekstura 2048 × 2048. |
| [Operator](Horror/Assets/Resources/Operator) | Oddzielne siatki głowy i tułowia obracają się zgodnie z kamerą. Głowę widać tylko w lustrze. |

## Nocna zmiana

[NightShift](Horror/Assets/Code/NightShift.cs) zaczyna od spokojnego kursu z biznesmenem na parterze. Pasażer wsiada sam. Kiedy zajmie miejsce, [na ekranie pojawia się prośba o piętro](Horror/Assets/Code/RidePrompt.cs). Na błędnym przystanku gość zostaje w kabinie i przypomina cel. Na właściwym dziękuje i wysiada.

Po wyjściu i zamknięciu drzwi [PassengerRoster](Horror/Assets/Code/PassengerRoster.cs) zapamiętuje piętro gościa oraz wyznacza godzinę jego kolejnego wezwania. Następne wezwanie tej osoby przychodzi z tego samego piętra. [Zasady losowania](Horror/README.md#nocna-zmiana) zostawiają 3–6 spokojnych kursów pomiędzy anomaliami. Przy błędnym wyborze pasażer ponawia prośbę tylko raz na przystanku. Podczas dodatkowego postoju nie powtarza jej wcale.

W trakcie zwykłego kursu `BusinessPassenger` nakłada na pozę oddech, przeniesienie ciężaru, skinienie i spojrzenie na operatora. W `LateWatch` drugi ludzki szkielet odtwarza gest z opóźnieniem 0,88 s. `HelenaPassenger` dodaje skinienie, rzut oka na numer lub panel i reakcję na ruch windy. W `LateExit` kopia w lustrze rusza 0,95 s po Helenie. Kroki słychać tylko przy rzeczywistej postaci.

Na spokojnym kursie obie kamery widzą ten sam model i cień na warstwie 0. Gdy odbicie ma zachowywać się inaczej, postać w kabinie trafia na warstwę 10, a jej odbicie na 9.

## Biznesmen

[BusinessCue](Horror/Assets/Code/BusinessCue.cs) steruje wejściem, postojem i wyjściem na wskazanym piętrze. W wariancie z demonem [BusinessPassenger](Horror/Assets/Code/BusinessPassenger.cs) prowadzi oba modele w tym samym rytmie od wejścia do wyjścia. Dźwięki kroków i cień mają jedno źródło. Stałą trasę **0 → 4** uruchomisz przez **K → Wsiadanie i wyjście**.

- `Wejscie` i `Wyjscie` trwają po 4,4 s przy 30 kl./s. Dziesięć kontaktów stóp wypada od klatki 14 do 131 co 13 klatek. Trasa jest zapisana względem początku kabiny. Punkt postoju ma współrzędne X = 0,89 m, Z = 0,19 m i obrót 173°.
- `Chod` to osobna pętla dwóch kroków w miejscu, 26/30 s na metr. `Stoi` i `Zegarek` są pozami odniesienia. `WatchGesture` steruje przejściem między nimi. Podczas gestu człowiek spogląda na nadgarstek, a demon w oczy operatora.
- [BusinessAnomalies](Horror/Assets/Code/BusinessAnomalies.cs) zmienia oczy lub wydłuża kości palców wyłącznie w odbiciu. Kierunek spojrzenia i położenie tafli decydują o tym, kiedy efekt narasta. **T** pozwala najpierw opuścić dłoń, potem uruchamia zegarek. Dla mrugania człowieka zachowaj **Read/Write Enabled** w imporcie `BiznesmenRuch.fbx`. `BusinessBlink` dodaje ruch powiek na kopii siatki w pamięci. Przy braku dostępu do wierzchołków pomija ten efekt.

[Generator modelu](Modele/Animacje/biznesmen.py) i [ruchu](Modele/Animacje/biznesmen_ruch.py) czytają [oryginał](Horror/Assets/Resources/Guests/Biznesmen.fbx) oraz jego teksturę JPG. Uruchom z katalogu repozytorium z pobranymi `Horror` i `Modele/Animacje`. W Unity zachowaj Legacy, hierarchię i znaczniki `Sole`, `Forward` i `Vertical`.

```sh
blender -b -t 6 --python-exit-code 1 -P Modele/Animacje/biznesmen.py
```

## Helena

[HelenaCue](Horror/Assets/Code/HelenaCue.cs) rozpoczyna wsiadanie po pełnym otwarciu drzwi. Trwa ono 3,6 s. Gdy Helena wysiada na swoim piętrze, po 3,6 s `LiftMotion.CloseAtStop()` zaczyna zamykać drzwi. W tym czasie odtwarzana jest ostatnia sekunda klipu. Trasę **3 → 0** z przemianą po dłuższym spojrzeniu uruchomisz przez **K → Pierwsze spojrzenie**.

[HelenaPassenger](Horror/Assets/Code/HelenaPassenger.cs) odtwarza `Wejscie`, `Postoj` i `Wyjscie`. Przy przemianie [shader odbicia](Horror/Assets/Resources/Helena/Odbicie.shader) śledzi oczy, zmienia kolor skóry i przełącza piksele między modelami. W lustrze `Krok` przechodzi w `Spojrzenie`. Głowa celuje w obraz kamery za taflą.

[Warianty Heleny](Horror/README.md#helena) mają osobne ustawienia w konsoli.

- **Pukanie z drugiej strony**. Stan `Held` wstrzymuje otwieranie przez 5 s. [Wizjer](Horror/Assets/Resources/Helena/Wizjer.shader) pokazuje Helenę za drzwiami tylko w odbiciu. [HelenaArm](Horror/Assets/Code/HelenaArm.cs) prowadzi dłoń do drzwi w rytmie stuknięć. Ten sam skrypt wydłuża rękę w wariancie **Nie ta ręka**.
- **Dwie na raz**. W tej próbie pod **K** klipy `Razem` prowadzą pasażerkę i demona różnymi ścieżkami w ciągu 3,6 s. Można jej też odmówić i przy kolejnym kursie **0 → 3** zobaczyć samo odbicie.
- **Odbicie zostaje**. Podczas zwykłej zmiany odbicie oddziela się od Heleny dopiero przy wysiadaniu. Faza `Remnant` utrzymuje demona aż do przyjazdu na inne piętro.

Zachowaj import Legacy, hierarchię i znaczniki `Sole`, `Vertical`, `Forward`. Do każdej z 52-kościowych postaci generator dodaje trzy znaczniki przy głowie. Względem kości `EyeCentre`, `EyeAxis` i `EyeUp` shader ustawia maskę oczu w metrach. Trasę zapisano w ruchu bioder przy 30 kl./s.

Aby przeliczyć animacje z [oryginałów](Modele/Meshy/Helena), uruchom [generator](Modele/Animacje/helena.py) w Blenderze 4.3.2. Przy częściowym pobraniu repozytorium dołącz `Modele/Animacje` i `Modele/Meshy/Helena`. Argument `-- Helena` lub `-- Usmiech` ogranicza eksport do jednej wersji.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/helena.py
```

## Przebieg między pokojami

[RoomPassageCue](Horror/Assets/Code/RoomPassageCue.cs) po wylosowaniu tego zdarzenia na parterze czeka na 0,58 s patrzenia w korytarz. Po odgłosie klamki otwierają się pierwsze drzwi. Zszyty rusza w 0,80 s i przebiega 6,56 m w 1,60 s. Druga klamka odzywa się w 0,91 s. Drugie drzwi zatrzaskują się w 2,64 s, pierwsze powoli wracają do ościeżnicy. Odjazd przerywa scenę i przywraca stan początkowy.

- Oś ruchu w lokalnych współrzędnych korytarza biegnie od X = −3,48 m do X = 3,08 m przy Z = 4,40 m. Lewy i prawy zawias obracają się odpowiednio o −90° i +90°. [RoomPassage](Horror/Assets/Code/RoomPassage.cs) synchronizuje drzwi, światła i dźwięk. Położenie źródła kroków zmienia się razem z postacią.
- [RoomRunner](Horror/Assets/Code/RoomRunner.cs) używa klipów `Do02` i `Do01` zapisanych w miejscu. Pozycję i orientację ustala na podstawie stałych znaczników `Sole`, `Forward` i `Vertical`. Przy imporcie zachowaj **Legacy**, **Import Animation** i hierarchię. Odstęp między krokami wynosi 0,30 s.
- [Generator szkieletu i wag](Modele/Animacje/zszyty.py) czyta [źródłowy ZIP](Modele/Meshy/Zszyty/Zszyty.zip). [Generator ruchu](Modele/Animacje/przebieg.py) oblicza pracę nóg, bioder i ramion. Podczas mijania windy głowa odwraca się do 80°. Przy częściowym pobraniu repozytorium dołącz źródła poleceniem `git sparse-checkout add Modele/Animacje Modele/Meshy/Zszyty`. Uruchom eksport z katalogu głównego repozytorium.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/zszyty.py
```

Dodatkowy argument `-- /pełna/ścieżka/Zszyty_Bieg.fbx` zapisze też osobny FBX z osadzoną teksturą. W grze wystarcza wersja z teksturą JPG obok pliku modelu.

### Kierunek i skala Zmiennika

Pierwsza klatka biegu ma wysuniętą nogę. Obliczanie rozmiaru i kierunku z rozstawu kostek w tej klatce mogło zmniejszyć model do około 62% zakładanej wielkości i odchylić go o około 59°. Teraz kod odtwarza pozycje spoczynkowe z macierzy wiązania, mierzy pion od kostek do głowy i ustawia przód ciała według palców obu stóp. Wzrost w wyproście to 2,14 m, oś drzwi ma lokalnie X = −0,22 m. Zmiennik ugina nogi i pochyla się przy progu.

[Bieg](Horror/Assets/Code/CorridorCue.cs) jest próbkowany według przebytej drogi. Przy zmianie rozmiaru sprawdź też długość kroku i momenty kontaktu stóp. W imporcie zachowaj **Legacy**, **Import Animation** i **Read/Write Enabled**. Automatyczne odtwarzanie jest wyłączone, bo klip próbkuje kod.

## Odtworzenie klipów

W [źródłowych FBX](Modele/Meshy) pielęgniarki i pajęczaka jest tylko poza `rest`. Gra ma gotowe dane ruchu obok modeli w [Resources/Monsters](Horror/Assets/Resources/Monsters). Do zmiany momentu rozpoczęcia spotkania wystarczy edycja kodu. Przy zmianie ruchu jednej postaci edytuj [bake.py](Modele/Animacje/bake.py) i uruchom z katalogu głównego repozytorium w Blenderze 4.3.2 tylko jej eksport.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/bake.py -- Pielegniarka
```

Zamień `Pielegniarka` na `Pajeczak`, aby przeliczyć pajęczaka. Pominięcie `-- Pielegniarka` przelicza obie postacie. Generator pomija zapis, jeśli wynik jest identyczny. Przy częściowym pobraniu repozytorium dołącz skrypty raz poleceniem `git sparse-checkout add Modele/Animacje`.

Każda postać ma osobny plik `*Ruch.bytes` w formacie `ZMK1` z 30 próbkami na sekundę. [SkeletalMotion](Horror/Assets/Code/SkeletalMotion.cs) dopasowuje obroty do osi importowanych kości i interpoluje klatki. [MonsterRig](Horror/Assets/Code/MonsterRig.cs) dodaje przesunięcie wzdłuż korytarza. Zachowaj **Generic**, wyłączone **Optimize Game Objects** i włączone **Read/Write Enabled** pajęczaka. Przy zmianie rytmu popraw również czasy kontaktu stóp w `CorridorCue`.

| Klip | Pielęgniarka | Pajęczak |
| --- | --- | --- |
| Idle | 4 s w pętli, oddech i przenoszenie ciężaru | 4 s w pętli, kołysanie i ruch pazurów |
| Glass | 2 s, głowa i dłoń zbliżają się do twarzy gracza w odbiciu | 2 s, wyprost i sięgnięcie do tafli |
| Approach | 2,4 s, dwa wolne kroki i pięć szybszych | 1,8 s, siedem kontaktów stóp z podłożem |
| Strike | 29/30 s, wykrok i zamach ręką | 29/30 s, przysiad, skok i złożenie środkowych odnóży w drzwiach |

## Testy w Unity

W Play naciśnij **K**, aby wybrać jeden z 22 testów bez czekania na losowanie. [Konsola](Horror/Assets/Code/AdminConsole.cs) korzysta z [tych samych zegarów ruchu](Horror/Assets/Code/TestEvent.cs) co zwykła zmiana. Przełącz test podczas ruchu, pukania i czekania na decyzję. Upewnij się, że światła, drzwi i odgłosy poprzedniej próby wróciły do stanu początkowego.

Otwórz [Winda.unity](Horror/Assets/Scenes/Winda.unity). Poza trybem Play uruchom **Hotel → Sprawdź nocną zmianę**. [CheckShift](Horror/Assets/Editor/LiftChecks.cs) sprawdza m.in. błędne przystanki i moment losowania dla szans 0%, 30% i 100% przy 24, 60 i 144 FPS.

**Hotel → Sprawdź scenę windy** obejmuje też [sprawdzenie importowanych modeli](Horror/Assets/Code/MotionProbe.cs). Sam test modeli uruchomisz przez **Hotel → Sprawdź animacje szkieletowe**. Mierzy wysokość, zakres kroku, odchylenie od osi, drogę pary i zmianę położenia wierzchołków podczas ataku.

| Próba w Play | Co obserwować z kamery operatora |
| --- | --- |
| **K → Nowa zwykła zmiana**. Poczekaj na prośbę, naciśnij **T**, potem wybierz błędne piętro i właściwy cel. | W Windows z polskim głosem sprawdź prośbę, przypomnienie i pożegnanie. Sprawdź, czy biznesmen mruga i zerka na zegarek tak samo w obu widokach. Powinien przypomnieć cel, wysiąść tylko na swoim piętrze i zostawić kabinę pustą do kolejnego wezwania. |
| **K → Wsiadanie i wyjście**. Potem Nie mruga, Za dużo palców, Zegarek | Porównaj rytm kroków i obie twarze. Po ok. 3,5 s obserwacji sprawdź czarne oczy lub uniesioną dłoń. W trybie zegarka porównaj kierunki spojrzenia. |
| **K → 19** i **20** | Porównaj ludzki gest i jego odbicie, stopy w progu przy wyjściu Heleny oraz jeden zestaw odgłosów. |
| **K → 21** i **22**. Wybierz **4**. | Na **2** sprawdź świecący przycisk **4**, brak przypomnienia pasażera i samoczynny odjazd. Powtórz **22** i naciśnij ponownie **4** podczas postoju. Sprawdź zniknięcie postaci i powrót światła. |
| **K → Pukanie z drugiej strony**, potem Dwie na raz | Przed otwarciem drzwi sprawdź pukanie i pusty korytarz. Przy podwójnej postaci sprawdź **E**, powtórz przez **Backspace**, wybierz **Q**, następnie **0 → 3** i **F**. |
| **K → Odbicie zostaje**. Wybierz **0**. Potem sprawdź Nie ta ręka. | Po wyjściu kobiety jedź na 1. piętro. Demon powinien zostać aż do przyjazdu. W kolejnym teście porównaj długość, ruch i powrót ręki po **F** i **R**. |
| **K → Echo przycisków**. Wystukaj **2, 2… 4**, powtórz próbę bez naciskania przycisków. | Porównaj rytm, światła panelu, widok przez szczelinę i piętro docelowe. Włącz pauzę w trakcie, wróć do gry i przerwij próbę przez **Backspace**. Sprawdź też **Hotel → Sprawdź echo przycisków**. |
| **K → 23** i **K → 24** | Przełączaj **F/R** podczas wejścia, prośby i wyjścia. Wybierz 1, zaczekaj na przypomnienie i wybierz 2. Tylko w próbie 23 w lustrze ma być Negatyw. Upewnij się, że obie wersje stawiają stopy w tych samych miejscach. |
| **G** podczas zwykłego kursu | Zobacz trzy portrety, wybierz gościa i wróć przez **Esc**. Sprawdź zatrzymanie czasu i dźwięku oraz wznowienie tej samej animacji. W czasie jazdy na piętra 5–7 obserwuj panel i numery na korytarzu. |
| **K → Nasłuchujący**. Po pełnej próbie wybierz **4** podczas szarży, a potem powtórz z błędnym piętrem. | Sprawdź ruch głowy, pięć kroków, dłoń przy progu, reakcję na zamykanie drzwi i przywrócenie światła. Po pomyłce pasażer powtarza prośbę, ale potwór nie wraca. Zegar zdarzenia sprawdza **Hotel → Sprawdź Nasłuchującego**. |
| **K → Zszyty między pokojami**. Po 4 s naciśnij **B**. | Zobacz, czy skrzydła otwierają się przed biegiem, czy w obu kierunkach głowa obraca się ku windzie i czy słychać sześć kroków oraz trzask po drugiej stronie. Przerwij odjazdem i sprawdź drzwi, światła i dźwięk. |
| **K → Szarża Zmiennika**. Po zakończeniu jedź na parter i naciśnij **G**. | Krótki i długi rozbieg środkiem drzwi. Zmiennik przyspiesza, pracuje ramionami i pochyla się przy framudze. Porównaj kontakt stóp z cieniem i odgłosem butów. |
| **K → Pajęczak w korytarzu**, potem Pielęgniarka w korytarzu. Sekunda obserwacji, **F**, po kroku **R**. | Obie postacie muszą odegrać obie role. Po powrocie wzroku zobaczysz podejście od końca korytarza do progu. Sprawdź dłonie, kolana, dół sukienki i odnóża przy framudze. Powtórz, patrząc tylko w korytarz około 6 s. |
| **K → Pierwsze spojrzenie**. Podczas wsiadania wybierz **0**. Po wejściu naciśnij **F**, po 2 s **R**. Powtórz test przez **Backspace**, patrząc w lustro na postoju. | Sprawdź kontakt stóp z progiem, narastanie przemiany, reset, pojedynczy krok po 3,5 s oraz różnicę między twarzami. Ostatnie spojrzenie powinno być widoczne w lustrze podczas zamykania drzwi na parterze. |
| **K → Zjawa za ramieniem**, potem Trzy stuknięcia w taflę. Po stuknięciach **F**. Gdy zobaczysz twarz, użyj **R**, potem **F**. | Puste odbicie poprzedza zbliżenie. Sprawdź kontakt dłoni ze szkłem i rytm trzech stuknięć podczas drugiego finału. Zjawa ma być widoczna wyłącznie w odbiciu. |
| **K → Zmiennik podchodzi**. Dwa razy popatrz na postać, naciśnij **F**, po kroku **R**. | Jeden krok na każde odwrócenie wzroku. Przy progu patrz dalej na postać. W drugim przejściu po pół sekundy naciśnij **F** i sprawdź, czy Zmiennik pojawia się za plecami w odbiciu. |
| Przerwij spotkanie w korytarzu odjazdem. Wróć przez **K → Nowa zwykła zmiana**. | Sprawdź zniknięcie potworów, wyciszenie dźwięków, powrót lamp do stanu początkowego i zwyczajne odbicie pierwszego pasażera. |
