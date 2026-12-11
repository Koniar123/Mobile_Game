# Flower Farm – lista paczek w sklepie Google Play

Autor: Kacper Koniarczyk
Gra: Flower Farm (Android, Unity 6.6)
Package name: `com.koniar.flowerfarm`

W sklepie Google Play sprzedawane są tylko **płatki** (waluta gry). Wszystkie produkty są **konsumowalne**
(typ *Consumable* w Unity IAP), więc można je kupować wiele razy. Płatków nie da się wypłacić ani zamienić z powrotem na pieniądze.

## Produkty w aplikacji (Google Play Console → Monetyzacja → Produkty w aplikacji)

| Product ID      | Nazwa w sklepie   | Typ        | Zawartość   | Cena (USD / PLN) | Uwagi                       |
|-----------------|-------------------|------------|-------------|-----------:|-----------------------------|
| `petals_small`  | Handful of Petals | Consumable | 100 płatków | $0.99 / 3,99 zł | paczka startowa             |
| `petals_medium` | Basket of Petals  | Consumable | 600 płatków | $4.99 / 19,99 zł | +20% płatków za złotówkę    |
| `petals_large`  | Cart of Petals    | Consumable | 1300 płatków | $9.99 / 39,99 zł | „najlepsza oferta”, +30%    |

Product ID w Google Play muszą być identyczne jak w kodzie (`Assets/Scripts/IapManager.cs`, lista `packs`).

## Na co gracz wydaje płatki (w grze, nie w Google Play)

| Element                                   | Cena w płatkach                          |
|-------------------------------------------|------------------------------------------|
| **Lucky Charm** – lepsze szanse na rzadkie kwiaty przez całą wyprawę | 120                |
| **Mystery Seeds** – 3 losowe nasiona, duża szansa na rzadkie        | 150                |
| **Grow now** – roślina rośnie o 1 dzień od razu                     | 15 / 30 / 50 (zależnie od rzadkości) |
| Zamrożenie serii (Streak Freeze)          | 100                                      |
| Nowa grządka                              | 100, 200, 350, 500, 750, 1000, 1500, 2000 |
| Nasiona: Daisy, Dandelion                 | 12                                       |
| Nasiona: Chamomile / Corn Poppy           | 18 / 20                                  |
| Nasiona: Cornflower, Forget-me-not        | 40                                       |
| Nasiona: Wood Anemone / Heather           | 45 / 50                                  |

Lily of the Valley i Marsh Marigold nie są w sklepie – można je znaleźć tylko na wyprawach albo w Mystery Seeds.

## Skąd gracz ma kwiaty i płatki za darmo

- **Wyprawy (główne źródło kwiatów):** gracz naprawdę chodzi z telefonem. Co 200 m jest 40% szans na losowe nasiono.
  Im dłuższy spacer, tym rzadsze kwiaty: do 1 km głównie pospolite, od 1 km więcej rzadkich, od 3 km „dzikie tereny” z największą szansą na bardzo rzadkie. Każdy przebyty kilometr daje +10 płatków.
- Zbiór kwiatów: 2 kwiaty do sprzedania na rynku; nasiono wraca tylko czasem (35% przy pełnym zdrowiu rośliny).
- Codzienne podlewanie: 3–8 płatków dziennie, a za pełną serię 7 / 14 / 30 dni bonus 25 / 50 / 100 płatków.
- Reklama z nagrodą (LevelPlay / Unity Ads): **+15 płatków**, maksymalnie **3 reklamy dziennie**.

## Dlaczego warto kupić płatki

Kupione nasiona dają tylko mały zysk, a najlepsze kwiaty są losowe i trzeba po nie chodzić. Płatki pozwalają to przyspieszyć:
Lucky Charm (rzadsze kwiaty na spacerze), Mystery Seeds (szansa na rzadki gatunek bez wychodzenia), Grow now (szybszy zbiór)
i Streak Freeze (ochrona serii). Paczka 100 płatków za $0.99 to np. jeden Lucky Charm albo zamrożenie serii.
