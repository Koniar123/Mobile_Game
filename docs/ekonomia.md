# Gospodarka – symulacja i nowe liczby

Symulacja: `tools/econ/sim.py` (uruchom: `python3 tools/econ/tune.py '{...}'`). Odwzorowuje dzień po dniu:
sadzenie, podlewanie, serca, zbiory, zwrot nasion, sprzedaż z bonusem serii i straganu, zamówienia,
spacery (znaleziska, cel dzienny, skrzynki za 1/3/5 km), darmową skrzynkę, dbanie o siebie, poziomy,
dziennik oraz zakupy grządek i ulepszeń. Każdy typ gracza to 120 przebiegów, wynik to mediana.

Typy graczy:

| Typ | Gra w dni | Spacer dziennie | Dbanie o siebie | Zamówienia |
|---|---|---|---|---|
| Okazjonalny (casual) | 80% dni | 0,8–1,8 km | 2 zadania | 1 |
| Regularny | 95% dni | 1,5–3,5 km | 3 | 2 |
| Spacerowicz | 98% dni | 4–8 km | 4 | 3 |
| Bez spacerów | 95% dni | 0,1–0,4 km | 3 | 2 |

„+PAY” oznacza, że gracz kupił pakiet startowy w 3. dniu.

## Przed zmianą (gra była za hojna)

| Gracz | Płatki/dzień (śr. do dnia 30) | 12 grządek | 20 grządek | Wszystkie ulepszenia | Poziom 30 | Karnet w 1. miesiącu |
|---|---|---|---|---|---|---|
| Okazjonalny | ~230 | dzień 19 | dzień 63 | dzień 80 | dzień 102 | 30/30 |
| Regularny | ~530 | dzień 12 | dzień 38 | dzień 49 | dzień 67 | 30/30 |
| Spacerowicz | ~780 | dzień 9 | dzień 29 | dzień 39 | dzień 52 | 30/30 |

Wniosek: paczka 300 płatków za 9,99 zł była warta mniej niż jeden dzień gry. Pakiet startowy przyspieszał
wszystko o 2–3 dni, a karnet każdy kończył za darmo. Nie było powodu, żeby płacić.

## Po zmianie

| Gracz | Płatki/dzień (do d30 / do d90) | 8 grządek | 12 grządek | 20 grządek | Poziom 10 | Poziom 30 | Karnet w 1. miesiącu |
|---|---|---|---|---|---|---|---|
| Okazjonalny | 116 / 156 | dzień 10 | dzień 45 | > 6 mies. | dzień 30 | > 6 mies. | 15/30 |
| Okazjonalny + pakiet | 164 / 179 | dzień 3 | dzień 36 | > 6 mies. | dzień 27 | – | 18/30 |
| Regularny | 249 / 369 | dzień 6 | dzień 26 | dzień 110 | dzień 18 | dzień 157 | 30/30 |
| Regularny + pakiet | 300 / 396 | dzień 3 | dzień 21 | dzień 105 | dzień 17 | dzień 154 | 30/30 |
| Spacerowicz | 388 / 601 | dzień 4 | dzień 18 | dzień 77 | dzień 13 | dzień 117 | 30/30 |
| Bez spacerów | 152 / 185 | dzień 9 | dzień 37 | > 6 mies. | dzień 24 | > 6 mies. | 22/30 |

- Pierwszy tydzień dalej jest szybki: nowe grządki co 1–2 dni, poziom co 1–2 dni.
- Później cele są długie: 20 grządek po ok. 4 miesiącach, poziom 30 (Złoty ogród) po ok. 5 miesiącach, wszystkie ulepszenia po ok. pół roku.
- Paczka 300 płatków to 2–3 dni gry okazjonalnego gracza, a pakiet startowy (800) to około tygodnia.
- Karnet: okazjonalny gracz kończy ok. połowy, więc reklama (+25 XP) i Złoty karnet mają sens. Regularny gracz kończy go w miesiąc.
- Spacer nadal daje najwięcej, zgodnie z ideą gry.

### Co zmieniono w kodzie

| Parametr | Było | Jest |
|---|---|---|
| Znalezisko na spacerze co | 200 m | 300 m |
| Szansa na zwrot nasiona | 35% | 30% |
| Ceny na rynku | 100% | 55% (`FarmManager.SellScale`) |
| Nagroda za zamówienie | wartość × 1,8 | wartość × 1,4 |
| Maks. bonus serii | +30% | +20% |
| Stragan (ulepszenie) | +10% za poziom | +7% za poziom (pierwsze 3) |
| Koszt ulepszeń | 30/20/30/40/15 × 1,9^poz. | 90/60/90/120/45 × 1,9^poz. |
| Grządki 5–20 | 30 … 2400 (razem 12 980) | 40 … 4700 (razem 25 450) |
| Punkty na poziom | 30 + 25·L | (30 + 25·L) · (1 + L/15) |
| Punkty na poziom karnetu | 70 | 120 |

## Rywalizacja, która zachęca do wydawania

1. **Dopalacz wyścigu**: ×1,5 punktów wyścigu do północy za 120 płatków, najwyżej 2 razy w tygodniu.
   Znajomi widzą przy Twoim nicku napis „DOPALACZ!”, więc mają powód, żeby odpowiedzieć tym samym.
2. **Dodatkowe naloty**: +3 naloty na dziś za 60 płatków, raz dziennie.
3. **„Ktoś Cię wyprzedza!”**: gdy znajomy Cię wyprzedzi, pojawia się okienko z przyciskiem dopalacza.
4. **„Ostatni dzień wyścigu!”**: w niedzielę, gdy do wyższego miejsca brakuje niewiele, pojawia się propozycja dopalacza (raz w tygodniu).
5. **Za mało płatków**: zamiast suchego komunikatu pojawia się okienko z przyciskiem „Do sklepu”, który otwiera paczki płatków.

Pętla: rywalizacja → chęć wygrania → płatki → paczka za 10–50 zł. Limity (2 dopalacze w tygodniu, ×1,5 zamiast ×2)
sprawiają, że gracz bez wydatków dalej może wygrać spacerami. To ważne, żeby gra nie była „płać, żeby wygrać”,
bo to zniechęca większość graczy i psuje opinie w sklepie.
