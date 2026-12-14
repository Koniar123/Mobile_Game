using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sezonowa przepustka: co miesiąc (według prawdziwego kalendarza) 30 poziomów nagród.
// Punkty to te same punkty co poziom ogrodu - liczy się każde podlanie, zbiór i każdy spacer.
//  - Darmowa ścieżka: płatki, skrzynki, a na końcu ozdoba miesiąca (tylko w tym miesiącu!).
//  - Złota ścieżka (zakup "season_pass"): więcej skrzynek, rzadkie nasiona i złota ozdoba.
// Trudność: regularny gracz kończy sezon ok. 25. dnia, gracz bez spacerów zwykle nie zdąży -
// chodzenie naprawdę się opłaca, a złota ścieżka jest dodatkiem, nie warunkiem.
public static class GardenPass
{
    public const int Tiers = 30;
    public const int XpPerTier = 120;
    public const int AdXp = 25;
    public const string ProductId = "season_pass";

    enum Kind { Petals, Chests, Freeze, Seed, Decoration }

    struct Reward { public Kind kind; public int amount; public FlowerRarity rarity; }

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    static int SeasonNow { get { var n = GameClock.Now; return n.Year * 12 + n.Month; } }
    static int Month => (SeasonNow - 1) % 12 + 1;

    public static bool Unlocked => GardenLevel.Unlocked(GardenLevel.PassLevel);

    // Nowy miesiąc = nowy sezon. Nieodebrane nagrody z poprzedniego dajemy od razu, żeby nic nie przepadło.
    public static void EnsureSeason()
    {
        if (Farm == null || Farm.Data == null) return;
        int now = SeasonNow;
        if (D.passSeason == now) return;
        // Najpierw zapamiętujemy stary sezon i od razu zaczynamy nowy. Dawanie nagród odświeża ekran,
        // który znowu woła EnsureSeason - bez tego nagrody z poprzedniego sezonu wpadłyby podwójnie.
        int old = D.passSeason, oldTier = Tier, oldFree = D.passClaimedFree, oldPremiumClaimed = D.passClaimedPremium;
        bool oldPremium = D.passPremium;
        D.passSeason = now;
        D.passXp = 0;
        D.passPremium = false;
        D.passClaimedFree = 0;
        D.passClaimedPremium = 0;
        if (old >= 0)
        {
            int month = (old - 1) % 12 + 1;
            int given = 0;
            for (int t = 1; t <= oldTier; t++)
            {
                if ((oldFree & (1 << t)) == 0) { Grant(Free(t), month, false); given++; }
                if (oldPremium && (oldPremiumClaimed & (1 << t)) == 0) { Grant(Premium(t), month, true); given++; }
            }
            if (given > 0) Farm.Message(L.F("Last season's unclaimed rewards were added to your garden ({0}).", given));
        }
        Farm.Save();
    }

    public static void AddXp(int xp)
    {
        if (!Unlocked) return;
        EnsureSeason();
        int before = Tier;
        D.passXp += xp;
        if (Tier > before && Tier <= Tiers) Farm.Message(L.F("Season Pass: tier {0} reached! Claim it in My garden.", Tier));
    }

    public static int Tier => Mathf.Min(Tiers, D.passXp / XpPerTier);
    public static int DaysLeft
    {
        get
        {
            var n = GameClock.Now;
            return System.DateTime.DaysInMonth(n.Year, n.Month) - n.Day + 1;
        }
    }

    static bool Claimed(int tier, bool premium) => ((premium ? D.passClaimedPremium : D.passClaimedFree) & (1 << tier)) != 0;

    public static int ReadyCount
    {
        get
        {
            if (Farm == null || Farm.Data == null || !Unlocked) return 0;
            EnsureSeason();
            int n = 0;
            for (int t = 1; t <= Tier; t++)
            {
                if (!Claimed(t, false)) n++;
                if (D.passPremium && !Claimed(t, true)) n++;
            }
            return n;
        }
    }

    // ---------------- NAGRODY ----------------

    static Reward R(Kind k, int amount = 1, FlowerRarity r = FlowerRarity.Pospolity) => new Reward { kind = k, amount = amount, rarity = r };

    static Reward Free(int t)
    {
        if (t == Tiers) return R(Kind.Decoration);
        if (t == 15) return R(Kind.Freeze);
        if (t % 5 == 0) return R(Kind.Chests, 2);
        if (t % 3 == 0) return R(Kind.Chests, 1);
        if (t % 4 == 0) return R(Kind.Seed, 1, FlowerRarity.Rzadki);
        return R(Kind.Petals, 10 + t);
    }

    static Reward Premium(int t)
    {
        if (t == Tiers) return R(Kind.Decoration);
        if (t % 10 == 0) return R(Kind.Seed, 1, FlowerRarity.BardzoRzadki);
        if (t % 5 == 0) return R(Kind.Chests, 3);
        if (t == 8 || t == 22) return R(Kind.Freeze);
        if (t % 2 == 0) return R(Kind.Chests, 1);
        if (t % 3 == 0) return R(Kind.Seed, 1, FlowerRarity.Rzadki);
        return R(Kind.Petals, 30);
    }

    static string Describe(Reward r, bool premium)
    {
        switch (r.kind)
        {
            case Kind.Petals: return "+" + L.Petals(r.amount);
            case Kind.Chests: return r.amount == 1 ? L.T("1 garden chest") : L.F("{0} garden chests", r.amount);
            case Kind.Freeze: return L.T("Streak freeze");
            case Kind.Seed: return r.rarity == FlowerRarity.BardzoRzadki ? L.T("Very rare seed") : L.T("Rare seed");
            default: return Decor.Name(Decor.MonthId(Month, premium));
        }
    }

    static void Grant(Reward r, int month, bool premium)
    {
        switch (r.kind)
        {
            case Kind.Petals: Farm.AddPetals(r.amount); break;
            case Kind.Chests: Chests.Give(r.amount); break;
            case Kind.Freeze: D.streakFreezes += r.amount; break;
            case Kind.Seed:
                var f = Chests.Pick(r.rarity);
                if (f != null) Farm.AddItem(f.id, ItemType.Nasiono, r.amount);
                break;
            case Kind.Decoration: Decor.Give(Decor.MonthId(month, premium)); break;
        }
    }

    static void Claim(int tier, bool premium, Dialog d)
    {
        EnsureSeason();
        if (tier > Tier || Claimed(tier, premium) || (premium && !D.passPremium)) return;
        if (premium) D.passClaimedPremium |= 1 << tier; else D.passClaimedFree |= 1 << tier;
        var r = premium ? Premium(tier) : Free(tier);
        Grant(r, Month, premium);
        GameFeel.Play(r.kind == Kind.Decoration ? Sfx.LevelUp : Sfx.Coin, true);
        if (r.kind == Kind.Decoration) { Fx.Confetti(90); Farm.Message(L.F("New decoration for your garden: {0}!", Decor.Name(Decor.MonthId(Month, premium)))); }
        else Farm.Message(Describe(r, premium));
        Analytics.Event("pass_claim", "tier", tier, "premium", premium ? 1 : 0);
        Farm.Save();
        Farm.Changed();
        if (d != null) Fill(d);
    }

    // Wywoływane przez IapManager po zakupie.
    public static void GrantPremium()
    {
        EnsureSeason();
        D.passPremium = true;
        Chests.Give(3);
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(100);
        Farm.Message(L.T("Golden Pass active! Thank you - claim your golden rewards."));
        Farm.Save();
        Farm.Changed();
        if (open != null) Fill(open);
    }

    // ---------------- OKNO "MÓJ OGRÓD" ----------------

    static Dialog open;

    public static void Open()
    {
        if (Unlocked) EnsureSeason();
        var d = Dialog.Show(L.T("My garden"), null);
        if (d == null) return;
        open = d;
        d.OnClosed += () => { if (open == d) open = null; };
        Fill(d);
    }

    static void Fill(Dialog d)
    {
        foreach (Transform child in d.Content) Object.Destroy(child.gameObject);
        int level = GardenLevel.Level;
        GardenLevel.Progress(out int have, out int need);

        // Poziom ogrodu
        UiKit.Label(d.Content, L.F("Level {0} - {1}", level, GardenLevel.Title(level)), 44, Theme.Text, true);
        if (need > 0) Bar(d.Content, have / (float)need, Theme.Green, L.F("{0} / {1} XP", have, need));
        string hint = GardenLevel.NextUnlockHint(level);
        if (!string.IsNullOrEmpty(hint)) d.AddText(hint, 28);

        var list = UiKit.ScrollList(d.Content, 820, 12);

        if (!Unlocked)
        {
            UiKit.Label(list, L.F("Season Pass unlocks at garden level {0}.", GardenLevel.PassLevel), 34, Theme.TextMuted);
            Decorations(list);
            return;
        }

        // Sezon
        int tier = Tier;
        UiKit.Label(list, L.F("{0} season - tier {1}/{2}", MonthName(Month), tier, Tiers), 40, Theme.Accent, true);
        float into = tier >= Tiers ? 1f : (D.passXp - tier * XpPerTier) / (float)XpPerTier;
        Bar(list, into, Theme.Yellow, tier >= Tiers ? L.T("Season complete!") : L.F("Next tier: {0} / {1} XP", D.passXp - tier * XpPerTier, XpPerTier));
        UiKit.Label(list, L.F("Ends in {0}. The decoration of this month can be won only now!", L.Days(DaysLeft)), 28, Theme.TextMuted);

        var ads = AdsManager.Instance;
        if (D.passAdDay != GameClock.Today && ads != null && ads.CanShowAd && tier < Tiers)
        {
            var adBtn = UiKit.Btn(list, L.F("+{0} XP: watch a short ad", AdXp), Theme.Blue, () =>
                ads.ShowRewarded(() => { D.passAdDay = GameClock.Today; GardenLevel.Add(AdXp); if (open != null) Fill(open); }), 100, 34);
            UiKit.Size(adBtn, 100);
        }
        if (!D.passPremium)
        {
            var iap = Farm.GetComponent<IapManager>();
            string price = iap != null ? iap.PriceOf(ProductId) : null;
            var buy = UiKit.Btn(list, price != null ? L.F("Get the Golden Pass ({0})", price) : L.T("Get the Golden Pass"), Theme.Purple,
                () => { if (iap != null) iap.BuyPack(ProductId); }, 110, 38);
            UiKit.Size(buy, 110);
            UiKit.Label(list, L.T("Golden Pass: more chests, rare seeds and a golden decoration. Rewards you already reached are unlocked at once."), 26, Theme.TextMuted);
        }

        // Nagłówek kolumn
        var head = UiKit.HStack(list, 10, "Head");
        UiKit.Size(head, 50);
        UiKit.Label(head.transform, L.T("Tier"), 28, Theme.TextMuted, true);
        UiKit.Label(head.transform, L.T("Free"), 28, Theme.Green, true);
        UiKit.Label(head.transform, L.T("Golden"), 28, Theme.Purple, true);
        UiKit.Size(head.transform.GetChild(0).GetComponent<RectTransform>(), -1, 110, 0);

        for (int t = 1; t <= Tiers; t++) TierRow(list, t, tier, d);

        Decorations(list);
    }

    static void TierRow(Transform list, int t, int tier, Dialog d)
    {
        var row = UiKit.Panel(list, t <= tier ? Theme.Row : Theme.CardDark, "Tier" + t);
        UiKit.Size(row, 120);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(12, 12, 10, 10);
        h.spacing = 10;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = true;

        var num = UiKit.Label(row.transform, t.ToString(), 40, t <= tier ? Theme.Accent : Theme.Gray, true);
        UiKit.Size(num, -1, 110, 0);
        Cell(row.transform, t, tier, false, d);
        Cell(row.transform, t, tier, true, d);
    }

    static void Cell(Transform row, int t, int tier, bool premium, Dialog d)
    {
        var r = premium ? Premium(t) : Free(t);
        string text = Describe(r, premium);
        bool claimed = Claimed(t, premium);
        bool can = t <= tier && !claimed && (!premium || D.passPremium);
        Color c = claimed ? Theme.Gray : can ? (premium ? Theme.Purple : Theme.Green)
                : premium && !D.passPremium ? Theme.Hex(0xCDB8E8) : Theme.Hex(0xD9CBB0);
        string label = claimed ? L.T("Claimed") : can ? text : (premium && !D.passPremium ? text + " *" : text);
        var b = UiKit.Btn(row, label, c, () => Claim(t, premium, d), 100, 28);
        b.interactable = can;
        if (r.kind == Kind.Decoration && !claimed)
        {
            var icon = Decor.Icon(b.transform, Decor.MonthId(Month, premium), 70, true);
            icon.anchorMin = icon.anchorMax = new Vector2(0, 0.5f);
            icon.anchoredPosition = new Vector2(40, 0);
            Object.Destroy(icon.GetComponent<LayoutElement>());
        }
    }

    static void Decorations(Transform list)
    {
        UiKit.Label(list, L.F("Decorations: {0}/{1}", D.decorations.Count, Decor.Total), 36, Theme.Text, true);
        var grid = UiKit.Rect("Decorations", list);
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(130, 130);
        g.spacing = new Vector2(14, 14);
        g.childAlignment = TextAnchor.UpperCenter;
        int rows = Mathf.CeilToInt(Decor.Total / 6f);
        UiKit.Size(grid, rows * 144);
        for (int m = 1; m <= 12; m++)
        {
            Decor.Icon(grid, Decor.MonthId(m, false), 130, Decor.Owned(Decor.MonthId(m, false)));
            Decor.Icon(grid, Decor.MonthId(m, true), 130, Decor.Owned(Decor.MonthId(m, true)));
        }
        Decor.Icon(grid, Decor.LegendId, 130, Decor.Owned(Decor.LegendId));
    }

    static void Bar(Transform parent, float value, Color color, string text)
    {
        var bg = UiKit.Panel(parent, Theme.CardDark, "Bar");
        UiKit.Size(bg, 54);
        var fill = UiKit.Panel(bg.transform, color, "Fill");
        var rt = fill.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var label = UiKit.Label(bg.transform, text, 28, Theme.Text, true);
        UiKit.Stretch(label.rectTransform);
    }

    public static string MonthName(int month)
    {
        string[] en = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        return L.T(en[month - 1]);
    }
}
