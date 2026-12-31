# Testy

[Start](../README.md) · [Kontrola w Unity](../Horror/README.md#kontrola-projektu) · [Mapa kodu](../AGENTS.md)

Testy sprawdzają grę bez Unity. Kompilują cały kod, otwierają prawdziwą scenę `Winda.unity`, naciskają klawisze i rozgrywają próbne noce. Na GitHubie uruchamiają się same po każdej zmianie.

## Wynik na GitHubie

Otwórz [zakładkę Actions](https://github.com/pabloosss/Horror/actions). Zielony znak oznacza, że wszystko działa. Czerwony otwiera listę sprawdzeń z opisem błędu i miejscem w kodzie. O nieudanym sprawdzeniu GitHub zwykle wysyła też e-mail do autora zmiany.

Test można uruchomić ponownie przyciskiem **Run workflow** na stronie **Testy**. Wyniki się powtarzają, bo gra dostaje w testach zawsze te same liczby losowe.

## Uruchomienie na komputerze

Potrzebny jest [.NET SDK](https://dotnet.microsoft.com/download) w wersji 8 lub nowszej. Unity może być zamknięte. W katalogu repozytorium wpisz:

```sh
dotnet run --project Testy/Sprawdzian
dotnet run --project Testy/Sprawdzian -- pasaż
```

Drugie polecenie uruchamia tylko te sprawdzenia, które mają w nazwie podany fragment.

## Co jest sprawdzane

| Sprawdzenie | Zakres |
| --- | --- |
| Kompilacja | Kod gry i edytora, także tak, jak Unity buduje wersję dla Windows. |
| Pliki `.meta` | Każdy zasób ma swój plik i własny numer `guid`. Bez tego Unity gubi powiązania. |
| Linki i katalog zdarzeń | Odnośniki w dokumentach prowadzą do istniejących plików i nagłówków. Każda próba z konsoli ma opis. |
| **Hotel → Sprawdź…** | Wszystkie sprawdzenia z menu Unity. Nowe dołączają same. |
| Powiązania w scenie | Pola skryptów w `Winda.unity` do czegoś prowadzą. |
| Menu, księga i pasażerowie | Opcje, pauza, zapiski i strona gości działają z klawiatury. |
| Próby z konsoli **K** | Każda się uruchamia, pokazuje swoje zdarzenie i powtarza przez **Backspace**. |
| Zwykłe noce | Każdy skład gości i operator, który się myli, patrzy w lustro, otwiera księgę i zatrzymuje grę. |
| Nowy pasażer | Gość dodany na próbę samą [kartą](../Horror/Postacie.md#nowy-pasażer) wsiada, jeździ i jest w menu, raporcie oraz konsoli. |
| [Tempo straszenia](../Horror/README.md#kiedy-straszy) | Udział strasznych kursów i długość spokojnych przerw przy szybkim i wolnym operatorze. Noc o tym samym numerze przebiega tak samo. |
| Powtórki | Po wielokrotnym **Backspace** nie przybywa obiektów, dźwięków ani obrazów. |
| Przypadkowe klawisze | Kilkadziesiąt tysięcy klatek z losowymi klawiszami i kliknięciami. |

Po każdej klatce testy pilnują też stałych zasad: w kabinie widać najwyżej jednego pasażera, kości modeli i kamera są na miejscu, winda nie jedzie z otwartymi drzwiami, a gra nie zgłasza błędów.

**Czego testy nie zobaczą.** Zastępnik Unity nie rysuje obrazu i nie odtwarza dźwięku. Wygląd, brzmienie, głos Windows i wydajność trzeba ocenić w Unity.

## Gdy testy nie znają elementu Unity

Błąd kompilacji w rodzaju „`Mathf` does not contain a definition for…” oznacza, że gra używa czegoś, czego zastępnik jeszcze nie ma. Dopisz ten element w odpowiednim pliku katalogu [Unity](Unity) tak, żeby działał jak w prawdziwym Unity. Jeśli nie da się tego zrobić wiernie, niech zgłasza `NotSupportedException`.

## Po zmianie modelu lub klipu

GitHub nie pobiera ciężkich plików FBX. Testy korzystają z małych plików `.szkielet` z kośćmi i ruchem. Po podmianie modelu uruchom [eksport.py](Dane/eksport.py) w Blenderze:

```sh
blender -b -P Testy/Dane/eksport.py
```

Jeśli o tym zapomnisz, testy pokażą ostrzeżenie. Nowy model dopisz do listy `MODELE` na początku skryptu.

## Jak dodać sprawdzenie

Najprościej dodać w [LiftChecks](../Horror/Assets/Editor/LiftChecks.cs) metodę z atrybutem `[MenuItem("Hotel/Sprawdź …")]`. Działa wtedy w Unity i tutaj. Sytuacje, które wymagają naciskania klawiszy w całej scenie, opisuje [Game.cs](Sprawdzian/Game.cs).

| Katalog | Zawartość |
| --- | --- |
| [Unity](Unity) | Zastępnik Unity: matematyka, obiekty, pętla gry, wejście, interfejs. |
| [Gra](Gra), [Edytor](Edytor) | Projekty, które kompilują `Horror/Assets/Code` i `Horror/Assets/Editor`. |
| [Sprawdzian](Sprawdzian) | Wczytywanie sceny, gracz sterowany przez test i same sprawdzenia. |
| [Dane](Dane) | Szkielety i ruchy postaci. |
