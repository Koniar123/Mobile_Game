# Farma (roboczy tytuł) – gra mobilna na Androida

**Silnik:** Unity 6 (6000.6.7f1), URP, platforma docelowa Android
**Gatunek:** symulator farmy z czasem rzeczywistym + handel plonami między graczami
**Model biznesowy:** free-to-play (reklamy z nagrodą + zakupy w aplikacji)

## Krótki opis projektu

Gracz prowadzi małą farmę w telefonie. Wszystkie rośliny rosną **w prawdziwym czasie**: rzeżucha rośnie
około 10 minut, pomidor 8 godzin, a dynia całą dobę. Rośliny rosną także wtedy, gdy gra jest wyłączona.
Gdy roślina urośnie albo zaczyna jej brakować wody, gra wysyła **powiadomienie na telefon**.
Rośliny trzeba **podlewać**. Sucha roślina przestaje rosnąć, a zaniedbana usycha.

Zebrane plony mają **rzadkość** (zwykła, niepospolita, rzadka, epicka, legendarna) i działają jak
**karty kolekcjonerskie**. Można je:
- sprzedać w skupie po aktualnej cenie (ceny zmieniają się co godzinę, jak na prawdziwym rynku),
- wystawić na **rynku** innym graczom po własnej cenie,
- **wymienić** z innymi graczami (np. 3 zwykłe marchewki za 1 epicką dynię).

Za zarobione monety gracz kupuje nasiona i nowe grządki oraz zdobywa poziomy, które odblokowują nowe rośliny.

## Co już działa (prototyp)

| Funkcja | Stan |
|---|---|
| Grządki, sadzenie, podlewanie, zbiory, usychanie | gotowe |
| Prawdziwe timery (czas UTC, działa po zamknięciu gry) | gotowe |
| Powiadomienia Android (gotowa roślina, brak wody, zaraz uschnie) | gotowe (pakiet Mobile Notifications) |
| Rzadkość plonów (system "kart") | gotowe |
| Rynek: ceny zmienne co godzinę, oferty, kupno, wymiany | gotowe – offline, na symulowanych graczach |
| Poziomy i XP, odblokowywanie roślin | gotowe |
| Sklep z nasionami, zakup grządek | gotowe |
| Monetyzacja: reklama z nagrodą, pakiety diamentów, przyspieszanie wzrostu | punkty wpięte, płatności udawane (stub) |
| Zapis gry (JSON lokalnie) | gotowe |
| UI | tymczasowe, generowane z kodu – do podmiany na grafiki |
| Narzędzia testowe (przewijanie czasu, podgląd powiadomień) | gotowe (tylko w edytorze i w buildzie deweloperskim) |

## Plan dalszych prac

1. **Grafika i UI:** podmiana tymczasowego UI na grafiki (prefaby). Ikony i etapy wzrostu roślin podpina się w `PlantCatalog`.
2. **Prawdziwy rynek online:** implementacja `IMarketService` na serwerze (Unity Gaming Services: Cloud Save + Cloud Code, albo Firebase), żeby gracze handlowali między sobą naprawdę.
3. **Monetyzacja:** Unity LevelPlay (reklamy z nagrodą) i Unity IAP / Google Play Billing (diamenty).
4. Wydarzenia sezonowe, rośliny limitowane, osiągnięcia i kolekcja "kart".
5. Testy na urządzeniach, publikacja w Google Play (wewnętrzne testy, potem otwarta beta).

## Architektura (w skrócie)

```
Assets/FarmGame/Scripts
├── Core/          logika gry bez UI: rośliny, grządki, timery, zapis, ekwipunek
├── Market/        IMarketService + LocalMarketService (rynek offline z botami)
├── Services/      powiadomienia (Android / edytor), monetyzacja (stub)
├── UI/            tymczasowy interfejs (Farma, Magazyn, Rynek, Sklep)
└── GameManager.cs spina wszystko razem (obiekt "FarmGame" na scenie)
```

UI tylko wywołuje metody logiki i nasłuchuje zdarzenia `Changed`, więc grafiki można wymienić bez ruszania logiki gry.

## Lista assetów (linki)

Przed użyciem trzeba sprawdzić licencję każdego assetu (szczególnie pod kątem użytku komercyjnego).

### Grafika 2D
- Sprout Lands – farmerski pixel art (rośliny, narzędzia, UI): https://cupnooble.itch.io/sprout-lands-asset-pack
- Kenney – UI Pack (przyciski, panele), licencja CC0: https://kenney.nl/assets/ui-pack
- Kenney – Game Icons (ikony interfejsu), licencja CC0: https://kenney.nl/assets/game-icons
- Kenney – wszystkie darmowe paczki: https://kenney.nl/assets
- Game-icons.net – ikony (CC BY 3.0): https://game-icons.net
- OpenGameArt – darmowe grafiki: https://opengameart.org
- Unity Asset Store – paczki farmerskie: https://assetstore.unity.com/?q=farm

### Dźwięk
- Kenney – Interface Sounds (CC0): https://kenney.nl/assets/interface-sounds
- Freesound – efekty dźwiękowe: https://freesound.org

### Czcionki
- Google Fonts (np. Fredoka): https://fonts.google.com/specimen/Fredoka

### Pakiety Unity / usługi
- Mobile Notifications (powiadomienia lokalne): https://docs.unity3d.com/Packages/com.unity.mobile.notifications@2.4/manual/index.html
- Unity IAP (zakupy w aplikacji): https://unity.com/products/iap
- Unity LevelPlay (reklamy): https://unity.com/products/levelplay
- Unity Cloud Save (zapis w chmurze / rynek online): https://unity.com/products/cloud-save
- Device Simulator (test UI telefonu bez urządzenia): https://docs.unity3d.com/Manual/device-simulator-introduction.html

## Jak uruchomić

1. Otwórz projekt w Unity 6000.6.7f1.
2. Z menu **FarmGame** wybierz „Utwórz osobną scenę gry (Farm)”, albo w dowolnej scenie „Dodaj grę do otwartej sceny” i zapisz scenę (Ctrl+S). Gra działa tylko w scenach, do których ją dodano.
3. W oknie Game wybierz widok **Simulator** i dowolny telefon z Androidem, potem wciśnij **Play**.
4. Przycisk **TEST** w górnym pasku przewija czas (+10 min, +1 h, +24 h) i pokazuje powiadomienia, które przyszłyby na telefon.
