# Marian V3 · zachowanie fotografa

Marian korzysta z [modelu i szkieletu V2](MarianV2.md). Nowe zachowania powstają w Unity. Próba 24 uruchamia się po rozpoczęciu zmiany z samym Marianem. Skład zmienisz w [menu pasażerów](README.md#menu).

## Kilka minut w windzie

1. Po powitaniu otwórz **K → Gesty → Pokaż odbitkę**. Marian sięgnie do kieszeni i pokaże zdjęcie miasta. Przy drugim pokazie zobaczysz jezioro. W tej samej zakładce sprawdź czyszczenie obiektywu, licznik klatek, poprawienie paska i rezygnację ze zdjęcia. **Zdjęcie operatora** i osobny przycisk **Zrób zdjęcie** uruchamiają migawkę i błysk.
2. Kliknij **Więcej gestów i postawy**. Wybierz **Klucz do pokoju**, **Chustkę na czoło** i **Zacieranie rąk**, potem kilka postaw. Porównaj ten sam gest z różnych postaw, na przykład kaszel z dłońmi na aparacie i z rękami za plecami.
3. W **K → Nastrój** wybierz **Pogodny**, ustaw małe zmęczenie i użyj **Sprawdź głos**. Porównaj z mocno zmęczonym lub rozdrażnionym Marianem. Zwróć uwagę na powieki, brwi i kąciki ust przy tym samym nagraniu. **G → Marian** pokazuje bieżący stan oraz liczbę zakończonych kursów.
4. Po wypowiedzi spójrz na twarz Mariana. Trzymając prawy przycisk myszy, pochyl widok o około 5–15° i szybko wróć. Marian może odwzajemnić skinienie. Samo **F** i **R** nie liczy się jako skinienie. Po dłuższej obserwacji odwzajemni spojrzenie, potem poprawi kołnierzyk, a na końcu zapyta gestem, o co chodzi. Czasem zerka również w lustro, kiedy operator na nie patrzy.
5. Odczekaj bez otwierania panelu. Po 10 sekundach od prośby usłyszysz przypomnienie. Po około 13,4 s, gdy ręce są wolne, Marian wskaże cel. Kliknij inny przycisk. Zerknie na niego, przy przyspieszaniu i hamowaniu ugnie kolana, a przed zatrzymaniem chwyci aparat i odwróci się do drzwi. Po błędnym przystanku poczeka na właściwy wybór.
6. Sprawdź [reakcje na zdarzenia 30–37](README.md#zdarzenia-w-kabinie). Wybierz **K → Wszystkie próby** i sprawdź, jak Marian reaguje na [migotanie, żywy obraz i gasnący korytarz](Marian.md#zachowanie-w-kabinie).
7. [Lista kwestii i próba dwóch pomyłek](Marian.md#próba-w-windzie) opisuje kolejne kursy. Pamięć dotyczy jednej nocnej zmiany. **Backspace** rozpoczyna próbę od nowa. [Jak włączyć pozostałych gości](README.md#nocna-zmiana).

Pokaz gestu z panelu ustawia szerszy kadr. Jeżeli trwa wypowiedź, wybrany gest czeka na przerwę. Podczas ręcznego pokazu Marian nie dolicza czasu do kolejnego ponaglenia. Wybranie piętra cyfrą pozwala kontynuować przejazd. Po powrocie do zwykłego widoku gracz odzyskuje wcześniejsze ustawienie kamery. Odbitki pokazują dwa gotowe ujęcia. Nie zapisują zdjęć z ekranu gracza.

## Mimika i wydajność

Przy nieruchomej, milczącej postaci mimika odświeża się do 30 razy na sekundę, a powyżej 2,4 m do 20 razy. Przy mowie, zbliżeniu poniżej 85 cm, ręcznym podglądzie i podczas zdarzeń wraca pełne próbkowanie. Układ kości i ust korzysta z tego samego zegara co wcześniej. [PassengerFaceRig](Assets/Code/PassengerFaceRig.cs) przywraca aktywne wagi po próbkowaniu klipu FBX, ponieważ klip zeruje kanały twarzy.

[MarianScares](Assets/Code/MarianScares.cs) ustawia reakcje na próby 30–37. W próbie 36 zachowuje ostatnie pozy, położenie operatora i stan mowy w stałym buforze. Odtwarza je w drugim modelu bez drugiego źródła głosu. Porównaj [wyniki pod K](README.md#pomiar-wydajności) na tym samym ujęciu.

## Gdzie edytować

| Obszar | Plik |
| --- | --- |
| Nastrój na noc, zmęczenie, pamięć pomyłek i temat rozmowy | [MarianState.cs](Assets/Code/MarianState.cs) |
| Kwestie, obsługa nagrań i napisów | [PassengerLines.cs](Assets/Code/PassengerLines.cs) · [PassengerVoice.cs](Assets/Code/PassengerVoice.cs) · [RidePrompt.cs](Assets/Code/RidePrompt.cs) |
| Wybór gestów i postaw, okresy spokoju, skinienie, odpowiedzi na długi wzrok | [MarianBehaviour.cs](Assets/Code/MarianBehaviour.cs) |
| Rozglądanie się i przenoszenie ciężaru ciała | [MarianGaze.cs](Assets/Code/MarianGaze.cs) |
| Strach przy migotaniu, gasnącym korytarzu i pukaniu | [MarianAlarm.cs](Assets/Code/MarianAlarm.cs) |
| Pozycja, spojrzenie, priorytet rozmowy i podział odbicia | [MarianPassenger.cs](Assets/Code/MarianPassenger.cs) |
| Tułów, reakcja na przyspieszenie i oparcie stóp | [MarianBody.cs](Assets/Code/MarianBody.cs) · [LiftMotion.cs](Assets/Code/LiftMotion.cs) |
| Postawy i gesty obu rąk, palce, dotyk twarzy i kołnierza | [MarianArms.cs](Assets/Code/MarianArms.cs) |
| Klucz z numerem 212 i chustka | [MarianPocket.cs](Assets/Code/MarianPocket.cs) |
| Trzymanie papieru, wskazanie przycisku | [MarianHands.cs](Assets/Code/MarianHands.cs) |
| Głowa, barki i twarz w czasie gestów | [MarianIdle.cs](Assets/Code/MarianIdle.cs) |
| Aparat, licznik, materiał koszuli, pasek oraz chwyt | [MarianCameraV2.cs](Assets/Code/MarianCameraV2.cs) |
| Odbitki, po jednym zdjęciu na każdej połowie tekstury | [Odbitki.png](Assets/Resources/Marian/Odbitki.png) · [Odbitka.shader](Assets/Resources/Marian/Odbitka.shader) |
| Analiza głosu, wagi ust, brwi, policzków i powiek | [MarianSpeech.cs](Assets/Code/MarianSpeech.cs) · [MarianFace.cs](Assets/Code/MarianFace.cs) |

Przyciski w [MarianPanel.cs](Assets/Code/MarianPanel.cs) podają numery z `MarianBehaviour`. Numery 1–30 to gesty, a od 100 zaczynają się postawy. Wspólny zegar steruje obiema postaciami przy rozdzieleniu odbicia. Ręczne suwaki twarzy zachowują pierwszeństwo.

**Kiedy pojawia się gest.** Pierwszy przychodzi zwykle 4–6 s po wejściu, następne po 6–10 s przerwy, a dłuższa jazda przyspiesza kolejny. Marian wybiera to, czego najdawniej nie robił. Ulubione gesty nastroju (`Favourites`) wracają dwa razy częściej, a postawy (`Habits`) zmieniają się po kolei, więc każdy kurs wygląda inaczej. Gest zaczyna się tylko wtedy, gdy zdąży się skończyć przed hamowaniem lub przypomnieniem. Reakcja na operatora, wybór piętra i hamowanie mają pierwszeństwo.

**Jak powstaje ruch rąk.** Postawa i gest to położenie nadgarstka, dłoni, łokcia i palców względem tułowia lub twarzy (`Hold` w MarianArms). Dłoń przechodzi między nimi płynnie, więc każdy gest działa z każdej postawy. Nowy gest wymaga numeru, czasu i miejsca na liście `Options` w `MarianBehaviour`, położenia dłoni w `MarianArms.Act`, ruchu głowy w `MarianIdle` oraz przycisku w `MarianPanel`. Poza zależy tylko od podanego czasu, dlatego pauza i odbicie zawsze się zgadzają.

Głowa zatrzymuje się kilka stopni przed rozmówcą, a resztę kąta przejmują oczy. Ruszają pierwsze i trzymają cel, kiedy głowa się kołysze (`Toward` w MarianPassenger, `hold` w MarianFace). Sąsiednie głoski łączą się w jeden ruch żuchwy na sylabę, a wargi stykają się dokładnie na „b”, „p” i „m” (`Articulate` w MarianSpeech).

Kwestia 01 ma ręcznie ustawione czasy ruchu ust. Wysokość i natężenie głosu zmieniają wyraz twarzy i ruch głowy. Pozostałe teksty korzystają z lokalnego głosu Windows lub napisów do czasu dodania kolejnych plików. Gesty kaszlu, chrząknięcia i westchnienia pozostają bez osobnych nagrań.

## Kontrola po imporcie w Unity

**Hotel → Sprawdź scenę windy** obejmuje kontrolę shaderów i ruchu. **Hotel → Sprawdź animacje szkieletowe** uruchamia też [MarianChecks](Assets/Code/MarianChecks.cs) dla 24, 60 i 144 FPS oraz sprawdza na modelu widoczność papieru, kierunek palca, podparcie stóp, siedem postaw i rzeczy z kieszeni. Po uruchomieniu **Play** oceń z miejsca operatora czytelność odbitki, ułożenie kciuka i materiału na obiektywie oraz zgodność odbicia przy pauzie.
