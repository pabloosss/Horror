# Zmiennik

[![Testy](https://github.com/pabloosss/Horror/actions/workflows/testy.yml/badge.svg)](https://github.com/pabloosss/Horror/actions/workflows/testy.yml)

**Horror psychologiczny w Unity 6** · Nocna zmiana w polskim hotelu lat 90. Obsługujesz windę. Marian prosi na drugie piętro. Zanim zamkniesz drzwi, sprawdź, czy jego odbicie też czeka na odjazd.

[Uruchom grę](#uruchom-grę) · [Katalog zdarzeń](Horror/Zdarzenia.md) · [Postacie](Horror/Postacie.md) · [Pająk V2](Horror/Pajak.md) · [Odnóże](Horror/Postacie.md#odnóże) · [Zmiany i plany](Horror/Rozwoj.md)

## Co sprawdzić w obecnej wersji

**64 zdarzenia**, w tym **44 spotkania z Pająkiem** i **9 z Odnóżem**. Domyślnie jeździ tylko Marian. Jego trasa to **0 → 2 → 7 → 2 → 0**. Pod **K** masz też osobną próbę całej trasy, czyli łącznie **65 pozycji**. Z całą obsadą masz **68 pozycji**.

| Chcę zobaczyć | Wybieram pod K | W trakcie gry |
| --- | --- | --- |
| [Jak Odnóże zatrzymuje drzwi](Horror/Zdarzenia.md#spotkania-z-odnóżem) | **91** Za późno | Gdy Marian poprosi o parter, wybierz **0** i patrz na szczelinę między drzwiami. |
| [Kto jedzie na suficie](Horror/Zdarzenia.md#spotkania-z-odnóżem) | **94** Pasażer | Wybierz **0**, potem **F**. Podczas jazdy porównaj widok w lustrze i w kabinie. |
| [Jak Odnóże zbliża się poza polem widzenia](Horror/Zdarzenia.md#spotkania-z-odnóżem) | **89** Martwy punkt | Kiedy zastygnie, naciśnij **F**. Po 4 sekundach wróć do drzwi przez **R**. |
| [Przemianę Mariana](Horror/Zdarzenia.md#27-migotanie-światła) | **27** Migotanie światła | Wybierz **2**, naciśnij **F** i obserwuj twarz w lustrze. |
| [Jak Pająk naśladuje pasażera](Horror/Pajak.md) | **58** Naśladowca | Poczekaj z odjazdem. Najpierw poruszy się Marian. |
| [Jak Pająk naśladuje mnie](Horror/Pajak.md#nowe-spotkania) | **77** Żywe lustro | Przytrzymaj **PPM**. Przekręć głowę i przytaknij. |
| [Co zostaje po potworze](Horror/Pajak.md#nowe-spotkania) | **81** Ślady pazurów | Patrz na lewą ścianę. Obejrzyj rysy po jego odejściu. |
| [Polowanie przez cztery kursy](Horror/Pajak.md#polowanie) | **86** Polowanie | Poczekaj na każdym postoju. Zmieniaj stronę, którą obserwujesz. |

**K → Wszystkie próby → Odnóże** otwiera [próby 87–95](Horror/Zdarzenia.md#spotkania-z-odnóżem). Filtr **Nowe 75–86** dotyczy Pająka. Na liście **Tab** zmienia postać, **Spacja** rodzaj sceny, a **Enter** ją uruchamia. W grze **Backspace** powtarza próbę. Żeby wrócić do zwykłej zmiany, ustaw **Wszyscy → Wszystkie** i wybierz **24** przy samym Marianie albo **00** przy innym składzie.

## Uruchom grę

1. W Unity Hub otwórz katalog [Horror](Horror) z folderami `Assets`, `Packages` i `ProjectSettings`. Wybierz **Unity 6000.2.5f1**.
2. W edytorze wybierz **Hotel → Otwórz windę** i kliknij **Play**.
3. Kliknij okno **Game**, wybierz **4 Rozpocznij zmianę** i poczekaj na prośbę pasażera. Naciśnij cyfrę **0–7** lub kliknij przycisk piętra.
4. **F** przełącza na lustro, **R** kieruje wzrok na drzwi, **G** otwiera księgę gości. **K** zatrzymuje grę i wyświetla konsolę.

**[Menu → 3 Pasażerowie](Horror/README.md#menu)** · Obejrzyj gości w windzie i zdecyduj, kto dziś jeździ. Pasażera, cel i wezwania pokazuje [karta kursu](Horror/README.md#karta-kursu). **G** otwiera [księgę z zapiskami](Horror/README.md#księga-gości), a **Esc** pokazuje raport zmiany.

[Pełne sterowanie](Horror/README.md#sterowanie) · [Ustawienia i pauza](Horror/README.md#menu) · [Pomiar wydajności](Horror/README.md#pomiar-wydajności) · [Testy w Unity](Horror/README.md#kontrola-projektu)

## Pobieranie i aktualizacje

Jeżeli masz już kopię na gałęzi `main`, w katalogu repozytorium wykonaj `git pull --ff-only`. Otwórz w Unity ten sam projekt.

Do pierwszego uruchomienia wystarczy sam projekt z gotowymi zasobami. Poniższe polecenia pomijają źródła modeli i dawny prototyp.

```sh
git clone --filter=blob:none --sparse https://github.com/pabloosss/Horror.git Zmiennik
cd Zmiennik
git sparse-checkout set Horror
```

## Mapa projektu

| Obszar | Gdzie zajrzeć |
| --- | --- |
| Scena i rozgrywka | [Instrukcja gry](Horror/README.md) · [Winda.unity](Horror/Assets/Scenes/Winda.unity) · [Kod gry](Horror/Assets/Code) |
| Katalog prób | [Kursy gości, kabina i korytarze](Horror/Zdarzenia.md) · [Pająk 40 i 44–86](Horror/Pajak.md) · [Odnóże 87–95](Horror/Zdarzenia.md#spotkania-z-odnóżem) · [Dawne próby 01–23](Horror/Archiwum.md) |
| Pasażerowie i potwory | [Karty postaci](Horror/Postacie.md) · [Marian i kwestie do nagrania](Horror/Marian.md) · [Gesty i pamięć](Horror/MarianV3.md) |
| Ruch i grafika | [Animacje](ANIMACJE.md) · [Modele źródłowe](Modele/README.md) · [Generator korytarzy](Modele/Korytarze/README.md) |
| Prace nad grą | [Historia i kolejne testy](Horror/Rozwoj.md) · [Mapa kodu i zasady zmian](AGENTS.md) · [Jak dodać pasażera](Horror/Postacie.md#nowy-pasażer) · [Kod Pająka](Horror/Assets/Code/Pajak) |
| Sprawdzanie gry | [Testy, które GitHub uruchamia po każdej zmianie](Testy/README.md) · [Kontrola w Unity](Horror/README.md#kontrola-projektu) · [Kiedy gra straszy](Horror/README.md#kiedy-straszy) |
| Poprzednie wersje | [Prototyp hotelu](Archiwum/Hotel/README.md) · [Gałąź dawnych zdarzeń](https://github.com/pabloosss/Horror/tree/archiwum/eventy-windy) |
