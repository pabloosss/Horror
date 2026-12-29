# Zmiennik — ruch pasażerów

[Instrukcja gry](Horror/README.md) · [Dawne sceny i klipy w archiwum](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md)

## Marian i Negatyw

**[Marian V3](Horror/MarianV3.md)** rozwija zachowania na istniejącym modelu V2. Po prośbie o piętro w panelu **K** są dostępne próby 15 gestów i sześciu nastrojów. Sprawdź odruchy przy hamowaniu, ruch oczu przed skrętem głowy, sięganie po odbitki i intonację nagrania.

**[Marian V2](Horror/MarianV2.md)** ma wspólny szkielet dla człowieka i Negatywu, 52 kości, trzy znaczniki oczu, 48 600 trójkątów i 21 kształtów twarzy. **Play** uruchamia próbę 24 z samym Marianem. W obu kamerach widać tę samą postać na warstwie 0. Dopiero **K → Rozdziel** uruchamia osobną mimikę i przemianę w odbiciu.

![Marian V2 w Blenderze](Modele/Meshy/MarianV2/Podglad.jpg)

[MarianPassenger](Horror/Assets/Code/MarianPassenger.cs) próbkuje postoje i przejścia z FBX. Podczas postoju zostają oddech i zmiany podparcia. Kod nakłada na szkielet sprawdzanie aparatu prawą ręką, ruch barków i spojrzenie w stronę drzwi. Kolejność i odstępy zależą od kursu. Prośba, pomyłka, ruszenie i długie czekanie mają własne reakcje. Otwarcie drzwi na właściwym piętrze płynnie sprowadza szkielet do pierwszej klatki wyjścia.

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

[HelenaCue](Horror/Assets/Code/HelenaCue.cs) rozpoczyna wsiadanie po pełnym otwarciu drzwi. Trwa ono 3,6 s. Gdy Helena wysiada na swoim piętrze, po 3,6 s `LiftMotion.CloseAtStop()` zaczyna zamykać drzwi. W tym czasie odtwarzana jest ostatnia sekunda klipu.

[HelenaPassenger](Horror/Assets/Code/HelenaPassenger.cs) odtwarza `Wejscie`, `Postoj` i `Wyjscie`. Orientację głowy wyznaczają trzy znaczniki. Zachowaj hierarchię, import Legacy oraz `Sole`, `Vertical` i `Forward`.

Aby przeliczyć animacje z [oryginałów](Modele/Meshy/Helena), uruchom [generator](Modele/Animacje/helena.py) w Blenderze 4.3.2. Przy częściowym pobraniu repozytorium dołącz `Modele/Animacje` i `Modele/Meshy/Helena`. Argument `-- Helena` lub `-- Usmiech` ogranicza eksport do jednej wersji.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/helena.py
```

## Testy w Unity

1. **Hotel → Sprawdź animacje szkieletowe** sprawdza oznaczenia, kontakt stóp, wychylenie głowy, ruch barków, powtarzalność gestu aparatu i przejście do wyjścia.
2. **Hotel → Sprawdź scenariusze panelu testowego** sprawdza trasę 24, przypomnienie po 10 sekundach i reakcje na błędne piętro.
3. [Próba w windzie](Horror/Marian.md#próba-w-windzie) pozwala ocenić ruch i głos z perspektywy gracza w Play. Ta ocena pozostaje otwarta.
