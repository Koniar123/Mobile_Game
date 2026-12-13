using System;
using UnityEngine;

// Serce gry: grządki, podlewanie, seria dni, ekwipunek i płatki.
// Wrzuć ten skrypt na pusty obiekt "GameManager" na scenie.
public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [SerializeField] FlowerDatabase database;
    [SerializeField] int startPlots = 4;
    [SerializeField] int maxPlots = 12;
    [Range(0, 1)] [SerializeField] float seedReturnChance = 0.5f; // szansa na nasiono przy zbiorze (tylko przy 3 sercach)

    public SaveData Data { get; private set; }
    public FlowerDatabase Database => database;

    public event Action OnChanged;          // UI nasłuchuje i się odświeża
    public event Action<string> OnMessage;  // komunikaty dla gracza

    int lastKnownDay;

    void Awake()
    {
        Instance = this;
        Data = SaveSystem.Load() ?? NewGame();
        GameClock.DebugOffsetTicks = Data.debugOffsetTicks;
        lastKnownDay = GameClock.Today;
        CheckAllPlots();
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

    void Update()
    {
        // O północy (albo po przewinięciu czasu) sprawdzamy, czy coś nie zostało bez wody.
        if (GameClock.Today != lastKnownDay)
        {
            lastKnownDay = GameClock.Today;
            CheckAllPlots();
            Changed();
        }
    }

    // ---------------- GRZĄDKI ----------------

    // Za każdy pełny dzień bez podlania kwiat traci 1 serce. 0 serc = usycha.
    void CheckPlot(PlotSave p)
    {
        if (p.IsEmpty || p.dead) return;
        int lastSafeDay = Mathf.Max(p.lastWateredDay, p.lastPenaltyDay);
        int missedDays = (GameClock.Today - 1) - lastSafeDay;
        if (missedDays <= 0) return;

        p.hearts -= missedDays;
        p.lastPenaltyDay = GameClock.Today - 1;
        if (p.hearts <= 0)
        {
            p.hearts = 0;
            p.dead = true;
            Message($"{Flower(p).displayName} withered from lack of water...");
        }
    }

    void CheckAllPlots()
    {
        foreach (var p in Data.plots) CheckPlot(p);
    }

    public FlowerData Flower(PlotSave p) => p.IsEmpty ? null : database.Get(p.flowerId);

    public bool IsBloomed(PlotSave p) => !p.IsEmpty && !p.dead && p.daysWatered >= Flower(p).daysToBloom;

    public bool WateredToday(PlotSave p) => p.lastWateredDay == GameClock.Today;

    // 0 = nasiono, 1 = kiełek, 2 = sadzonka, 3 = pąk, 4 = kwiat
    public int GetStage(PlotSave p)
    {
        if (p.IsEmpty) return 0;
        if (IsBloomed(p)) return 4;
        float progress = (float)p.daysWatered / Flower(p).daysToBloom;
        return Mathf.Clamp(Mathf.FloorToInt(progress * 4), 0, 3);
    }

    public void Plant(int plotIndex, string flowerId)
    {
        var p = Data.plots[plotIndex];
        if (!p.IsEmpty) { Message("This plot is already taken."); return; }
        if (!TakeItem(flowerId, ItemType.Nasiono, 1)) { Message("You don't have these seeds."); return; }

        p.flowerId = flowerId;
        p.plantedDay = GameClock.Today;
        p.lastWateredDay = GameClock.Today;   // sadzimy od razu podlane
        p.lastPenaltyDay = GameClock.Today;
        p.daysWatered = 1;
        p.hearts = 3;
        p.dead = false;
        RegisterCare();
        Message($"Planted: {Flower(p).displayName}");
        GameFeel.Play(Sfx.Seed, true);
        Changed();
        Save();
    }

    // quality: 0 = rozlane, 1 = dobrze, 2 = idealnie (z minigierki podlewania).
    // Podlewa się zawsze - minigierka daje tylko bonus, nigdy karę.
    public void Water(int plotIndex, int quality = 1)
    {
        var p = Data.plots[plotIndex];
        if (p.IsEmpty || p.dead) return;
        CheckPlot(p);
        if (p.dead) { Changed(); return; }
        if (WateredToday(p)) { Message("Already watered today - come back tomorrow!"); return; }

        p.lastWateredDay = GameClock.Today;
        if (quality >= 2)
        {
            p.perfectWaters++;
            if (p.hearts < 3) p.hearts++;
        }
        if (!IsBloomed(p))
        {
            p.daysWatered++;
            if (IsBloomed(p)) Message($"{Flower(p).displayName} is blooming! Ready to harvest.");
        }
        RegisterCare();
        Changed();
        Save();
    }

    public void Harvest(int plotIndex)
    {
        var p = Data.plots[plotIndex];
        if (!IsBloomed(p)) return;
        var f = Flower(p);

        // Lepsza opieka = większy zbiór. Przy 3 sercach dostajesz też dodatkowe nasiono.
        int flowers = Mathf.Max(1, f.harvestAmount * p.hearts / 3);
        // Ulepszenie Rich Soil i idealne podlewanie (co 2 idealne podlania = +1 kwiat).
        int bonus = Upgrades.ExtraFlowers + p.perfectWaters / 2;
        flowers += bonus;
        // Nasiona wracają rzadko - trzeba je kupować w sklepie albo szukać na wyprawach.
        int seeds = p.hearts == 3 && UnityEngine.Random.value < seedReturnChance + Upgrades.SeedChanceBonus ? 1 : 0;
        AddItem(f.id, ItemType.Kwiat, flowers);
        AddItem(f.id, ItemType.Nasiono, seeds);

        ClearPlot(plotIndex);
        GameFeel.Play(Sfx.Harvest, true);
        Message(seeds > 0
            ? $"Harvested {flowers}x {f.displayName}{(bonus > 0 ? $" (+{bonus} bonus)" : "")} and found a seed!"
            : $"Harvested {flowers}x {f.displayName}{(bonus > 0 ? $" (+{bonus} bonus)" : "")}");
    }

    public void ClearPlot(int plotIndex)
    {
        Data.plots[plotIndex] = new PlotSave();
        Changed();
        Save();
    }

    // Każda kolejna grządka jest wyraźnie droższa.
    static readonly int[] PlotPrices = { 25, 50, 75, 100, 150, 200, 300, 400 };

    public int NextPlotPrice
    {
        get
        {
            int i = Mathf.Clamp(Data.plots.Count - startPlots, 0, PlotPrices.Length - 1);
            return PlotPrices[i];
        }
    }

    // ---------------- PRZYSPIESZANIE WZROSTU ----------------

    // Cena za jeden dodatkowy dzień wzrostu (zależy od rzadkości kwiatu).
    public int GrowNowPrice(FlowerData f) =>
        f.rarity == FlowerRarity.Pospolity ? 5 : f.rarity == FlowerRarity.Rzadki ? 10 : 20;

    public bool CanGrowNow(PlotSave p) => !p.IsEmpty && !p.dead && !IsBloomed(p) && WateredToday(p);

    // Dodaje roślinie jeden dzień wzrostu za płatki (gdy dziś już była podlana).
    public void GrowNow(int plotIndex)
    {
        var p = Data.plots[plotIndex];
        if (!CanGrowNow(p)) return;
        var f = Flower(p);
        if (!SpendPetals(GrowNowPrice(f))) return;

        p.daysWatered++;
        Message(IsBloomed(p) ? $"{f.displayName} is blooming! Ready to harvest." : $"{f.displayName} grew a day!");
        Changed();
        Save();
    }

    public void BuyPlot()
    {
        if (Data.plots.Count >= maxPlots) { Message("You already have the maximum number of plots."); return; }
        if (!SpendPetals(NextPlotPrice)) return;
        Data.plots.Add(new PlotSave());
        GameFeel.Play(Sfx.LevelUp, true);
        Message($"New plot unlocked! You now have {Data.plots.Count} plots.");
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
        if (skipped == 0) Data.streak++;
        else if (skipped <= Data.streakFreezes)
        {
            Data.streakFreezes -= skipped;
            Data.streak++;
            Message("A streak freeze saved your streak!");
        }
        else Data.streak = 1;
        Data.lastCareDay = today;

        // Płatki zarabia się tylko na plonach. Seria podnosi ceny na rynku,
        // a za pełny tydzień / dwa tygodnie / miesiąc daje rzadsze nasiona.
        int seeds = StreakMilestoneSeeds(Data.streak);
        if (seeds > 0 && ExpeditionManager.Instance != null)
        {
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < seeds; i++)
            {
                var f = ExpeditionManager.Instance.PickFlower(1);
                if (f == null) continue;
                AddItem(f.id, ItemType.Nasiono, 1);
                names.Add(f.displayName);
            }
            Message($"{Data.streak}-day streak! Gift: {string.Join(", ", names)} seeds");
        }
        else
        {
            int bonus = Mathf.RoundToInt((StreakBonus - 1f) * 100f);
            Message($"Streak: {Data.streak} days! Market prices +{bonus}%");
        }
    }

    static int StreakMilestoneSeeds(int streak)
    {
        if (streak == 7) return 1;
        if (streak == 14) return 2;
        if (streak > 0 && streak % 30 == 0) return 3;
        return 0;
    }

    // Seria "na żywo": jeśli wczoraj nic nie podlałeś i nie masz zamrożeń, jest już stracona.
    public int CurrentStreak =>
        GameClock.Today - Data.lastCareDay - 1 <= Data.streakFreezes ? Data.streak : 0;

    // Premia za systematyczność do cen sprzedaży: +1% za dzień serii, maks. +30%.
    public float StreakBonus => 1f + Mathf.Min(CurrentStreak, 30) / 100f;

    // ---------------- RYNEK ----------------

    // Kwiat dnia: codziennie inny gatunek kupowany jest za podwójną cenę.
    public FlowerData DemandFlower
    {
        get
        {
            var list = database.flowers;
            if (list.Count == 0) return null;
            var rnd = new System.Random(GameClock.Today * 7919 + 13);
            return list[rnd.Next(list.Count)];
        }
    }

    // Cena jednego kwiatu: cena bazowa * premia za serię, x2 dla kwiatu dnia.
    public int SellPrice(FlowerData f)
    {
        float price = f.sellPrice * StreakBonus * Upgrades.SellMultiplier;
        if (f == DemandFlower) price *= 2f;
        return Mathf.Max(1, Mathf.RoundToInt(price));
    }

    public void SellFlowers(string id, int count)
    {
        var f = database.Get(id);
        if (f == null) return;
        count = Mathf.Min(count, CountItem(id, ItemType.Kwiat));
        if (count <= 0) { Message("You have no flowers of this kind."); return; }

        int total = SellPrice(f) * count;
        TakeItem(id, ItemType.Kwiat, count);
        Data.petals += total;
        GameFeel.Play(Sfx.Coin, true);
        Message($"Sold {count}x {f.displayName} for {total} petals");
        Changed();
        Save();
    }

    // ---------------- EKWIPUNEK I PŁATKI ----------------

    public int CountItem(string id, ItemType type) =>
        Data.items.Find(i => i.flowerId == id && i.type == type)?.count ?? 0;

    public void AddItem(string id, ItemType type, int count)
    {
        var stack = Data.items.Find(i => i.flowerId == id && i.type == type);
        if (stack == null) Data.items.Add(stack = new ItemStack { flowerId = id, type = type });
        stack.count += count;
        if (!Data.atlas.Contains(id)) Data.atlas.Add(id);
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
            Message($"Not enough petals (you need {amount}, you have {Data.petals}).");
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
        Message("Skipped to the next day");
    }

    public void DebugResetGame()
    {
        SaveSystem.Delete();
        GameClock.DebugOffsetTicks = 0;
        Data = NewGame();
        lastKnownDay = GameClock.Today;
        Changed();
    }
}