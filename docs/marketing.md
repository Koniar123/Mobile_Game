# Flower Farm – plan wydania i marketingu

Na podstawie wątku z r/SoloDevelopment („What's the best way to market a mobile game”) i ogólnych zasad publikowania w Google Play.
Z wątku znam tylko jeden komentarz (Dorilian_Games, 3 gry w Google Play). Wnioski z niego:

| Co próbował | Wynik |
|---|---|
| TikTok, Instagram, YouTube Shorts – 2 filmiki tygodniowo przez pół roku | ~0 pobrań, 59 i 25 obserwujących (pojedyncze filmy miały 200 tys. wyświetleń, ale bez instalacji) |
| Komentarze na Reddicie i Facebooku (wątki „Show-off Saturday/Sunday”) | Mało pobrań, ale **cenne opinie** o grze |
| Kampania Google Ads za **50 €** (tydzień) | **~1000 pobrań** |
| Firebase Analytics u tych ~1000 graczy | Pokazało, że trzeba **poprawić samouczek i trudność początku gry** |

**Główny wniosek:** małe płatne kampanie + pomiar w grze dają więcej niż miesiące wrzucania filmików. Filmiki robić tylko wtedy, gdy są gotowe i tak (np. do reklam).

---

## Co już jest w grze (pod marketing i powroty graczy)

| Funkcja | Po co |
|---|---|
| **Pomiar zdarzeń** (`Analytics.cs`): kroki samouczka, start sesji z numerem dnia gry, zbiory, wyprawy, zakupy, reklamy, utrata i naprawa serii | Lejek samouczka i powroty w dniu 1 / 7 / 30. Działa po podpięciu Firebase (instrukcja niżej) |
| **Udostępnianie** (`Share.cs`): „Zaproś znajomych” w menu, „Pochwal się” po bardzo rzadkim znalezisku i po serii 14 / 30 dni | Polecenia od znajomych są darmowe i najlepiej konwertują |
| **Dziennik ogrodnika** (`Journal.cs`): 7 celów z poziomami bez końca (zbiory, sprzedaż, kilometry, idealne podlania, zamówienia, seria do 1000+ dni, atlas) | Zawsze jest następny cel – powód, żeby grać miesiącami |
| **Prośba o ocenę** po 7 dniach serii (raz) | Dobre oceny = lepsza pozycja w wyszukiwarce sklepu |
| **Zgoda na powiadomienia dopiero po samouczku** | Więcej zgód = więcej przypomnień = więcej powrotów |
| **Link do społeczności** (`Settings.CommunityUrl`) – pokaże się w menu, gdy wpiszesz adres | Discord lub grupa na Facebooku |

---

## Główny haczyk gry: „zadbaj o kwiaty = zadbaj o siebie”

Inspiracja: popularne filmiki o „relatable” bałaganiarzach (np. „girlfailure”). Komentarze pod nimi pokazują, że ludzie lubią treści,
w których widzą siebie („też tak mam”). Nie dodajemy takiej postaci do gry. **Haczyk działa na samych graczy:**
gra jest dla ludzi, którym czasem ciężko wstać z łóżka, i nikogo nie ocenia.

| W grze | Dlaczego zatrzymuje |
|---|---|
| **Pytanie o energię** każdego dnia („Słaba bateria / W porządku / Pełna moc”). W słabszy dzień cel spaceru to tylko 500 m | Gra dopasowuje się do gracza, a nie odwrotnie. Wzór: aplikacja Finch |
| **„Zadbaj też o siebie”**: 4 malutkie zadania dziennie (szklanka wody, otwarte okno, 5 oddechów…), za każde płatki, za komplet skrzynka | Każdy, nawet w gorszy dzień, może coś „wygrać” |
| **Miłe słowa zamiast kar**: „Samo otwarcie gry też się liczy. Serio.” Naprawa serii, zamrożenia, łagodne przypomnienia | Brak poczucia winy = gracz wraca |
| **Skrzynki ogrodnika** (lekka gacha): potrząsanie, błysk, konfetti, 3 karty nagród od najsłabszej do najlepszej | Mała niespodzianka codziennie |
| **Efekty przy każdej akcji**: ziemia przy sadzeniu, kropelki przy podlewaniu, gwiazdki przy „Idealnie”, płatki i „+5” przy zbiorze, konfetti przy nowej grządce | Każde dotknięcie daje satysfakcję |
| **Kod od znajomego**: znajomy dostaje 2 skrzynki i 50 płatków, zapraszający skrzynkę (raz dziennie) | Powód, żeby wysłać grę dalej |
| **Limit nagród: 15 km dziennie** (~21 tys. kroków) | Zdrowy rozsądek i ochrona przed oszukiwaniem (telefon na psie albo na wiatraku). Powyżej limitu gra mówi: „odpoczynek też jest zdrowy” |

**Tekst do filmików i sklepu:** *„Nie potrafię o siebie zadbać, ale moje wirtualne kwiaty mają się świetnie”*,
*„POV: jedyny powód, dla którego dziś wyszłam z domu, to rzadkie nasiono”*,
*„Gra, która pyta, ile masz dziś energii”*. Humor w tekście, w obrazie sama gra.

## Skrzynki i dzieci – ważne zasady (Google Play)
- Skrzynek **nie da się kupić za prawdziwe pieniądze**, zdobywa się je tylko grając. Szanse są widoczne w grze (przycisk „Szanse”), a co 10. skrzynka ma gwarantowane bardzo rzadkie nasiono.
- Gdyby skrzynki były płatne, Google Play wymaga podania szans **przed zakupem**. W Belgii i Holandii płatne skrzynki są zakazane. Dlatego zostają darmowe.
- **Grupa wiekowa w Play Console:** gra jest prosta dla każdego (4–80 lat, opcja „Duży tekst” w ustawieniach). Zaznaczenie dzieci jako odbiorców uruchamia jednak program „Families”: tylko certyfikowane sieci reklamowe, inne zasady prywatności, zgoda rodzica na GPS. **Na start: odbiorcy 13+**. Dzieci mogą grać z rodzicami, a wersję „dla rodzin” można zrobić później.

---

## Plan krok po kroku

### 1. Przed wydaniem (2–3 tygodnie)
1. **Firebase Analytics:**
   - Utwórz projekt na console.firebase.google.com i dodaj aplikację Android `com.koniar.flowerfarm`.
   - Pobierz `google-services.json` do `Assets/`.
   - Zaimportuj `FirebaseAnalytics.unitypackage` z firebase.google.com/download/unity.
   - W `Player Settings > Scripting Define Symbols` dopisz `FIREBASE_ANALYTICS`.
2. **Zamknięte testy (wymóg Google: 12 testerów przez 14 dni).** Znajomi i rodzina oraz wątki „testers for testers” na r/AndroidClosedTesting i r/TestersCommunity. Zbierz opinie w ankiecie (Google Forms).
3. **Strona w sklepie (ASO):**
   - Tytuł (max 30 znaków): `Flower Farm: Walk & Grow`.
   - Krótki opis (80 znaków), PL: *„Spaceruj, zbieraj nasiona i hoduj kwiaty. Codzienna opieka buduje serię!”*
   - 6–8 zrzutów ekranu z napisami (1 zrzut = 1 korzyść): spacer daje nasiona, codzienne podlewanie, rzadkie kwiaty, zamówienia klientów, atlas, pory roku.
   - Krótki film 15–30 s (ten sam posłuży do reklam).
   - Słowa kluczowe do opisu: *kwiaty, ogród, farma, spacer, krokomierz, kroki, relaks, codzienna rutyna, walking game, flower garden, idle garden*.
4. **Kategoria:** Symulacja lub Casual. Klasyfikacja wiekowa 13+, prościej z reklamami.

### 2. Wydanie
1. Wydaj najpierw w **Polsce** – mniejszy rynek, tańsze reklamy, łatwiej czytać opinie.
2. **Kampania Google Ads typu „App campaign”: 50–100 €**, cel: instalacje.
3. Po tygodniu sprawdź w Firebase:
   - **Lejek samouczka** (`tutorial_step`): w którym kroku odpada najwięcej ludzi?
   - **Powroty** (`session_start` z parametrem `day`): ile osób wraca w dniu 1 i 7. Dobry wynik dla gry casual to D1 ≥ 35% i D7 ≥ 12%.
   - **Wyprawy** (`expedition_end`): czy ludzie w ogóle chodzą? Jeśli nie, dzienny cel spaceru jest za wysoki (`DailyGoalMeters`).
4. Popraw najsłabszy punkt i dopiero wtedy zrób **kolejną kampanię**. Nie płać za ruch do gry, która gubi graczy.

### 3. Po wydaniu – co działa za darmo
- **Reddit:** wątki „Show-off Saturday” na r/IndieDev, r/AndroidGaming, r/WalkingGames, r/cozygames. Pisz o tym, co w grze ciekawe („gra, w której kwiaty rosną od spacerów”), a nie „pobierz moją grę”.
- **Grupy o spacerach, nordic walking i ogrodnictwie** na Facebooku. Tematyka gry pasuje do ludzi spoza świata gier, a to mniejsza konkurencja.
- **Sezonowe aktualizacje** (nowy kwiat co porę roku) to powód do posta i do wyróżnienia w sklepie („Co nowego”).
- **Odpowiadaj na każdą opinię** w Google Play. Algorytm i gracze to widzą.

### 3a. Krótkie filmiki (do reklam Google Ads i ewentualnie TikToka)
Rady z wątku r/gamemarketing („how do you make a good hook for short videos”):
- **Akcja od pierwszej klatki.** Bez logo, bez menu, bez wstępu. Wytnij wszystko, co prowadzi do efektu, i pokaż od razu sam efekt.
- **Pokaż najbardziej satysfakcjonujący moment w pierwszych 3 sekundach.** Przykład z wątku: zamiast „upuszczam pingwina” od razu „5 połączeń naraz”.
- **Test bez dźwięku i test samego dźwięku.** Film musi ciekawić w obu wersjach (większość ogląda bez dźwięku).
- **Sprawdzaj statystyki** każdego filmu (ile osób obejrzało pierwsze 3 s) i rób więcej tego, co działa.

Pomysły na „haczyk” dla Flower Farm (pierwsze 1–3 sekundy):
1. **Licznik kroków rośnie, a na ekranie wyskakuje „Bardzo rzadkie znalezisko!”** z kwiatem. Napis: *„Poszedłem na spacer i znalazłem to…”*.
2. **12 kwitnących grządek naraz i jeden zbiór.** Kwiaty lecą do magazynu, licznik płatków skacze w górę.
3. **Kalendarz serii: 100 dni z rzędu.** Napis: *„Podlewam wirtualne kwiaty od 100 dni”*.
4. **Podział ekranu:** z jednej strony prawdziwy spacer w lesie, z drugiej telefon, na którym pojawia się konwalia.
5. **Garden Rush:** od razu kaskada i „Cała linia!”, bez pokazywania początku planszy.

Do nagrywania: telefon w trybie dewelopera bez paska powiadomień, a w edytorze przyciski TEST (następny dzień, spacer 100 m), żeby szybko dojść do efektownych momentów.

### 4. Czego NIE robić (z doświadczenia z wątku)
- Nie liczyć na TikToka i Instagram jako główne źródło graczy.
- Nie wydawać dużych pieniędzy na reklamy przed sprawdzeniem samouczka i powrotów.
- Nie spamować linkami w obcych wątkach – to daje bany, a nie graczy.

---

## Co jeszcze warto dodać później
| Pomysł | Dlaczego | Trudność |
|---|---|---|
| **Systemowa ocena (Google Play In-App Review)** zamiast otwierania sklepu | Więcej ocen | Mała – trzeba dodać pakiet `com.google.play.review` |
| **Crashlytics** | Raporty błędów z telefonów graczy | Mała (razem z Firebase) |
| **Zapis w chmurze (Play Games)** | Gracz nie traci serii przy zmianie telefonu | Średnia |
| **Wydarzenia sezonowe** (np. tydzień konwalii w maju) | Powód do powrotu i do posta | Średnia |
| **Kod polecający** (oboje dostają nasiona) | Większy zasięg z poleceń | Duża – potrzebny serwer |

## Cele w grze i zarabianie (wersja z poziomem ogrodu)

**Cele dla gracza (od najkrótszego):**
- Dzień: cel spaceru, drobne zadania "zadbaj o siebie", zamówienia, darmowa skrzynka.
- Miesiąc: **Przepustka sezonu** – 30 poziomów, na końcu ozdoba tego miesiąca (tylko teraz!).
  Regularny gracz kończy ok. 25. dnia; bez spacerów zwykle nie zdąży, więc chodzenie się opłaca.
- Rok: **Poziom ogrodu** 1–50 (poziom 30 = Złoty ogród, poziom 50 = Posąg Złotego Ogrodnika),
  kolekcja 25 ozdób, atlas 27 gatunków i złote wersje kwiatów.
- Nowe rzeczy odblokowują się po kolei (przepustka od poz. 2, dziennik od 3, zamówienia od 4, szklarnia z kwiatami tropikalnymi od 8),
  dzięki czemu początek jest prosty nawet dla dziecka albo babci.

**Produkty do założenia w Google Play Console** (identyfikatory muszą się zgadzać z kodem):

| ID | Typ | Co daje | Sugerowana cena |
|---|---|---|---|
| petals_small | zużywalny | 300 płatków | **9,99 zł** |
| petals_medium | zużywalny | 900 płatków („Popularne”, +20%) | **24,99 zł** |
| petals_large | zużywalny | 2200 płatków („Najlepsza oferta”, +47%) | **49,99 zł** |
| starter_pack | zużywalny (raz) | 800 płatków, 3 rzadkie nasiona, 2 skrzynki, 3 zamrożenia serii, amulet | **19,99 zł** |
| season_pass | zużywalny (kupowany co miesiąc) | Złota ścieżka przepustki w tym miesiącu | **19,99 zł** |
| skin_sakura (Jesienny klon), skin_night, skin_winter, skin_ocean | niezużywalny | wygląd ogrodu | **9,99 zł** |
| skins_all | niezużywalny | wszystkie płatne wyglądy | **29,99 zł** |

Najtańszy zakup w grze kosztuje ok. 10 zł. Ceny ustawia się w Google Play Console (Monetyzacja → Produkty → Produkty w aplikacji);
w grze wyświetla się cena ze sklepu, a te w kodzie (`IapManager.FallbackPrices`) są tylko zapasowe.

Zasady uczciwości (ważne dla oceny w sklepie i dla rodziców): wyglądy nic nie dają w grze,
przepustkę da się skończyć bez płacenia, szanse w skrzynkach są pokazane w grze.
Dodatkowo raz dziennie +25 XP do przepustki za reklamę.
