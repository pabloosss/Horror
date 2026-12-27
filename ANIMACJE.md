# Zmiennik — ruch postaci i spotkania

**Do sprawdzenia w Unity 6** · Ruch modeli przeliczono w Blenderze 4.3.2, a logikę spotkań przetestowano poza edytorem. Import w Unity, widok z kamery operatora, światło i dźwięk w trybie Play wymagają jeszcze oceny. [Instrukcja uruchomienia gry](Horror/README.md).

## Co jest zapisane w repozytorium

| Postać | Źródło i odtwarzanie |
| --- | --- |
| [Długoręki Zmiennik](Horror/Assets/Resources/Runner/Bellhop.fbx) | 56 kości, oryginalny bieg w miejscu `Running` w trybie Legacy, 39 klatek przy 60 kl./s. [BellhopModel](Horror/Assets/Code/BellhopModel.cs) wyznacza rozmiar i kierunek z pozy wiązania szkieletu, następnie łączy bieg z przygotowaniem i sięgnięciem do kabiny. |
| [Pielęgniarka](Horror/Assets/Resources/Monsters/Pielegniarka.fbx) | 89 kości w FBX, 87 ścieżek obrotu w [PielegniarkaRuch.bytes](Horror/Assets/Resources/Monsters/PielegniarkaRuch.bytes). Nierówne obciążenie nóg, przechył głowy, dłoń przy twarzy, przyspieszenie i zamach. |
| [Pajęczak](Horror/Assets/Resources/Monsters/Pajeczak.fbx) | 52 kości w FBX i w [PajeczakRuch.bytes](Horror/Assets/Resources/Monsters/PajeczakRuch.bytes). Niskie podejście w dwóch zrywach i wyrzut tułowia. [SpiderLimbs](Horror/Assets/Code/SpiderLimbs.cs) dodaje 24 kości do kopii siatki w pamięci. Wszystkie 12 odnóży zgina się niezależnie. |
| [Zjawa za ramieniem](Horror/Assets/Resources/Porter/PorterMesh.bytes) | [PorterModel](Horror/Assets/Code/PorterModel.cs) przypisuje wagi i tworzy w grze szkielet z dziewięcioma węzłami. Postać podnosi głowę, dociska dłoń do tafli lub odpowiada pukaniem. |
| [Biznesmen](Horror/Assets/Resources/Guests/Biznesmen.fbx) | 52 kości. `BusinessPassenger` steruje gestem z zegarkiem i rozdziela kierunki spojrzenia pasażera i jego odbicia. |
| [Operator](Horror/Assets/Resources/Operator) | Oddzielne siatki głowy i tułowia obracają się zgodnie z kamerą. Głowę widać tylko w lustrze. |

### Kierunek i skala Zmiennika

Pierwsza klatka biegu ma wysuniętą nogę. Obliczanie rozmiaru i kierunku z rozstawu kostek w tej klatce mogło zmniejszyć model do około 62% zakładanej wielkości i odchylić go o około 59°. Teraz kod odtwarza pozycje spoczynkowe z macierzy wiązania, mierzy pion od kostek do głowy i ustawia przód ciała według palców obu stóp. Wzrost w wyproście to 2,14 m, oś drzwi ma lokalnie X = −0,22 m. Zmiennik ugina nogi i pochyla się przy progu.

[Bieg](Horror/Assets/Code/CorridorCue.cs) jest próbkowany według przebytej drogi. Przy zmianie rozmiaru sprawdź też długość kroku i momenty kontaktu stóp. W imporcie zachowaj **Legacy**, **Import Animation** i **Read/Write Enabled**. Automatyczne odtwarzanie jest wyłączone, bo klip próbkuje kod.

## Odtworzenie klipów

W [źródłowych FBX](Modele/Meshy) pielęgniarki i pajęczaka jest tylko poza `rest`. Gra ma gotowe dane ruchu obok modeli w [Resources/Monsters](Horror/Assets/Resources/Monsters). Wystarczy sam projekt Unity. Do edycji ruchu zmień [bake.py](Modele/Animacje/bake.py) i uruchom z katalogu głównego repozytorium w Blenderze 4.3.2.

```sh
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/bake.py
```

Skrypt zapisuje dwa pliki `*Ruch.bytes` w formacie `ZMK1` przy 30 próbkach na sekundę. [SkeletalMotion](Horror/Assets/Code/SkeletalMotion.cs) dopasowuje obroty do osi importowanych kości i interpoluje klatki. [MonsterRig](Horror/Assets/Code/MonsterRig.cs) dodaje przesunięcie wzdłuż korytarza. Zachowaj **Generic**, wyłączone **Optimize Game Objects** i włączone **Read/Write Enabled** pajęczaka. Przy zmianie rytmu popraw również czasy kontaktu stóp w `CorridorCue`.

| Klip | Pielęgniarka | Pajęczak |
| --- | --- | --- |
| Idle | 4 s w pętli, oddech i przenoszenie ciężaru | 4 s w pętli, kołysanie i ruch pazurów |
| Glass | 2 s, głowa i dłoń zbliżają się do twarzy gracza w odbiciu | 2 s, wyprost i sięgnięcie do tafli |
| Approach | 2,4 s, dwa wolne kroki i pięć szybszych | 1,8 s, siedem kontaktów stóp z podłożem |
| Strike | 29/30 s, wykrok i zamach ręką | 29/30 s, przysiad, skok i złożenie środkowych odnóży w drzwiach |

## Testy w Unity

Otwórz [Winda.unity](Horror/Assets/Scenes/Winda.unity). Poza trybem Play uruchom **Hotel → Sprawdź scenę windy**. Zawiera test przebiegu zdarzeń przy 24, 60 i 144 FPS oraz [sprawdzenie importowanych modeli](Horror/Assets/Code/MotionProbe.cs). Sam test modeli uruchomisz przez **Hotel → Sprawdź animacje szkieletowe**. Mierzy wysokość, zakres kroku, odchylenie od osi, drogę pary i zmianę położenia wierzchołków podczas ataku.

| Próba w Play | Co obserwować z kamery operatora |
| --- | --- |
| Parter, **G**, następnie piętro **1** | Krótki i długi rozbieg środkiem drzwi. Zmiennik przyspiesza, pracuje ramionami i pochyla się przy framudze. Porównaj kontakt stóp z cieniem i odgłosem butów. |
| Piętro **2**, sekunda obserwacji, **F**, po kroku **R**. Odjedź i wróć. | Obie postacie muszą odegrać obie role. Po powrocie wzroku zobaczysz podejście od końca korytarza do progu. Sprawdź dłonie, kolana, dół sukienki i odnóża przy framudze. Powtórz, patrząc tylko w korytarz około 6 s. |
| Kurs na **3**, po stuknięciach **F**. Przy powtórce po zauważeniu twarzy użyj **R**, potem **F**. | Puste odbicie poprzedza zbliżenie. Sprawdź kontakt dłoni ze szkłem i rytm trzech stuknięć podczas drugiego finału. Zjawa ma być widoczna wyłącznie w odbiciu. |
| Piętro **4**, dwa razy popatrz na postać, naciśnij **F**, po kroku **R**. | Jeden krok na każde odwrócenie wzroku. Przy progu patrz dalej na postać. W drugim przejściu po pół sekundy naciśnij **F** i sprawdź, czy Zmiennik pojawia się za plecami w odbiciu. |
| Spokojny postój, **T**. Przerwij wybrane spotkanie odjazdem. | Sprawdź zegarek i spojrzenie biznesmena, zniknięcie potworów, wyciszenie dźwięków, powrót lamp do stanu początkowego i ponowny przyjazd. |
