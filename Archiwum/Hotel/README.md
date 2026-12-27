# Hotel — wcześniejszy prototyp

Aktualną grę z windą znajdziesz w [Horror](../../Horror). Ten katalog zawiera dwa warianty wcześniejszego prototypu.

## Unity

Dodaj w Unity Hub folder `Archiwum/Hotel` i otwórz scenę [Hotel.unity](Assets/Scenes/Hotel.unity) w Unity 6 (6000.0.40f1). W menu **Hotel → Poprzedni prototyp** znajdziesz kontrolę zasobów, import pasażera i budowanie wersji Windows.

Opcjonalny import pasażera korzysta z folderu [Modele/Humano](../../Modele/Humano). Jeśli go brakuje, gra używa grafiki zastępczej.

## Przeglądarka

Uruchom poniższe polecenia z katalogu głównego repozytorium. Wystarczy Node.js.

```sh
node Archiwum/Hotel/Browser/check.mjs
node Archiwum/Hotel/Browser/pack.mjs
```

Otwórz wygenerowany plik `Archiwum/Hotel/Browser/dist/Zmiennik.html`. Obrazy, dźwięki i czcionki są osadzone w HTML, więc można grać bez połączenia z internetem.
