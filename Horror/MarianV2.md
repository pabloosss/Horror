# Marian V2 · próba głosu i animacji

[Marian V3](MarianV3.md) korzysta z tego samego modelu. W V3 rozszerzono zestaw gestów, analizę głosu i obsługę aparatu.

**Play** uruchamia teraz próbę 24 z samym Marianem. Pierwszy kurs prowadzi z parteru na drugie piętro. Po wejściu usłyszysz „Dobry wieczór. Na drugie piętro, proszę”. Zanim wybierzesz piętro, otwórz panel klawiszem **K**.

![Model w Blenderze. Od lewej spoczynek, samogłoska w słowie „Na” i przykładowa przemiana](../Modele/Meshy/MarianV2/Podglad.jpg)

*Trzy ujęcia edytowalnego modelu z Blendera, w oświetleniu studyjnym. Ostatnie łączy przemianę, strach i otwarcie ust. Oświetlenie windy i aparat powstają w Unity.*

## Co sprawdzić

| Cel | Czynność |
| --- | --- |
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

## Odtworzenie źródła i test

Polecenia dla Blendera 4.3.2 uruchamiaj z katalogu głównego repozytorium z pobranymi katalogami `Modele` i `Horror`. **Pierwsze nadpisuje wygenerowany plik .blend, FBX i tekstury V2.** Zachowaj osobną kopię ręcznych poprawek albo przenieś je do generatora. Drugie polecenie sprawdza istniejący eksport bez zmian w plikach.

```sh
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2.py
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2_test.py
```

W Unity 6000.2.5f1 uruchom **Hotel → Sprawdź scenę windy**, następnie **Play**. Wykonaj [próbę obrazu](README.md#jak-działa-lustro). W grze sprawdź domykanie warg, palce na aparacie, widoczność paska i odbicie. W szczególności sprawdź zatrzymanie powtórki klawiszem **K** i zmianę widoku podczas pauzy.
