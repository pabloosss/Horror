# Modele postaci

[Spis postaci używanych w grze, dostępne klipy i otwarte problemy z ruchem](../ANIMACJE.md)

Nowe pliki z Meshy wrzucaj do `Modele/Meshy/NazwaPostaci/`. Każda postać ma własny folder. Oryginalny ZIP zachowaj obok wersji przygotowanej do Unity. Pliki z tego katalogu pozostają poza projektem gry.

## Postacie ze szkieletem

| Model | Kości | Trójkąty | Pliki |
| --- | ---: | ---: | --- |
| [Pielęgniarka](Meshy/Pielegniarka) | 89 | 10 000 | [FBX](Meshy/Pielegniarka/Pielegniarka_Unity.fbx) · [Tekstury](Meshy/Pielegniarka/Tekstury) · [Oryginał ZIP](Meshy/Pielegniarka/Pielegniarka.zip) |
| [Pajęczak](Meshy/Pajeczak) | 52 | 51 142 | [FBX](Meshy/Pajeczak/Pajeczak_Unity.fbx) · [Tekstury](Meshy/Pajeczak/Tekstury) · [Oryginał ZIP](Meshy/Pajeczak/Pajeczak.zip) |

Obie postacie mają szkielet humanoidalny z palcami. W plikach jest tylko poza spoczynkowa. Ruch wymaga klipów animacji lub sterowania kośćmi w kodzie.

Dodatkowe odnóża pajęczaka poruszają się razem z tułowiem. Nie mają własnych kości. Dwie nasady łączą się z przedramionami i mogą się lekko odkształcać przy ruchu łokci.

### Wersje używane przez grę

Na drugim piętrze gra korzysta z [kopii FBX i tekstur JPG](../Horror/Assets/Resources/Monsters). Skrypt `MonsterRig` ustawia ramiona pielęgniarki przy tworzeniu modelu. W czasie spotkania przemieszcza postacie i przechyla im głowy. Brakuje animacji nóg, tułowia i rąk podczas ataku. Obie kopie mają ustawienia importu Generic.

### Osobny import do Unity z animacjami Humanoid

1. Z wybranego folderu skopiuj plik `*_Unity.fbx` razem z podfolderem `Tekstury` do osobnego katalogu w `Horror/Assets`. Zachowaj układ plików. ZIP zostaw tutaj.
2. W ustawieniach FBX wybierz **Rig → Animation Type → Humanoid** oraz **Avatar Definition → Create From This Model**. Kliknij **Apply**.
3. W **Configure** sprawdź przypisanie kości. Jeżeli Unity zgłasza złą pozę, użyj **Pose → Enforce T-Pose** i sprawdź ramiona. Przy sterowaniu kośćmi z kodu pozostaw wyłączone **Optimize Game Objects**.
4. Sprawdź materiał. Mapę `Kolor` przypisz do **Albedo**, a plik `Normal` oznacz jako **Normal map**. Mapa `Roughness` wymaga odwrócenia, jeśli wykorzystasz ją jako gładkość w shaderze Standard.

Szkielety, przypisania wierzchołków i cztery tekstury 2048 × 2048 na postać sprawdzono w Blenderze. Jeśli używasz osobnych klipów Humanoid, zweryfikuj awatar w Unity.

## Pozostałe źródła

- [Zmiennik](Meshy/Zmiennik) zawiera oryginał z animacją biegu. Gra korzysta z [wersji w folderze Runner](../Horror/Assets/Resources/Runner).
- [Humano](Humano) zawiera model pasażera używany przez archiwalny hotel. Biznesmen z zegarkiem jest w [folderze Guests](../Horror/Assets/Resources/Guests).
- [Monster](Unreal/Monster) to osobny projekt Unreal z oryginalnymi zasobami.
