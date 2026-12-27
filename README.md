# Zmiennik

Horror psychologiczny z perspektywy nocnego operatora windy w polskim hotelu z lat 90. Na pięciu przystankach obserwujesz korytarz, pasażera i jego odbicie. Gdy biznesmen zerka na zegarek, w lustrze patrzy prosto na Ciebie.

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
3. Kliknij okno **Game**. Biznesmen wsiada na parterze. W kabinie jest człowiekiem, w lustrze od początku widzisz demona. Wybierz **4**, żeby zobaczyć również wyjście. Przełączaj widok klawiszami **F** i **R**.

**Szybkie testy** · Naciśnij **K**, aby otworzyć [konsolę administratora](Horror/README.md#konsola-administratora). Wybierz jedno z 16 ustawień. **Backspace** odtwarza je od początku. **Nowa zwykła zmiana** przywraca pełną kolejność zdarzeń.

**Pierwszy kurs Heleny** · Z parteru wybierz **3**. Kiedy pasażerka wsiądzie, wybierz **0**, naciśnij **F** i obserwuj odbicie przez co najmniej 3,5 s. Klawisz **R** przerywa przemianę. Przy zamykaniu drzwi na parterze spójrz jeszcze raz w lustro. [Opis zdarzenia](Horror/README.md#helena).

## Gdzie co jest

| Folder | Zawartość |
| --- | --- |
| [Horror](Horror/README.md) | Aktualna gra. Sterowanie, zdarzenia na piętrach, edycja sceny i budowanie wersji Windows. |
| [Modele](Modele/README.md) | Oryginały modeli i postacie przygotowane do animowania. Tutaj trafiają kolejne pliki z Meshy. |
| [Archiwum/Hotel](Archiwum/Hotel/README.md) | Wcześniejszy projekt Unity i jego wersja przeglądarkowa. |

Sam folder `Horror` wystarcza do uruchomienia gry. Na drugim piętrze spotkasz [pajęczaka i pielęgniarkę](Horror/README.md). Po otwarciu drzwi spójrz na korytarz, potem w lustro (**F**). Po usłyszeniu kroku wróć do drzwi (**R**).
