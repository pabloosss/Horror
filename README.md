# Zmiennik

Horror psychologiczny z perspektywy nocnego operatora windy w polskim hotelu z lat 90. Na ośmiu przystankach obserwujesz korytarz, pasażera i jego odbicie. Gdy biznesmen zerka na zegarek, w lustrze patrzy prosto na Ciebie.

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
4. Winda sama odpowiada na następne wezwanie. **F** pokazuje lustro, **R** przywraca widok drzwi. Zwróć uwagę, czy po wyjściu gościa jego odbicie też zniknęło.

**Nocna zmiana** · Przez pierwsze trzy kursy poznajesz zwyczaje biznesmena, Mariana i Heleny. **G** otwiera [księgę gości](Horror/README.md#księga-gości) z portretami, numerami pięter i godzinami wezwań. Goście sami wsiadają, proszą o piętro i wysiadają. Co kilka kursów możesz zauważyć drobną zmianę. Czy biznesmen już opuścił rękę? Dlaczego winda otworzyła drzwi, skoro przycisk czwartego piętra wciąż się świeci? [Zasady i sterowanie](Horror/README.md#pierwszy-kurs).

**Szybkie testy** · **K** otwiera [konsolę administratora](Horror/README.md#konsola-administratora) z 26 próbami. Porównaj **24 Marian** z **23 Marian — Negatyw**. W obu wybierz **2** i sprawdź odbicie przez **F**. Zwykłe kursy Heleny i biznesmena mają numery **25** i **26**. **Backspace** powtarza próbę. **Nowa zwykła zmiana** zaczyna grę na parterze.

## Gdzie co jest

| Folder | Zawartość |
| --- | --- |
| [Horror](Horror/README.md) | Aktualna gra. Sterowanie, zdarzenia na piętrach, edycja sceny i budowanie wersji Windows. |
| [Modele](Modele/README.md) | Oryginały modeli i postacie przygotowane do animowania. Tutaj trafiają kolejne pliki z Meshy. |
| [Archiwum/Hotel](Archiwum/Hotel/README.md) | Wcześniejszy projekt Unity i jego wersja przeglądarkowa. |

Sam folder `Horror` wystarcza do uruchomienia gry. Aby od razu zobaczyć [pajęczaka i pielęgniarkę](Horror/README.md), wybierz **K → Pajęczak w korytarzu**. Po otwarciu drzwi spójrz na korytarz, potem w lustro (**F**). Po usłyszeniu kroku wróć do drzwi (**R**).
