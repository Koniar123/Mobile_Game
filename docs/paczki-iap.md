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

| Element                    | Cena w płatkach         |
|----------------------------|-------------------------|
| Nasiona (Daisy, Dandelion) | 5                       |
| Nasiona (Chamomile)        | 8                       |
| Nasiona (Corn Poppy)       | 10                      |
| Nasiona (Cornflower, Forget-me-not) | 15             |
| Nasiona (Wood Anemone)     | 18                      |
| Nasiona (Heather)          | 20                      |
| Zamrożenie serii (Streak Freeze) | 100               |
| Nowa grządka               | 50, 100, 150… (rośnie)  |

Lily of the Valley i Marsh Marigold nie są w sklepie – można je znaleźć tylko na wyprawach.

## Darmowe płatki

- Codzienne podlewanie: nagroda za serię dni (im dłuższa seria, tym większy bonus, max +30%).
- Reklama z nagrodą (LevelPlay / Unity Ads): **+20 płatków**, maksymalnie **5 reklam dziennie**.
