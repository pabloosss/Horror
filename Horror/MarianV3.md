# Marian V3 · zachowanie fotografa

Marian korzysta z [modelu i szkieletu V2](MarianV2.md). Nowe zachowania powstają w Unity. Próba 24 uruchamia się razem z grą. Na czas testów tylko Marian korzysta z windy.

## Kilka minut w windzie

1. Po powitaniu otwórz **K → Gesty → Pokaż odbitkę**. Marian sięgnie do kieszeni i pokaże zdjęcie miasta. Przy drugim pokazie zobaczysz jezioro. W tej samej zakładce sprawdź czyszczenie obiektywu, licznik klatek, poprawienie paska i rezygnację ze zdjęcia. Tylko osobny przycisk **Zrób zdjęcie** uruchamia migawkę i błysk.
2. W **K → Nastrój** wybierz **Pogodny**, ustaw małe zmęczenie i użyj **Sprawdź głos**. Porównaj z mocno zmęczonym lub rozdrażnionym Marianem. Zwróć uwagę na powieki, brwi i kąciki ust przy tym samym nagraniu. **G → Marian** pokazuje bieżący stan oraz liczbę zakończonych kursów.
3. Po wypowiedzi spójrz na twarz Mariana. Trzymając prawy przycisk myszy, pochyl widok o około 5–15° i szybko wróć. Marian może odwzajemnić skinienie. Samo **F** i **R** nie liczy się jako skinienie. Po dłuższej obserwacji może odwzajemnić spojrzenie. Czasem zerka również w lustro, kiedy operator na nie patrzy.
4. Odczekaj bez otwierania panelu. Po 10 sekundach od prośby usłyszysz przypomnienie. Po około 13,4 s, gdy ręce są wolne, Marian wskaże cel. Kliknij inny przycisk. Zerknie na niego, przy przyspieszaniu i hamowaniu ugnie kolana, a przed zatrzymaniem chwyci aparat. Po błędnym przystanku poczeka na właściwy wybór.
5. [Lista kwestii i próba dwóch pomyłek](Marian.md#próba-w-windzie) opisuje kolejne kursy. Pamięć dotyczy jednej nocnej zmiany. **Backspace** rozpoczyna próbę od nowa. [Przywracanie pełnej obsady](README.md#nocna-zmiana).

Pokaz gestu z panelu ustawia szerszy kadr. Jeżeli trwa wypowiedź, wybrany gest czeka na przerwę. Podczas ręcznego pokazu Marian nie dolicza czasu do kolejnego ponaglenia. Wybranie piętra cyfrą pozwala kontynuować przejazd. Po powrocie do zwykłego widoku gracz odzyskuje wcześniejsze ustawienie kamery. Odbitki pokazują dwa gotowe ujęcia. Nie zapisują zdjęć z ekranu gracza.

## Gdzie edytować

| Obszar | Plik |
| --- | --- |
| Nastrój na noc, zmęczenie, pamięć pomyłek i temat rozmowy | [MarianState.cs](Assets/Code/MarianState.cs) |
| Kwestie, obsługa nagrań i napisów | [PassengerLines.cs](Assets/Code/PassengerLines.cs) · [PassengerVoice.cs](Assets/Code/PassengerVoice.cs) · [RidePrompt.cs](Assets/Code/RidePrompt.cs) |
| Kolejność gestów, okresy spokoju, rozpoznawanie skinienia | [MarianBehaviour.cs](Assets/Code/MarianBehaviour.cs) |
| Pozycja, spojrzenie, priorytet rozmowy i podział odbicia | [MarianPassenger.cs](Assets/Code/MarianPassenger.cs) |
| Tułów, reakcja na przyspieszenie i oparcie stóp | [MarianBody.cs](Assets/Code/MarianBody.cs) · [LiftMotion.cs](Assets/Code/LiftMotion.cs) |
| Gesty dłoni i palców, trzymanie papieru, wskazanie przycisku | [MarianHands.cs](Assets/Code/MarianHands.cs) · [MarianIdle.cs](Assets/Code/MarianIdle.cs) |
| Aparat, licznik, materiał koszuli, pasek oraz chwyt | [MarianCameraV2.cs](Assets/Code/MarianCameraV2.cs) |
| Odbitki, po jednym zdjęciu na każdej połowie tekstury | [Odbitki.png](Assets/Resources/Marian/Odbitki.png) · [Odbitka.shader](Assets/Resources/Marian/Odbitka.shader) |
| Analiza głosu, wagi ust, brwi, policzków i powiek | [MarianSpeech.cs](Assets/Code/MarianSpeech.cs) · [MarianFace.cs](Assets/Code/MarianFace.cs) |

Kolejność przycisków w [MarianPanel.cs](Assets/Code/MarianPanel.cs) odpowiada numerom gestów 1–15. Wspólny zegar steruje obiema postaciami przy rozdzieleniu odbicia. Ręczne suwaki twarzy zachowują pierwszeństwo. Podczas zwykłego postoju przerwa od końca gestu do kolejnego losowanego ruchu trwa 12,4–18,4 s. Reakcja na operatora, wybór piętra i hamowanie mają pierwszeństwo.

Głowa zatrzymuje się kilka stopni przed rozmówcą, a resztę kąta przejmują oczy. Ruszają pierwsze i trzymają cel, kiedy głowa się kołysze (`Toward` w MarianPassenger, `hold` w MarianFace). Sąsiednie głoski łączą się w jeden ruch żuchwy na sylabę, a wargi stykają się dokładnie na „b”, „p” i „m” (`Articulate` w MarianSpeech).

Kwestia 01 ma ręcznie ustawione czasy ruchu ust. Wysokość i natężenie głosu zmieniają wyraz twarzy i ruch głowy. Pozostałe teksty korzystają z lokalnego głosu Windows lub napisów do czasu dodania kolejnych plików. Gesty kaszlu, chrząknięcia i westchnienia pozostają bez osobnych nagrań.

## Kontrola po imporcie w Unity

**Hotel → Sprawdź scenę windy** obejmuje kontrolę shaderów i ruchu. **Hotel → Sprawdź animacje szkieletowe** uruchamia też [MarianChecks](Assets/Code/MarianChecks.cs) dla 24, 60 i 144 FPS oraz sprawdza widoczność papieru, kierunek palca i podparcie stóp na modelu. Po uruchomieniu **Play** oceń z miejsca operatora czytelność odbitki, ułożenie kciuka i materiału na obiektywie oraz zgodność odbicia przy pauzie.
