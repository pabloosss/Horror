# Zmiennik

Horror psychologiczny z perspektywy nocnego operatora windy w polskim hotelu z lat 90. Na ośmiu przystankach obserwujesz korytarz, pasażera i jego odbicie. Teraz testujemy zwykłe zachowania pasażerów. [Marian · karta postaci, zachowania i 30 kwestii](Horror/Marian.md).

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

1. W Unity Hub dodaj **[Horror](Horror)**, czyli folder zawierający `Assets`, `Packages` i `ProjectSettings`. Wybierz Unity 6 **6000.0.40f1**.
2. W edytorze wybierz **Hotel → Otwórz windę** i kliknij **Play**.
3. Kliknij okno **Game**. Zaczekaj, aż biznesmen wsiądzie i poprosi o piętro. Kliknij przycisk w kabinie albo naciśnij cyfrę **0–7**. Na miejscu gość sam wysiądzie. Po pomyłce przypomni cel.
4. Winda sama odpowiada na następne wezwanie. **F** pokazuje lustro, **R** przywraca widok drzwi.

**Nocna zmiana** · Goście sami wsiadają, proszą o piętro i wysiadają. **G** otwiera [księgę gości](Horror/README.md#księga-gości) z portretami, numerami pięter i godzinami wezwań. [Zasady i sterowanie](Horror/README.md#pierwszy-kurs).

**[Test Mariana V3](Horror/MarianV3.md)** · Wybierz **K → 24**. Po prośbie o piętro wybierz **K → Gesty → Pokaż odbitkę** lub **K → Sprawdź głos**. Księga pod **G** pokazuje nastrój i zmęczenie. W tej serii jeździ tylko Marian, między parterem a piętrami 2 i 7. Zaczekaj 10 sekund po jego prośbie albo wybierz błędne piętro. **Backspace** powtarza próbę od początku. **K → 00** przywraca zwykłą zmianę.

## Gdzie co jest

| Folder | Zawartość |
| --- | --- |
| [Horror](Horror/README.md) | Aktualna gra. Sterowanie, trasy pasażerów, edycja sceny i budowanie wersji Windows. |
| [Modele](Modele/README.md) | Oryginały modeli i postacie przygotowane do animowania. Tutaj trafiają kolejne pliki z Meshy. |
| [Archiwum/Hotel](Archiwum/Hotel/README.md) | Wcześniejszy projekt Unity i jego wersja przeglądarkowa. |

Sam folder `Horror` wystarcza do uruchomienia gry. [Archiwum 23 dawnych zdarzeń](https://github.com/pabloosss/Horror/blob/archiwum/eventy-windy/Horror/README.md#konsola-administratora) zawiera opis, scenę i kod sprzed zmiany.
