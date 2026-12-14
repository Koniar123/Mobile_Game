# Flower Farm – opis projektu

**Autor:** Kacper Koniarczyk
**Silnik:** Unity 6.6 (6000.6.7f1), Universal Render Pipeline (szablon mobilny)
**Platforma:** Android (pionowo, IL2CPP, ARM64)
**Repozytorium:** https://github.com/Koniar123/Mobile_Game

## Krótki opis

Flower Farm to mobilna gra, w której prowadzi się własną farmę kwiatów. Na początku są to zwykłe kwiaty, które rosną w Polsce: stokrotka, mak polny, chaber, rumianek, mniszek, niezapominajka, wrzos, zawilec, konwalia i kaczeniec. Kwiaty są podzielone na kategorie: polne, leśne, wodne, miejskie, górskie, a później także tropikalne.

Najważniejsza w grze jest **systematyczność**. Każdą roślinę trzeba podlewać codziennie, a ona rośnie tylko w dni, w które była podlana. Kwiat, który nie dostanie wody, traci „serca”, a w końcu usycha. Codzienna opieka buduje **serię dni (streak)**. Seria podnosi ceny sprzedaży i co tydzień daje w prezencie rzadsze nasiona.

Kwiaty i nasiona zdobywa się w stylu Pokémon GO. Gracz wybiera się na **wyprawę**: idzie w prawdziwe miejsce (las, łąka, okolice wody, park), a gra losuje szansę na znalezienie kwiatu z danego terenu. Tylko część kwiatów da się kupić w sklepie. Niektóre (konwalia, kaczeniec) są dostępne wyłącznie z wypraw.

## Ekonomia i monetyzacja

- Walutą gry są **płatki (petals)**. Seria dni opieki podnosi ceny na rynku i daje prezenty w postaci rzadszych nasion.
- **Płatki zarabia się tylko na plonach** (sprzedaż kwiatów na rynku) albo kupuje w sklepie Google Play. Wydaje się je na: nowe grządki (25–400), „zamrożenie serii” (25), **Lucky Charm** (30, rzadsze kwiaty na wyprawie), **Mystery Seeds** (40, 3 losowe nasiona) i **Grow now** (5–20, szybszy wzrost). **Nasion nie da się kupić** – zdobywa się je na spacerach.
- **Zakupy w aplikacji (IAP):** paczki płatków za prawdziwe pieniądze, 100 / 600 / 1300 płatków.
- **Reklamy z nagrodą:** obejrzenie reklamy daje darmowe nasiono, maksymalnie 6 razy dziennie (darmowe nasiono, podwojenie zbioru, ożywienie rośliny, naprawa serii).
- **Pakiet startowy:** jednorazowa oferta dla nowych graczy (300 płatków, Lucky Charm, 2 rzadkie nasiona, 2 zamrożenia serii).
- Płatków nie da się wymienić z powrotem na prawdziwe pieniądze (zgodnie z zasadami Google Play).

## Stan projektu

Zrobione:
- logika farmy: sadzenie, codzienne podlewanie, zdrowie roślin, kwitnienie, zbiory,
- seria dni opieki i zapis gry,
- interfejs: farma, okno wyboru nasion, dolny pasek zakładek,
- grafiki kwiatów: ikonka i 5 etapów wzrostu dla każdego z 10 gatunków (rysowane narzędziem `Farma > Generate flower art`),
- **Storage (magazyn):** nasiona, zebrane kwiaty i atlas odkrytych gatunków,
- **Explore (wyprawy) – główne źródło kwiatów, bez limitu:** prawdziwy spacer (krokomierz albo GPS), co 200 m 40% szans na losowe nasiono; im dłuższy spacer, tym rzadsze kwiaty (progi 1 km i 3 km), jazda szybsza niż 4 m/s się nie liczy,
- **Garden Rush:** minigierka na złą pogodę – łączenie kwiatów w trójki (plansza 6×6, 25 ruchów, kaskady i combo, 4 w linii czyści cały rząd, chwasty dają bonus), 3 gry dziennie z szansą na nasiono,
- **Garden upgrades:** główny długoterminowy cel – 5 stałych ulepszeń po 3 poziomy (Rich Soil, Green Thumb, Explorer Boots, Market Stall, Golden Watering Can) i tytuły od Beginner do Master Gardener.
- **Minigierka przy podlewaniu:** kropla na pasku, „Perfect” leczy roślinę i daje dodatkowe kwiaty przy zbiorze.
- **Market (rynek):** sprzedaż kwiatów za płatki, premia za serię dni i „kwiat dnia” sprzedawany za podwójną cenę,
- sklep: nasiona i zamrożenie serii za płatki,
- IAP (paczki płatków) i reklamy z nagrodą,
- skrypt budowania APK na Androida,
- powiadomienia przypominające o podlewaniu (codziennie o 18:00, jeśli kwiaty nie są podlane),
- samouczek przy pierwszym uruchomieniu, kolejka komunikatów, ikonki nasion, obrazek pustej grządki i ikona aplikacji.
- **krokomierz na wyprawach:** kroki liczą się też z telefonem w kieszeni i przy zamkniętej grze, GPS zostaje jako zapas,
- dźwięki i wibracje przy akcjach (generowane w kodzie), sprężyste przyciski, płynny licznik płatków, 60 FPS, obsługa przycisku „wstecz” na Androidzie,
- bezpieczny zapis gry (plik tymczasowy + kopia zapasowa) po każdej akcji,
- budowanie pliku AAB do Google Play (`Farma > Build AAB (Google Play)`),
- **nowy wygląd:** ciepłe kolory, zaokrąglone przyciski, drugi font (Nunito) do zwykłego tekstu, animacje roślin, lecące kwiaty i płatki,
- **gra po polsku i angielsku** (wybór w ustawieniach, domyślnie język telefonu),
- **samouczek krok po kroku** – pierwszy kwiat kwitnie od razu,
- **zamówienia klientów** na Targu (3 dziennie),
- **pory roku** i 4 kwiaty sezonowe (ciemiernik, krokus, słonecznik, aster),
- **naprawa utraconej serii**, kalendarz serii, dzienny cel spaceru,
- **ustawienia:** dźwięk, wibracje, godzina przypomnienia, język, polityka prywatności, ocena gry, reset,
- ochrona przed cofaniem zegara (czas z internetu),
- polityka prywatności: `docs/privacy-policy.html`.

Pełna lista dalszych ulepszeń: [docs/ulepszenia.md](docs/ulepszenia.md).

Planowane:
- rozpoznawanie terenu na wyprawach (las, łąka, woda) na podstawie mapy,
- wymiana kwiatów między graczami,

## Lista assetów i pakietów

| Asset / pakiet | Do czego służy | Link |
|---|---|---|
| Unity 6.6 (6000.6.7f1) | silnik gry | https://unity.com/releases/unity-6 |
| Universal Render Pipeline 17.6 | renderowanie (szablon mobilny) | https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest |
| Input System 1.20 | obsługa dotyku i kliknięć | https://docs.unity3d.com/Packages/com.unity.inputsystem@latest |
| Unity UI (uGUI) 2.6 + TextMesh Pro | interfejs i teksty | https://docs.unity3d.com/Packages/com.unity.ugui@latest |
| Unity In-App Purchasing 5.6 | zakupy w aplikacji (paczki płatków) | https://docs.unity.com/ugs/en-us/manual/iap/manual/overview |
| Unity LevelPlay 9.6 | reklamy z nagrodą | https://docs.unity3d.com/Packages/com.unity.services.levelplay@latest |
| Unity Mobile Notifications 2.5 | przypomnienia o podlewaniu | https://docs.unity3d.com/Packages/com.unity.mobile.notifications@latest |
| Czcionka Lilita One (Google Fonts, licencja OFL) | czcionka interfejsu | https://fonts.google.com/specimen/Lilita+One |
| Czcionka Nunito (Google Fonts, licencja OFL) | czytelny tekst opisów | https://fonts.google.com/specimen/Nunito |
| Czcionka Liberation Sans (w TextMesh Pro, licencja OFL) | zapasowa czcionka | https://github.com/liberationfonts/liberation-fonts |

Planowane do użycia:

| Asset / pakiet | Do czego | Link |
|---|---|---|
| OpenStreetMap (dane mapy, licencja ODbL) | rozpoznawanie terenu na wyprawach | https://www.openstreetmap.org/copyright |

Gra nie używa gotowych grafik z zewnątrz: wszystkie obrazki kwiatów są rysowane w Unity przez skrypt `Assets/Editor/FlowerArtGenerator.cs` i zapisane w `Assets/Farm/Art`.
