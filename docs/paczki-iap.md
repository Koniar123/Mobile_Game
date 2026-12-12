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


## Główny cel: ulepszenia ogrodu (Garden upgrades)

Stałe ulepszenia kupowane za płatki w sklepie. Każde ma 3 poziomy, razem 15. Za poziomy gracz dostaje tytuły:
Beginner → Gardener (3) → Skilled Gardener (6) → Expert Gardener (10) → **Master Gardener (15)**.
Wszystkie kosztują razem ok. 1750 płatków, więc to cel na kilka miesięcy gry albo powód, żeby kupić paczkę.

| Ulepszenie            | Co daje (na poziom)                          | Ceny (poz. 1 / 2 / 3) |
|-----------------------|----------------------------------------------|-----------------------|
| Rich Soil             | +1 kwiat z każdego zbioru                    | 40 / 100 / 200        |
| Green Thumb           | +10% szans na nasiono przy zbiorze           | 30 / 80 / 160         |
| Explorer Boots        | szukanie nasion co 170 / 140 / 110 m zamiast 200 m | 50 / 120 / 250  |
| Market Stall          | +10% cen na rynku                            | 60 / 150 / 300        |
| Golden Watering Can   | większe pole „Perfect” przy podlewaniu       | 25 / 60 / 120         |

## Minigierka przy podlewaniu

Kropla jeździ po pasku, gracz klika „Pour!”, gdy jest w zielonym polu. **Perfect** = roślina odzyskuje 1 serce,
a co 2 idealne podlania dają +1 kwiat przy zbiorze. Pudło nie karze – roślina i tak jest podlana.
## Skąd gracz ma nasiona za darmo

- **Wyprawy (główne źródło, bez limitu):** prawdziwy spacer z telefonem, co 200 m 40% szans na losowe nasiono.
  Im dłuższy spacer, tym rzadsze kwiaty: do 1 km głównie pospolite, od 1 km więcej rzadkich, od 3 km „dzikie tereny”.
- **Zbiór:** 50% szans na nasiono, jeśli roślina miała pełne zdrowie.
- **Minigierka Garden Rush (na złą pogodę):** 3 nagradzane gry dziennie, za 800+ punktów 50% szans na nasiono, za 1200+ nasiono na pewno, za 1800+ rzadkie nasiono.
- **Seria dni podlewania:** za 7 / 14 / 30 dni prezent 1 / 2 / 3 rzadsze nasiona.
- **Reklama z nagrodą** (LevelPlay / Unity Ads): darmowe nasiono, maksymalnie 3 reklamy dziennie.

## Dlaczego warto kupić płatki

Farma z kilkoma grządkami zarabia mniej więcej 5–15 płatków dziennie, zależnie od tego, jakie kwiaty rosną.
Paczka 100 płatków za $0.99 to więc około tygodnia pracy farmy naraz: np. 2 poziomy ulepszeń ogrodu, 3 Lucky Charmy
albo 2 Mystery Seeds i nowa grządka. Gracz, który nie płaci, może zdobyć wszystko samą grą, tylko wolniej.
Zakup jest skrótem, a nie warunkiem gry.
