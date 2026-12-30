# Korytarze, kabina i menu

Skrypty rysują tekstury, budują geometrię, liczą światło w Blenderze i zapisują wszystko w projekcie Unity razem ze sceną. Nie korzystają z płatnych usług ani z cudzych tekstur.

## Przygotowanie

Potrzebny jest Python 3.13 i pakiety:

```sh
pip install bpy numpy scipy opencv-python-headless pillow cairocffi xatlas xxhash pyoidn
```

## Zmiana wyglądu

Uruchamiaj w tym katalogu. Zwykle wystarczy jeden lub dwa kroki.

| Co zmieniasz | Polecenia |
| --- | --- |
| Tapety, drewno, dywany | `python3 tekstury.py`, potem `python3 eksport.py materialy` |
| Obrazy, tabliczki, panel przycisków | `python3 obrazy.py`, potem `python3 eksport.py materialy` |
| Upiorne wersje obrazów | `python3 postacie.py`, `python3 zywe.py` |
| Kolory i połysk materiałów | [materialy.py](materialy.py), potem `python3 eksport.py materialy` |
| Meble, ściany, lampy na piętrze 3 | [pietra.py](pietra.py), `python3 podglad.py 3 .`, `python3 wypiek.py 3`, `python3 eksport.py` |
| Kabina i przyciski | [kabina.py](kabina.py), `python3 wypiek.py K`, `python3 eksport.py` |
| Grafiki menu | `python3 menu.py`, potem `python3 eksport.py materialy` |
| Zdjęcia w księdze, karta raportu | [Portrety gości](../Ksiega), potem `python3 ksiega.py` |

`wypiek.py` liczy jedno piętro około trzech minut na dwóch rdzeniach. Wyniki trzyma w `/tmp/korytarze`, więc na nowym komputerze policz wszystkie pomieszczenia przed pełnym eksportem: `python3 wypiek.py 0 1 2 3 4 5 6 7 K`.

`eksport.py` można uruchamiać wielokrotnie. Najpierw usuwa ze sceny własne obiekty (numery od 910000000), potem tworzy je od nowa. Reszty sceny nie zmienia.

## Pliki

| Plik | Rola |
| --- | --- |
| [klocki.py](klocki.py) | Narzędzia do modelowania w osiach Unity: listwy, tralki, rury, tkaniny. |
| [czesci.py](czesci.py) | Drzwi, boazerie, kinkiety, fotele i inne wyposażenie. |
| [pietra.py](pietra.py) | Recepcja i siedem korytarzy. |
| [kabina.py](kabina.py) | Winda, drzwi, lustro i panel. |
| [scena.py](scena.py), [podglad.py](podglad.py) | Materiały i kamera gracza w Blenderze. |
| [wypiek.py](wypiek.py) | Światło, cienie i odbicia. |
| [eksport.py](eksport.py) | FBX, materiały, pliki `.meta` i scena `Winda.unity`. |

## Ustalenia

1. Podłoga leży na wysokości 0, bo tuż nad nią gra rysuje cień pod butami pasażera.
2. Pasażerowie przechodzą przez pas od -0,6 do 1,55 m w bok i do 4 m w głąb. Nie stawiaj tam mebli.
3. `Wnętrze/Światło` i `Wnętrze/Plafon` zachowują nazwy, bo szuka ich `CabinFlicker`.
4. Obraz, który ma ożywać, potrzebuje klatek z [zywe.py](zywe.py): 0 to zwykły obraz, 1–19 przemiana, 20–31 pętla.
