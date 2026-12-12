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

Płatków zdobywa się mało, więc każdy jest coś wart. Za to wszystko kosztuje niewiele:

| Element                                   | Cena w płatkach                          |
|-------------------------------------------|------------------------------------------|
| **Lucky Charm** – lepsze szanse na rzadkie kwiaty przez całą wyprawę | 30                 |
| **Mystery Seeds** – 3 losowe nasiona, duża szansa na rzadkie        | 40                 |
| **Grow now** – roślina rośnie o 1 dzień od razu                     | 5 / 10 / 20 (zależnie od rzadkości) |
| Zamrożenie serii (Streak Freeze)          | 25                                       |
| Nowa grządka                              | 25, 50, 75, 100, 150, 200, 300, 400      |

**Nasion nie da się kupić za płatki.** Zdobywa się je tylko na wyprawach, przy zbiorze (50% szans przy pełnym zdrowiu rośliny), w minigierce albo w Mystery Seeds.

## Skąd gracz ma kwiaty i płatki za darmo

- **Wyprawy (główne źródło kwiatów, bez limitu):** gracz naprawdę chodzi z telefonem. Co 200 m jest 40% szans na losowe nasiono.
  Im dłuższy spacer, tym rzadsze kwiaty: do 1 km głównie pospolite, od 1 km więcej rzadkich, od 3 km „dzikie tereny”. Każdy kilometr daje +2 płatki.
- **Minigierka Garden Rush (na złą pogodę):** 30 sekund klikania kwiatów, omijania chwastów. 3 nagradzane gry dziennie: do 2 płatków za grę i 35% szans na nasiono przy wyniku 40+.
- **Rynek:** kwiaty sprzedaje się za 1–15 płatków (zależnie od rzadkości), „kwiat dnia” za podwójną cenę.
- **Codzienne podlewanie:** 1–3 płatki dziennie, a za serię 7 / 14 / 30 dni bonus 5 / 10 / 25 płatków.
- **Reklama z nagrodą** (LevelPlay / Unity Ads): **+5 płatków**, maksymalnie **3 reklamy dziennie**.

## Dlaczego warto kupić płatki

Za darmo gracz zbiera kilka płatków dziennie. Paczka 100 płatków za $0.99 to od razu np. 3 Lucky Charmy albo 2 Mystery Seeds,
czyli dużo rzadkich kwiatów bez czekania. Płatki z paczki starczają na długo, bo wszystko w grze kosztuje mało.
