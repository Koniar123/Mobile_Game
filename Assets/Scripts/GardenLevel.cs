using System.Collections.Generic;
using UnityEngine;

// Poziom ogrodu: jeden pasek postępu, do którego liczy się wszystko, co gracz robi.
// To długi cel na cały rok (poziom 50 = Legendarny ogród). Każdy poziom daje skrzynkę i płatki,
// a niektóre odblokowują nowe rzeczy. Dzięki temu nowy gracz nie dostaje wszystkiego naraz
// (prościej dla dzieci i starszych osób), a stary gracz zawsze ma następny krok przed sobą.
public static class GardenLevel
{
    public const int MaxLevel = 50;

    // Co odblokowuje się na którym poziomie (reszta gry działa od początku).
    public const int PassLevel = 2;          // sezonowa przepustka
    public const int JournalLevel = 3;       // dziennik ogrodnika
    public const int OrdersLevel = 4;        // zamówienia klientów na Targu
    public const int GreenhouseLevel = 8;    // kwiaty tropikalne na spacerach i w skrzynkach

    // Ile punktów za co. Dzień zwykłej gry to ok. 60-90 pkt, ze spacerem więcej.
    public const int XpPlant = 1, XpWater = 2, XpPerfect = 2, XpHarvest = 4, XpOrder = 15,
                     XpSelfCare = 3, XpJournal = 10, XpGolden = 20, XpPlot = 10;
    public const float MetersPerXp = 100f;

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    public static event System.Action<int> OnLevelUp;   // nowy poziom

    // Ile punktów trzeba z poziomu L na L+1: 55, 80, 105... Na początku poziom co 1-2 dni,
    // poziom 10 po ok. 3 tygodniach, 20 po ok. 2-3 miesiącach, 50 po ok. 7-8 miesiącach regularnej gry.
    // Początek szybki, potem coraz dłużej (poziom 30 po ~5 miesiącach regularnej gry - z symulacji).
    public static int Need(int level) => Mathf.RoundToInt((30 + 25 * level) * (1f + level / 15f));

    public static int Level
    {
        get
        {
            if (Farm == null || Farm.Data == null) return 1;
            return LevelFor(D.gardenXp);
        }
    }

    static int LevelFor(int xp)
    {
        int level = 1;
        while (level < MaxLevel && xp >= Need(level)) { xp -= Need(level); level++; }
        return level;
    }

    // Postęp w bieżącym poziomie: (ile mam, ile trzeba).
    public static void Progress(out int have, out int need)
    {
        int xp = D.gardenXp, level = 1;
        while (level < MaxLevel && xp >= Need(level)) { xp -= Need(level); level++; }
        have = xp;
        need = level >= MaxLevel ? 0 : Need(level);
    }

    public static bool Unlocked(int level) => Level >= level;

    // Kwiaty tropikalne rosną dopiero w szklarni.
    public static bool CanFind(FlowerData f) => f != null && (f.category != FlowerCategory.Tropikalne || Level >= GreenhouseLevel);

    public static string Title(int level) =>
        level >= 50 ? L.T("Legendary Garden") :
        level >= 40 ? L.T("Royal Garden") :
        level >= 30 ? L.T("Famous Garden") :
        level >= 20 ? L.T("Blooming Garden") :
        level >= 10 ? L.T("Lovely Garden") :
        level >= 5 ? L.T("Little Garden") : L.T("New Garden");

    // ---------------- PUNKTY ----------------

    static FarmManager hooked;   // farma, pod którą już się podpięliśmy (działa też bez przeładowania domeny)

    // Podpinamy się pod zdarzenia farmy - wtedy punkty liczą się same.
    public static void Init()
    {
        if (Farm == null || Farm.Data == null || hooked == Farm) return;
        hooked = Farm;
        Farm.OnPlanted += _ => Add(XpPlant);
        Farm.OnWatered += (_, quality) => Add(XpWater + (quality >= 2 ? XpPerfect : 0));
        Farm.OnHarvested += (_, f, count) => Add(XpHarvest + (f != null ? 3 * (int)f.rarity : 0));
        Farm.OnSold += total => Add(Mathf.Clamp(total / 5, 1, 40));
        Farm.OnGolden += (_, f, petals) => Add(XpGolden);
        Farm.OnPlotBought += () => Add(XpPlot);

        // Starszy zapis: punkty za to, co gracz już zrobił (żeby nie zaczynał od zera).
        if (!D.gardenXpInit)
        {
            D.gardenXpInit = true;
            int xp = D.totalHarvested * 3 + D.totalSold / 2 + (int)(D.totalMeters / MetersPerXp) +
                     D.ordersCompleted * XpOrder + D.selfCareTotal * XpSelfCare;
            D.gardenXp = Mathf.Max(D.gardenXp, xp);
            D.gardenLevel = Mathf.Max(D.gardenLevel, Level);   // bez zalewu nagród za stare poziomy
        }
    }

    public static void AddWalk(float meters)
    {
        if (Farm == null || meters <= 0) return;
        D.walkXpMeters += meters;
        int xp = (int)(D.walkXpMeters / MetersPerXp);
        if (xp <= 0) return;
        D.walkXpMeters -= xp * MetersPerXp;
        Add(xp);
    }

    public static void Add(int xp)
    {
        if (Farm == null || Farm.Data == null || xp <= 0 || Tutorial.Active) return;
        D.gardenXp += xp;
        GardenPass.AddXp(xp);
        Rivals.AddXp(xp);
        CheckLevelUp();
        Farm.Changed();
    }

    // Nagrody za każdy nowy poziom. Pokazujemy jedno okienko, nawet gdy wpadło kilka poziomów naraz.
    static void CheckLevelUp()
    {
        int level = Level;
        if (level <= D.gardenLevel) return;
        var lines = new List<string>();
        int petals = 0, chests = 0;
        while (D.gardenLevel < level)
        {
            D.gardenLevel++;
            int l = D.gardenLevel;
            petals += 10 + 2 * l;
            chests += l % 10 == 0 ? 3 : 1;
            string unlock = UnlockText(l);
            if (unlock != null) lines.Add(unlock);
            if (l % 10 == 0 || l == MaxLevel) lines.Add(L.F("New title: {0}!", Title(l)));
            if (l == MaxLevel && !D.decorations.Contains(Decor.LegendId)) D.decorations.Add(Decor.LegendId);
        }
        Farm.AddPetals(petals);
        Chests.Give(chests);
        Analytics.Event("garden_level", "level", level);
        Farm.Save();

        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(90);
        string body = L.F("Reward: +{0} and {1}", L.Petals(petals), chests == 1 ? L.T("1 garden chest") : L.F("{0} garden chests", chests));
        if (lines.Count > 0) body += "\n\n" + string.Join("\n", lines);
        if (level < MaxLevel) body += "\n\n" + NextUnlockHint(level);
        Dialog.Show(L.F("Garden level {0}!", level), body, Dialog.Btn(L.T("Hooray!"), Theme.Yellow));
        OnLevelUp?.Invoke(level);
    }

    static string UnlockText(int level)
    {
        switch (level)
        {
            case PassLevel: return L.T("Unlocked: Season Pass - a new reward path every month!");
            case JournalLevel: return L.T("Unlocked: Gardener's journal (in the menu)");
            case OrdersLevel: return L.T("Unlocked: customer orders at the Market");
            case GreenhouseLevel: return L.T("Unlocked: Greenhouse - tropical flowers can now be found!");
            case MaxLevel: return L.T("Unlocked: the Golden Gardener statue!");
            default: return null;
        }
    }

    // "Co dalej?" - zawsze widać następny cel.
    public static string NextUnlockHint(int level)
    {
        int[] steps = { PassLevel, JournalLevel, OrdersLevel, GreenhouseLevel, 10, 20, 30, 40, MaxLevel };
        foreach (int s in steps)
            if (s > level)
            {
                string what = UnlockText(s);
                if (what == null) what = L.F("New title: {0}!", Title(s));
                return L.F("Next at level {0}: {1}", s, what.Replace(L.T("Unlocked: "), ""));
            }
        return "";
    }
}
