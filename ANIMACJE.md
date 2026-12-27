# Zmiennik — ruch postaci i spotkania

**Do sprawdzenia w Unity 6** · Ruch modeli przeliczono w Blenderze 4.3.2, a logikę spotkań przetestowano poza edytorem. Import w Unity, widok z kamery operatora, światło i dźwięk w trybie Play wymagają jeszcze oceny. [Instrukcja uruchomienia gry](Horror/README.md).

## Co jest zapisane w repozytorium

| Postać | Źródło i odtwarzanie |
| --- | --- |
| [Helena](Horror/Assets/Resources/Helena/Helena.fbx) | 30 800 trójkątów. Wchodzi, obraca się, spokojnie oddycha i wychodzi. |
| [Uśmiech](Horror/Assets/Resources/Helena/Usmiech.fbx) | 22 612 trójkątów. W lustrze zmienia postawę, przenosi ciężar na prawą stopę i robi krok lewą. |
| [Zszyty](Horror/Assets/Resources/Monsters/Zszyty.fbx) | 17 kości i dwa klipy Legacy, po 97 próbek przy 60 kl./s. Głowa skręca w stronę windy niezależnie od kierunku biegu. |
| [Długoręki Zmiennik](Horror/Assets/Resources/Runner/Bellhop.fbx) | 56 kości, oryginalny bieg w miejscu `Running` w trybie Legacy, 39 klatek przy 60 kl./s. [BellhopModel](Horror/Assets/Code/BellhopModel.cs) wyznacza rozmiar i kierunek z pozy wiązania szkieletu, następnie łączy bieg z przygotowaniem i sięgnięciem do kabiny. |
| [Pielęgniarka](Horror/Assets/Resources/Monsters/Pielegniarka.fbx) | 89 kości w FBX, 87 ścieżek obrotu w [PielegniarkaRuch.bytes](Horror/Assets/Resources/Monsters/PielegniarkaRuch.bytes). Nierówne obciążenie nóg, przechył głowy, dłoń przy twarzy, przyspieszenie i zamach. |
| [Pajęczak](Horror/Assets/Resources/Monsters/Pajeczak.fbx) | 52 kości w FBX i w [PajeczakRuch.bytes](Horror/Assets/Resources/Monsters/PajeczakRuch.bytes). Niskie podejście w dwóch zrywach i wyrzut tułowia. [SpiderLimbs](Horror/Assets/Code/SpiderLimbs.cs) dodaje 24 kości do kopii siatki w pamięci. Wszystkie 12 odnóży zgina się niezależnie. |
| [Zjawa za ramieniem](Horror/Assets/Resources/Porter/PorterMesh.bytes) | [PorterModel](Horror/Assets/Code/PorterModel.cs) przypisuje wagi i tworzy w grze szkielet z dziewięcioma węzłami. Postać podnosi głowę, dociska dłoń do tafli lub odpowiada pukaniem. |
| [Biznesmen](Horror/Assets/Resources/Guests/BiznesmenRuch.fbx) | 7823 trójkąty. Wchodzi, staje obok lustra, sprawdza godzinę i wychodzi za prawą framugę. |
| [Odbicie biznesmena](Horror/Assets/Resources/Guests/BiznesmenDemon.fbx) | 19 887 trójkątów. Wspólny ruch 52 kości, osobna geometria oczu, paszczy i pazurów oraz [tekstura 2048 × 2048](Horror/Assets/Resources/Guests/BiznesmenDemon_Kolor.png). |
| [Operator](Horror/Assets/Resources/Operator) | Oddzielne siatki głowy i tułowia obracają się zgodnie z kamerą. Głowę widać tylko w lustrze. |

## Biznesmen

[BusinessCue](Horror/Assets/Code/BusinessCue.cs) zaczyna kurs po otwarciu drzwi na parterze. Na 4. piętrze wstrzymuje zdarzenie w korytarzu do końca wyjścia. Podczas każdego przejścia przez próg zapamiętuje ostatni wybrany cel. [BusinessPassenger](Horror/Assets/Code/BusinessPassenger.cs) odtwarza równocześnie postać w kabinie (warstwa 10) i demona (9). Dźwięki kroków i cień mają jedno źródło.

- `Wejscie` i `Wyjscie` trwają po 4,4 s przy 30 kl./s. Dziesięć kontaktów stóp wypada od klatki 14 do 131 co 13 klatek. Trasa jest zapisana względem początku kabiny. Punkt postoju ma współrzędne X = 0,89 m, Z = 0,19 m i obrót 173°.
- `Chod` to osobna pętla dwóch kroków w miejscu, 26/30 s na metr. `Stoi` i `Zegarek` są pozami odniesienia. `WatchGesture` steruje przejściem między nimi. Podczas gestu człowiek spogląda na nadgarstek, a demon w oczy operatora.
- [BusinessAnomalies](Horror/Assets/Code/BusinessAnomalies.cs) zmienia oczy lub wydłuża kości palców wyłącznie w odbiciu. Kierunek spojrzenia i położenie tafli decydują o tym, kiedy efekt narasta. **T** pozwala najpierw opuścić dłoń, potem uruchamia zegarek. Dla mrugania człowieka zachowaj **Read/Write Enabled** w imporcie `BiznesmenRuch.fbx`. `BusinessBlink` dodaje ruch powiek na kopii siatki w pamięci. Przy braku dostępu do wierzchołków pomija ten efekt.

[Generator modelu](Modele/Animacje/biznesmen.py) i [ruchu](Modele/Animacje/biznesmen_ruch.py) czytają [oryginał](Horror/Assets/Resources/Guests/Biznesmen.fbx) oraz jego teksturę JPG. Uruchom z katalogu repozytorium z pobranymi `Horror` i `Modele/Animacje`. W Unity zachowaj Legacy, hierarchię i znaczniki `Sole`, `Forward` i `Vertical`.

```sh
blender -b -t 6 --python-exit-code 1 -P Modele/Animacje/biznesmen.py
```

## Helena

[HelenaCue](Horror/Assets/Code/HelenaCue.cs) rezerwuje lustro przy wyborze **3** na parterze. Wsiadanie trwa 3,6 s. Pełny kurs powrotny daje czas na krok po 3,5 s obserwacji. Wybranie celu w trakcie wsiadania lub wysiadania ustawia kolejkę. `LiftMotion.CloseAtStop()` po wyjściu zamyka drzwi bez zmiany wysokości. Przy stanie `Closed` można wybrać inny przystanek lub ponownie otworzyć parter.

[HelenaPassenger](Horror/Assets/Code/HelenaPassenger.cs) odtwarza `Wejscie`, `Postoj` i `Wyjscie` na dwóch kopiach szkieletu pasażerki. Warstwa 10 jest widoczna w kabinie, a 9 w lustrze. [Shader odbicia](Horror/Assets/Resources/Helena/Odbicie.shader) śledzi oczy, zmienia kolor skóry i przełącza piksele między modelami. W lustrze `Krok` przechodzi w `Spojrzenie`. Głowa celuje w obraz kamery za taflą. Ostatnia sekunda klipu wyjścia biegnie podczas zamykania drzwi.

Przy kolejnych rezerwacjach [warianty](Horror/README.md#helena) zmieniają się cyklicznie. `Held` wstrzymuje otwieranie przez 5 s przy pukaniu. [Wizjer](Horror/Assets/Resources/Helena/Wizjer.shader) pokazuje Helenę za zamkniętymi drzwiami tylko w odbiciu. [HelenaArm](Horror/Assets/Code/HelenaArm.cs) prowadzi dłoń do drzwi w rytmie stuknięć i steruje wydłużeniem ręki w ostatnim wariancie. W „Dwóch na raz” odrębne klipy `Razem` prowadzą pasażerkę i demona różnymi ścieżkami w ciągu 3,6 s. Odmowa zapisuje powrót samego odbicia przy kolejnym kursie 0 → 3. W „Odbicie zostaje” faza `Remnant` utrzymuje demona po zamknięciu drzwi aż do przyjazdu na inne piętro.

Zachowaj import Legacy, hierarchię i znaczniki `Sole`, `Vertical`, `Forward`. Do każdej z 52-kościowych postaci generator dodaje trzy znaczniki przy głowie. Względem kości `EyeCentre`, `EyeAxis` i `EyeUp` shader ustawia maskę oczu w metrach. Trasę zapisano w ruchu bioder przy 30 kl./s.

Aby przeliczyć animacje z [oryginałów](Modele/Meshy/Helena), uruchom [generator](Modele/Animacje/helena.py) w Blenderze 4.3.2. Przy częściowym pobraniu repozytorium dołącz `Modele/Animacje` i `Modele/Meshy/Helena`. Argument `-- Helena` lub `-- Usmiech` ogranicza eksport do jednej wersji.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/helena.py
```

## Przebieg między pokojami

[RoomPassageCue](Horror/Assets/Code/RoomPassageCue.cs) czeka na powrót na parter i 0,58 s patrzenia w korytarz. Po odgłosie klamki otwierają się pierwsze drzwi. Zszyty rusza w 0,80 s i przebiega 6,56 m w 1,60 s. Druga klamka odzywa się w 0,91 s. Drugie drzwi zatrzaskują się w 2,64 s, pierwsze powoli wracają do ościeżnicy. Odjazd przerywa scenę i przywraca stan początkowy.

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

W Play naciśnij **K**, aby wybrać zdarzenie bez poprzednich przejazdów. [Konsola](Horror/Assets/Code/AdminConsole.cs) korzysta z [tych samych zegarów ruchu](Horror/Assets/Code/TestEvent.cs) co zwykła zmiana. Przełącz test podczas ruchu, pukania i czekania na decyzję. Upewnij się, że światła, drzwi i odgłosy poprzedniej próby wróciły do stanu początkowego.

Otwórz [Winda.unity](Horror/Assets/Scenes/Winda.unity). Poza trybem Play uruchom **Hotel → Sprawdź scenę windy**. Zawiera test przebiegu zdarzeń przy 24, 60 i 144 FPS oraz [sprawdzenie importowanych modeli](Horror/Assets/Code/MotionProbe.cs). Sam test modeli uruchomisz przez **Hotel → Sprawdź animacje szkieletowe**. Mierzy wysokość, zakres kroku, odchylenie od osi, drogę pary i zmianę położenia wierzchołków podczas ataku.

| Próba w Play | Co obserwować z kamery operatora |
| --- | --- |
| **K** → Wsiadanie i wyjście. Potem Nie mruga, Za dużo palców, Zegarek | Porównaj rytm kroków i obie twarze. Po ok. 3,5 s obserwacji sprawdź czarne oczy lub uniesioną dłoń. W trybie zegarka porównaj kierunki spojrzenia. |
| **K** → Pukanie z drugiej strony, potem Dwie na raz | Przed otwarciem drzwi sprawdź pukanie i pusty korytarz. Przy podwójnej postaci sprawdź **E**, powtórz przez **Backspace**, wybierz **Q**, następnie **0 → 3** i **F**. |
| **K** → Odbicie zostaje, potem Nie ta ręka | Po wyjściu kobiety jedź na 1. piętro. Demon powinien zostać aż do przyjazdu. W kolejnym teście porównaj długość, ruch i powrót ręki po **F** i **R**. |
| Parter po wejściu biznesmena, dwa razy **B** z przerwą 4 s. Potem kurs na piętro i powrót na **0**. | Zobacz, czy skrzydła otwierają się przed biegiem, czy w obu kierunkach głowa obraca się ku windzie i czy słychać sześć kroków oraz trzask po drugiej stronie. Przerwij odjazdem i sprawdź drzwi, światła i dźwięk. |
| Parter, **G**, następnie piętro **1** | Krótki i długi rozbieg środkiem drzwi. Zmiennik przyspiesza, pracuje ramionami i pochyla się przy framudze. Porównaj kontakt stóp z cieniem i odgłosem butów. |
| Piętro **2**, sekunda obserwacji, **F**, po kroku **R**. Odjedź i wróć. | Obie postacie muszą odegrać obie role. Po powrocie wzroku zobaczysz podejście od końca korytarza do progu. Sprawdź dłonie, kolana, dół sukienki i odnóża przy framudze. Powtórz, patrząc tylko w korytarz około 6 s. |
| **0 → 3**. Wybierz **0** podczas wsiadania. Wciśnij **F**, po 2 s **R**. Powtórz spojrzenie bez przerwy na postoju podczas kolejnego kursu. | Sprawdź kontakt stóp z progiem, narastanie przemiany, reset, pojedynczy krok po 3,5 s oraz różnicę między twarzami. Ostatnie spojrzenie powinno być widoczne w lustrze podczas zamykania drzwi na parterze. |
| Kurs z **1**, **2** lub **4** na **3** bez Heleny, po stuknięciach **F**. Przy powtórce po zauważeniu twarzy użyj **R**, potem **F**. | Puste odbicie poprzedza zbliżenie. Sprawdź kontakt dłoni ze szkłem i rytm trzech stuknięć podczas drugiego finału. Zjawa ma być widoczna wyłącznie w odbiciu. |
| Piętro **4**, dwa razy popatrz na postać, naciśnij **F**, po kroku **R**. | Jeden krok na każde odwrócenie wzroku. Przy progu patrz dalej na postać. W drugim przejściu po pół sekundy naciśnij **F** i sprawdź, czy Zmiennik pojawia się za plecami w odbiciu. |
| Spokojny postój, **T**. Przerwij wybrane spotkanie odjazdem. | Sprawdź zegarek i spojrzenie biznesmena, zniknięcie potworów, wyciszenie dźwięków, powrót lamp do stanu początkowego i ponowny przyjazd. |
