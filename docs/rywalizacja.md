# Wyścig znajomych – jak włączyć (ok. 15 minut, za darmo)

Gra zapisuje wyniki w **Firebase Realtime Database** zwykłymi zapytaniami HTTPS – bez dodatkowych wtyczek w Unity.
Dopóki tego nie skonfigurujesz, gra działa normalnie, a okno wyścigu pokazuje „wkrótce”.

1. Wejdź na https://console.firebase.google.com → **Dodaj projekt** (np. „Flower Farm”). Ten sam projekt przyda się do pomiaru zdarzeń.
2. **Build → Authentication → Rozpocznij → Sign-in method → Anonymous → Włącz.**
   (Gracz nie podaje e-maila ani hasła. Dostaje tylko niewidoczny identyfikator.)
3. **Build → Realtime Database → Utwórz bazę danych**, lokalizacja `europe-west1`, tryb zablokowany.
4. Zakładka **Rules** → wklej całą zawartość `docs/firebase-rules.json` → **Opublikuj**.
5. Skopiuj adres bazy (u góry zakładki Data, np. `https://flower-farm-default-rtdb.europe-west1.firebasedatabase.app`)
   oraz **Ustawienia projektu → Ogólne → Klucz interfejsu Web API**.
6. Wpisz oba w `Assets/Scripts/Online.cs` (`DatabaseUrl` i `ApiKey`).

Darmowy plan Spark: 100 jednoczesnych połączeń, 1 GB danych, 10 GB transferu miesięcznie. Na start w zupełności wystarczy.
Jeden gracz to kilkaset bajtów, a gra łączy się co kilka minut na ułamek sekundy.

## Co robią zasady bezpieczeństwa
- Każdy gracz może zmieniać tylko swoje dane (powiązane z jego anonimowym kontem).
- Inni mogą tylko dopisać się do „followers” (dodanie do wyścigu) i „cheers” (kibicowanie).
- Wynik tygodnia jest ograniczony do 20 000 punktów (więcej nie da się uczciwie zdobyć).
- Pseudonimy są tylko z listy w grze. Nikt nie wpisze brzydkiego słowa, co jest ważne przy dzieciach.

## Co gracz widzi
- Puchar nad skrzynką na farmie, z miejscem w wyścigu (#1, #2…).
- Lista znajomych z punktami tygodnia, paskami i zdaniem w stylu „Ola ma 35 pkt przewagi – to ok. 3,5 km spaceru”.
- Komunikat, gdy ktoś go wyprzedzi, oraz raz dziennie informacja, kto prowadzi.
- W poniedziałek podsumowanie z podium: 1. miejsce 2 skrzynki, 2. miejsce 1 skrzynka.
- Kibicowanie: raz dziennie dla każdego znajomego. Znajomy dostaje komunikat i 3 płatki.
- Top 50 ogrodników tygodnia na świecie.
- Znajomych dodaje się kodem z zaproszenia. Wpisanie kodu prezentowego od razu dodaje do wyścigu, w obie strony.

## Naloty (pomysł z Coin Mastera, w łagodnej wersji)
Coin Master wciąga głównie pętlą: ktoś mi coś zrobił → dostaję powiadomienie → mszczę się → on się mści… i tak w kółko.
Do tego tarcze, limit energii i zapraszanie znajomych, żeby mieć kogo napadać. U nas:

| Coin Master | Flower Farm |
|---|---|
| Napad na wioskę znajomego | Nalot: kret, ślimak albo wrona podkrada 10 płatków (psotnik dostaje 8) |
| Tarcza | Strach na wróble (max 3): za cel spaceru albo za 40 płatków, jeden na start |
| Zemsta | Darmowa zemsta na każdego, kto zrobił ci nalot (nie zużywa limitu) |
| Spiny / energia | 2 naloty dziennie + 1 za każdy przebyty dziś km (max 5) |
| „X zaatakował twoją wioskę!” | Okno „Gdy cię nie było…” z zaczepką i przyciskiem ZEMSTA |

Granice, żeby było zabawnie, a nie przykro (gra dla 4–80 lat):
- strata to najwyżej 30 płatków dziennie i nigdy kwiaty, grządki ani postęp,
- ogród w dniu „mało energii” jest chroniony (zostaje tylko kibicowanie),
- naloty tylko między znajomymi (pilnują tego zasady bazy), a zaczepki tylko z listy.

Następny krok (wymaga Firebase Cloud Messaging): prawdziwe powiadomienie na telefon „Lisek 31 wysłał kreta do twojego ogrodu!”.
To w Coin Masterze najmocniej ściąga ludzi z powrotem.

## Odwiedziny w ogrodzie

- Każdy gracz wysyła do bazy zdjęcie ogrodu: co rośnie, etap, dzień podlania, wygląd ogrodu (`players/{kod}/garden`, `skin`).
- W „Wyścigu znajomych” przy każdym znajomym jest przycisk **Odwiedź**. Otwiera on ogród znajomego w jego kolorach.
- Raz dziennie u każdego znajomego można podlać **jedną** spragnioną roślinę. Gdy wszystko jest podlane, zostawia się serduszko.
- Odwiedzający dostaje 5 płatków (2 za serduszko) i punkty ogrodu, ale nagroda działa najwyżej 3 razy dziennie.
- Właściciel po wejściu do gry widzi: „Ola podlewa Twój kwiat: Róża! +3 płatki” i przycisk **Odwiedź** (rewanż).
- Podlanie przez znajomego sprawia, że roślina rośnie, ale **nie liczy się do serii**: seria zależy od własnej opieki. Znajomi mogą podlać najwyżej 3 rośliny dziennie.
- W oknie odwiedzin są też przyciski Kibicuj i Zmień nazwę (wcześniej były na liście).

**Ważne:** wgraj nowe reguły z `docs/firebase-rules.json` w Firebase (Realtime Database → Rules → wklej → Publish). Bez nich znajomi nie mogą podlewać (ścieżka `help`).
