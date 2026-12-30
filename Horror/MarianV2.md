# Marian V2 · próba głosu i animacji

[Marian V3](MarianV3.md) korzysta z tego samego modelu. W V3 rozszerzono zestaw gestów, analizę głosu i obsługę aparatu.

Włącz **Play**, w [menu pasażerów](README.md#menu) zostaw samego Mariana i wybierz **4 Rozpocznij zmianę**. Uruchomisz próbę 24. Pierwszy kurs prowadzi z parteru na drugie piętro. Po wejściu usłyszysz „Dobry wieczór. Na drugie piętro, proszę”. Zanim wybierzesz piętro, otwórz panel klawiszem **K**.

![Model w świetle windy. Od lewej spoczynek, samogłoska w słowie „Na” i przemiana](../Modele/Meshy/MarianV2/Podglad.jpg)

*Trzy ujęcia modelu z gry z bliska, w świetle windy. Podgląd powstał poza Unity na tych samych plikach i shaderze.*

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

Ciało pochodzi ze skanu z Meshy. Głowę zbudowano od nowa na [portrecie](../Modele/Meshy/MarianV2/Portret.png): gładka twarz, powieki na kulach oczu, zęby, język, uszy, włosy z pasemek.

- [MarianV2.blend](../Modele/Meshy/MarianV2/MarianV2.blend) zawiera cztery akcje szkieletu. Tekstury wczytuje prosto z [folderu gry](Assets/Resources/Marian), dlatego pobierz katalogi `Modele` i `Horror` razem. Na siatce `MarianV2` wybierz **Object Data Properties → Shape Keys**. Wartość 0 daje spoczynek, 1 pełną zmianę danego kształtu. Grupy wierzchołków `Edytuj - …` zaznaczają skórę, oczy, zęby, język, wnętrze ust, uszy, włosy, wąsy i rzęsy. Przełącz widoczność nakładek w widoku 3D podczas pracy nad szkieletem.
- `Monster` steruje geometrią i podglądem materiału. `Fear`, `JawForward`, `Open` i oba uśmiechy można łączyć z przemianą. [MarianFace](Assets/Code/MarianFace.cs) w Unity zmienia także proporcje kości.
- [MarianSkin](Assets/Resources/Marian/MarianSkin.shader) rysuje całą postać jednym materiałem. Drugi kanał UV, `Rodzaj`, wskazuje część ciała. Kolor wierzchołków `Maska` przechowuje cień od kołnierza, powiek i włosów.

| `Rodzaj` | Część | Tekstura `MarianV2_…` |
| ---: | --- | --- |
| 0 | Ubranie i dłonie | `Kolor` |
| 1 | Skóra głowy i uszu | `Twarz` z połyskiem w kanale alfa, `Relief` ze zmarszczkami, `Negatyw` po przemianie |
| 2 | Oczy, zęby, język, wnętrze ust | `Wstawki` |
| 3 | Włosy, wąsy, rzęsy | `Wlosy` z kryciem w kanale alfa |

Brzegi włosów wygładza MSAA. [CabinMirror](Assets/Code/CabinMirror.cs) włącza co najmniej 4×.

- [MarianPassenger](Assets/Code/MarianPassenger.cs) nakłada gesty po próbkowaniu FBX. [MarianIdle](Assets/Code/MarianIdle.cs) odpowiada za odruchy i spojrzenie. [MarianCameraV2](Assets/Code/MarianCameraV2.cs) buduje aparat i pasek w Unity, steruje rękami, palcami, obiektywem, migawką, błyskiem oraz dźwiękami mechanizmu. Aparatu nie ma w bazowym FBX.
- Rozdzielone odbicie wykorzystuje drugi szkielet na warstwie 9. Postać w kabinie trafia na warstwę 10. Czas, głos, odgłosy kroków i migawki mają jedno źródło.

## Wzór dla kolejnej postaci

W pliku [MarianV2.blend](../Modele/Meshy/MarianV2/MarianV2.blend) jest też samodzielny obiekt **Glowa_pasazera**. Ma 45 852 wierzchołki, osobny materiał i wszystkie 21 kształtów. Punkt zaczepienia leży u nasady szyi. Obiekt pozostaje poza sceną Mariana, więc w FBX do gry jest tylko jedna siatka.

1. W pliku nowej postaci użyj **File → Append → MarianV2.blend → Object → Glowa_pasazera**. Zachowaj kopię wzorca.
2. Przygotuj portret na wprost w równym świetle, z neutralną miną i domkniętymi ustami. Dla nowej twarzy skopiuj [generator głowy](../Modele/Animacje/marian_glowa), podmień `Portret.png` i zapisz w `Punkty.json` 478 punktów z MediaPipe Face Landmarker. Skalę i pochylenie ustawiasz w `punkty.py`. Obszary wąsów, brwi i konturu skóry są wpisane w pikselach portretu Mariana w `skora.py` i `wlosy_tekstura.py`.
3. Przy ręcznych zmianach rysów, fryzury i zarostu przenoś zmiany kształtu bazowego na odpowiadające wierzchołki wszystkich póz. Zachowaj kolejność wierzchołków. Pod włosami z grupy `Edytuj - Wlosy` jest pełna czaszka.
4. Dopasuj szyję i przypisz głowę do kości `Head`. Ustaw `EyeCentre` między oczami, `EyeAxis` 45 mm do przodu, `EyeUp` 45 mm w górę. Sprawdź obrót głowy i połączenie z szyją. Eksportuj kształty, oba kanały UV oraz `Maska`. W Unity włącz **Import BlendShapes**, ustaw **Normals → Import** i **Blend Shape Normals → None**. Przy ustawieniu Calculate Unity 6000.2 źle liczy cień i podczas mimiki na skórze widać pojedyncze trójkąty.
5. Użyj [PassengerFaceRig](Assets/Code/PassengerFaceRig.cs) osobno dla każdego `SkinnedMeshRenderer`. `Valid(mesh)` sprawdza nazwy, `Set` przyjmuje wagę 0–1, `Gaze` obie osie od −1 do 1, a `Neutral()` zeruje mimikę. Ruch ciała i czas wypowiedzi mogą być wspólne dla obu widoków. Przemianę i parametr materiału `_Monster` ustawiaj tylko na odbiciu podczas [próby 27](README.md#27-migotanie-światła).

| Ruch | Nazwy kształtów w FBX |
| --- | --- |
| Mowa i żuchwa | `Open`, `Close`, `Round`, `Wide`, `Teeth`, `Tongue`, `JawForward` |
| Oczy | `BlinkL`, `BlinkR`, `Pupil`, `LookLeft`, `LookRight`, `LookUp`, `LookDown` |
| Mimika i przemiana | `SmileL`, `SmileR`, `Frown`, `BrowUp`, `Cheek`, `Fear`, `Monster` |

Powieki są połączone ze skórą i ślizgają się po kuli oka. Tęczówka przesuwa się po tej samej powierzchni co białko. Wargi łączą się z wnętrzem ust wzdłuż wspólnego konturu.

## Odtworzenie źródła i test

Polecenia uruchamiaj z katalogu głównego repozytorium z pobranymi katalogami `Modele` i `Horror`. Twarz zmieniasz w [marian_glowa](../Modele/Animacje/marian_glowa). [zbuduj.py](../Modele/Animacje/marian_glowa/zbuduj.py) w zwykłym Pythonie oblicza kształt, mimikę i pięć tekstur. Trwa to około minuty i jest potrzebne tylko po zmianie twarzy, bo wynik leży już w `Glowa.npz`.

```sh
pip install numpy scipy opencv-python numba
python Modele/Animacje/marian_glowa/zbuduj.py
```

Dalej wystarczy Blender 4.3.2. **Pierwsze polecenie nadpisuje plik .blend i FBX.** Zachowaj osobną kopię ręcznych poprawek albo przenieś je do generatora. Drugie sprawdza istniejący eksport bez zmian w plikach.

```sh
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2.py
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2_test.py
```

Test ponownie wczytuje FBX i sprawdza cztery klipy, tekstury i ustawienia importu, kierunek spojrzenia, domknięcie powiek z trzech stron, ciągłość czaszki oraz dziewięć układów ust. Następnie w pustym pliku Blendera wczytuje sam wzorzec i porównuje jego pozy z głową Mariana.

W Unity 6000.2.5f1 uruchom **Hotel → Sprawdź scenę windy**, następnie **Play**. Wykonaj [próbę obrazu](README.md#jak-działa-lustro). W grze sprawdź domykanie warg, palce na aparacie, widoczność paska i odbicie. W szczególności sprawdź zatrzymanie powtórki klawiszem **K** i zmianę widoku podczas pauzy.
