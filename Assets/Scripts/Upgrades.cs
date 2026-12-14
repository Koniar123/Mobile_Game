using UnityEngine;

// Stałe ulepszenia ogrodu kupowane za płatki - długoterminowy cel gracza.
// Każde ma 3 poziomy, razem 15 poziomów. Im więcej poziomów, tym wyższy tytuł ogrodnika.
public static class Upgrades
{
    public enum Id { RichSoil, GreenThumb, ExplorerBoots, MarketStall, WateringCan }

    public const int MaxLevel = 3;
    public static readonly int Count = System.Enum.GetValues(typeof(Id)).Length;

    static readonly string[] Names = { "Rich Soil", "Green Thumb", "Explorer Boots", "Market Stall", "Golden Watering Can" };
    static readonly string[] Icons = { "EmptySoil", "Up_GreenThumb", "Up_Boots", "Up_Stall", "Up_Can" };
    static readonly int[][] Costs =
    {
        new[] { 30, 100, 200 },   // Rich Soil
        new[] { 20, 80, 160 },    // Green Thumb
        new[] { 30, 120, 250 },   // Explorer Boots
        new[] { 40, 150, 300 },   // Market Stall
        new[] { 15, 60, 120 },    // Golden Watering Can
    };

    static SaveData D => FarmManager.Instance.Data;

    public static string Name(Id id) => L.T(Names[(int)id]);
    public static string IconName(Id id) => Icons[(int)id];

    public static int Level(Id id)
    {
        if (FarmManager.Instance == null) return 0;
        var list = D.upgradeLevels;
        int i = (int)id;
        return i < list.Count ? list[i] : 0;
    }

    public static bool IsMax(Id id) => Level(id) >= MaxLevel;
    public static int Cost(Id id) => IsMax(id) ? 0 : Costs[(int)id][Level(id)];

    // Co daje dany poziom (0 = brak ulepszenia).
    public static string Effect(Id id, int level)
    {
        switch (id)
        {
            case Id.RichSoil: return L.F("+{0} from every harvest", L.Flowers(level));
            case Id.GreenThumb: return L.F("+{0}% chance to get a seed back at harvest", level * 10);
            case Id.ExplorerBoots: return L.F("Search for seeds every {0} m (instead of 200 m)", SearchMeters(200f, level).ToString("0"));
            case Id.MarketStall: return L.F("+{0}% Market prices", level * 10);
            default:
                string size = level == 0 ? "Normal" : level == 1 ? "Bigger" : level == 2 ? "Much bigger" : "Huge";
                return L.F("{0} perfect zone when watering", L.T(size));
        }
    }

    public static string Description(Id id)
    {
        int lvl = Level(id);
        if (lvl == 0) return L.T("Next:") + " " + Effect(id, 1);
        if (IsMax(id)) return L.T("Now:") + " " + Effect(id, lvl);
        return L.T("Now:") + " " + Effect(id, lvl) + "\n" + L.T("Next:") + " " + Effect(id, lvl + 1);
    }

    public static bool Buy(Id id)
    {
        var farm = FarmManager.Instance;
        if (IsMax(id)) return false;
        int cost = Cost(id);
        if (!farm.SpendPetals(cost)) return false;

        while (D.upgradeLevels.Count < Count) D.upgradeLevels.Add(0);
        D.upgradeLevels[(int)id]++;
        GameFeel.Play(Sfx.LevelUp, true);
        farm.Message(L.F("{0} level {1}! {2}", Name(id), Level(id), Effect(id, Level(id))));
        if (TotalLevels == Count * MaxLevel) farm.Message(L.T("All upgrades done - you are a Master Gardener!"));
        farm.Changed();
        farm.Save();
        return true;
    }

    public static int TotalLevels
    {
        get { int t = 0; for (int i = 0; i < Count; i++) t += Level((Id)i); return t; }
    }

    public static string Title
    {
        get
        {
            int t = TotalLevels;
            if (t >= Count * MaxLevel) return L.T("Master Gardener");
            if (t >= 10) return L.T("Expert Gardener");
            if (t >= 6) return L.T("Skilled Gardener");
            if (t >= 3) return L.T("Gardener");
            return L.T("Beginner");
        }
    }

    // ---- Efekty używane w grze ----
    public static int ExtraFlowers => Level(Id.RichSoil);
    public static float SeedChanceBonus => Level(Id.GreenThumb) * 0.1f;
    public static float SellMultiplier => 1f + Level(Id.MarketStall) * 0.1f;
    public static float SearchMeters(float baseMeters) => SearchMeters(baseMeters, Level(Id.ExplorerBoots));
    static float SearchMeters(float baseMeters, int level) => Mathf.Max(80f, baseMeters - 30f * level);
    public static float PerfectZoneBonus => Level(Id.WateringCan) * 0.06f;
}
