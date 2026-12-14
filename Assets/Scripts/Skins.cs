using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Wygląd ogrodu (skórki): kolory tła, górnego i dolnego paska, kart, grządek i zakładek
// oraz "pogoda" w ogrodzie (płatki wiśni, śnieg, świetliki...).
// Część za płatki (do zdobycia grą), część za prawdziwe pieniądze, jedna za poziom 30 ogrodu.
// Skórki zmieniają tylko wygląd - nigdy nie dają przewagi w grze (zgodnie z zasadami Google Play i fair play).
public static class Skins
{
    public enum Weather { None, Petals, Snow, Fireflies, Leaves, Sparkles, Bubbles }
    public enum Unlock { Free, Petals, Purchase, Level }

    public class Skin
    {
        public string id, name;
        public Color background, bars, card, plot, tabIdle, tabActive;
        public Weather weather;
        public Unlock unlock;
        public int cost;            // płatki albo poziom ogrodu
        public string productId;    // zakup w sklepie Google Play
    }

    public const string BundleId = "skins_all";   // wszystkie płatne skórki naraz (taniej)
    public const int GoldenLevel = 30;

    static Skin S(string id, string name, int bg, int bars, int card, int plot, int tabIdle, int tabActive, Weather w,
                  Unlock u, int cost = 0, string product = null) =>
        new Skin { id = id, name = name, background = Theme.Hex(bg), bars = Theme.Hex(bars), card = Theme.Hex(card),
                   plot = Theme.Hex(plot), tabIdle = Theme.Hex(tabIdle), tabActive = Theme.Hex(tabActive),
                   weather = w, unlock = u, cost = cost, productId = product };

    public static readonly List<Skin> All = new List<Skin>
    {
        S("classic",  "Classic Garden",    0xCFE8B8, 0xFFF6E5, 0xFFF6E5, 0xFFF6E5, 0x2B3F6B, 0xFFC93C, Weather.None,      Unlock.Free),
        S("meadow",   "Sunny Meadow",      0xE6F5A8, 0xFFF9DC, 0xFFFBEA, 0xFFF4C7, 0x5E8C2F, 0xFFB81C, Weather.Leaves,    Unlock.Petals, 400),
        S("lavender", "Lavender Field",    0xDCCBF2, 0xF6EEFF, 0xFBF6FF, 0xEFE3FF, 0x5B3F8C, 0xFFC93C, Weather.Petals,    Unlock.Petals, 1200),
        S("sakura",   "Cherry Blossom",    0xFFD6E5, 0xFFF0F5, 0xFFF7FA, 0xFFE6EF, 0x8C3F63, 0xFF7EB6, Weather.Petals,    Unlock.Purchase, 0, "skin_sakura"),
        S("night",    "Firefly Night",     0x1F2A48, 0x2E3B63, 0xFFF6E5, 0xF3EBDD, 0x141C33, 0xFFC93C, Weather.Fireflies, Unlock.Purchase, 0, "skin_night"),
        S("winter",   "Snowy Garden",      0xDDEFFF, 0xF4FAFF, 0xFAFDFF, 0xEAF4FF, 0x3F5F8C, 0x7CC8FF, Weather.Snow,      Unlock.Purchase, 0, "skin_winter"),
        S("ocean",    "Seaside Garden",    0xBFEAF0, 0xEFFBFC, 0xF7FDFE, 0xE0F6F8, 0x1F6F80, 0xFFC93C, Weather.Bubbles,   Unlock.Purchase, 0, "skin_ocean"),
        S("golden",   "Golden Garden",     0xFFE9A8, 0xFFF6D6, 0xFFFBEC, 0xFFF1C2, 0x8C6A1F, 0xFFD700, Weather.Sparkles,  Unlock.Level, GoldenLevel),
    };

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    public static Skin Current
    {
        get
        {
            if (Farm == null || Farm.Data == null) return All[0];
            var s = All.Find(x => x.id == D.skin);
            return s != null && Owned(s) ? s : All[0];
        }
    }

    public static event System.Action OnChanged;

    public static bool Owned(Skin s)
    {
        switch (s.unlock)
        {
            case Unlock.Free: return true;
            case Unlock.Level: return GardenLevel.Level >= s.cost;
            default: return D.skinsOwned.Contains(s.id) || (s.unlock == Unlock.Purchase && D.skinsOwned.Contains(BundleId));
        }
    }

    public static void Use(Skin s)
    {
        if (!Owned(s)) return;
        D.skin = s.id;
        Analytics.Event("skin_use", "id", s.id);
        Farm.Save();
        Apply();
        OnChanged?.Invoke();
    }

    // Zakup w sklepie Google Play przeszedł (wołane przez IapManager, także przy przywracaniu zakupów).
    public static bool IsProduct(string productId) => productId == BundleId || All.Exists(s => s.productId == productId);

    public static void GrantProduct(string productId, bool announce)
    {
        string id = productId == BundleId ? BundleId : All.Find(s => s.productId == productId)?.id;
        if (id == null || D.skinsOwned.Contains(id)) return;
        D.skinsOwned.Add(id);
        Farm.Save();
        if (!announce) return;
        var skin = All.Find(s => s.id == id);
        if (skin != null) Use(skin);
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(80);
        Farm.Message(L.T("New garden look unlocked - thank you!"));
        if (open != null) Fill(open);
    }

    static void BuyWithPetals(Skin s)
    {
        if (Owned(s) || !Farm.SpendPetals(s.cost)) return;
        D.skinsOwned.Add(s.id);
        Use(s);
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(60);
    }

    // ---------------- MALOWANIE EKRANU ----------------

    static readonly Dictionary<Graphic, Color> original = new Dictionary<Graphic, Color>();

    static void Paint(Graphic g, Color c)
    {
        if (g == null) return;
        if (!original.ContainsKey(g)) original[g] = g.color;
        g.color = c;
    }

    static Image Find(string path)
    {
        var go = GameObject.Find(path);
        return go != null ? go.GetComponent<Image>() : null;
    }

    // Kolory ekranu. "Classic" przywraca to, co jest ustawione na scenie.
    public static void Apply()
    {
        var s = Current;
        bool classic = s.id == "classic";

        var bg = Find("Canvas/Background");
        var top = Find("Canvas/SafeArea/TopBar");
        var bottom = Find("Canvas/SafeArea/BottomBar");
        foreach (var pair in new[] { (bg, s.background), (top, s.bars), (bottom, s.bars) })
        {
            if (pair.Item1 == null) continue;
            if (classic && original.TryGetValue(pair.Item1, out var o)) pair.Item1.color = o;
            else if (!classic) Paint(pair.Item1, pair.Item2);
        }

        var pages = GameObject.Find("Canvas/SafeArea/Pages");
        if (pages != null)
            foreach (Transform page in pages.transform)
            {
                var card = page.Find("Card");
                var img = card != null ? card.GetComponent<Image>() : null;
                if (img == null) continue;
                if (classic && original.TryGetValue(img, out var o)) img.color = o;
                else if (!classic) Paint(img, s.card);
            }

        ApplyPlots();

        var tabs = Object.FindAnyObjectByType<TabBar>();
        if (tabs != null) tabs.SetColors(s.tabActive, s.tabIdle);
    }

    public static void ApplyPlots()
    {
        var s = Current;
        foreach (var v in Object.FindObjectsByType<PlotView>(FindObjectsSortMode.None))
        {
            var img = v.GetComponent<Image>();
            if (img == null) continue;
            if (s.id == "classic") { if (original.TryGetValue(img, out var o)) img.color = o; }
            else Paint(img, s.plot);
        }
    }

    // ---------------- OKNO WYBORU ----------------

    static Dialog open;

    public static void Open()
    {
        var d = Dialog.Show(L.T("Garden looks"), L.T("Change how your garden looks. Looks are only for beauty - they never change the game."));
        if (d == null) return;
        open = d;
        d.OnClosed += () => { if (open == d) open = null; };
        Fill(d);
    }

    static void Fill(Dialog d)
    {
        foreach (Transform child in d.Content) Object.Destroy(child.gameObject);
        var list = UiKit.ScrollList(d.Content, 980, 14);
        var iap = Farm.GetComponent<IapManager>();

        if (!D.skinsOwned.Contains(BundleId) && All.Exists(x => x.unlock == Unlock.Purchase && !Owned(x)))
        {
            string price = iap != null ? iap.PriceOf(BundleId) : null;
            var all = UiKit.Btn(list, price != null ? L.F("All premium looks - best value ({0})", price) : L.T("All premium looks - best value"),
                                Theme.Purple, () => { if (iap != null) iap.BuyPack(BundleId); }, 110, 36);
            UiKit.Size(all, 110);
        }

        foreach (var s in All) Row(list, s, iap);
    }

    static void Row(Transform list, Skin s, IapManager iap)
    {
        var row = UiKit.Panel(list, Theme.Row, "Skin_" + s.id);
        UiKit.Size(row, 170);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(18, 18, 16, 16);
        h.spacing = 16;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleLeft;

        // Podgląd: małe okienko w kolorach skórki
        var preview = UiKit.Panel(row.transform, s.background, "Preview");
        UiKit.Size(preview, 138, 138, 0);
        var bar = UiKit.Panel(preview.transform, s.bars, "Bar");
        bar.rectTransform.anchorMin = new Vector2(0.08f, 0.72f);
        bar.rectTransform.anchorMax = new Vector2(0.92f, 0.9f);
        bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
        var plot = UiKit.Panel(preview.transform, s.plot, "Plot");
        plot.rectTransform.anchorMin = new Vector2(0.15f, 0.12f);
        plot.rectTransform.anchorMax = new Vector2(0.85f, 0.62f);
        plot.rectTransform.offsetMin = plot.rectTransform.offsetMax = Vector2.zero;
        var dot = UiKit.Panel(plot.transform, s.tabActive, "Dot", false);
        dot.sprite = UiKit.Circle;
        dot.rectTransform.anchorMin = new Vector2(0.35f, 0.25f);
        dot.rectTransform.anchorMax = new Vector2(0.65f, 0.75f);
        dot.rectTransform.offsetMin = dot.rectTransform.offsetMax = Vector2.zero;

        string extra = s.weather == Weather.None ? "" : "\n<size=80%>" + WeatherName(s.weather) + "</size>";
        var label = UiKit.Label(row.transform, L.T(s.name) + extra, 34, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
        UiKit.Size(label, -1, -1, 1);

        bool owned = Owned(s), used = Current == s;
        string btnText; Color color; UnityEngine.Events.UnityAction act = null;
        if (used) { btnText = L.T("In use"); color = Theme.Gray; }
        else if (owned) { btnText = L.T("Use"); color = Theme.Green; act = () => { Use(s); if (open != null) Fill(open); }; }
        else if (s.unlock == Unlock.Petals) { btnText = L.Petals(s.cost); color = Theme.Yellow; act = () => { BuyWithPetals(s); if (open != null) Fill(open); }; }
        else if (s.unlock == Unlock.Level) { btnText = L.F("Level {0}", s.cost); color = Theme.Gray; }
        else
        {
            string price = iap != null ? iap.PriceOf(s.productId) : null;
            btnText = price ?? L.T("Buy");
            color = Theme.Purple;
            act = () => { if (iap != null) iap.BuyPack(s.productId); };
        }
        var b = UiKit.Btn(row.transform, btnText, color, act, 110, 34);
        UiKit.Size(b, 110, 230, 0);
        b.interactable = act != null;
    }

    static string WeatherName(Weather w)
    {
        switch (w)
        {
            case Weather.Petals: return L.T("with falling petals");
            case Weather.Snow: return L.T("with gentle snow");
            case Weather.Fireflies: return L.T("with fireflies");
            case Weather.Leaves: return L.T("with dancing leaves");
            case Weather.Sparkles: return L.T("with golden sparkles");
            case Weather.Bubbles: return L.T("with sea bubbles");
            default: return "";
        }
    }
}
