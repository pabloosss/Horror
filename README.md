# Zmiennik

Warszawa, listopad 1995. Zaczynasz nocny dyżur w windzie hotelu Polonez. Gość prosi na drugie piętro. Patrzy na zegarek. Przez chwilę masz wrażenie, że w lustrze patrzy prosto na ciebie.

Pierwsza wersja obejmuje jedną zmianę od 22:00 do 06:00, pięć poziomów (0–4), 13 kursów i sześć telefonów z recepcji. Po pomyłce po prostu wybierz właściwe piętro. Gra nie ma walki, śmierci ani limitu czasu na decyzje.

## Szybki start w przeglądarce

W głównym katalogu repozytorium wykonaj w Node.js polecenie

```sh
node Horror/Browser/pack.mjs
```

Otwórz powstały plik `Horror/Browser/dist/Zmiennik.html` w Chrome lub Edge. Gra działa offline. Skrypt pakuje grafiki, dźwięki, czcionki i scenariusz do jednego pliku bez instalowania pakietów. Plik `Browser/index.html` jest szablonem dla skryptu.

Klikaj przyciski pięter lub użyj klawiszy **0–4**. Telefon odbierasz kliknięciem albo **spacją**. Kliknij lustro lub korytarz, żeby przyjrzeć się szczegółom. Kolejne kliknięcie oddala widok. **Esc** otwiera pauzę i ustawienia, **F** przełącza pełny ekran, a **M** wycisza dźwięk. Pauza pozwala ograniczyć miganie światła. Gra zapisuje postęp lokalnie, jeśli przeglądarka zezwala na zapis. Otwórz ponownie ten sam plik w tym samym profilu.

## Projekt Unity 3D

1. W Unity Hub dodaj katalog `Horror` zawierający `Assets`, `Packages` i `ProjectSettings`. Projekt jest przygotowany dla Unity 6 (6000.0.40f1) i wbudowanego renderera.
2. Otwórz `Assets/Scenes/Hotel.unity` i wybierz **Play**. Skrypt buduje kabinę po rozpoczęciu gry. Jeśli edytor pyta o obsługę wejścia, projekt korzysta z klasycznego Input Managera.
3. Uruchom zmianę klawiszem **Enter**. Przytrzymaj prawy przycisk myszy i przeciągnij, aby się rozejrzeć. Kółko przybliża obraz, **R** przywraca kamerę, **Tab** przypomina cel. Piętra, telefon, pauza i wyciszenie działają jak w wersji przeglądarkowej.
4. Wybierz **Hotel → Sprawdź zasoby**. Po zainstalowaniu modułu budowania dla Windows wybierz **Hotel → Zbuduj wersję Windows x64**. Wynikiem jest katalog `Builds/Windows` z plikiem `Zmiennik.exe` i wymaganymi plikami obok niego.

Wersja Unity tworzy geometrię kabiny i korytarza, fizyczne przyciski i lustro z osobną kamerą. Wersja przeglądarkowa składa widok z warstw 2D i ma własne sterowanie kamerą. Oba warianty korzystają z tych samych kwestii, scenariusza i dźwięków. Wygląd i drobne zdarzenia różnią się między wersjami. Zapisy są osobne.

Postacie są nieruchome. Edytor próbuje zaimportować model 30K OBJ z sąsiedniego folderu `Humano_01BusinessOffice_01_Rhino` do lokalnego katalogu `GuestCache`. Gdy go brakuje, gra dysponuje zastępczą sylwetką. Materiały potwora z katalogu `Monster` pozostają w formacie Unreal. Zmiennik korzysta z własnej grafiki. Dialogi są wyświetlane jako polskie napisy. Czcionki przeglądarkowe są dołączone z licencjami w `Horror/Browser/fonts`.

## Scenariusz i sprawdzanie zmian

W `Horror/Assets/Resources/Data/night.json` każda pozycja określa godzinę, piętro odbioru i docelowe, pasażera, wydarzenie, kwestię i ewentualny telefon po dojeździe. Grafik prowadzi przez całą zmianę. Drobne dźwięki oraz czas pojawienia się części zjawisk zmieniają się pomiędzy rozgrywkami.

```sh
node Horror/Browser/check.mjs
```

Test symuluje zmianę przy krokach czasowych odpowiadających 24, 60 i 144 FPS. Sprawdza obsługę pomyłek, telefony, działanie zapisu i dotarcie do świtu. Po zmianie danych lub grafiki uruchom ponownie skrypt pakujący. Kompilację Unity i docelową wydajność trzeba zweryfikować w edytorze.
