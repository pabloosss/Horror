# Postacie hotelu

[Start](../README.md) · [Katalog zdarzeń](Zdarzenia.md) · [Animacje i testy](../ANIMACJE.md) · [Źródła modeli](../Modele/README.md) · [Archiwum 01–23](Archiwum.md)

**Domyślnie jeździ tylko Marian.** Podczas jego kursów można spotkać Negatyw, Gościa z ciemności, Pająka i Odnóże. **Pielęgniarka i Pająk są dwoma osobnymi potworami.** Ich wspólne sceny należą do archiwum.

| Dostępność | Postacie | Jak je znaleźć |
| --- | --- | --- |
| Domyślna zmiana | [Operator](#operator), [Marian](#marian) | **24** i próby z Marianem |
| Obecne zdarzenia | [Negatyw](#negatyw), [Gość z ciemności](#gość-z-ciemności), [Pająk](#pająk), [Odnóże](#odnóże) | **27**, **29 i 31**, **40 i 44–86**, **87–95** |
| Dodatkowi pasażerowie | [Helena](#helena), [Biznesmen](#biznesmen) | **00**, **25**, **26** |
| Archiwalne odbicia | [Uśmiech](#uśmiech), [Demon biznesmena](#demon-biznesmena) | [Sceny lustrzane](Archiwum.md) |
| Archiwalne potwory | [Pielęgniarka](#pielęgniarka), [Zmiennik](#zmiennik), [Nasłuchujący](#nasłuchujący), [Zszyty](#zszyty) | [Poprzednie spotkania](Archiwum.md) |

## Pasażerowie

**[Menu → 3 Pasażerowie](README.md#menu)** pozwala wybrać gości na nocną zmianę. **G** otwiera księgę ze wszystkimi kartami i zapiskami operatora. Goście, którzy zostają w pokojach, są wyblakli. **K → Wszystkie próby** pozwala wymusić przejazd. Dawne sceny z potworami pozostają w archiwum.

| Portret | Gość | Pokój i trasa | Zwyczaje |
| --- | --- | --- | --- |
| <img src="Assets/Resources/Ksiega/Marian.jpg" width="72" alt="Marian"> | **Marian** | 2. piętro · **0 → 2 → 7 → 2 → 0** | Odbiera klucze w recepcji. Z góry fotografuje miasto. |
| <img src="Assets/Resources/Ksiega/Helena.jpg" width="72" alt="Helena"> | **Helena** | 3. piętro · odwiedza **0** i **5** | Pyta w recepcji o listy. Na piątym mieszka jej siostra. |
| <img src="Assets/Resources/Ksiega/Biznesmen.jpg" width="72" alt="Biznesmen"> | **Biznesmen** | 4. piętro · odwiedza **0** i **6** | Dzwoni z recepcji. Na szóstym piętrze ma spotkania. |

Przy pełnej obsadzie biznesmen zaczyna na parterze. W księdze widać, z którego piętra wsiądzie kolejna osoba. Gość wraca po wizycie na swoje piętro. [Rozkład i profile gości](Assets/Code/PassengerRoster.cs) są wspólne dla księgi i gry.

### Marian

**72 lata, emerytowany fotograf.** Siwy wąs, bordowa kurtka, aparat na szyi. Obecna postać łączy [model V2](MarianV2.md) z [zachowaniami V3](MarianV3.md). W **24** można obejrzeć zwykły kurs i wymusić pojedyncze gesty. W **27–37** reaguje na anomalie. W spotkaniach z Pająkiem potrafi wskazać zagrożenie, ostrzec operatora, sięgnąć po aparat lub osłonić twarz.

- **Ruch.** Klipy `Wejscie`, `Postoj`, `Wyjscie` i `Chod` uzupełniają [26 gestów oraz 7 postaw](Marian.md#gesty-i-postawy). **K → Gesty** pozwala oddzielnie sprawdzić m.in. wycieranie obiektywu, poprawianie wąsa i pokazanie odbitki.
- **Pamięć.** Marian reaguje na spojrzenie i skinienie głową. Pamięta błędne przystanki, rozpoznaje operatora i może dokończyć opowieść w drodze powrotnej. Zmęczenie oraz jeden z sześciu nastrojów wpływają na gesty i kwestie.
- **Głos.** Pierwsza prośba ma [nagranie](Assets/Resources/Audio/Marian/marian_01.mp3). [Lista 30 kwestii](Marian.md#kwestie-do-elevenlabs) zachowuje numerację nagrań. [Ostrzeżenia przed Pająkiem](Assets/Code/PassengerLines.cs) są osobne.
- **Do sprawdzenia w Play.** Porównaj usta i powieki w kabinie oraz w lustrze przy tej samej kwestii. W **58** Marian powinien wykonać gest pierwszy. W **74** obserwuj jego lewe ramię podczas chwytu i stopy podczas odciągania od windy.

[Model](Assets/Resources/Marian/MarianV2.fbx) · [Zachowanie](Assets/Code/MarianBehaviour.cs) · [Reakcje w kabinie](Assets/Code/MarianScares.cs) · [Reakcje na Pająka](Assets/Code/MarianSpider.cs)

### Helena

**Włącz Helenę w menu · 00 i 25.** Ma ciemne włosy do ramion, sukienkę w drobne kwiaty i wełniany sweter. W **25** prosi na trzecie piętro. Podczas prośby zwraca się do operatora i kiwa głową. Przy ruszaniu zmienia podparcie i zerka na panel lub wskaźnik.

**Ruch.** `Wejscie` trwa 3,6 s, `Postoj` 6 s, a `Wyjscie` 4,6 s. Ostatnia sekunda wyjścia przypada na zamykanie drzwi. Krokowi towarzyszy odgłos obcasa. Dodatkowy klip `Razem` pochodzi ze sceny z Uśmiechem.

**Do sprawdzenia w Play.** Wybierz **25**, zrób błędny przystanek, potem wybierz **3**. Sprawdź ponowienie prośby, rytm obcasów i zwolnienie progu przed zamknięciem drzwi.

[Model](Assets/Resources/Helena/Helena.fbx) · [Karta](Assets/Code/PassengerRoster.cs) · [Animacja](Assets/Code/WalkingGuest.cs) · [Przebieg kursu](Assets/Code/GuestCue.cs)

### Biznesmen

**Włącz biznesmena w menu · 00 i 26.** Rozpoznasz go po garniturze i zegarku. Staje przy lustrze. W **26** prosi na czwarte piętro. Pierwszą prośbę odtwarza z [nagrania](Assets/Resources/Audio/biz_01.mp3).

**Ruch.** `Wejscie` i `Wyjscie` trwają po 4,4 s. Model zawiera też `Chod` oraz pozy `Stoi` i `Zegarek`. Pasażer mruga, oddycha, rozgląda się i sprawdza godzinę. Gest można ponowić klawiszem **T**, gdy poprzedni dobiegł końca.

**Do sprawdzenia w Play.** Naciśnij **T**, po czym wybierz **4**. Obserwuj, czy wzrok trafia na nadgarstek, a ręka opada przed wyjściem. Porównaj oba widoki klawiszami **F** i **R**.

[Model](Assets/Resources/Guests/BiznesmenRuch.fbx) · [Animacja](Assets/Code/BusinessPassenger.cs) · [Zegarek](Assets/Code/WatchGesture.cs)

### Nowy pasażer

Gość, który wchodzi, prosi o piętro, jedzie i wysiada, potrzebuje tylko karty, modelu i zdjęcia. Menu, księga, karta kursu, konsola, rozkład, głos i testy czytają tę samą kartę. Wzorem jest Helena.

1. **Numery.** Dopisz gościa na końcu `GuestId` w [PassengerRoster](Assets/Code/PassengerRoster.cs) i dodaj numer jego próby w [TestEvent](Assets/Code/TestEvent.cs). Dotychczasowe numery i kolejność zostają bez zmian.
2. **Karta.** Skopiuj wpis Heleny w tablicy `Hotel` i wpisz nowe dane.

   | Pola | Znaczenie |
   | --- | --- |
   | `Room`, `Home`, `Visit` | Numer pokoju, piętro pokoju i piętro, które gość odwiedza. Na parter zjeżdża każdy. |
   | `FirstCall`, `RoomMinutes`, `VisitMinutes` | Minuta pierwszego wezwania po 22:00 oraz czas spędzany w pokoju i na wizycie. |
   | `Description`, `Habit`, `Routine` | Teksty do księgi i menu. |
   | `VisitLine`, `Lines`, `Recordings` | Własne kwestie i nagrania. W miejsce `{0}` gra wstawia piętro słowami. Bez własnych kwestii gość korzysta ze wspólnych, a bez nagrań mówi głosem Windows. |
   | `Voice` | Głos żeński lub męski i jego wysokość. |
   | `Walk` | Czas wejścia i wyjścia w sekundach. Trzecia liczba to końcówka wyjścia, w czasie której drzwi już się zamykają. |
   | `Figure` | Model, miejsce w kabinie, rytm i dźwięk kroków. |

3. **Model.** Plik FBX w `Assets/Resources` ma klipy Legacy `Wejscie`, `Postoj` i `Wyjscie`, a obok teksturę o tej samej nazwie z końcówką `_Kolor`. Długość wejścia i wyjścia musi zgadzać się z `Walk`. Gra szuka kości `LeftFoot`, `RightFoot`, `Chest`, `Neck`, `Head` i znaczników `Sole`, `Vertical`, `Forward`, `EyeCentre`, `EyeAxis`, `EyeUp`. [Generator Heleny](../Modele/Animacje/helena.py) pokazuje, jak je dodać.
4. **Zdjęcie.** `Assets/Resources/Ksiega/Imię.jpg`, co najmniej 240 × 300 pikseli. Nazwa pliku jest taka sama jak `Name` na karcie.
5. **Testy.** Dopisz numer próby do [katalogu zdarzeń](Zdarzenia.md) i model do listy `MODELE` w [eksport.py](../Testy/Dane/eksport.py), po czym uruchom ten skrypt w Blenderze. W Unity wybierz **Hotel → Sprawdź scenę windy**, **Sprawdź animacje szkieletowe** i **Sprawdź pasażerów i zapiski**.

Przy nowym gościu działają obrazy i gasnący korytarz. Pozostałe zdarzenia są napisane dla Mariana. Kto ma zachowywać się w całkiem własny sposób, tak jak Marian lub biznesmen, dostaje osobną klasę z [IGuestView](Assets/Code/IGuestView.cs), podłączoną w `LiftStation.Build`.

## Potwory obecnej zmiany

### Negatyw

**27 Migotanie światła.** Spaczony Marian ma popielatą twarz, zapadnięte oczodoły i czarne ślady pod oczami. W lustrze pojawia się w chwili przygasania plafonu. Przy ostatnim przygaszeniu szuka wzroku operatora.

**Ruch.** Drugi egzemplarz modelu Mariana V2 odtwarza tę samą pozę. Kształt `Monster`, tekstura i kierunek spojrzenia zmieniają odbicie. Osobny plik `Negatyw.fbx` pochodzi z pierwszej wersji postaci.

**Do sprawdzenia w Play.** Po wybraniu **2** naciśnij **F**. Przy kolejnych trzaskach sprawdź oczy i rysy. Wróć przez **R**. W kabinie Marian powinien nadal wyglądać jak człowiek.

[Tekstura](Assets/Resources/Marian/MarianV2_Negatyw.png) · [Przemiana](Assets/Code/MarianPassenger.cs) · [Rytm mignięć](Assets/Code/MirrorFlicker.cs)

### Gość z ciemności

**29 Gasnący korytarz · 31 Dodatkowy pasażer.** Sylwetka portiera ma świecące oczy przypominające przyciski góra i dół. W **29** pojawia się w pięciu kolejnych miejscach między końcem korytarza a progiem. W **31** prostuje się za ramieniem Mariana, wysuwa w bok i przechyla głowę wyłącznie w odbiciu.

**Ruch.** Oba zdarzenia korzystają ze wspólnej siatki. Kod ustawia położenie, przechył i blask oczu. Archiwalne sceny **15 i 16** z dłonią na tafli wykorzystywały wcześniejsze sterowanie tą postacią.

**Do sprawdzenia w Play.** W **29** pozwól postaci dojść do drzwi. Powtórz próbę i odjedź po zgaśnięciu pierwszej lampy. W **31** porównaj **F** i **R**. Sprawdź, czy blask oczu znika razem z sylwetką.

[Model portiera](Assets/Resources/Porter/PorterMesh.bytes) · [Ruch i oczy](Assets/Code/HallVisitor.cs) · [Światła i kroki](Assets/Code/DarkHall.cs)

### Pająk

**Naśladowca · 40 i 44–86.** Wysoka postać z odnóżami na grzbiecie potrafi przyjąć postawę pasażera, opaść na czworaki i przejść na sufit. Ma 52 kości, w tym 30 stawów palców. Odnóża grzbietowe poruszają się razem z tułowiem. Za ruch żuchwy i wygląd oczu odpowiada materiał skóry.

W **48** Pająk zastyga pod Twoim spojrzeniem. W **58** naśladuje Mariana, a w **77** powtarza ruchy operatora. W **80** reaguje na ruch kamery. W **86** obserwuje gracza przez cztery kursy. Pamięć zmiany uwzględnia m.in. patrzenie w lustro, pośpiech i ucieczki. **K → Pająk → Diagnostyka** pokazuje bieżące wartości. **Zachowanie** pozwala zmieniać je ręcznie.

**K → Pająk → Animacje** udostępnia 54 ruchy. Zakładka **Ataki** skraca drogę do 12 z nich. **Pozycja** ustawia podgląd w korytarzu, w kabinie, na ścianie, na suficie lub w lustrze.

| Grupa | Ruchy do sprawdzenia w panelu |
| --- | --- |
| Przemieszczanie się | Spoczynek, Chód, Skradanie, Na czworakach, Pełzanie, Sprint, Bieg na czworakach, Krok w bok, Wycofanie |
| Zmiana powierzchni i podparcia | Wspinaczka, Chód po suficie, Zeskok, Przeciskanie się, Potknięcie, Podnoszenie się |
| Oddech i napięcie | Oddech, Drżenie, Zaciskanie dłoni, Ruch palców, Zmiana podparcia, Szarpnięcie, Nasłuchiwanie, Prostowanie, Skręt karku, Zastygnięcie, Kołysanie, Węszenie |
| Otoczenie | Drapanie, Oparcie o ścianę, Chwyt za framugę, Pazury na metalu, Rozpychanie drzwi, Dotyk lustra, Uderzenie głową, Naciśnięcie piętra, Wychylanie się, Twarz przy szybie |
| Zasadzki | Przykucnięcie, Wypad, Chwyt, Pazury, Skok na ofiarę, Zwód, Uderzenie, Odrzut, Pozorna śmierć |
| Naśladowanie | Ukłon, Zakrywanie oczu, Wąs Mariana, Zdjęcie, Wskazywanie, Kaszel, Poprawianie marynarki, Skinienie |

**Do sprawdzenia w Play.** W **40** śledź dłonie na przejściu ze ściany na sufit. W **46** obserwuj chwyt obu skrzydeł, w **55** palce pod drzwiami, w **78** zmianę chodu, a w **85** powrót widoku po szarpnięciu. Po **81** powtórz próbę i sprawdź reset rys.

[Wszystkie spotkania](Pajak.md#jak-wywołać-każde-spotkanie) · [Model](Assets/Resources/Monsters/Pajeczak.fbx) · [Szkielet](Assets/Code/Pajak/SpiderRig.cs) · [Zachowanie](Assets/Code/Pajak/SpiderDirector.cs) · [Dźwięki](Assets/Code/Pajak/SpiderAudio.cs)

### Odnóże

**Piętra 2 i 7 · [próby 87–95](Zdarzenia.md#spotkania-z-odnóżem).** Najpierw widać bladą czaszkę bez oczu. Nad nią biegnie długa, wygięta szyja. Czarny tułów z wystającymi żebrami trzyma się blisko sufitu. Na karku sterczą kostne wyrostki, a spod popiołu widać napięte ścięgna. Rozchylona czaszka odsłania dwa rzędy krzywych zębów. Głębiej porusza się gardziel z drobnymi kłami.

**Ruch i dźwięk.** Odnóże przenosi ciężar między czterema łapami. Po gwałtownym skręcie głowy drżenie przechodzi wzdłuż karku. Każda dłoń ma własne źródło dźwięku. Wśród ośmiu odgłosów są trzask kręgów, zachłyśnięcie i zgrzyt blachy. W **93** odgłosy cichną na prawie dwie sekundy, zanim potwór wróci.

**Do sprawdzenia w Play.** W **87** obserwuj podparcie palców. W **88** przerwij skok przez **Backspace** i posłuchaj, czy dźwięk ucichł. W **89** porównaj odległość od drzwi przed spojrzeniem w lustro i po powrocie. W **95** zatrzymaj mysz po szybkim obrocie i obserwuj, kiedy czaszka dogoni ruch kamery.

[Model](Assets/Code/Odnoze/OdnozeModel.cs) · [Rytm ruchu](Assets/Code/Odnoze/OdnozeMotion.cs) · [Szkielet](Assets/Code/Odnoze/OdnozePose.cs) · [Przebieg spotkań](Assets/Code/Odnoze/OdnozeEvent.cs) · [Dźwięki](Assets/Code/Odnoze/OdnozeAudio.cs)

## Operator

**Postać gracza.** Mundur i głowa są oddzielnymi siatkami. Ruch kamery obraca głowę i barki w różnym zakresie. Głowę operatora renderuje wyłącznie kamera lustra.

**Do sprawdzenia w Play.** Naciśnij **F** i wróć przez **R**. Obróć widok z przytrzymanym prawym przyciskiem myszy. W **77** sprawdź reakcję Pająka na skinienie. W **85** obserwuj pozycję kamery i odbicia po puszczeniu operatora.

[Model](Assets/Resources/Operator) · [Głowa i barki](Assets/Code/OperatorAvatar.cs) · [Lustro](Assets/Code/CabinMirror.cs)

## Postacie z archiwum

Poniższe modele nadal są w repozytorium. Ich spotkania można odtworzyć w [wersji archiwalnej](Archiwum.md). W obecnym projekcie można obejrzeć pliki modeli i klipów. Sceny z tej sekcji mają własną, dawną numerację **01–23**.

### Pielęgniarka

**Osobny potwór · 12 i 13 w archiwum.** Nosi strój pielęgniarki, nierówno obciąża nogi i przechyla głowę. W jednej scenie czekała w korytarzu, w drugiej pojawiała się w lustrze. Drugą rolę w obu przypadkach odgrywał Pajęczak.

**Ruch i kontrola.** Model ma 89 kości. Osobny plik ruchu obejmuje `Idle` (postój), `Glass` (dłoń przy twarzy), `Approach` (nierówne kroki i przyspieszenie) oraz `Strike` (zamach). Przy odtwarzaniu archiwalnych scen sprawdź kolana, ruch materiału sukienki i kontakt dłoni z okolicą twarzy.

[Model](Assets/Resources/Monsters/Pielegniarka.fbx) · [Dane ruchu](Assets/Resources/Monsters/PielegniarkaRuch.bytes) · [Generator klipów](../Modele/Animacje/bake.py)

### Zmiennik

**Długoręki hotelowy goniec · 11 i 14 w archiwum.** Ruszał środkiem korytarza po krótkim przygotowaniu albo przybliżał się po odwróceniu wzroku. Przy framudze uginał nogi i sięgał w głąb kabiny.

**Ruch i kontrola.** Szkielet ma 56 kości i klip biegu w miejscu `Running`. Przy odtwarzaniu scen sprawdź wysokość w wyproście, kierunek biegu względem środka drzwi i pochylenie pod framugą.

[Model](Assets/Resources/Runner/Bellhop.fbx) · [Źródło animacji](../Modele/Meshy/Zmiennik)

### Nasłuchujący

**17 i 18 w archiwum.** Wysoki, kołyszący się potwór reagował na pierwszą prośbę biznesmena lub rytm przycisków. W próbie **80** obecnej wersji nasłuchuje Pająk.

**Ruch i kontrola.** Model ma 59 kości i cztery klipy. `Nasluch` odpowiada za oddech i kołysanie, `Reakcja` za przechylenie głowy i ugięcie kolan, `Szarza` za bieg, a `Podejscie` za ostrożne kroki. Przy odtwarzaniu sprawdź reakcję na głos, na rytm przycisków i na ciszę.

[Podgląd póz](../Modele/Meshy/Nasluchujacy/Podglad.jpg) · [Model](Assets/Resources/Monsters/Nasluchujacy.fbx) · [Generator](../Modele/Animacje/nasluchujacy.py)

### Zszyty

**10 w archiwum.** Przebiegał między pokojami 01 i 02 na parterze. W chwili mijania windy obracał głowę w stronę gracza. W bieżącej próbie **49** między pokojami przebiega Pająk.

**Ruch i kontrola.** Model ma 17 kości i dwa kierunki biegu, `Do01` i `Do02`. Przy odtwarzaniu sprawdź skręt głowy w obu kierunkach oraz moment otwarcia i zatrzaśnięcia drzwi.

[Model](Assets/Resources/Monsters/Zszyty.fbx) · [Generator szkieletu](../Modele/Animacje/zszyty.py) · [Bieg](../Modele/Animacje/przebieg.py)

### Uśmiech

**Demoniczna postać Heleny · sceny 01–05 w archiwum.** Nienaturalny uśmiech i spojrzenie skierowane w stronę operatora zdradzały obecność drugiej postaci. W lustrze przenosiła ciężar na prawą stopę i robiła krok lewą.

**Ruch i kontrola.** Model ma klipy `Krok`, `Spojrzenie` i `Razem`. Ostatni korzysta z osobnej trasy względem Heleny. Przy odtwarzaniu sceny z obiema postaciami sprawdź odstęp między nimi oraz kierunek spojrzenia w lustrze. W **25** jeździ zwykła Helena.

[Model](Assets/Resources/Helena/Usmiech.fbx) · [Generator obu wersji](../Modele/Animacje/helena.py)

### Demon biznesmena

**Demoniczne odbicie · sceny lustrzane z archiwum.** Paszcza, zęby, język i pazury odróżniają ten model od człowieka w garniturze. W dawnej próbie **08** biznesmen sprawdzał godzinę, a jego odbicie patrzyło na gracza.

**Ruch i kontrola.** Oba modele korzystają z ruchu tego samego zestawu 52 kości. Przy odtwarzaniu sceny z zegarkiem porównaj wysokość dłoni i kierunek spojrzenia. W **26** widać biznesmena z naturalnym odbiciem.

[Model](Assets/Resources/Guests/BiznesmenDemon.fbx) · [Generator](../Modele/Animacje/biznesmen.py) · [Klipy szkieletu](../Modele/Animacje/biznesmen_ruch.py)
