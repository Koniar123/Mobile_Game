using System;
using System.Collections.Generic;

public enum ItemType { Nasiono, Kwiat }

[Serializable]
public class PlotSave
{
    public string flowerId;      // pusty = grządka wolna
    public int plantedDay;
    public int lastWateredDay;
    public int daysWatered;      // ile dni był podlewany (to jest "wzrost")
    public int hearts;           // zdrowie 0-3, traci 1 za każdy dzień bez wody
    public int lastPenaltyDay;
    public bool dead;
    public int perfectWaters;    // ile razy podlany idealnie (minigierka) - bonus przy zbiorze
    public bool fastBloom;       // roślina z samouczka - kwitnie od razu
    public int grewNowDay = -1;  // "Grow now" najwyżej raz dziennie (żeby nie przeskoczyć codziennej opieki)

    public bool IsEmpty => string.IsNullOrEmpty(flowerId);
}

// Znajomy z wyścigu tygodnia (ostatnie znane wyniki - żeby lista działała też bez internetu).
[Serializable]
public class RivalSave
{
    public string code;
    public string nick;
    public string label;         // imię wpisane przez gracza (widzi je tylko on)
    public int level, streak, species, km;
    public int week = -1, weekXp;
    public int lastWeek = -1, lastWeekXp;
    public int boostDay = -1;    // dzień, w którym znajomy ma dopalacz wyścigu
}

[Serializable]
public class ItemStack
{
    public string flowerId;
    public ItemType type;
    public int count;
}

[Serializable]
public class OrderLine
{
    public string flowerId;
    public int count;
}

// Zamówienie od klienta z tablicy na rynku (bukiet z kilku kwiatów).
[Serializable]
public class OrderSave
{
    public string customer;
    public List<OrderLine> lines = new List<OrderLine>();
    public int reward;
    public bool seedReward;
    public bool done;
}

[Serializable]
public class SaveData
{
    public int petals = 40;              // waluta gry: "płatki"
    public int streak;                   // seria dni opieki
    public int lastCareDay = -100;       // ostatni dzień, w którym coś podlałeś
    public int streakFreezes;            // "zamrożenia serii" (do kupienia)
    public List<PlotSave> plots = new List<PlotSave>();
    public List<ItemStack> items = new List<ItemStack>();
    public List<string> atlas = new List<string>();   // znalezione gatunki
    public int adsDay = -1;              // dzień, w którym liczymy obejrzane reklamy
    public int adsWatched;               // ile reklam z nagrodą obejrzano tego dnia
    public bool expeditionActive;        // czy trwa wyprawa
    public float expeditionMeters;       // ile metrów przeszedłeś na tej wyprawie
    public float expeditionNextFind;     // przy ilu metrach następne szukanie kwiatka
    public int expeditionDay = -1;       // dzień, w którym liczymy wyprawy
    public int expeditionsToday;         // ile wypraw rozpoczęto tego dnia
    public List<string> expeditionFinds = new List<string>();
    public int expeditionKm;             // ile pełnych kilometrów już nagrodzono
    public bool expeditionCharm;         // czy na tej wyprawie działa Lucky Charm
    public bool luckyCharmReady;         // kupiony Lucky Charm czeka na następną wyprawę
    public int expeditionLastSteps = -1; // stan krokomierza przy ostatnim odczycie (-1 = jeszcze nie czytano)
    public long expeditionLastStepsTicks; // kiedy był ostatni odczyt krokomierza
    public int miniGameDay = -1;         // dzień, w którym liczymy gry w Garden Rush
    public int miniGamePlays;            // ile nagradzanych gier zagrano tego dnia
    public int miniGameBest;             // najlepszy wynik
    public List<int> upgradeLevels = new List<int>();   // poziomy ulepszeń ogrodu (Upgrades.Id)
    public bool tipsShown;               // czy pokazaliśmy już wskazówki na start
    public int tutorialStep;             // krok samouczka (Tutorial.Done = skończony)
    public int bestStreak;               // najdłuższa seria
    public List<int> careDays = new List<int>();   // dni z opieką (ostatnie 60) - do kalendarza serii
    public int lostStreak;               // seria, którą można jeszcze naprawić
    public int lostStreakDay = -100;     // kiedy seria przepadła
    public int walkDay = -1;             // dzień, w którym liczymy dzienny cel spaceru
    public float walkMetersToday;
    public bool walkGoalClaimed;
    public int ordersDay = -1;           // dzień, dla którego wylosowano zamówienia
    public List<OrderSave> orders = new List<OrderSave>();
    public int ordersCompleted;          // wszystkie zrealizowane zamówienia
    public List<int> categoryRewards = new List<int>();   // kategorie atlasu, za które dano nagrodę
    public long maxSeenTicks;            // najpóźniejszy widziany czas gry (ochrona przed cofaniem zegara)
    public bool rateAsked;               // czy prosiliśmy o ocenę w sklepie
    public bool starterPackBought;       // czy kupiono pakiet startowy
    public int starterOfferDay = -1;     // kiedy ostatnio pokazano ofertę pakietu startowego
    public int doubleHarvestDay = -1;    // dzień, w którym liczymy "podwój zbiór" za reklamę
    public int doubleHarvestUsed;
    public int chests;                   // nieotwarte skrzynki ogrodnika
    public int freeChestDay = -1;        // kiedy odebrano darmową skrzynkę dnia
    public int chestsOpened;
    public int chestPity;                // ile skrzynek z rzędu bez bardzo rzadkiej nagrody
    public bool friendCodeUsed;          // czy wpisano już kod od znajomego
    public int shareRewardDay = -1;      // kiedy ostatnio dostano nagrodę za zaproszenie
    public int invitesSent;
    public int stepCapDay = -1;          // dzień, w którym wyświetlono komunikat o limicie kroków
    public int checkInDay = -1;          // dzień, w którym gracz powiedział, ile ma energii
    public int energy = 1;               // 0 = mało energii, 1 = w porządku, 2 = pełna moc
    public int selfCareDay = -1;         // dzień listy "zadbaj o siebie"
    public int selfCareDone;             // zaznaczone zadania (bity)
    public bool selfCareBonus;           // czy dano skrzynkę za całą listę
    public int selfCareTotal;            // wszystkie zrobione drobne zadania
    public int passiveSteps = -1;        // stan krokomierza przy ostatnim liczeniu "w tle" (bez wyprawy)
    public long passiveTicks;
    public int walkChestKm;              // za ile km dzisiejszego spaceru dano już skrzynki (1, 3, 5)
    public bool walkTracking;            // gracz włączył liczenie kroków w tle
    public int goldenFound;              // złote kwiaty (rzadki bonus przy zbiorze)
    public List<string> goldenAtlas = new List<string>();
    // Poziom ogrodu (długi cel na cały rok) i sezonowa przepustka (cel na miesiąc)
    public int gardenXp;                 // całe doświadczenie zebrane w grze
    public int gardenLevel = 1;          // poziom, za który dano już nagrody
    public bool gardenXpInit;            // starsze zapisy dostają doświadczenie za dotychczasową grę
    public float walkXpMeters;           // metry spaceru, które jeszcze nie dały punktu
    public int passSeason = -1;          // rok*12+miesiąc bieżącego sezonu
    public int passXp;                   // doświadczenie w tym sezonie
    public bool passPremium;             // kupiona złota przepustka na ten sezon
    public int passClaimedFree;          // odebrane nagrody (bity, poziomy 1-30)
    public int passClaimedPremium;
    public int passAdDay = -1;           // dzień bonusu za reklamę w przepustce
    public List<string> decorations = new List<string>();   // zdobyte ozdoby ogrodu
    // Wyścig znajomych (tydzień od poniedziałku)
    public int weekId = -1;
    public int weekXp;                   // punkty w tym tygodniu
    public int settleWeek = -1;          // tydzień czekający na podsumowanie
    public int settleXp;
    public string nickname = "";         // pseudonim z listy, np. "3-27" = "Jeż 27"
    public List<string> friends = new List<string>();
    public List<RivalSave> rivals = new List<RivalSave>();
    public int rivalLastRank;
    public int rivalNudgeDay = -1;
    public int cheerDay = -1;
    public List<string> cheered = new List<string>();
    public int cheersGotDay = -1, cheersGot;
    public int weeklyWins;
    // Psikusy (jak napady w Coin Masterze, ale łagodnie)
    public int prankDay = -1, pranksUsed, prankLossToday;
    public int scarecrows = 1;           // strach na wróble = tarcza (na start jeden w prezencie)
    public List<string> revengeFrom = new List<string>();   // kto zrobił nam psikus (darmowa zemsta)

    // Odwiedziny w ogrodach znajomych
    public int visitDay = -1;
    public List<string> visitedToday = new List<string>();   // komu dziś pomogliśmy
    public int helpGotToday;                                 // ile roślin podlali nam dziś znajomi
    public int visitsTotal;

    // Dopalacz wyścigu i dodatkowe naloty (wydatki w rywalizacji)
    public int boostDay = -1, boostWeek = -1, boostsUsed;
    public int extraRaidsDay = -1;
    public int lastDayOfferWeek = -1;
    public string skin = "classic";      // wybrany wygląd ogrodu
    public List<string> skinsOwned = new List<string>();    // kupione wyglądy
    public int firstDay = -1;            // pierwszy dzień gry (do mierzenia powrotów: dzień 1, 7, 30)
    public int expeditionStartDay = -1;  // dzień startu wyprawy (wyprawa kończy się sama następnego dnia)
    // Statystyki do "Dziennika ogrodnika" (cele bez końca)
    public int totalHarvested;           // zebrane kwiaty
    public int totalSold;                // sprzedane i dostarczone kwiaty
    public float totalMeters;            // przebyta droga na wyprawach
    public int totalPerfect;             // idealne podlania
    public List<int> journalLevels = new List<int>();   // poziom każdego celu dziennika
    public long debugOffsetTicks;
}
