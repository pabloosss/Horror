# Marian V2 · próba głosu i animacji

[Marian V3](MarianV3.md) korzysta z tego samego modelu. W V3 rozszerzono zestaw gestów, analizę głosu i obsługę aparatu.

**Play** uruchamia teraz próbę 24 z samym Marianem. Pierwszy kurs prowadzi z parteru na drugie piętro. Po wejściu usłyszysz „Dobry wieczór. Na drugie piętro, proszę”. Zanim wybierzesz piętro, otwórz panel klawiszem **K**.

![Model w Blenderze. Od lewej spoczynek, samogłoska w słowie „Na” i przykładowa przemiana](../Modele/Meshy/MarianV2/Podglad.jpg)

*Trzy ujęcia edytowalnego modelu z Blendera, w oświetleniu studyjnym. Ostatnie łączy przemianę, strach i otwarcie ust. Oświetlenie windy i aparat powstają w Unity.*

## Co sprawdzić

| Cel | Czynność |
| --- | --- |
| Kształt głowy | **Twarz → Neutralna twarz** zeruje mimikę i efekt na skórze w obu widokach bez kasowania ustawień. Porównaj **R** i **F**. Wróć przez **Przywróć mimikę**, zmianę zakładki lub wznowienie gry. Trwająca przemiana w lustrze ma pierwszeństwo. |
| Mowa w zbliżeniu | **R → Usta → Auto dla tej zakładki → Sprawdź głos**. Kamera trzyma wybrany kadr do końca nagrania. Na czas powtórki zegar kursu staje. |
| Mimika | Przesuń suwaki oczu, brwi, policzków i obu kącików ust. **Auto** przywraca automatykę dla jednego suwaka. |
| Samo odbicie | **Rozdziel → F → Przemiana**. Zwiększ pierwszy suwak. Długość ramion, palców i szyi możesz potem zmieniać niezależnie. **R** pokazuje, co zostało w kabinie. |
| Aparat | **Oddal → Zrób zdjęcie**. Marian podnosi aparat, przymyka lewe oko, ustawia ostrość, wciska spust i przesuwa film. Błysk pojawia się po 2,22 s. Sekwencja trwa 4,5 s. |
| Gesty | **Gesty →** wybierz jedną z siedmiu reakcji. Automatyczny gest czeka na przerwę w mowie. Kaszel, chrząknięcie i westchnienie mają na razie sam ruch. |
| Powrót | **Reset obu widoków** przywraca automatykę. **K** wznawia kurs. **Backspace** powtarza serię po zamknięciu panelu. |

Trzy miejsca na zestawy w panelu zapisują lokalnie ustawienia obu widoków i wybór Auto. Połączenie widoków pozostawia ustawienia kabiny. Przemianę można ustawić ręcznie w próbie 24. [Migotanie światła](README.md#27-migotanie-światła) rozdziela widoki na czas zdarzenia i zachowuje zapisane zestawy.

## Dźwięk

[Pierwsze nagranie](Assets/Resources/Audio/Marian/marian_01.mp3) ma około 3,32 s. [MarianSpeech](Assets/Code/MarianSpeech.cs) czyta pozycję próbki dźwięku. Tabela `Greeting` zawiera 43 punkty dla tego konkretnego wykonania. Sprawdź zwarcie na „b” w „dobry”, pauzę po powitaniu oraz oba „p” w „piętro, proszę”. W pauzie zerowane są wagi mowy, pozostała mimika może działać.

Dalsze nagrania dodawaj według [numeracji kwestii](Marian.md#kwestie-do-elevenlabs). Dla nowego wykonania program przybliża ruch na podstawie tekstu, głośności i pauz. Żeby ręcznie dostroić nowe nagranie 01, zmień również czasy i warunek rozpoznania wersji w `MarianSpeech.Begin`. Przy imporcie użyj **Decompress On Load**, aby umożliwić odczyt próbek. Bez nagrania grę obsługuje lokalna synteza Windows lub napisy.

## Edycja modelu

- [MarianV2.blend](../Modele/Meshy/MarianV2/MarianV2.blend) zawiera cztery akcje szkieletu. Pobierz cały [folder Mariana V2](../Modele/Meshy/MarianV2). W tym samym katalogu obok projektu pozostaw oba obrazy `Portret.png` oraz `MarianV2_Kolor.png`. Na siatce `MarianV2` wybierz **Object Data Properties → Shape Keys**. Wartość 0 daje spoczynek, 1 pełną zmianę danego kształtu. Grupy wierzchołków `Edytuj - …` ułatwiają zaznaczanie m.in. każdej powieki, tęczówek, wąsa, warg, zębów, kłów i języka. Przełącz widoczność nakładek w widoku 3D podczas pracy nad szkieletem.
- `Monster` steruje geometrią i podglądem materiału. `Fear`, `JawForward`, `Open` i oba uśmiechy można łączyć z przemianą. [MarianFace](Assets/Code/MarianFace.cs) w Unity zmienia także proporcje kości. [MarianSkin](Assets/Resources/Marian/MarianSkin.shader) używa kanałów UV sylwetki i portretu oraz maski RGBA dla portretu, oczodołów, głowy i śladów na skórze.
- [MarianPassenger](Assets/Code/MarianPassenger.cs) nakłada gesty po próbkowaniu FBX. [MarianIdle](Assets/Code/MarianIdle.cs) odpowiada za odruchy i spojrzenie. [MarianCameraV2](Assets/Code/MarianCameraV2.cs) buduje aparat i pasek w Unity, steruje rękami, palcami, obiektywem, migawką, błyskiem oraz dźwiękami mechanizmu. Aparatu nie ma w bazowym FBX.
- Rozdzielone odbicie wykorzystuje drugi szkielet na warstwie 9. Postać w kabinie trafia na warstwę 10. Czas, głos, odgłosy kroków i migawki mają jedno źródło.

## Wzór dla kolejnej postaci

W pliku [MarianV2.blend](../Modele/Meshy/MarianV2/MarianV2.blend) jest też samodzielny obiekt **Glowa_pasazera**. Ma 15 356 wierzchołków, osobny materiał i wszystkie 21 kształtów. Punkt zaczepienia leży u nasady szyi. Obiekt pozostaje poza sceną Mariana, więc w FBX do gry jest tylko jedna siatka.

1. W pliku nowej postaci użyj **File → Append → MarianV2.blend → Object → Glowa_pasazera**. Zachowaj kopię wzorca. Obok źródłowego pliku Blendera zostaw obie tekstury.
2. Przygotuj portret na wprost w równym świetle, z neutralną miną i domkniętymi ustami. Przy dopasowaniu profilu pomaga drugie ujęcie z boku. Podmień portret na kopii materiału i dopasuj UV `Portret` do kącików oczu, nosa i warg. Dopasuj też kolor skóry na skroniach i szyi z atlasu `UVMap`.
3. Zmień rysy, fryzurę i zarost dla nowej osoby. Przenoś zmiany kształtu bazowego na odpowiadające wierzchołki wszystkich póz. Zachowaj kolejność wierzchołków. Grupa `Edytuj - Wlosy` obejmuje nową fryzurę. Jeśli ją usuwasz, uzupełnij odsłonięte sklepienie czaszki pod nową fryzurą.
4. Dopasuj szyję i przypisz głowę do kości `Head`. Ustaw `EyeCentre` między oczami, `EyeAxis` 45 mm do przodu, `EyeUp` 45 mm w górę. Sprawdź obrót głowy i połączenie z szyją. Eksportuj kształty, oba kanały UV oraz maskę `Maska` RGBA. W Unity włącz **Import BlendShapes** i wyłącz **Weld Vertices**.
5. Użyj [PassengerFaceRig](Assets/Code/PassengerFaceRig.cs) osobno dla każdego `SkinnedMeshRenderer`. `Valid(mesh)` sprawdza nazwy, `Set` przyjmuje wagę 0–1, `Gaze` obie osie od −1 do 1, a `Neutral()` zeruje mimikę. Ruch ciała i czas wypowiedzi mogą być wspólne dla obu widoków. Przemianę i parametr materiału `_Monster` ustawiaj tylko na odbiciu podczas [próby 27](README.md#27-migotanie-światła).

| Ruch | Nazwy kształtów w FBX |
| --- | --- |
| Mowa i żuchwa | `Open`, `Close`, `Round`, `Wide`, `Teeth`, `Tongue`, `JawForward` |
| Oczy | `BlinkL`, `BlinkR`, `Pupil`, `LookLeft`, `LookRight`, `LookUp`, `LookDown` |
| Mimika i przemiana | `SmileL`, `SmileR`, `Frown`, `BrowUp`, `Cheek`, `Fear`, `Monster` |

Powieki są połączone ze skórą. Tęczówka, źrenica i białko oka leżą na jednej powierzchni. Wargi łączą się z wnętrzem ust wzdłuż wspólnego konturu. Kolor oczu, włosów i wnętrza ust zapisano w `UVMap.xy` i `Portret.x`. W tych miejscach `Portret.y = -1`. Przy poprawkach skóry pozostaw te współrzędne bez zmian.

[Generator wzorca](../Modele/Animacje/wzor_twarzy.py) kopiuje gotową głowę. Skrypty [oczu](../Modele/Animacje/marian_oczy.py), [ust](../Modele/Animacje/marian_usta.py) i [włosów](../Modele/Animacje/marian_wlosy.py) zawierają wymiary **Mariana**. Dla innego surowego modelu trzeba wyznaczyć jego własne punkty twarzy.

## Odtworzenie źródła i test

Polecenia dla Blendera 4.3.2 uruchamiaj z katalogu głównego repozytorium z pobranymi katalogami `Modele` i `Horror`. **Pierwsze nadpisuje wygenerowany plik .blend, FBX i tekstury V2.** Zachowaj osobną kopię ręcznych poprawek albo przenieś je do generatora. Drugie polecenie sprawdza istniejący eksport bez zmian w plikach.

```sh
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2.py
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2_test.py
```

Test ponownie wczytuje FBX i sprawdza cztery klipy, kierunek spojrzenia, domknięcie powiek z trzech stron, ciągłość fryzury oraz dziewięć układów ust. Następnie w pustym pliku Blendera wczytuje sam wzorzec i porównuje jego pozy z głową Mariana.

W Unity 6000.2.5f1 uruchom **Hotel → Sprawdź scenę windy**, następnie **Play**. Wykonaj [próbę obrazu](README.md#jak-działa-lustro). W grze sprawdź domykanie warg, palce na aparacie, widoczność paska i odbicie. W szczególności sprawdź zatrzymanie powtórki klawiszem **K** i zmianę widoku podczas pauzy.
