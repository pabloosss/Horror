# Zmiennik

Horror psychologiczny z perspektywy nocnego operatora windy w polskim hotelu z lat 90. Na ośmiu przystankach obserwujesz korytarz, pasażera i jego odbicie. Teraz testujemy Mariana i spotkania z Pająkiem. [Marian · karta postaci, zachowania i 30 kwestii](Horror/Marian.md).

**Dla osób i agentów rozwijających grę** · [Założenia i mapa projektu](AGENTS.md) · [Modele, klipy szkieletowe i testy](ANIMACJE.md)

## Pobieranie i aktualizacje

Jeśli masz już kopię z GitHuba na gałęzi `main`, w katalogu repozytorium wykonaj `git pull --ff-only`. W Unity Hub otwieraj ten sam projekt.

Przy pierwszym pobraniu możesz pominąć archiwum i źródła modeli. Poniższe polecenia pobiorą grę z gotowymi animacjami.

```sh
git clone --filter=blob:none --sparse https://github.com/pabloosss/Horror.git Zmiennik
cd Zmiennik
git sparse-checkout set Horror
```

## Uruchom grę

1. W Unity Hub dodaj **[Horror](Horror)**, czyli folder zawierający `Assets`, `Packages` i `ProjectSettings`. Wybierz Unity 6 **6000.2.5f1**.
2. W edytorze wybierz **Hotel → Otwórz windę** i kliknij **Play**.
3. Kliknij okno **Game** i wybierz **4 Rozpocznij zmianę**. Zaczekaj, aż Marian wsiądzie i poprosi o drugie piętro. Kliknij przycisk w kabinie albo naciśnij cyfrę **0–7**. Na miejscu gość sam wysiądzie. Po pomyłce przypomni cel.
4. Winda sama odpowiada na następne wezwanie. **F** pokazuje lustro, **R** przywraca widok drzwi.

**[Menu → 3 Pasażerowie](Horror/README.md#menu)** · Obejrzyj gości w windzie i zdecyduj, kto dziś jeździ. Na początku jeździ tylko Marian na trasie **0 → 2 → 7 → 2 → 0**. W czasie zmiany pasażera, cel i wezwania pokazuje [karta kursu](Horror/README.md#karta-kursu), a **G** otwiera [księgę gości z zapiskami](Horror/README.md#księga-gości). [Zasady i sterowanie](Horror/README.md#pierwszy-kurs).

**[Pająk · Naśladowca](Horror/Pajak.md)** · Wybierz **K → Pająk → Zdarzenia**. W **48** odwróć wzrok przez **F** i wróć przez **R**. W **58** porównaj gesty Mariana i Pająka. W **74** wybierz **2** i obserwuj próg przy wysiadaniu. Wszystkie 32 spotkania znajdziesz też w **K → Wszystkie próby**.

**[Próby 30–37](Horror/README.md#zdarzenia-w-kabinie)** · Wybierz **K → Wszystkie próby**. Na początek sprawdź **32** (zjazd na −1), **34** (Marian po zgaśnięciu światła) i **36** (spóźnione odbicie). Gdy Marian poprosi, naciśnij **2**. W próbie 36 od razu spójrz w lustro przez **F**.

**[K → Wydajność](Horror/README.md#pomiar-wydajności)** · Włącz licznik, zapamiętaj wynik i powtórz kurs przez **Backspace**. Możesz osobno wyłączyć mimikę i lustro.

**[Migotanie światła](Horror/README.md#27-migotanie-światła)** · Wybierz **K → Wszystkie próby → 27**. Gdy Marian poprosi o piętro, naciśnij **2**, potem **F**. Przy każdym przygaszeniu światła w lustrze pojawi się Negatyw. **Backspace** powtarza próbę, a **K → 24** przywraca serię kursów.

**[Żywe obrazy](Horror/README.md#28-żywe-obrazy) i [gasnący korytarz](Horror/README.md#29-gasnący-korytarz)** · **K → Wszystkie próby → 28** lub **29**. Oba zdarzenia działają na każdym piętrze, a w zwykłej grze pojawiają się losowo.

**[Test Mariana V3](Horror/MarianV3.md)** · Po prośbie o piętro otwórz panel klawiszem **K**. Porównaj twarz w kabinie (**R**) i w lustrze (**F**). Użyj **Sprawdź głos**, żeby obejrzeć mimikę podczas tej samej wypowiedzi. Zaczekaj 10 sekund po jego prośbie albo wybierz błędne piętro. **Backspace** powtarza próbę od początku. Pozostałych gości włączysz w [menu](Horror/README.md#nocna-zmiana).

## Gdzie co jest

| Folder | Zawartość |
| --- | --- |
| [Horror](Horror/README.md) | Aktualna gra. Sterowanie, trasy pasażerów, edycja sceny i budowanie wersji Windows. |
| [Modele](Modele/README.md) | Oryginały modeli, postacie przygotowane do animowania oraz [źródła korytarzy i kabiny](Modele/Korytarze/README.md). Tutaj trafiają kolejne pliki z Meshy. |
| [Archiwum/Hotel](Archiwum/Hotel/README.md) | Wcześniejszy projekt Unity i jego wersja przeglądarkowa. |

Sam folder `Horror` wystarcza do uruchomienia gry. [Archiwum 23 dawnych zdarzeń](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/Horror/README.md#konsola-administratora) zawiera opis, scenę i kod sprzed zmiany.
