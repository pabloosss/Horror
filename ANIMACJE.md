# Zmiennik — ruch pasażerów i potworów

[Instrukcja gry](Horror/README.md) · [Dawne sceny i klipy w archiwum](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md)

## Odnóże

[Próby 87–95 i sterowanie](Horror/Zdarzenia.md#spotkania-z-odnóżem) · [Karta postaci](Horror/Postacie.md#odnóże)

[OdnozeMotion](Horror/Assets/Code/Odnoze/OdnozeMotion.cs) określa moment zrywu, napięcia i wycofania w każdej próbie. [OdnozePose](Horror/Assets/Code/Odnoze/OdnozePose.cs) prowadzi cztery kończyny. Pozycja tułowia wzdłuż korytarza wyznacza kolejność ruchu. Podczas podparcia palce pozostają w miejscu, a łokieć dopasowuje się do przesunięcia barku. Dwanaście odcinków szyi łączy tułów z czaszką. Obie połówki szczęki rozchylają się osobno.

[OdnozeEvent](Horror/Assets/Code/Odnoze/OdnozeEvent.cs) rozróżnia czas od początku spotkania i postęp ruchu. W próbie **89** obserwacja zatrzymuje podejście, ale żebra nadal poruszają się przy oddychaniu. W **Play** porównaj pierwszy chwyt po naciśnięciu **F** i po powrocie przez **R**. Na piętrze 2 sprawdź przejście pod tablicą, na 7 przed przewężeniem korytarza.

W **91** postęp animacji wynika z czasu zamykania drzwi. Przednie dłonie śledzą krawędzie skrzydeł, tylne podpierają tułów. W **94** ruch trwa od ruszenia do zatrzymania windy. Model chwyta sufit kabiny i jest widoczny wyłącznie w odbiciu na warstwie 9. W **95** czaszka z lekkim opóźnieniem śledzi obrót i pochylenie kamery.

Model powstaje w Unity przy pierwszym użyciu. Jedna siatka ma 16 911 wierzchołków, 32 192 trójkąty, 48 kości i jeden materiał. Kolejne spotkania korzystają z tego samego modelu. **Hotel → Sprawdź animacje szkieletowe** sprawdza wagi, podparcie dłoni, zasięg ataku i prześwit przy drzwiach, tablicy, przewężeniu oraz lampach na obu piętrach.

## Pająk · Naśladowca

[Lista 44 spotkań i sterowanie](Horror/Pajak.md). Wybierz **K → Pająk → Pozycja**, a następnie **Animacje** lub **Ataki**. [SpiderRig](Horror/Assets/Code/Pajak/SpiderRig.cs) steruje szkieletem istniejącego modelu. Ruch palców korzysta z 30 stawów obu dłoni. Odnóża grzbietowe zostają związane z tułowiem. W [SpiderStaging](Horror/Assets/Code/Pajak/SpiderStaging.cs) trasy i chwyty są liczone względem kabiny. Próba 74 korzysta ze wspólnego punktu na ramieniu Mariana. W [75–86](Horror/Assets/Code/Pajak/SpiderPredator.cs) można sprawdzić m.in. obciążenie niesprawnej nogi, naśladowanie ruchu operatora i chwyt munduru. [Karta Pająka](Horror/Postacie.md#pająk) zawiera listę wszystkich animacji.

**Hotel → Sprawdź spotkania z Pająkiem** kontroluje przejścia między postojem, jazdą i wyjściem. **Hotel → Sprawdź animacje szkieletowe** obejmuje też 54 ruchy Pająka.

## Marian i Negatyw

**[Marian V3](Horror/MarianV3.md)** rozwija zachowania na istniejącym modelu V2. Po prośbie o piętro w panelu **K** są dostępne próby 26 gestów, siedmiu postaw i sześciu nastrojów. Sprawdź odruchy przy hamowaniu, ruch oczu przed skrętem głowy, sięganie po odbitki, klucz i chustkę oraz intonację nagrania.

**[Marian V2](Horror/MarianV2.md)** ma wspólny szkielet dla człowieka i Negatywu, 52 kości, trzy znaczniki oczu, 94 429 trójkątów i 21 kształtów twarzy. Aby uruchomić próbę 24, w [menu pasażerów](Horror/README.md#menu) zostaw samego Mariana i rozpocznij zmianę. Obie kamery korzystają z warstwy 0 do czasu ręcznego rozdzielenia widoków, [migotania światła](Horror/README.md#27-migotanie-światła) lub [opóźnienia odbicia w próbie 36](Horror/README.md#zdarzenia-w-kabinie).

[Wzór głowy dla nowych postaci](Horror/MarianV2.md#wzór-dla-kolejnej-postaci) pozwala przenieść samą głowę z kompletem ruchów do innego pliku Blendera. W próbie 24 porównaj **K → Twarz → Neutralna twarz** i **Przywróć mimikę** przy tej samej pozycji kamery.

### Przemiana podczas jazdy

[MirrorFlicker](Horror/Assets/Code/MirrorFlicker.cs) korzysta z czasu ruchu windy. [CabinFlicker](Horror/Assets/Code/CabinFlicker.cs) steruje plafonem i odtwarza pierwszy trzask z `Audio/electric`. Marian korzysta z dwóch egzemplarzy V2 na warstwach 10 i 9. Oba dostają tę samą pozę. Tylko odbicie przyjmuje kształt `Monster` i kieruje wzrok na `CabinMirror.VirtualEye`.

Aby podłączyć kolejnego pasażera z parą gotowych modeli, dodaj [MirrorActor](Horror/Assets/Code/MirrorActor.cs) na wspólnym rodzicu obu modeli pod kabiną. Włącz **Flicker Only**, wybierz **Passenger** i przypisz **In Cabin** oraz **In Mirror**. Oba modele muszą mieć zgodny szkielet, skalę i unikalne nazwy kości, w tym `Neck`, `Head`, `EyeCentre` i `EyeAxis`. Model odbicia powinien zawierać tylko elementy wizualne. Komponent kopiuje pozę po animacji gościa, przed renderowaniem lustra.

![Marian V2 w świetle windy](Modele/Meshy/MarianV2/Podglad.jpg)

[MarianPassenger](Horror/Assets/Code/MarianPassenger.cs) próbkuje postoje i przejścia z FBX. Podczas postoju zostają oddech i zmiany podparcia. Kod nakłada na szkielet postawy i gesty rąk, rozglądanie się, ruch barków i spojrzenie w stronę drzwi. Kolejność i odstępy zależą od kursu i nastroju. Powitanie, prośba, pomyłka, ruszenie, długie czekanie, wzrok operatora, straszne zdarzenia i pożegnanie mają [własne reakcje](Horror/Marian.md#zachowanie-w-kabinie). Otwarcie drzwi na właściwym piętrze płynnie sprowadza szkielet do pierwszej klatki wyjścia.

Model V2 korzysta z [tych źródeł i ustawień eksportu](Horror/MarianV2.md#odtworzenie-źródła-i-test). Cztery klipy zachowują czas i trasę poprzedniej wersji.

| Klip Legacy | Czas | Zastosowanie |
| --- | --- | --- |
| `Wejscie` | 5,07 s | Przejście z korytarza do miejsca przy lustrze i obrót |
| `Postoj` | 6 s | Pętla oddechu, spojrzenie na wskaźnik pięter, potem na aparat |
| `Wyjscie` | 5,07 s | Obrót w stronę drzwi i przejście na korytarz |
| `Chod` | 1 s | Pętla dwóch kroków w miejscu, do użycia przy prędkości 1 m/s |

W Unity zachowaj oryginalne pliki `.meta` i hierarchię. Trasę zapisano w biodrach w układzie kabiny. Środek rozstawu stóp na postoju wypada przy X = 0,80 m i Z = 0,19 m, z obrotem 173°.

### Zachowana wersja V1

[Poprzednia para](Modele/Meshy/Marian/Twarze.jpg) ma po 40 644 trójkąty i po 56 kości poza znacznikami oczu. Z katalogu głównego repozytorium uruchom w Blenderze 4.3.2 poniższe polecenia tylko do pracy nad V1. Pierwsze odbudowuje oba modele i tekstury z lokalnych źródeł. Drugie można uruchomić osobno, żeby sprawdzić gotowe FBX, wagi kości, kontakt stóp z podłożem, przejścia i synchronizację.

```bash
blender -b --factory-startup --python-exit-code 1 -t 4 -P Modele/Animacje/marian.py
blender -b --factory-startup --python-exit-code 1 -t 4 -P Modele/Animacje/marian_test.py
```

## Biznesmen

[BusinessPassenger](Horror/Assets/Code/BusinessPassenger.cs) odtwarza chód, ukłon, oddech, mruganie i gest zerkania na zegarek. Dla ruchu powiek zachowaj **Read/Write Enabled** w imporcie `BiznesmenRuch.fbx`.

- `Wejscie` i `Wyjscie` trwają po 4,4 s przy 30 kl./s. Dziesięć kontaktów stóp wypada od klatki 14 do 131 co 13 klatek. Trasa jest zapisana względem początku kabiny. Punkt postoju ma współrzędne X = 0,89 m, Z = 0,19 m i obrót 173°.
- `Chod` to osobna pętla dwóch kroków w miejscu, 26/30 s na metr. `Stoi` i `Zegarek` są pozami odniesienia. `WatchGesture` steruje przejściem między nimi.

[Generator modelu](Modele/Animacje/biznesmen.py) i [ruchu](Modele/Animacje/biznesmen_ruch.py) czytają [oryginał](Horror/Assets/Resources/Guests/Biznesmen.fbx) oraz jego teksturę JPG. Uruchom z katalogu repozytorium z pobranymi `Horror` i `Modele/Animacje`. W Unity zachowaj Legacy, hierarchię i znaczniki `Sole`, `Forward` i `Vertical`.

```sh
blender -b -t 6 --python-exit-code 1 -P Modele/Animacje/biznesmen.py
```

## Helena

[GuestCue](Horror/Assets/Code/GuestCue.cs) rozpoczyna wsiadanie po pełnym otwarciu drzwi. Trwa ono 3,6 s. Gdy Helena wysiada na swoim piętrze, po 3,6 s `LiftMotion.CloseAtStop()` zaczyna zamykać drzwi. W tym czasie odtwarzana jest ostatnia sekunda klipu.

[WalkingGuest](Horror/Assets/Code/WalkingGuest.cs) odtwarza `Wejscie`, `Postoj` i `Wyjscie`. Czasy, miejsce w kabinie i rytm kroków bierze z karty gościa, więc ten sam skrypt obsłuży [kolejnych pasażerów](Horror/Postacie.md#nowy-pasażer). Orientację głowy wyznaczają trzy znaczniki. Zachowaj hierarchię, import Legacy oraz `Sole`, `Vertical` i `Forward`.

Aby przeliczyć animacje z [oryginałów](Modele/Meshy/Helena), uruchom [generator](Modele/Animacje/helena.py) w Blenderze 4.3.2. Przy częściowym pobraniu repozytorium dołącz `Modele/Animacje` i `Modele/Meshy/Helena`. Argument `-- Helena` lub `-- Usmiech` ogranicza eksport do jednej wersji.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/helena.py
```

## Testy w Unity

1. **Hotel → Sprawdź animacje szkieletowe** sprawdza oznaczenia, kontakt stóp, wychylenie głowy, ruch barków, położenie dłoni w postawach i gestach, powtarzalność gestu aparatu i przejście do wyjścia.
2. **Hotel → Sprawdź scenariusze panelu testowego** sprawdza trasę 24, przypomnienie po 10 sekundach, reakcje na błędne piętro i przebieg prób 27 i 30–37 przy 24, 60 i 144 FPS.
3. [Próba w windzie](Horror/Marian.md#próba-w-windzie) pozwala ocenić ruch i głos z perspektywy gracza w Play. Ta ocena pozostaje otwarta.
