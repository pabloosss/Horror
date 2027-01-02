# Modele postaci

[Postacie i ich dostępność](../Horror/Postacie.md) · [Klipy i testy ruchu](../ANIMACJE.md) · [Dawne próby](../Horror/Archiwum.md)

Nowe pliki z Meshy wrzucaj do `Modele/Meshy/NazwaPostaci/`. Każda postać ma własny folder. Oryginalny ZIP zachowaj obok wersji przygotowanej do Unity. Pliki z tego katalogu pozostają poza projektem gry.

## Korytarze, kabina i menu

[Skrypty i kolejność pracy](Korytarze/README.md). Osiem pięter, wnętrze windy, tapety, obrazy i światło powstają z kodu w Pythonie i Blenderze. Gotowe pliki trafiają do [Horror/Assets/Korytarze](../Horror/Assets/Korytarze).

## Odnóże

Gra buduje [model Odnóża](../Horror/Assets/Code/Odnoze/OdnozeModel.cs) bezpośrednio w Unity. Jeden szkielet obsługuje chwyty na ścianach korytarza, na skrzydłach drzwi i na suficie kabiny. Powierzchnię czaszki i skóry wykańcza [materiał Odnóża](../Horror/Assets/Resources/Monsters/Odnoze.shader). [Opis ruchu](../ANIMACJE.md#odnóże) · [Próby 87–95](../Horror/Zdarzenia.md#spotkania-z-odnóżem)

## Marian i Negatyw

**V2 używana w grze** · [Projekt Blendera](Meshy/MarianV2/MarianV2.blend) · [Podgląd](Meshy/MarianV2/Podglad.jpg) · [Źródłowy FBX](Meshy/MarianV2/Zrodlo.fbx) · [Sylwetka](Meshy/MarianV2/Sylwetka.png) · [Portret](Meshy/MarianV2/Portret.png) · [Edycja, eksport i testy](../Horror/MarianV2.md)

Model i szkielet pobrano raz. Łącznie 21 kredytów Meshy. Geometria twarzy, mimika, przemiana i ruchy obu wersji powstają lokalnie. Głowę V2 buduje z portretu [marian_glowa](Animacje/marian_glowa), a [marian_v2.py](Animacje/marian_v2.py) łączy ją z ciałem ze skanu.

| Etap w Meshy | Identyfikator zadania V2 |
| --- | --- |
| Model z teksturą | `01a2c3bf-11b9-7046-b8d7-9fca5526ef7d` |
| Sprawdzenie postaci dwunożnej | `01a2c3c0-0646-75c1-8fd2-163a24d10c97` |
| Szkielet z palcami | `01a2c3c0-416b-7729-932f-8e323c832fe4` |

### Wersja V1

[Marian z aparatem](Meshy/Marian/Koncepcja.png) · [Spaczona wersja](Meshy/Marian/Negatyw.png) · [Źródłowy FBX z Meshy](Meshy/Marian/Marian.fbx) · [Modele i tekstury do gry](../Horror/Assets/Resources/Marian) · [Eksport i testy](../ANIMACJE.md#marian-i-negatyw)

Obie postacie powstają z jednego modelu. [Generator](Animacje/marian.py) dopasowuje rysy twarzy do obu grafik i zmienia geometrię twarzy Negatywu. Każdy FBX w grze ma własną teksturę PNG i ten sam zestaw [animacji](Animacje/marian_ruch.py). Surowy FBX w tym katalogu służy wyłącznie do odtworzenia eksportu.

| Etap w Meshy | Identyfikator zadania |
| --- | --- |
| Model z teksturą | `01a2c185-aeb9-705e-9a0f-5cd047d5f59a` |
| Sprawdzenie postaci dwunożnej | `01a2c186-c693-71da-9ed8-c60ea2f03dc6` |
| Szkielet z palcami | `01a2c187-3ee6-7528-8bcd-a679abed845d` |

## Biznesmen

[Oryginalny biznesmen](../Horror/Assets/Resources/Guests/Biznesmen.fbx) z 52 kośćmi jest źródłem obu wersji. [Generator](Animacje/biznesmen.py) tworzy odbicie z paszczą, zębami, językiem i pazurami. [Animacje](Animacje/biznesmen_ruch.py) trafiają do dwóch FBX w [Guests](../Horror/Assets/Resources/Guests). Zachowaj źródłowy FBX i JPG. [Eksport i testy](../ANIMACJE.md#biznesmen).

## Helena

Oryginalne FBX z Meshy mają osadzone tekstury 2048 × 2048 i po 52 kości. W [wersjach do gry](../Horror/Assets/Resources/Helena) jest łącznie siedem klipów, w tym dwie różne ścieżki wejścia `Razem`. [Instrukcja eksportu i testy](../ANIMACJE.md#helena).

| Źródło | Model w Meshy | Szkielet w Meshy |
| --- | --- | --- |
| [Pasażerka](Meshy/Helena/Helena.fbx) | `01a2b9c0-ff86-705e-afed-8a4493a5c767` | `01a2b9c2-55a0-7523-9d3f-c1566606eaa5` |
| [Uśmiech](Meshy/Helena/Usmiech.fbx) | `01a2b9c2-8a08-72b3-99f4-f11c7ca7e102` | `01a2b9c3-a18a-721c-90fb-5b8d3d9776f6` |

## Nasłuchujący

[Grafika](Meshy/Nasluchujacy/Koncepcja.png) · [Oryginał ze szkieletem i teksturą](Meshy/Nasluchujacy/Nasluchujacy.fbx) · [Podgląd klipów](Meshy/Nasluchujacy/Podglad.jpg) · [Eksport i testy](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md#nasłuchujący)

| Etap w Meshy | Identyfikator zadania |
| --- | --- |
| Model T2.5 i tekstura N1 | `01a2bc72-5348-70c0-9d27-9a164ce2441d` |
| Sprawdzenie postaci dwunożnej | `01a2bc73-3a55-75d6-9460-b0357bad409a` |
| Szkielet Unity Humanoid z palcami | `01a2bc73-89a4-775d-a848-4ac5500831ab` |

[Generator w Blenderze](Animacje/nasluchujacy.py) tworzy [FBX do gry](../Horror/Assets/Resources/Monsters/Nasluchujacy.fbx) i wyodrębnia [teksturę PNG](../Horror/Assets/Resources/Monsters/Nasluchujacy_Kolor.png). Wersja do gry korzysta z 59 kości i czterech klipów Legacy. Czwarty klip `Podejscie` służy do [Echa przycisków](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md#echo-przycisków). Źródłowy FBX pozostaje bez zmian.

## Zszyty z parteru

[Oryginalny model Meshy z teksturą](Meshy/Zszyty/Zszyty.zip) pochodzi z grafiki postaci dostarczonej przez autora. Identyfikator modelu to `01a2b99e-da3d-75a2-85a9-e9fe8eb7b268`. [Wersja do gry](../Horror/Assets/Resources/Monsters/Zszyty.fbx) ma 21 077 trójkątów, 17 kości i dwa biegi. [Tekstura 2048 × 2048](../Horror/Assets/Resources/Monsters/Zszyty_Kolor.jpg) leży obok FBX. Szkielet, wagi i klipy powstają lokalnie w Blenderze. [Opis i odtworzenie eksportu](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md#przebieg-między-pokojami).

## Postacie ze szkieletem na drugim piętrze

| Model | Kości | Trójkąty | Pliki |
| --- | ---: | ---: | --- |
| [Pielęgniarka](Meshy/Pielegniarka) | 89 | 10 000 | [FBX](Meshy/Pielegniarka/Pielegniarka_Unity.fbx) · [Tekstury](Meshy/Pielegniarka/Tekstury) · [Oryginał ZIP](Meshy/Pielegniarka/Pielegniarka.zip) |
| [Pajęczak](Meshy/Pajeczak) | 52 | 51 142 | [FBX](Meshy/Pajeczak/Pajeczak_Unity.fbx) · [Tekstury](Meshy/Pajeczak/Tekstury) · [Oryginał ZIP](Meshy/Pajeczak/Pajeczak.zip) |

Obie postacie mają szkielet z palcami. W samych plikach FBX jest tylko poza spoczynkowa. [Generator klipów](Animacje/bake.py) tworzy ruch na tych kościach. Oryginały pozostają bez zmian.

### Wersje używane przez grę

[Pająk V2](../Horror/Pajak.md) korzysta z [modelu w grze](../Horror/Assets/Resources/Monsters/Pajeczak.fbx) i [ruchów liczonych na szkielecie](../Horror/Assets/Code/Pajak/SpiderRig.cs). Zachowaj import Generic i wyłączone **Optimize Game Objects**. Odnóża grzbietowe zostają związane z tułowiem.

Pielęgniarka i Pajęczak z drugiego piętra, zapisane klipy oraz dodatkowe ruchy odnóży w `SpiderLimbs` dotyczą [archiwalnych prób 12 i 13](../Horror/Archiwum.md). [Instrukcja odtworzenia dawnych klipów](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/ANIMACJE.md#odtworzenie-klipów) opisuje ówczesny format i testy.

### Osobny import do Unity z animacjami Humanoid

1. Z wybranego folderu skopiuj plik `*_Unity.fbx` razem z podfolderem `Tekstury` do osobnego katalogu w `Horror/Assets`. Zachowaj układ plików. ZIP zostaw tutaj.
2. W ustawieniach FBX wybierz **Rig → Animation Type → Humanoid** oraz **Avatar Definition → Create From This Model**. Kliknij **Apply**.
3. W **Configure** sprawdź przypisanie kości. Jeżeli Unity zgłasza złą pozę, użyj **Pose → Enforce T-Pose** i sprawdź ramiona. Przy sterowaniu kośćmi z kodu pozostaw wyłączone **Optimize Game Objects**.
4. Sprawdź materiał. Mapę `Kolor` przypisz do **Albedo**, a plik `Normal` oznacz jako **Normal map**. Mapa `Roughness` wymaga odwrócenia, jeśli wykorzystasz ją jako gładkość w shaderze Standard.

Szkielety, przypisania wierzchołków i cztery tekstury 2048 × 2048 na postać sprawdzono w Blenderze. Jeśli używasz osobnych klipów Humanoid, zweryfikuj awatar w Unity.

## Pozostałe źródła

- [Zmiennik](Meshy/Zmiennik) zawiera oryginał z animacją biegu. Archiwalne próby 11 i 14 korzystały z [wersji w folderze Runner](../Horror/Assets/Resources/Runner).
- [Humano](Humano) zawiera model pasażera używany przez archiwalny hotel. Biznesmen z zegarkiem jest w [folderze Guests](../Horror/Assets/Resources/Guests).
- [Monster](Unreal/Monster) to osobny projekt Unreal z oryginalnymi zasobami.
