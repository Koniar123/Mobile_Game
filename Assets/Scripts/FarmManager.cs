using System;
using System.Collections.Generic;
using UnityEngine;

// Serce gry: grządki, podlewanie, seria dni, ekwipunek i płatki.
// Wrzuć ten skrypt na pusty obiekt "GameManager" na scenie.
public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [SerializeField] FlowerDatabase database;
    [SerializeField] int startPlots = 4;
    [SerializeField] int maxPlots = 20;
    [Range(0, 1)] [SerializeField] float seedReturnChance = 0.3f; // szansa na nasiono przy zbiorze (tylko przy 3 sercach)

    public SaveData Data { get; private set; }
    public FlowerDatabase Database => database;
    public int MaxPlots => maxPlots;

    public event Action OnChanged;          // UI nasłuchuje i się odświeża
    public event Action<string> OnMessage;  // komunikaty dla gracza
    public event Action<int, FlowerData, int> OnHarvested;   // grządka, kwiat, ile sztuk
    public event Action<int> OnSold;                         // ile płatków zarobiono
    public event Action<int> OnStreakLost;                   // seria, która właśnie przepadła
    public event Action<int> OnStreakMilestone;              // 7 / 14 / 30... dni
    public event Action<int> OnPlanted;                      // grządka
    public event Action<int, int> OnWatered;                 // grządka, jakość (0-2)
    public event Action OnPlotBought;
    public event Action<int, FlowerData, int> OnGolden;       // grządka, kwiat, płatki

    int lastKnownDay;

    void Awake()
    {
        Instance = this;
        Data = SaveSystem.Load() ?? NewGame();
        Migrate(Data);
        // Zapis bez grządek (uszkodzony albo z błędnej wersji) - oddajemy startowe grządki.
        if (Data.plots == null) Data.plots = new List<PlotSave>();
        while (Data.plots.Count < Mathf.Max(1, startPlots)) Data.plots.Add(new PlotSave());
        GameClock.DebugOffsetTicks = Data.debugOffsetTicks;
        GameClock.FloorTicks = Data.maxSeenTicks;
        lastKnownDay = GameClock.Today;
        if (Data.firstDay < 0) Data.firstDay = GameClock.Today;
        CheckAllPlots();
        Analytics.Event("session_start", "day", GameClock.Today - Data.firstDay, "streak", CurrentStreak,
                        "plots", Data.plots.Count, "species", Data.atlas.Count);
    }

    SaveData NewGame()
    {
        var d = new SaveData();
        for (int i = 0; i < startPlots; i++) d.plots.Add(new PlotSave());
        // Na start parę nasion pierwszych kwiatków z bazy.
        for (int i = 0; i < Mathf.Min(2, database.flowers.Count); i++)
            d.items.Add(new ItemStack { flowerId = database.flowers[i].id, type = ItemType.Nasiono, count = 3 });
        return d;
    }

    // Starsze zapisy nie mają nowych pól - uzupełniamy je sensownie.
    static void Migrate(SaveData d)
    {
        if (d.tipsShown && d.tutorialStep == 0) d.tutorialStep = Tutorial.Done;   // stary gracz nie potrzebuje samouczka
        if (d.bestStreak < d.streak) d.bestStreak = d.streak;
        if (d.careDays == null) d.careDays = new List<int>();
        if (d.orders == null) d.orders = new List<OrderSave>();
        if (d.categoryRewards == null) d.categoryRewards = new List<int>();
        if (d.journalLevels == null) d.journalLevels = new List<int>();
        if (d.goldenAtlas == null) d.goldenAtlas = new List<string>();
        if (d.decorations == null) d.decorations = new List<string>();
        if (d.skinsOwned == null) d.skinsOwned = new List<string>();
        if (d.friends == null) d.friends = new List<string>();
        if (d.rivals == null) d.rivals = new List<RivalSave>();
        if (d.cheered == null) d.cheered = new List<string>();
        if (d.revengeFrom == null) d.revengeFrom = new List<string>();
        if (d.visitedToday == null) d.visitedToday = new List<string>();
        if (string.IsNullOrEmpty(d.skin)) d.skin = "classic";
        if (d.gardenLevel < 1) d.gardenLevel = 1;
        foreach (var p in d.plots) if (p.grewNowDay == 0 && p.plantedDay > 0) p.grewNowDay = -1;
        if (d.expeditionActive && d.expeditionStartDay < 0) d.expeditionStartDay = GameClock.Today;
    }

    void Update()
    {
        // Zapamiętujemy najpóźniejszy czas - cofnięcie zegara w telefonie nic nie da.
        long now = GameClock.Now.Ticks;
        if (now > Data.maxSeenTicks) { Data.maxSeenTicks = now; GameClock.FloorTicks = now; }

        // O północy (albo po przewinięciu czasu) sprawdzamy, czy coś nie zostało bez wody.
        if (GameClock.Today != lastKnownDay) OnClockChanged();
    }

    public void OnClockChanged()
    {
        lastKnownDay = GameClock.Today;
        CheckAllPlots();
        Changed();
    }

    // ---------------- GRZĄDKI ----------------

    // Za każdy pełny dzień bez podlania kwiat traci 1 serce. 0 serc = usycha.
    // Zamrożenia serii chronią też rośliny (wyjazd na weekend nie zabija ogrodu).
    void CheckPlot(PlotSave p)
    {
        if (p.IsEmpty || p.dead) return;
        int lastSafeDay = Mathf.Max(p.lastWateredDay, p.lastPenaltyDay);
        int missedDays = (GameClock.Today - 1) - lastSafeDay;
        if (missedDays <= 0) return;

        // Chronione są tylko dni tuż po ostatniej opiece, po jednym na każde zamrożenie
        // (inaczej codzienne otwieranie gry bez podlewania chroniłoby rośliny w nieskończoność).
        int protectedUntil = Mathf.Min(GameClock.Today - 1, Data.lastCareDay + Data.streakFreezes);
        int protectedDays = Mathf.Clamp(protectedUntil - lastSafeDay, 0, missedDays);
        p.hearts -= missedDays - protectedDays;
        p.lastPenaltyDay = GameClock.Today - 1;
        if (p.hearts <= 0)
        {
            p.hearts = 0;
            p.dead = true;
            Message(L.F("{0} withered from lack of water... You can still revive it!", L.Name(Flower(p))));
        }
    }

    void CheckAllPlots()
    {
        foreach (var p in Data.plots) CheckPlot(p);
    }

    public FlowerData Flower(PlotSave p) => p.IsEmpty ? null : database.Get(p.flowerId);

    // Ile dni podlewania potrzeba do kwitnienia (roślina z samouczka kwitnie od razu).
    public int BloomDays(PlotSave p) => p.fastBloom ? 1 : Mathf.Max(1, Flower(p).daysToBloom);

    public bool IsBloomed(PlotSave p) => !p.IsEmpty && !p.dead && Flower(p) != null && p.daysWatered >= BloomDays(p);

    public bool WateredToday(PlotSave p) => p.lastWateredDay == GameClock.Today;

    public bool IsThirsty(PlotSave p) => !p.IsEmpty && !p.dead && !IsBloomed(p) && !WateredToday(p);

    // 0 = nasiono, 1 = kiełek, 2 = sadzonka, 3 = pąk, 4 = kwiat
    public int GetStage(PlotSave p)
    {
        if (p.IsEmpty) return 0;
        if (IsBloomed(p)) return 4;
        float progress = (float)p.daysWatered / BloomDays(p);
        return Mathf.Clamp(Mathf.FloorToInt(progress * 4), 0, 3);
    }

    public void Plant(int plotIndex, string flowerId)
    {
        var p = Data.plots[plotIndex];
        if (!p.IsEmpty) { Message(L.T("This plot is already taken.")); return; }
        if (!TakeItem(flowerId, ItemType.Nasiono, 1)) { Message(L.T("You don't have these seeds.")); return; }

        p.flowerId = flowerId;
        p.plantedDay = GameClock.Today;
        p.lastWateredDay = GameClock.Today;   // sadzimy od razu podlane
        p.lastPenaltyDay = GameClock.Today;
        p.daysWatered = 1;
        p.hearts = 3;
        p.dead = false;
        p.perfectWaters = 0;
        // Pierwsza roślina w samouczku kwitnie od razu - gracz od razu przechodzi cały cykl.
        p.fastBloom = Tutorial.WantsFastBloom;
        RegisterCare();
        Message(IsBloomed(p)
            ? L.F("{0} is blooming already! Tap Harvest.", L.Name(Flower(p)))
            : L.F("Planted: {0}", L.Name(Flower(p))));
        GameFeel.Play(Sfx.Seed, true);
        Changed();
        Save();
        OnPlanted?.Invoke(plotIndex);
    }

    // quality: 0 = rozlane, 1 = dobrze, 2 = idealnie (z minigierki podlewania).
    // Podlewa się zawsze - minigierka daje tylko bonus, nigdy karę.
    public void Water(int plotIndex, int quality = 1, bool quiet = false)
    {
        var p = Data.plots[plotIndex];
        if (p.IsEmpty || p.dead) return;
        CheckPlot(p);
        if (p.dead) { Changed(); return; }
        if (WateredToday(p)) { if (!quiet) Message(L.T("Already watered today - come back tomorrow!")); return; }

        p.lastWateredDay = GameClock.Today;
        if (quality >= 2)
        {
            p.perfectWaters++;
            Data.totalPerfect++;
            if (p.hearts < 3) p.hearts++;
        }
        if (!IsBloomed(p))
        {
            p.daysWatered++;
            if (IsBloomed(p)) Message(L.F("{0} is blooming! Ready to harvest.", L.Name(Flower(p))));
        }
        RegisterCare();
        Changed();
        Save();
        OnWatered?.Invoke(plotIndex, quality);
    }

    // Podlanie przez znajomego (odwiedziny): roślina rośnie, ale to nie liczy się do serii gracza.
    public bool WaterByFriend(int plotIndex)
    {
        if (plotIndex < 0 || plotIndex >= Data.plots.Count) return false;
        var p = Data.plots[plotIndex];
        if (p.IsEmpty || p.dead) return false;
        CheckPlot(p);
        if (!IsThirsty(p)) return false;
        p.lastWateredDay = GameClock.Today;
        p.daysWatered++;
        if (IsBloomed(p)) Message(L.F("{0} is blooming! Ready to harvest.", L.Name(Flower(p))));
        Changed();
        Save();
        return true;
    }

    // Podlewa wszystkie spragnione rośliny naraz (bez minigierki, więc bez bonusu "Perfect").
    public int WaterAll()
    {
        int watered = 0;
        for (int i = 0; i < Data.plots.Count; i++)
        {
            if (!IsThirsty(Data.plots[i])) continue;
            Water(i, 1, true);
            watered++;
        }
        if (watered > 0)
        {
            GameFeel.Play(Sfx.Water, true);
            Message(L.F("Watered plants: {0}", watered));
        }
        else Message(L.T("Nothing to water right now."));
        return watered;
    }

    public int HarvestAmount(PlotSave p)
    {
        var f = Flower(p);
        int flowers = Mathf.Max(1, f.harvestAmount * p.hearts / 3);
        // Ulepszenie Rich Soil i idealne podlewanie (co 2 idealne podlania = +1 kwiat).
        return flowers + Upgrades.ExtraFlowers + p.perfectWaters / 2;
    }

    public void Harvest(int plotIndex)
    {
        var p = Data.plots[plotIndex];
        if (!IsBloomed(p)) return;
        var f = Flower(p);

        // Lepsza opieka = większy zbiór. Przy 3 sercach jest też szansa na nasiono.
        int flowers = HarvestAmount(p);
        int bonus = Upgrades.ExtraFlowers + p.perfectWaters / 2;
        bool tutorialPlant = p.fastBloom;
        int seeds = tutorialPlant || (p.hearts == 3 && UnityEngine.Random.value < seedReturnChance + Upgrades.SeedChanceBonus) ? 1 : 0;
        AddItem(f.id, ItemType.Kwiat, flowers);
        Data.totalHarvested += flowers;
        if (seeds > 0) AddItem(f.id, ItemType.Nasiono, seeds);

        // Złoty kwiat: mała szansa przy każdym zbiorze (większa za idealne podlewanie) - chwila "wow".
        bool golden = !tutorialPlant && UnityEngine.Random.value < 0.04f + 0.01f * p.perfectWaters;
        int goldenPetals = 0;
        if (golden)
        {
            goldenPetals = f.sellPrice * 10;
            Data.petals += goldenPetals;
            Data.goldenFound++;
            if (!Data.goldenAtlas.Contains(f.id)) Data.goldenAtlas.Add(f.id);
            Analytics.Event("golden_flower", "flower", f.id);
        }

        ClearPlot(plotIndex);
        GameFeel.Play(Sfx.Harvest, true);
        if (golden)
        {
            GameFeel.Play(Sfx.LevelUp, true);
            Message(L.F("GOLDEN {0}! It sold instantly for {1}!", L.Name(f).ToUpper(), L.Petals(goldenPetals)));
            OnGolden?.Invoke(plotIndex, f, goldenPetals);
        }
        string bonusText = bonus > 0 ? L.F(" (+{0} bonus)", bonus) : "";
        Message(seeds > 0
            ? L.F("Harvested {0}x {1}{2} and found a seed!", flowers, L.Name(f), bonusText)
            : L.F("Harvested {0}x {1}{2}", flowers, L.Name(f), bonusText));
        Analytics.Event("harvest", "flower", f.id, "count", flowers, "hearts", p.hearts);
        OnHarvested?.Invoke(plotIndex, f, flowers);
    }

    // Dodatkowe kwiaty z ostatniego zbioru (nagroda za reklamę "Podwój zbiór").
    public void GiveBonusFlowers(FlowerData f, int count)
    {
        if (f == null || count <= 0) return;
        AddItem(f.id, ItemType.Kwiat, count);
        GameFeel.Play(Sfx.Harvest, true);
        Message(L.F("Bonus: +{0}x {1}!", count, L.Name(f)));
        Save();
    }

    public void ClearPlot(int plotIndex)
    {
        Data.plots[plotIndex] = new PlotSave();
        Changed();
        Save();
    }

    // ---------------- RATOWANIE USCHNIĘTYCH ----------------

    public int RevivePrice(FlowerData f) =>
        f == null ? 10 : f.rarity == FlowerRarity.Pospolity ? 8 : f.rarity == FlowerRarity.Rzadki ? 15 : 30;

    // Uschnięta roślina wraca z 1 sercem i zachowuje swój wzrost.
    public bool Revive(int plotIndex, bool free = false)
    {
        var p = Data.plots[plotIndex];
        if (p.IsEmpty || !p.dead) return false;
        var f = Flower(p);
        if (!free && !SpendPetals(RevivePrice(f))) return false;

        p.dead = false;
        p.hearts = 1;
        p.lastPenaltyDay = GameClock.Today - 1;
        GameFeel.Play(Sfx.Perfect, true);
        Message(L.F("{0} is alive again! Water it today.", L.Name(f)));
        Changed();
        Save();
        return true;
    }

    // Każda kolejna grządka jest wyraźnie droższa.
    // Balans sprawdzony symulacją: codzienny gracz ze spacerami ma wszystkie grządki po ok. 1,5 miesiąca,
    // bez spacerów po ok. 3 miesiącach. Wcześniej wszystko było kupione po 2 tygodniach i płatki traciły sens.
    // Ceny grządek sprawdzone symulacją (econ/sim.py): przeciętny gracz ma 12 grządek po ~4 tygodniach, 20 po ~4 miesiącach.
    static readonly int[] PlotPrices = { 40, 80, 140, 220, 320, 450, 600, 800, 1050, 1350, 1700, 2100, 2600, 3200, 3900, 4700 };

    public int NextPlotPrice
    {
        get
        {
            int i = Mathf.Clamp(Data.plots.Count - startPlots, 0, PlotPrices.Length - 1);
            return PlotPrices[i];
        }
    }

    public bool CanBuyPlot => Data.plots.Count < maxPlots;

    // ---------------- PRZYSPIESZANIE WZROSTU ----------------

    // Cena za jeden dodatkowy dzień wzrostu (zależy od rzadkości kwiatu).
    public int GrowNowPrice(FlowerData f) =>
        f.rarity == FlowerRarity.Pospolity ? 3 : f.rarity == FlowerRarity.Rzadki ? 6 : 12;

    public bool CanGrowNow(PlotSave p) => !p.IsEmpty && !p.dead && !IsBloomed(p) && WateredToday(p) && p.grewNowDay != GameClock.Today;

    // Dodaje roślinie jeden dzień wzrostu za płatki (gdy dziś już była podlana).
    public void GrowNow(int plotIndex)
    {
        var p = Data.plots[plotIndex];
        if (!CanGrowNow(p)) return;
        var f = Flower(p);
        if (!SpendPetals(GrowNowPrice(f))) return;

        p.daysWatered++;
        p.grewNowDay = GameClock.Today;
        GameFeel.Play(Sfx.Perfect, true);
        Message(IsBloomed(p) ? L.F("{0} is blooming! Ready to harvest.", L.Name(f)) : L.F("{0} grew a day!", L.Name(f)));
        Changed();
        Save();
    }

    public void BuyPlot()
    {
        if (!CanBuyPlot) { Message(L.T("You already have the maximum number of plots.")); return; }
        if (!SpendPetals(NextPlotPrice)) return;
        Data.plots.Add(new PlotSave());
        GameFeel.Play(Sfx.LevelUp, true);
        Message(L.F("New plot unlocked! You now have {0} plots.", Data.plots.Count));
        Analytics.Event("buy_plot", "plots", Data.plots.Count);
        OnPlotBought?.Invoke();
        Changed();
        Save();
    }

    // ---------------- SERIA DNI ----------------

    // Wywoływane przy każdym podlaniu. Pierwsza opieka danego dnia przedłuża serię.
    void RegisterCare()
    {
        int today = GameClock.Today;
        if (Data.lastCareDay == today) return;

        int skipped = today - Data.lastCareDay - 1;
        int before = Data.streak;
        if (skipped == 0) Data.streak++;
        else if (skipped <= Data.streakFreezes)
        {
            Data.streakFreezes -= skipped;
            Data.streak++;
            Message(L.T("A streak freeze saved your streak and your flowers!"));
        }
        else
        {
            // Seria przepadła - przez 2 dni można ją jeszcze naprawić (płatki albo reklama).
            if (before >= 3 && Data.lastCareDay > 0)
            {
                Data.lostStreak = before;
                Data.lostStreakDay = today;
            }
            Data.streak = 1;
        }
        Data.lastCareDay = today;
        Data.bestStreak = Mathf.Max(Data.bestStreak, Data.streak);
        if (!Data.careDays.Contains(today)) Data.careDays.Add(today);
        while (Data.careDays.Count > 60) Data.careDays.RemoveAt(0);

        if (Data.streak == 1 && Data.lostStreakDay == today)
        {
            Analytics.Event("streak_lost", "streak", Data.lostStreak);
            OnStreakLost?.Invoke(Data.lostStreak);
        }

        // Za pełny tydzień / dwa tygodnie / miesiąc - rzadsze nasiona w prezencie.
        int seeds = StreakMilestoneSeeds(Data.streak);
        if (seeds > 0 && ExpeditionManager.Instance != null)
        {
            var names = new List<string>();
            for (int i = 0; i < seeds; i++)
            {
                var f = ExpeditionManager.Instance.PickFlower(1);
                if (f == null) continue;
                AddItem(f.id, ItemType.Nasiono, 1);
                names.Add(L.Name(f));
            }
            GameFeel.Play(Sfx.LevelUp, true);
            Message(L.F("{0}-day streak! Gift: {1} seeds", Data.streak, string.Join(", ", names)));
            Chests.Give(1, L.T("Streak gift: +1 garden chest!"));
            OnStreakMilestone?.Invoke(Data.streak);
        }
        else if (Data.streak > 1)
        {
            int bonus = StreakBonusPercent(Data.streak);
            Message(bonus > 0
                ? L.F("Streak: {0}! Market prices +{1}%", L.Days(Data.streak), bonus)
                : L.F("Streak: {0}! Keep it up!", L.Days(Data.streak)));
        }
    }

    static int StreakMilestoneSeeds(int streak)
    {
        if (streak == 7) return 1;
        if (streak == 14) return 2;
        if (streak > 0 && streak % 30 == 0) return 3;
        return 0;
    }

    public static int NextMilestone(int streak)
    {
        if (streak < 7) return 7;
        if (streak < 14) return 14;
        return (streak / 30 + 1) * 30;
    }

    // Seria "na żywo": jeśli wczoraj nic nie podlałeś i nie masz zamrożeń, jest już stracona.
    public int CurrentStreak =>
        GameClock.Today - Data.lastCareDay - 1 <= Data.streakFreezes ? Data.streak : 0;

    // Premia za systematyczność - wyraźne progi zamiast niewidocznego +1% dziennie.
    public static int StreakBonusPercent(int streak) =>
        streak >= 30 ? 20 : streak >= 14 ? 15 : streak >= 7 ? 10 : streak >= 3 ? 5 : 0;

    public float StreakBonus => 1f + StreakBonusPercent(CurrentStreak) / 100f;

    // Naprawa serii: przez 2 dni po stracie (dziś i jutro).
    public bool CanRepairStreak => Data.lostStreak > 0 && GameClock.Today - Data.lostStreakDay <= 1 && Data.streak <= 2;
    public int StreakRepairPrice => Mathf.Clamp(10 + Data.lostStreak, 15, 60);

    public bool RepairStreak(bool free = false)
    {
        if (!CanRepairStreak) return false;
        if (!free && !SpendPetals(StreakRepairPrice)) return false;
        Data.streak = Data.lostStreak + Data.streak;
        Data.bestStreak = Mathf.Max(Data.bestStreak, Data.streak);
        Data.lostStreak = 0;
        GameFeel.Play(Sfx.LevelUp, true);
        Message(L.F("Streak repaired: {0}!", L.Days(Data.streak)));
        Analytics.Event("streak_repaired", "streak", Data.streak, "ad", free ? 1 : 0);
        Changed();
        Save();
        return true;
    }

    // ---------------- RYNEK ----------------

    // Kwiat dnia: codziennie inny gatunek kupowany jest za podwójną cenę.
    public FlowerData DemandFlower
    {
        get
        {
            var list = database.flowers.FindAll(f => f != null && f.InSeason(GameClock.Now));
            if (list.Count == 0) return null;
            var rnd = new System.Random(GameClock.Today * 7919 + 13);
            return list[rnd.Next(list.Count)];
        }
    }

    // Cena jednego kwiatu: cena bazowa * premia za serię, x2 dla kwiatu dnia.
    // Mnożnik cen rynku (ceny w danych kwiatów są "bazowe"). Wartość z symulacji gospodarki.
    public const float SellScale = 0.55f;

    public int SellPrice(FlowerData f)
    {
        float price = f.sellPrice * SellScale * StreakBonus * Upgrades.SellMultiplier;
        if (f == DemandFlower) price *= 2f;
        return Mathf.Max(1, Mathf.RoundToInt(price));
    }

    // Zarobek spoza zwykłej sprzedaży (np. zamówienie klienta) - dla animacji i samouczka.
    public void NotifySold(int total) => OnSold?.Invoke(total);

    public void SellFlowers(string id, int count)
    {
        var f = database.Get(id);
        if (f == null) return;
        count = Mathf.Min(count, CountItem(id, ItemType.Kwiat));
        if (count <= 0) { Message(L.T("You have no flowers of this kind.")); return; }

        int total = SellPrice(f) * count;
        TakeItem(id, ItemType.Kwiat, count);
        Data.petals += total;
        Data.totalSold += count;
        GameFeel.Play(Sfx.Coin, true);
        Message(L.F("Sold {0}x {1} for {2}", count, L.Name(f), L.Petals(total)));
        OnSold?.Invoke(total);
        Changed();
        Save();
    }

    // ---------------- EKWIPUNEK I PŁATKI ----------------

    public int CountItem(string id, ItemType type) =>
        Data.items.Find(i => i.flowerId == id && i.type == type)?.count ?? 0;

    public void AddItem(string id, ItemType type, int count)
    {
        if (count <= 0) return;
        var stack = Data.items.Find(i => i.flowerId == id && i.type == type);
        if (stack == null) Data.items.Add(stack = new ItemStack { flowerId = id, type = type });
        stack.count += count;
        if (!Data.atlas.Contains(id))
        {
            Data.atlas.Add(id);
            CheckCategoryComplete(database.Get(id));
        }
        Changed();
    }

    public bool TakeItem(string id, ItemType type, int count)
    {
        var stack = Data.items.Find(i => i.flowerId == id && i.type == type);
        if (stack == null || stack.count < count) return false;
        stack.count -= count;
        if (stack.count == 0) Data.items.Remove(stack);
        Changed();
        return true;
    }

    public bool SpendPetals(int amount)
    {
        if (Data.petals < amount)
        {
            GameFeel.Play(Sfx.Error, true);
            Message(L.F("Not enough petals (you need {0}, you have {1}).", amount, Data.petals));
            return false;
        }
        Data.petals -= amount;
        Changed();
        return true;
    }

    public void AddPetals(int amount)
    {
        Data.petals += amount;
        Changed();
    }

    // ---------------- ATLAS ----------------

    const int CategoryReward = 50;

    // Za odkrycie wszystkich kwiatów z jednej kategorii - jednorazowa nagroda.
    void CheckCategoryComplete(FlowerData f)
    {
        if (f == null) return;
        int cat = (int)f.category;
        if (Data.categoryRewards.Contains(cat)) return;
        var all = database.flowers.FindAll(x => x != null && x.category == f.category);
        if (all.Count < 2 || !all.TrueForAll(x => Data.atlas.Contains(x.id))) return;

        Data.categoryRewards.Add(cat);
        Data.petals += CategoryReward;
        GameFeel.Play(Sfx.LevelUp, true);
        Message(L.F("Atlas: all {0} flowers found! +{1}", L.Category(f.category), L.Petals(CategoryReward)));
    }

    // ---------------- ZAPIS ----------------

    public void Changed() => OnChanged?.Invoke();
    public void Message(string text) { Debug.Log(text); OnMessage?.Invoke(text); }

    public void Save()
    {
        Data.debugOffsetTicks = GameClock.DebugOffsetTicks;
        SaveSystem.Save(Data);
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() => Save();

    // ---------------- TESTY ----------------

    public void DebugNextDay()
    {
        GameClock.SkipDays(1);
        Message(L.T("Skipped to the next day"));
    }

    public void DebugResetGame()
    {
        SaveSystem.Delete();
        GameClock.DebugOffsetTicks = 0;
        GameClock.FloorTicks = 0;
        Data = NewGame();
        lastKnownDay = GameClock.Today;
        Changed();
    }

    // Prawdziwy reset z ustawień (z potwierdzeniem).
    public void ResetGame()
    {
        DebugResetGame();
        Save();
        Message(L.T("A brand new farm! Good luck, gardener."));
    }
}
