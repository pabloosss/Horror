# Zmiennik • Winda

## Uruchomienie w Unity 6

1. W Unity Hub dodaj katalog `Horror` zawierający foldery `Assets`, `Packages` i `ProjectSettings`. Wersja projektu to 6000.0.40f1 z wbudowanym rendererem.
2. Wybierz **Hotel → Otwórz windę** lub otwórz scenę `Assets/Scenes/Winda.unity`.
3. Naciśnij **Play**. Kabina stoi na parterze z otwartymi drzwiami. Kliknij **4** na panelu, poczekaj na otwarcie drzwi i wybierz **0**, żeby wrócić.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| Lewy przycisk myszy lub cyfry 0–4 | Wybór piętra |
| Przytrzymany prawy przycisk myszy i ruch myszy | Rozejrzenie się z miejsca operatora |
| R lub środkowy przycisk myszy | Powrót do widoku na drzwi i panel |

## Scena

W hierarchii są dwie główne grupy. **Winda** zawiera kabinę, kamerę, wskaźnik i panel. **Piętra** zawierają pięć przystanków oddalonych od siebie o 3,2 m. Każdy ma własny korytarz i drzwi szybowe. Obiekty można edytować przed włączeniem Play.

Po wybraniu piętra drzwi kabiny i przystanku zamykają się razem. Kabina rusza, przyspiesza i hamuje. Wskaźnik pokazuje najbliższe piętro. Po zatrzymaniu otwierają się drzwi kabiny i tylko tego przystanku. Kolejne piętro wybierasz po pełnym otwarciu drzwi. Kamera pozostaje w kabinie.

W komponencie `LiftStation` można zmienić czas otwierania drzwi i prędkość jazdy. Rozstaw pięter i szerokość skrzydła odpowiadają geometrii sceny. Zmieniając te wymiary, dopasuj też obiekty w hierarchii.

## Kontrola projektu

**Hotel → Sprawdź scenę windy** sprawdza powiązania, siatki, materiały i shader cyfr. Test ruchu obejmuje 20 tras przy krokach czasowych odpowiadających 24, 60 i 144 FPS. Sam test ruchu uruchomisz też przez **Hotel → Sprawdź ruch windy**.

**Hotel → Zbuduj wersję Windows x64** tworzy grę w `Builds/Winda` po zainstalowaniu obsługi tej platformy w Unity. Przenoś cały katalog razem z plikiem `Zmiennik.exe`.

## Zawartość repozytorium

Projekt Unity znajduje się w katalogu **Horror**. W ustawieniach kompilacji aktywna jest tylko scena **Winda**. W tej scenie nie ma pasażerów, telefonu, zdarzeń fabularnych ani mechanik horroru.

Poprzedni prototyp pozostaje w `Assets/Scenes/Hotel.unity`. Jego narzędzia znajdziesz w menu **Hotel → Poprzedni prototyp**. Import dodatkowego modelu gościa dotyczy tylko starszego prototypu. Wcześniejsza wersja przeglądarkowa jest zachowana w katalogu `Browser`.
