# Pająk · Naśladowca

Wybierz **K → Pająk → Zdarzenia**. Kliknij nazwę albo użyj strzałek i klawisza **Enter**. Te same numery są w **K → Wszystkie próby**. **Backspace** w grze powtarza próbę, a **K → Wszystkie próby → 24** przywraca zwykłe kursy Mariana.

Na początek uruchom **48** i popatrz na Pająka. Przełącz widok na lustro klawiszem **F**, po chwili wróć przez **R**. Za drugim razem zostań dłużej przy lustrze. Potem sprawdź **58**, gdzie Marian prowadzi serię gestów, i **74**, gdzie przy wysiadaniu ktoś czeka na niego obok drzwi.

## Jak wywołać każde spotkanie

Poczekaj na prośbę Mariana. Na postoju wstrzymaj się z wyborem piętra do końca sceny. Przytrzymaj **PPM**, żeby obrócić widok. Próby **40, 47, 49 i 55** zaczynają się na drugim piętrze i kończą wyborem **0**. Pozostałe zaczynają się na parterze.

| Nr | Zdarzenie | Co zrobić i czego wypatrywać |
| --- | --- | --- |
| 40 | Po ścianie | Śledź Pająka od podłogi po lewej ścianie aż na sufit. |
| 44 | Nad drzwiami | Spójrz wysoko nad próg. Pająk opuszcza głowę i wyciąga rękę. |
| 45 | Za plecami | Naciśnij **F**, potem **R**. Porównaj to, co masz za plecami, z odbiciem. |
| 46 | Między skrzydłami | Wybierz **2**. Dłonie chwytają skrzydła, rozchylają je i puszczają przed ruszeniem. |
| 47 | Szarża | Patrz na pokój po lewej. Pająk wypada na czworakach, prostuje się i rusza na windę. |
| 48 | Nie spuszczaj oka | Patrz na potwora, odwróć wzrok i wróć. Pająk zastyga, dopóki go widzisz. |
| 49 | Przebieg | Obserwuj oboje drzwi w głębi korytarza. Pająk przecina przejście. |
| 50 | Za Marianem | Spójrz za ramię Mariana. Pająk podnosi się tuż przy nim. |
| 51 | Udaje martwego | Patrz na leżącą postać. Po chwili wstaje i rzuca się do kabiny. |
| 52 | Sufit kabiny | Wybierz **2** i spójrz w górę. Pająk przechodzi nad fotelem. |
| 53 | Coraz bliżej | Zapamiętaj, gdzie stoi. Po każdym przygaszeniu jest bliżej. |
| 54 | Wtargnięcie | Patrz na próg. Pająk kuli się przed skokiem i sięga po operatora. |
| 55 | Palce | Patrz przy podłodze pod drzwiami na wprost, na końcu korytarza. Wysuwają się same dłonie. |
| 56 | Czekający | Obserwuj, jak potwór podchodzi do windy i udaje gościa. Marian sięga po aparat. |
| 57 | Za rogiem | Poczekaj na kolejne wychylenia zza lewej strony wejścia. |
| 58 | Naśladowca | Obserwuj wąs, kaszel, aparat i skinienie głowy. Pająk powtarza ruchy Mariana z opóźnieniem. |
| 59 | Drugie piętro | Patrz na panel. Pająk dotyka **2** i przycisk się podświetla. Piętro nadal wybierasz sam. |
| 60 | Fałszywy alarm | Śledź szarżę do końca. Tuż przed progiem Pająk robi zwód i cofa się. |
| 61 | Drapanie | Wybierz **2**. Słuchaj, jak pazury przesuwają się wzdłuż kabiny. |
| 62 | Złamany kark | Patrz na głowę stojącej tyłem postaci. |
| 63 | Obserwator | Zrób cztery kursy na **2 → 7 → 2 → 0**. Na każdym postoju sprawdź odległość od progu. |
| 64 | Puste ubranie | Przyjrzyj się dłoniom, gdy potwór próbuje poprawić marynarkę. |
| 65 | Wyścig | Wybierz **2**. Słuchaj kroków w szybie poniżej i powyżej kabiny. |
| 66 | Ostatni krok | Wybierz **2**. Porównaj kierunek ostatniego kroku z poprzednimi. |
| 67 | Wpuść mnie | Zaczekaj na pukanie. Spójrz na drzwi, żeby skrócić przerwę przed ostatnim uderzeniem. |
| 68 | Lustrzany dotyk | Naciśnij **F** i obserwuj dłoń na tafli, potem twarz. |
| 69 | Zasłonięte oczy | Patrz na palce zakrywające oczy. Poczekaj, aż potwór zabierze dłonie. |
| 70 | Podglądacz | Spójrz pod ławkę bagażową w recepcji. Pająk podpełza do krawędzi. |
| 71 | Za późno | Wybierz **2**, patrz na zamykające się drzwi i od razu naciśnij **F**. |
| 72 | Wspólny kurs | Wpuść Pająka i wybierz **2**. Po przyjeździe zwróć uwagę, kto pierwszy rusza do wyjścia. |
| 73 | Ukłon | Poczekaj, aż Pająk się ukłoni. Gdy się prostuje, rusza na czworakach. |
| 74 | Nie odchodź | Wybierz **2**. Po przyjeździe obserwuj lewe ościeże i ramię wychodzącego Mariana. Pająk odciąga go w głąb korytarza. |

## Zwykła zmiana

Pająk pojawia się przy kursach Mariana, także gdy w [menu](README.md#menu) włączysz innych gości. Przy jego prośbie o piętro gra losuje spotkanie z domyślną szansą **26%** na dostępnym kursie. Po spotkaniu następują dwa kursy przerwy. Wyjątkiem jest zaplanowana seria czterech postojów Obserwatora. Pole **Spider Chance** w komponencie `LiftStation` zmienia szansę losowania. Wartość **0** zostawia dostęp do prób ręcznych.

Pająk zapamiętuje, czy operator go obserwuje, jak często zerka w lustro, jak szybko wybiera piętro i czy odjeżdża w połowie spotkania. Wpływa to na dobór kolejnych scen, tempo i reakcje. Kolejne losowania pomijają dwa ostatnie zdarzenia. Mocniejsze ataki i wspólny kurs stają się dostępne po wcześniejszych spotkaniach. Rozpoczęcie zmiany lub próby od nowa zeruje pamięć. Ręczne ustawienia cech pozostają do przywrócenia **Auto**.

Po każdym spotkaniu operator dopisuje je do [księgi](README.md#księga-gości), o ile coś zobaczył lub usłyszał. Teksty są w [SpiderNotes](Assets/Code/SpiderNotes.cs).

W próbach **61, 65 i 66** Pająka słychać poza kabiną. W próbach lustrzanych **45, 68 i 71** wymuszenie zdarzenia włącza lustro także po wyłączeniu go w panelu wydajności. Przy zwykłym losowaniu wyłączone lustro pomija te trzy sceny.

## Panel K → Pająk

| Zakładka | Jak użyć |
| --- | --- |
| Zdarzenia | Na dwóch stronach znajdziesz 32 próby z podpowiedziami. |
| Animacje | Wybierz jeden z 54 ruchów. Pętla zacznie się po prośbie Mariana. Naciśnij **0**, żeby odjechać. |
| Ataki | Skróty do 12 ruchów z listy animacji, w tym chwytu, zwodu, zeskoku i odrzutu. |
| Pozycja | Wybierz korytarz, kabinę, ścianę, sufit albo lustro, potem ruch. Pełne zdarzenia korzystają z własnych tras. |
| Zachowanie | Zmień jedną z 10 cech. **Auto** oddaje sterowanie wybraną cechą grze, a **Auto dla całej postaci** przywraca wszystkie. |
| Dźwięki | Odsłuchaj 16 efektów również przy zatrzymanej grze. |
| Diagnostyka | Sprawdź numer aktualnego spotkania, stan, odległość, widoczność i cechy. Na dole zobaczysz liczbę spojrzeń w lustro i ucieczek oraz piętro poprzedniego spotkania. |

## Model i kontrola w Unity

Pająk korzysta z istniejącego [modelu](Assets/Resources/Monsters/Pajeczak.fbx). Ruch ciała i palców liczy [SpiderRig](Assets/Code/SpiderRig.cs). Odnóża grzbietowe podążają za tułowiem bez osobnych ruchów. [Shader skóry](Assets/Resources/Monsters/PajeczakSkora.shader) porusza żuchwą i obsługuje maskę dłoni w próbie 55. W próbach 47 i 49 ciemne nakładki na drzwiach imitują otwarte pokoje. Ławka w próbie 70 pojawia się na czas spotkania.

[SpiderDirector](Assets/Code/SpiderDirector.cs) wybiera i odmierza zdarzenie. [SpiderStaging](Assets/Code/SpiderStaging.cs) wyznacza ruch i miejsca kontaktu. [MarianSpider](Assets/Code/MarianSpider.cs) odpowiada za reakcje Mariana. Siedem nowych ostrzeżeń korzysta z lokalnej syntezy Windows i napisów. [SpiderAudio](Assets/Code/SpiderAudio.cs) łączy dźwięki z projektu z efektami wytwarzanymi przy pierwszym użyciu.

**Hotel → Sprawdź spotkania z Pająkiem** symuluje prawidłowy i błędny wybór piętra przy 24, 60 i 144 klatkach na sekundę. **Hotel → Sprawdź animacje szkieletowe** sprawdza ruchy na zaimportowanym szkielecie. W **Play** obejrzyj z fotela operatora kontakt dłoni ze skrzydłami w 46, palce pod drzwiami w 55 oraz chwyt w 74. W 53 porównaj oba ustawienia migotania. W 72 wybierz piętro raz od razu, a raz po wejściu Pająka. Sprawdź też powtórkę przez **Backspace** w trakcie zaniku światła i powrót do 24.
