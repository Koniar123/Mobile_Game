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

## Skąd się biorą płatki

**Płatki zarabia się tylko na plonach.** Gracz zbiera kwiaty z farmy i sprzedaje je na rynku (Market).
Ceny: 2–8 płatków za zwykłe i rzadkie kwiaty, 15–20 za bardzo rzadkie. Premia za serię dni podnosi ceny (do +30%),
a „kwiat dnia” sprzedaje się za podwójną cenę. Druga droga to zakup płatków w Google Play.

## Na co gracz wydaje płatki

| Element                                   | Cena w płatkach                          |
|-------------------------------------------|------------------------------------------|
| **Lucky Charm** – lepsze szanse na rzadkie kwiaty przez całą wyprawę | 30                 |
| **Mystery Seeds** – 3 losowe nasiona, duża szansa na rzadkie        | 40                 |
| **Grow now** – roślina rośnie o 1 dzień od razu                     | 5 / 10 / 20 (zależnie od rzadkości) |
| Zamrożenie serii (Streak Freeze)          | 25                                       |
| Nowa grządka                              | 25, 50, 75, 100, 150, 200, 300, 400      |

**Nasion nie da się kupić za płatki.**

## Skąd gracz ma nasiona za darmo

- **Wyprawy (główne źródło, bez limitu):** prawdziwy spacer z telefonem, co 200 m 40% szans na losowe nasiono.
  Im dłuższy spacer, tym rzadsze kwiaty: do 1 km głównie pospolite, od 1 km więcej rzadkich, od 3 km „dzikie tereny”.
- **Zbiór:** 50% szans na nasiono, jeśli roślina miała pełne zdrowie.
- **Minigierka Garden Rush (na złą pogodę):** 3 nagradzane gry dziennie, za 800+ punktów 50% szans na nasiono, za 1200+ nasiono na pewno, za 1800+ rzadkie nasiono.
- **Seria dni podlewania:** za 7 / 14 / 30 dni prezent 1 / 2 / 3 rzadsze nasiona.
- **Reklama z nagrodą** (LevelPlay / Unity Ads): darmowe nasiono, maksymalnie 3 reklamy dziennie.

## Dlaczego warto kupić płatki

Farma z kilkoma grządkami zarabia mniej więcej 5–15 płatków dziennie, zależnie od tego, jakie kwiaty rosną.
Paczka 100 płatków za $0.99 to więc około tygodnia pracy farmy naraz: np. 3 Lucky Charmy na najbliższe spacery
albo 2 Mystery Seeds i nowa grządka. Gracz, który nie płaci, może zdobyć wszystko samą grą, tylko wolniej.
Zakup jest skrótem, a nie warunkiem gry.
