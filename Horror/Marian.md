# Marian · kwestie do ElevenLabs

Marian jest starszym fotografem. Zajmuje pokój na drugim piętrze. Klucze odbiera w recepcji, a na siódme jeździ fotografować miasto. Mówi do operatora, który stoi obok w niewielkiej windzie.

## Jak powinien brzmieć

> Polak około siedemdziesiątki, ciepły, lekko zachrypnięty głos. Mówi zwyczajnie, trochę wolniej, z krótką pauzą na oddech. Przy kolejnym spotkaniu lekko się uśmiecha. Kiedy winda stanie za wcześnie, poprawia operatora cierpliwie, z odrobiną zdziwienia. W pytaniu po długim czekaniu słychać niepewność. Bliski mikrofon, czysty głos, bez pogłosu.

Każdą kwestię nagraj osobno tym samym głosem. Do pola tekstu wklej tylko treść z ostatniej kolumny. Do pierwszej próby wystarczą **01, 10, 07 i 11**, w tej kolejności.

| Nazwa pliku | Moment | Tekst do nagrania |
| --- | --- | --- |
| `marian_01.mp3` | Powrót do pokoju | Dobry wieczór. Na drugie, proszę. |
| `marian_02.mp3` | Klucze w recepcji | Na parter, proszę. Klucz zostawiłem w recepcji. |
| `marian_03.mp3` | Zdjęcia na górze | Na siódme. Z góry lepiej widać miasto. |
| `marian_04.mp3` | Znajomy operator | O, znowu pan. Na drugie poproszę. |
| `marian_05.mp3` | Powrót do recepcji | Na dół, do recepcji. Na parter. |
| `marian_06.mp3` | Kolejna próba zdjęcia | Znowu na siódme. Może dziś złapię księżyc. |
| `marian_07.mp3` | Pomyłka, cel 2 | To jeszcze nie tu. Ja na drugie. |
| `marian_08.mp3` | Pomyłka, cel 0 | Chyba się nie zrozumieliśmy. Na parter. |
| `marian_09.mp3` | Pomyłka, cel 7 | Nie tutaj, proszę pana. Na siódme. |
| `marian_10.mp3` | Po 10 sekundach czekania | Przepraszam… możemy już jechać? |
| `marian_11.mp3` | Pożegnanie | Dziękuję. Spokojnej zmiany. |
| `marian_12.mp3` | Krótkie podziękowanie | O, tutaj. Dziękuję. |

## Próba w windzie

1. Otwórz **K → 24 Marian**. Po wejściu na parterze poprosi o drugie piętro. Zaczekaj 10 sekund od prośby. Sprawdzi aparat, a potem jeszcze raz spojrzy na operatora i zapyta, czy można jechać.
2. Wybierz **1**. Przy otwartych drzwiach pokręci głową i przypomni cel. Wybierz **2**. Przy wyjściu skinie głową i podziękuje.
3. Poczekaj na następny kurs. W tej próbie jeździ tylko Marian, kolejno **0 → 2 → 7 → 2 → 0**. Podczas następnej serii usłyszysz też warianty powtórnych wizyt. **Backspace** zaczyna serię od nowa, **K → 00** przywraca pełną obsadę.

## Podmiana głosu

W projekcie Unity utwórz folder `Assets/Resources/Audio/Marian` i umieść w nim wybrane nagrania. Pliki można dodawać pojedynczo. Odtwarzacz szuka klipu po nazwie bez rozszerzenia. Użyj jednej wersji każdego pliku.

Gra wybiera nagranie przed syntezą. Dla pozostałych kwestii używa polskiego głosu z Windows, a przy jego braku wyświetla napisy. [PassengerLines.cs](Assets/Code/PassengerLines.cs) łączy teksty z nazwami plików. Zachowaj ich numerację.
