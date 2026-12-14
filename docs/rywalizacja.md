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
