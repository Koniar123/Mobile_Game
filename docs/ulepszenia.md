# Flower Farm – plan ulepszeń przed premierą

Przegląd całej gry: kod, rozgrywka, ekonomia, wygląd i przygotowanie do sklepu.
Wzorce z gier i aplikacji z App Store i Google Play podaję przy każdym punkcie, żeby było wiadomo, na czym się wzorować.

**Legenda:** ✅ zrobione w tej sesji · 🔴 przed premierą · 🟡 w pierwszym miesiącu po premierze · 🟢 później

## 0. Stan po drugiej sesji (wdrożone w kodzie) ✅

Zrobione wszystko, co da się zrobić bez Unity i bez kont (Google Play, LevelPlay, GitHub Pages).
Kod sprawdzony kompilatorem C# (Android i bez definicji), ale **nie był uruchomiony w Unity** – po otwarciu projektu sprawdź konsolę i zagraj kilka minut.

| Punkt planu | Co zrobione | Pliki |
|---|---|---|
| 3.1 Kolorystyka | Cała scena i prefaby przemalowane z granatu na ciepłe, kremowo-zielone kolory; ciemny tekst na jasnym tle; paleta w jednym miejscu (`Theme`) | scena, `ItemRow.prefab`, `PlotView.prefab`, `UiKit.cs` |
| 3.2 Kształty | Zaokrąglone panele i przyciski (sprite rysowany w kodzie), „cukierkowe” przyciski z cieniem | `UiKit.cs` |
| 3.3 Typografia | Drugi font **Nunito Bold** (OFL) do zwykłego tekstu, Lilita One zostaje do nagłówków i przycisków | `Assets/Resources/Fonts/NunitoBold.TTF`, `UiKit.cs` |
| 3.4 Ikony | Serca zdrowia jako obrazki (font nie miał ♥), menu ☰ w górnym pasku | `PlotView.cs`, `FarmUi.cs` |
| 3.5 Ekran farmy | „Podlej wszystkie” obok „Kup grządkę”, dotknięcie kwiatu = akcja, seria w górnym pasku otwiera kalendarz | `FarmUi.cs`, `PlotView.cs` |
| 3.6 Animacje | Podskok przy wzroście, kołysanie spragnionych roślin, „oddychanie” kwitnących, lecące kwiaty i płatki przy zbiorze/sprzedaży, wjeżdżające komunikaty, wyskakujące okna | `PlotView.cs`, `FlyFx.cs`, `FarmUi.cs`, `Dialog.cs` |
| 3.8 Komunikaty | Kolejka komunikatów + okna dialogowe zamiast dziesiątek toastów | `Dialog.cs` |
| 4.1 Pierwsza sesja | Samouczek krok po kroku z podświetleniem: posadź → pierwszy kwiat kwitnie od razu → zbierz → sprzedaj na Targu. Można pominąć | `Tutorial.cs` |
| 4.2 Seria dni | Zamrożenie chroni też rośliny; utraconą serię można **naprawić** przez 2 dni (płatki lub reklama); kalendarz 7 dni, rekord, kamienie milowe | `FarmManager.cs`, `Settings.cs` |
| 4.3 Zamówienia | 3 zamówienia dziennie od stałych klientów na Targu, ostatnie daje rzadkie nasiono | `Orders.cs`, `MarketPage.cs` |
| 4.4 Pory roku | Sezon z prawdziwego kalendarza; 4 nowe kwiaty sezonowe: **Ciemiernik** (zima), **Krokus** (wiosna), **Słonecznik** (lato), **Aster** (jesień); popyt i znaleziska tylko z bieżącego sezonu | `FlowerData.cs`, `Assets/Farm/Flowers/*.asset` |
| 4.6 Wyprawy | Dzienny cel spaceru 2 km = 2 nasiona | `ExpeditionManager.cs`, `ExplorePage.cs` |
| 4.7 Atlas | Nagroda 50 płatków za ukończenie kategorii, informacja o sezonie przy nieodkrytych | `StoragePage.cs`, `FarmManager.cs` |
| 4.9 Ustawienia | Dźwięk, wibracje, godzina przypomnienia, **język PL/EN**, polityka prywatności, oceń grę, reset z potwierdzeniem, wersja | `Settings.cs` |
| Język polski | Cała gra po polsku i angielsku (domyślnie język telefonu), poprawne odmiany („1 płatek / 2 płatki / 5 płatków”) | `Loc.cs`, `LocPL.cs` |
| 5.2 Balans | Start 40 płatków, nowe ceny kwiatów, grządek, ulepszeń i „Grow now” (tabela w pkt 5) | `FarmManager.cs`, `Upgrades.cs`, assety kwiatów |
| 5.3 Zarabianie | **Pakiet startowy** (`starter_pack`, jednorazowy), podwojenie zbioru za reklamę, ożywienie rośliny za reklamę, 6 reklam dziennie | `ShopManager.cs`, `IapManager.cs`, `AdsManager.cs`, `FarmUi.cs` |
| 6.1 Oszustwa zegarem | Czas z internetu (nagłówek `Date`), zegar nie cofa się poniżej ostatnio widzianej daty | `TimeSync.cs`, `GameClock.cs` |
| 7 Ocena w sklepie | Prośba o ocenę po 7 dniach serii (raz), przycisk „Oceń” w ustawieniach | `Settings.cs` |
| 7.1 Polityka prywatności | Gotowa strona PL/EN | `docs/privacy-policy.html` |

### Trzecia sesja ✅
- **Dziennik ogrodnika** – 7 celów z poziomami bez końca i nagrodami (menu ☰).
- **Udostępnianie** – zaproś znajomych, pochwal się rzadkim znaleziskiem i długą serią.
- **Pomiar zdarzeń** (`Analytics.cs`) gotowy pod Firebase.
- Wyprawa kończy się sama następnego dnia (wcześniej można było jej nie wyłączać i stale mieć najrzadsze kwiaty).
- Zgoda na powiadomienia dopiero po samouczku.
- Plan wydania i marketingu: [marketing.md](marketing.md).

### Czwarta sesja ✅
- **Skrzynki ogrodnika** (darmowe, szanse widoczne, gwarancja co 10.): codziennie, za każdy km, za cele, za serię, za zaproszenia.
- **Efekty** przy każdej akcji (`Fx.cs`): drobinki, kropelki, gwiazdki, liczby „+5”, konfetti.
- **Zadbaj o siebie** (`SelfCare.cs`): pytanie o energię, 4 drobne zadania dziennie, łagodne cele w gorsze dni.
- **Kod od znajomego** i nagroda za zapraszanie (`Share.cs`).
- **Limit nagród za spacer:** 15 km dziennie.
- **Duży tekst** w ustawieniach.

### Do zrobienia w domu (wymaga Unity albo kont)

1. **Unity:** otwórz projekt, poczekaj na import, sprawdź konsolę (Console) – powinno być 0 błędów.
2. **Unity:** `Farma > Generate flower art` – dorysuje grafiki 4 nowych kwiatów sezonowych (do tego czasu mają kolorowe kółko zamiast obrazka).
3. **Unity:** zagraj od zera (Ustawienia ☰ > Zacznij od nowa) i przejdź samouczek. Sprawdź oba języki.
4. **GitHub Pages:** w repozytorium Settings > Pages > Branch `main`, folder `/docs`. Wtedy polityka będzie pod adresem z `Settings.PrivacyUrl`. W pliku wpisz swój e-mail w miejscu `[UZUPEŁNIJ]`.
5. **Play Console:** produkty IAP `petals_small`, `petals_medium`, `petals_large` **oraz `starter_pack`** (jednorazowy, ok. 9,99 zł).
6. **LevelPlay:** prawdziwy App Key i Ad Unit w `AdsManager`.
7. **Keystore:** utwórz i zachowaj w 2 miejscach, potem `Farma > Build AAB (Google Play)`.
8. Ankieta „Bezpieczeństwo danych” – odpowiedzi są w tabeli w `docs/privacy-policy.html`.

### Nie zrobione (świadomie, na później)
Analityka (Firebase/Unity Analytics), zapis w chmurze (Play Games), raportowanie błędów (Crashlytics), weryfikacja zakupów na serwerze, pogoda z internetu, rozpoznawanie terenu (OpenStreetMap), widżet na ekran główny, funkcje społecznościowe. Każde z nich wymaga konta w zewnętrznej usłudze albo serwera.

---

## 1. Najważniejsze w skrócie (top 10)

| # | Co | Dlaczego | Priorytet |
|---|---|---|---|
| 1 | Liczenie kroków krokomierzem zamiast samego GPS | Do tej pory trzeba było iść z otwartą aplikacją. Nikt tak nie chodzi. Pikmin Bloom i Pokémon GO (Adventure Sync) liczą drogę z telefonem w kieszeni | ✅ |
| 2 | Dźwięki, wibracje, animacje przycisków | Gra była „cicha i sztywna”. To największa różnica między projektem a grą ze sklepu | ✅ (podstawa) |
| 3 | Bezpieczny zapis gry | Wyłączenie telefonu w trakcie zapisu kasowało cały postęp i serię dni | ✅ |
| 4 | Ciepła, „ogrodowa” kolorystyka zamiast granatu | Granatowy interfejs wygląda jak aplikacja bankowa, a nie gra o kwiatach | 🔴 |
| 5 | Drugi, czytelniejszy font do zwykłego tekstu | Lilita One jest świetna do nagłówków, ale w opisach jest za gruba. Stąd problem z czytelnością na małych ekranach | 🔴 |
| 6 | Pierwsza sesja: szybka wygrana | Pierwszy kwiat kwitnie dopiero po 2–3 dniach. Większość graczy odpada pierwszego dnia | 🔴 |
| 7 | Tablica zamówień (bukiety dla klientów) | Rynek to teraz tylko „sprzedaj”. Zamówienia dają cel na każdy dzień (Hay Day) | 🟡 |
| 8 | Pory roku i wydarzenia sezonowe | Powód, żeby wracać przez cały rok (Animal Crossing, Pikmin Bloom) | 🟡 |
| 9 | Zapis w chmurze (Google Play Games) | Zmiana telefonu = utrata serii = gracz odchodzi | 🟡 |
| 10 | Analityka (lejek samouczka, retencja D1/D7) | Bez danych nie da się zbalansować gry | 🔴 |

---

## 2. Co zrobiłem w kodzie w tej sesji ✅

| Zmiana | Pliki |
|---|---|
| **Czytelność tekstu:** cieńsza obwódka i cień fontu, minimalny rozmiar tekstu 24 zamiast 18/20 | `Assets/Fonts/LilitaOne-Regular SDF.asset`, scena, prefaby |
| **Krokomierz na wyprawach:** droga liczy się z krokomierza telefonu, także z wyłączonym ekranem i przy zamkniętej grze (kroki doliczają się po powrocie). Ochrona przed potrząsaniem: maks. 3,5 kroku/s. GPS zostaje jako zapas dla telefonów bez krokomierza | `ExpeditionManager.cs`, `ExplorePage.cs`, `SaveData.cs` |
| **Uprawnienia Androida:** build sam dopisuje `ACTIVITY_RECOGNITION` (krokomierz) i `VIBRATE` | `Assets/Editor/AndroidPermissions.cs` |
| **Dźwięki:** 9 krótkich efektów generowanych w kodzie (bez plików audio): kliknięcie, podlewanie, „Perfect!”, zbiór, monety, nasiono, błąd, awans, dopasowanie w Garden Rush | `GameFeel.cs` |
| **Wibracje:** delikatne (Android 8+, regulowana siła) przy ważnych akcjach | `GameFeel.cs` |
| **Sprężyste przyciski:** każdy przycisk w grze lekko się wciska i odbija. Dodaje się sam, bez zmian na scenie | `ButtonFeel.cs` |
| **Licznik płatków:** liczy się płynnie w górę i „podskakuje”, gdy płatków przybywa | `FarmUi.cs` |
| **Przycisk „wstecz” na Androidzie:** zamyka otwarte okienko, a na ekranie głównym chowa grę | `GameFeel.cs` |
| **60 FPS:** Android domyślnie daje 30 klatek i animacje „szarpały” | `GameFeel.cs` |
| **Ekran nie gaśnie** podczas wyprawy w trybie GPS (bo wtedy GPS przestawał liczyć) | `ExpeditionManager.cs` |
| **Bezpieczny zapis:** zapis przez plik tymczasowy + kopia zapasowa `.bak`; gra zapisuje się po każdej akcji (sadzenie, podlewanie, zbiór, kupno grządki), a nie tylko przy wyjściu | `SaveSystem.cs`, `FarmManager.cs` |
| **Build do Google Play:** nowa opcja menu `Farma > Build AAB (Google Play)`. Sprawdza klucz (keystore), sama podbija numer wersji, dokłada ARMv7 dla starszych telefonów | `Assets/Editor/BuildApk.cs` |

> ⚠️ Nie miałem tu Unity, więc nic z tego nie jest jeszcze przetestowane. Składnię wszystkich plików sprawdziłem kompilatorem C#. Po otwarciu projektu sprawdź konsolę, a na telefonie wyprawę (pojawi się prośba o zgodę na „aktywność fizyczną”).

Ustawienia dźwięku i wibracji są już w kodzie (`GameFeel.SoundOn`, `GameFeel.HapticsOn`), brakuje tylko przełączników w UI (pkt 4.9).

---

## 3. Wygląd i UI

### 3.1 Kolorystyka 🔴
Teraz interfejs jest granatowy (`#2B3F6B`, `#0F1A30`) z jasnoniebieskim tekstem. Wygląda chłodno i „technicznie”. Udane gry ogrodowe są ciepłe i jasne: **Hay Day**, **Viridi**, **Finch**, **Animal Crossing: Pocket Camp**.

Proponowana paleta:

| Rola | Kolor | Gdzie |
|---|---|---|
| Tło | `#FFF6E5` (krem) | ekrany, karty |
| Tekst | `#4A3428` (ciemny brąz) | zamiast białego z obwódką |
| Główna akcja | `#6BBF59` (zieleń liścia) | Water, Plant, Start |
| Waluta / nagroda | `#FFC93C` (słońce) | płatki, Harvest – zostaje |
| Akcent | `#FF8FAB` (różowy płatek) | rzadkie kwiaty, nowości |
| Woda | `#4FB3E8` | podlewanie, minigierka |
| Ziemia | `#8B5E3C` | grządki |
| Ostrzeżenie | `#E0434F` | uschnięty kwiat, X |

Ciemny tekst na jasnym tle jest dużo czytelniejszy niż biały z obwódką na granacie. To druga połowa rozwiązania problemu czytelności.

**Pora dnia** 🟢: tło farmy delikatnie zmienia odcień z prawdziwą godziną: poranek, dzień, zachód, noc z gwiazdami. Robią tak Animal Crossing i Pikmin Bloom. To tani efekt, a gra przez niego wydaje się „żywa”.

### 3.2 Kształty i przyciski 🔴
Teraz prawie wszystkie panele używają domyślnego sprite’a Unity (`UISprite`), przez co gra wygląda na „prototyp”.
- Panele: zaokrąglone rogi (promień ok. 24 px), sprite 9-slice.
- Przyciski „cukierkowe” jak w **Royal Match** i **Hay Day**: ciemniejszy pasek 6–8 px na dole (grubość przycisku) i jaśniejszy na górze. Po wciśnięciu przycisk „opada” (animacja już jest).
- Jeden styl na cały interfejs: 3 rozmiary przycisków, 2 rozmiary paneli.
- Darmowe, gotowe zestawy: **Kenney UI Pack** (licencja CC0, kenney.nl). Można też narysować własne w `FlowerArtGenerator`.

### 3.3 Typografia 🔴
- **Lilita One** zostaje do nagłówków, liczb i przycisków.
- Do zwykłego tekstu (opisy, komunikaty) drugi, zaokrąglony i czytelny font: **Nunito** albo **Baloo 2** (oba z Google Fonts, licencja OFL, z polskimi znakami).
- Minimalny rozmiar tekstu: 28 przy rozdzielczości 1080×1920 (teraz zdarza się 30 przy automatycznym zmniejszaniu do 24).
- Na jasnym tle bez obwódki. Obwódka tylko na tekście leżącym na obrazkach.

### 3.4 Ikony zamiast słów 🔴
| Teraz | Lepiej |
|---|---|
| `50 petals` | ikona płatka + `50` |
| `Health: 2/3` | ❤️❤️🤍 (3 ikonki serc) |
| `Day 2/4` | pasek albo kółko postępu wokół rośliny |
| `Streak: 5 days` | ikonka płomienia/słońca + `5` (jak w **Duolingo**) |
| Zakładki z samym tekstem | ikona + krótki podpis |

### 3.5 Ekran farmy 🔴
- Grządki jako **kawałki ziemi na ilustracji ogrodu** (płot, trawa, niebo), a nie kafelki w liście.
- Stan rośliny widać od razu: spragniona roślina ma kropelkę nad sobą i lekko się chwieje, a kwitnąca błyszczy.
- **Akcja bez przycisku:** dotknięcie samej grządki = podlej / zbierz. Przycisk zostaje jako podpowiedź.
- **Podlej wszystkie** 🟡: przycisk podlewający wszystkie spragnione rośliny po kolei. Przy 12 grządkach klikanie każdej osobno męczy (**Plant Nanny**, **Hay Day** – zbieranie przeciąganiem palca).

### 3.6 Animacje („juice”) 🟡
Wzór: **Hay Day**, **Royal Match**, **Gardenscapes**.
- Zbiór: kwiaty „wyskakują” z grządki i lecą do zakładki Storage, a ikonka zakładki podskakuje.
- Sprzedaż: płatki lecą do licznika (licznik już liczy płynnie).
- Rozkwit: krótki błysk i cząsteczki płatków.
- Podlewanie: kropelki spadające na roślinę, roślina lekko „rośnie” (skala 1 → 1,1 → 1).
- Zmiana zakładki: przesunięcie strony w bok zamiast natychmiastowego przeskoku.
- Komunikaty (toast): wjeżdżają z góry z ikonką, a nie pojawiają się nagle.

Najprościej: darmowy **DOTween** (Asset Store) albo krótkie korutyny jak w `ButtonFeel.cs`.

### 3.7 Dźwięk 🟡
Podstawowe efekty już są (generowane w kodzie). Następny krok:
- Prawdziwe próbki zamiast generowanych: **Kenney Audio** (CC0) albo freesound.org (sprawdzić licencję CC0).
- Spokojna muzyka w tle (lo-fi, gitara, ptaki) + dźwięki otoczenia zależne od pory dnia. Viridi i Finch dużo zyskują na samym klimacie.
- Głośność muzyki i efektów osobno w ustawieniach.

### 3.8 Komunikaty 🔴
Teraz wszystko idzie przez jeden pasek toastów, także samouczek (5 komunikatów pod rząd).
- Ważne rzeczy (nowy kwiat, awans, rekord) jako **wyskakujące okienko z obrazkiem**.
- Drobne rzeczy jako krótki toast, maksymalnie 2 linie.
- Nie pokazywać „Streak: X days! Market prices +X%” przy każdym pierwszym podlaniu. Lepsza jest mała animacja licznika serii.

---

## 4. Rozgrywka

### 4.1 Pierwsza sesja (FTUE) 🔴
To najważniejsza rzecz dla utrzymania graczy: większość osób decyduje w pierwszych 5 minutach.
- **Interaktywny samouczek z palcem / strzałką** (jak w Hay Day): „dotknij grządkę” → „wybierz nasiono” → „podlej” → zbiór. Zamiast 5 toastów.
- **Szybka wygrana:** pierwsza roślina z samouczka kwitnie od razu po podlaniu (albo po 1 minucie). Gracz od razu przechodzi cały cykl: posadź → podlej → zbierz → sprzedaj → kup.
- **Obietnica na jutro:** na koniec pierwszej sesji „Twoja stokrotka zakwitnie jutro, wróć ją zebrać!” + powiadomienie.
- Pierwsza wyprawa z nagrodą gwarantowaną po 200 m.

### 4.2 Seria dni (streak) – mniej kary, więcej nagrody 🔴
Wzór: **Duolingo** (najlepiej działająca seria w sklepach) i **Finch** (łagodność).
- **Naprawa serii:** po stracie serii przez 48 h można ją odzyskać za płatki albo za reklamę.
- **Kalendarz serii** z zaznaczonymi dniami i najbliższym kamieniem milowym (7 / 14 / 30 dni).
- **Zamrożenie serii chroni też rośliny** (teraz chroni tylko licznik, a kwiaty dalej tracą serca). Inaczej wyjazd na weekend = martwy ogród = gracz nie wraca.
- **Uschnięta roślina do uratowania:** zamiast od razu „Remove” daj „Revive” za płatki albo reklamę.

### 4.3 Tablica zamówień i bukiety 🟡
Wzór: **Hay Day** (tablica zamówień i ciężarówka), **Animal Crossing** (prośby mieszkańców).
- Codziennie 3 zamówienia od klientów, np. „Bukiet: 3× mak + 1× chaber → 40 płatków + nasiono”.
- Zamówienia płacą więcej niż rynek, więc warto sadzić różne kwiaty, a nie tylko najszybsze.
- **Bukiety:** łączenie kwiatów w bukiety z przepisami do odkrycia (druga kolekcja obok atlasu).
- To lepszy sposób na wydawanie kwiatów niż samo „Sell all”.

### 4.4 Pory roku i wydarzenia 🟡
Wzór: **Pikmin Bloom**, **Pokémon GO**, **Animal Crossing**.
- Kwiaty sezonowe według prawdziwego kalendarza:
  - zima (teraz!): ciemiernik (Christmas rose), przebiśnieg na koniec zimy,
  - wiosna: krokus, sasanka, tulipan,
  - lato: słonecznik, lawenda, nenufar,
  - jesień: wrzos, astry.
- Krótkie wydarzenia (1–2 tygodnie) z własnym kwiatem i dekoracją, np. „Zimowy ogród”, „Majówka”.
- Wygląd farmy zmienia się z porą roku (śnieg na płocie, liście jesienią).

### 4.5 Pogoda z prawdziwego świata 🟢
- Darmowe API **Open-Meteo** (bez klucza): gdy u gracza pada, rośliny są „podlane przez deszcz” (+ komunikat „Rain watered your garden 🌧”).
- Ładny i oryginalny pomysł, do tego pasuje do Garden Rush („zła pogoda? zagraj w domu”).
- Uwaga: wymaga lokalizacji (przybliżonej wystarczy) i wpisu w polityce prywatności.

### 4.6 Wyprawy 🟡
- Krokomierz już działa ✅. Dalej:
- **Cel dzienny:** np. 3000 kroków = skrzynka z nasionami (Pikmin Bloom, **Sweatcoin**, **Walkr**).
- **Rozpoznawanie terenu** (już w planie): las / łąka / woda z OpenStreetMap. Teraz kategorie kwiatów (polne, leśne, wodne…) niczego nie zmieniają w grze, a to świetny wyróżnik.
- **Pocztówki** z wyprawy: znaleziony kwiat + miejsce + data, do zapisania lub udostępnienia (Pikmin Bloom).
- Przypomnienie, gdy wyprawa jest włączona od wielu godzin („Zakończyć wyprawę?”).

### 4.7 Atlas i kolekcjonowanie 🟡
- Karta gatunku z ciekawostką o prawdziwej roślinie (polska flora to fajny, edukacyjny wyróżnik: nazwa łacińska, gdzie rośnie, kiedy kwitnie).
- Nagroda za skompletowanie kategorii (np. wszystkie leśne → stała dekoracja albo +5% ceny leśnych).
- „Złote” (shiny) wersje kwiatów: bardzo rzadkie, tylko do kolekcji (Pokémon GO).
- Polskie nazwy kwiatów w polskiej wersji (stokrotka, mak, chaber). Mają duży urok.

### 4.8 Cel długoterminowy 🟢
- **Dekoracje ogrodu** (ławka, płot, fontanna, ścieżki, donice), kupowane za płatki. Najlepszy sposób na wydawanie waluty po kupieniu ulepszeń (Gardenscapes, Pocket Camp).
- Więcej niż 12 grządek albo rozbudowa ogrodu o nowe strefy (staw → kwiaty wodne, cień → leśne).
- Tytuły ogrodnika już są ✅. Można dodać odznaki i osiągnięcia (Google Play Games Achievements).

### 4.9 Ustawienia 🔴
Ekran ustawień (ikonka koła zębatego):
- dźwięk / muzyka / wibracje (kod już jest: `GameFeel.SoundOn`, `GameFeel.HapticsOn`),
- godzina przypomnienia (teraz na sztywno 18:00 w `ReminderManager.reminderHour`),
- język PL / EN,
- polityka prywatności (link, wymagany przez Google),
- „Przywróć zakupy” (wymagane przez Apple, jeśli kiedyś iOS),
- usuń dane / zacznij od nowa (z potwierdzeniem).

### 4.10 Społeczność 🟢
- Udostępnianie zdjęcia ogrodu / pocztówki (share sheet Androida).
- Kody znajomych i wysyłanie sobie 1 nasiona dziennie (Pokémon GO – prezenty).
- Wspólny cel tygodnia („Gracze razem przeszli 1 000 km”).

### 4.11 Widżet na ekran główny 🟢
- „2 rośliny są spragnione 💧” / „Seria: 12 dni” na ekranie głównym telefonu.
- Duolingo, Finch i Forest używają widżetów jako silnego przypomnienia. Wymaga trochę natywnego kodu Androida.

---

## 5. Ekonomia i balans

### 5.1 Obecne liczby
| Rzecz | Wartość |
|---|---|
| Start | 10 płatków, 4 grządki, 2 gatunki × 3 nasiona |
| Pospolite kwiaty | kwitną 2–3 dni, zbiór 2 szt., 2–3 płatki/szt. |
| Bardzo rzadkie | 5–6 dni, 2 szt., 15–20 płatków/szt. |
| Grządki | 25 → 50 → … → 400 (razem 1300) |
| Ulepszenia | razem 1735 płatków |
| Grow now | 5 / 10 / 20 płatków za 1 dzień |

Zarobek na start to około **2 płatki dziennie z grządki**. Pełne ulepszenia i grządki (ok. 3000 płatków) to **kilka miesięcy** gry bez kupowania. To dobrze jako cel długi, ale pierwsze nagrody przychodzą za wolno.

### 5.2 Propozycje 🔴
- **Pierwszy tydzień szybciej:** pierwsza nowa grządka w 1. dniu, pierwsze ulepszenie w 2.–3. dniu. Np. start z 40 płatkami, pierwsza grządka za 20, pierwsze poziomy ulepszeń tańsze.
- **Grow now się nie opłaca:** za 5 płatków przyspieszasz kwiat wart 4–6 płatków. Albo obniżyć cenę dla pospolitych (2–3), albo niech Grow now daje też +1 kwiat.
- **Seria +1% dziennie (maks. +30%)** jest prawie niewidoczna przy cenach 2–3 płatki. Lepiej: wyraźne progi (7 dni = +10%, 14 = +20%, 30 = +30%) pokazane w kalendarzu serii.
- **Zrobić prosty arkusz symulacji** (dzień, przychód, wydatki, co gracz może kupić). Najlepiej porównać trzech graczy: „tylko podlewa”, „podlewa + spacer 2 km”, „płaci 5 zł”.

### 5.3 Zarabianie 🟡
Wzór: **Finch** i **Duolingo** (subskrypcja bez blokowania gry), **Hay Day** (pakiety startowe).
- **Pakiet startowy** (jednorazowy, tani, np. 4,99 zł): 300 płatków + Lucky Charm + rzadkie nasiono. Najlepiej sprzedająca się oferta w grach mobilnych.
- **Reklama z nagrodą po zbiorze:** „Podwój zbiór” (Hay Day, Gardenscapes). Gracz sam wybiera, więc nie irytuje.
- **Kosmetyka za pieniądze:** motywy ogrodu, donice, dekoracje. Nie daje przewagi, więc gracze jej nie nienawidzą.
- **Subskrypcja „Gardener Pass”** 🟢: +1 grządka, 2 zamrożenia serii/tydzień, ekskluzywna dekoracja co miesiąc, bez reklam.
- Ceny paczek pokazuje sam Google Play w złotówkach, nie wpisywać ich na sztywno.

---

## 6. Technika i jakość

### 6.1 Znalezione problemy
| Problem | Stan |
|---|---|
| Uszkodzony plik zapisu = nowa gra bez ostrzeżenia | ✅ naprawione (kopia zapasowa) |
| Zapis tylko przy wyjściu z gry (ubicie aplikacji przez system = utrata akcji) | ✅ naprawione |
| Wyprawa liczy się tylko z otwartą aplikacją | ✅ naprawione (krokomierz) |
| Animacje w 30 FPS | ✅ naprawione |
| Przycisk „wstecz” na Androidzie nic nie robił | ✅ naprawione |
| **Oszukiwanie zegarem:** przestawienie daty w telefonie = natychmiastowy wzrost i seria | 🟡 brać czas z internetu (np. nagłówek `Date` z odpowiedzi serwera) i wykrywać cofnięcie zegara |
| **Brak weryfikacji zakupów** (paczki płatków) | 🟡 lokalna walidacja paragonu Google Play (`CrossPlatformValidator` w Unity IAP) |
| `AdsManager` – komentarz mówi o „+20 petals”, a reklama daje nasiono | 🟢 poprawić komentarz |
| Interfejs po angielsku, a gra dla Polaków | 🔴 dodać PL (pakiet `com.unity.localization`) |

### 6.2 Do dodania 🔴🟡
- **Analityka** (Unity Analytics albo Firebase): przejście samouczka, D1/D7/D30, długość wypraw, co ludzie kupują. Bez tego balans jest zgadywaniem.
- **Raporty awarii:** Unity Cloud Diagnostics albo Firebase Crashlytics.
- **Zapis w chmurze:** Google Play Games Services – Saved Games. Gracz zmienia telefon i nie traci serii.
- **Prośba o ocenę** (Google Play In-App Review API) w dobrym momencie: po zebraniu pierwszego rzadkiego kwiatu albo 7 dniach serii. Nigdy pierwszego dnia ani po porażce.
- **Ustawienia powiadomień:** godzina do wyboru; jedno przypomnienie dziennie wystarczy (teraz są dwa).

### 6.3 Wydajność i bateria
- Krokomierz zamiast GPS = dużo mniejsze zużycie baterii ✅.
- Sprawdzić grę na słabym telefonie (2–3 GB RAM): rozmiar tekstur kwiatów, kompresja ASTC.
- `Mobile_RPAsset` ma `RenderScale 0.8` – interfejsu to nie dotyczy, ale jeśli kiedyś będzie tło 3D/2D, warto dać 1.0 albo osobny Canvas.

---

## 7. Google Play – sklep i premiera

### 7.1 Wymagane 🔴
- [ ] Konto deweloperskie + weryfikacja tożsamości.
- [ ] Zamknięte testy: 12 testerów × 14 dni (nowe konta prywatne).
- [ ] Plik AAB podpisany własnym kluczem: `Farma > Build AAB (Google Play)` ✅. **Plik keystore i hasła zachować w 2 miejscach**, bez nich nie da się wydać aktualizacji.
- [x] Polityka prywatności – gotowa w `docs/privacy-policy.html`, trzeba tylko włączyć GitHub Pages i wpisać e-mail. Zawiera: lokalizacja (GPS), aktywność fizyczna (kroki), reklamy (LevelPlay, identyfikator reklamowy), zakupy.
- [ ] Ankieta „Bezpieczeństwo danych” w Play Console: lokalizacja, aktywność fizyczna, identyfikatory urządzenia.
- [ ] Deklaracja identyfikatora reklamowego (Advertising ID) – używa go LevelPlay.
- [ ] Klasyfikacja wiekowa (IARC). Uwaga: jeśli gra ma być też dla dzieci, reklamy muszą spełniać zasady „Families”. Prościej ustawić odbiorców 13+.
- [ ] Produkty IAP w Play Console: `petals_small`, `petals_medium`, `petals_large`, `starter_pack`.
- [ ] Prawdziwy App Key i Ad Unit LevelPlay (teraz w `AdsManager` są wartości testowe/startowe – sprawdzić w panelu LevelPlay).
- [ ] Usunąć przyciski TEST – w buildzie release chowają się same ✅ (sprawdzić na telefonie).

### 7.2 Strona w sklepie (ASO) 🔴
Wzór: strony **Pikmin Bloom**, **Finch**, **Viridi** w Google Play / App Store.
- **Nazwa:** „Flower Farm” jest bardzo ogólna i trudno ją wyszukać. Lepiej nazwa + podtytuł ze słowami kluczowymi, np. „Flower Farm: Walk & Grow” albo polska „Kwiatowa Farma: Spacer i Ogród”. Sprawdzić, czy nazwa nie jest zajęta.
- **Krótki opis (80 znaków):** „Spaceruj, zbieraj nasiona i dbaj o swój ogród kwiatów każdego dnia 🌼”.
- **Ikona:** jeden duży kwiat na jasnym, jednolitym tle, bez tekstu. Widoczna nawet w małym rozmiarze.
- **Grafika główna:** 1024×500.
- **Zrzuty ekranu:** 5–8 pionowych, z krótkim podpisem na każdym. Pierwsze 2 najważniejsze: „Idź na spacer – znajdź nasiona”, „Podlewaj codziennie – zbieraj kwiaty”.
- **Krótki film** (15–30 s): spacer → znalezisko → posadzenie → kwitnienie → zbiór.
- Opis w **PL i EN**.
- Po premierze: testy A/B ikony i zrzutów (Store listing experiments w Play Console).

### 7.3 Po premierze 🟡
- Odpowiadać na opinie w sklepie (wpływa na ocenę).
- Co 2–4 tygodnie mała aktualizacja (nowy kwiat, wydarzenie). Sklep lubi aktywne gry.
- Śledzić retencję D1 (cel: 35%+), D7 (cel: 12%+).

---

## 8. Proponowana kolejność

**Wieczór 1 – publikacja:** sprawdzenie zmian z tej sesji w Unity, keystore, AAB, IAP, LevelPlay, polityka prywatności, strona w sklepie, start zamkniętych testów.

**W trakcie 14 dni testów** (najlepszy moment na poprawki, bo i tak czekamy):
1. Kolorystyka, font do tekstu, zaokrąglone panele, ikony (3.1–3.4).
2. Interaktywny samouczek + szybka pierwsza wygrana (4.1).
3. Łagodniejsza seria: naprawa, ochrona roślin (4.2).
4. Balans pierwszego tygodnia (5.2).
5. Ekran ustawień + język polski (4.9).
6. Analityka i raporty awarii (6.2).

**Pierwszy miesiąc po premierze:** zamówienia i bukiety, zimowe wydarzenie, animacje zbioru, muzyka, zapis w chmurze, pakiet startowy.

**Później:** pogoda, teren z mapy, dekoracje, widżet, znajomi.
