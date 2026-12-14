using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Skrzynki ogrodnika: losowa nagroda z ładnym otwieraniem (potrząsanie, błysk, konfetti, karty nagród).
// Zasady (uczciwie, także dla dzieci):
//  - skrzynek NIE da się kupić za prawdziwe pieniądze - zdobywa się je tylko grając,
//  - szanse są zawsze widoczne (przycisk "Szanse"),
//  - "gwarancja": najpóźniej co 10. skrzynka ma bardzo rzadkie nasiono.
// Skąd skrzynki: darmowa codziennie, każdy przebyty kilometr, cele z dziennika, kamienie milowe serii, zaproszenia.
public static class Chests
{
    public const int PityLimit = 10;

    enum Kind { Petals, Common, Rare, VeryRare, Freeze, Charm, Jackpot }

    struct Prize
    {
        public Kind kind;
        public int amount;
        public FlowerData flower;
    }

    // Szanse na jedno miejsce w skrzynce (w promilach, suma 1000).
    static readonly (Kind kind, int weight)[] Table =
    {
        // Nasiona głównie ze spacerów - skrzynka to miły dodatek, nie główne źródło (sprawdzone symulacją).
        // Jackpot jest naprawdę rzadki: 0,2% na miejsce.
        (Kind.Petals, 568), (Kind.Common, 150), (Kind.Rare, 80), (Kind.Freeze, 100),
        (Kind.Charm, 70), (Kind.VeryRare, 30), (Kind.Jackpot, 2),
    };

    // 568 promili -> "56,8%" (po polsku przecinek).
    static string Percent(int perMille) =>
        perMille % 10 == 0 ? (perMille / 10).ToString()
                           : (perMille / 10) + (L.PL ? "," : ".") + (perMille % 10);

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    public static int Count => Farm != null && Farm.Data != null ? D.chests : 0;
    public static bool FreeAvailable => Farm != null && Farm.Data != null && D.freeChestDay != GameClock.Today && !Tutorial.Active;

    public static void Give(int n, string reason = null)
    {
        if (n <= 0) return;
        D.chests += n;
        if (!string.IsNullOrEmpty(reason)) Farm.Message(reason);
        Analytics.Event("chest_earned", "count", n);
        Farm.Changed();
        Farm.Save();
    }

    public static void ClaimFree()
    {
        if (!FreeAvailable) return;
        D.freeChestDay = GameClock.Today;
        Give(1);
    }

    // ---------------- LOSOWANIE ----------------

    static List<Prize> Roll()
    {
        var prizes = new List<Prize>();
        bool gotVeryRare = false;
        for (int slot = 0; slot < 3; slot++)
        {
            Kind k;
            if (slot == 2 && !gotVeryRare && D.chestPity >= PityLimit - 1) k = Kind.VeryRare;   // gwarancja
            else
            {
                int r = Random.Range(0, 1000), sum = 0;
                k = Kind.Petals;
                foreach (var e in Table) { sum += e.weight; if (r < sum) { k = e.kind; break; } }
            }
            if (k == Kind.Charm && ExpeditionManager.Instance != null &&
                (ExpeditionManager.Instance.CharmActive || ExpeditionManager.Instance.CharmReady)) k = Kind.Rare;

            var p = new Prize { kind = k };
            switch (k)
            {
                case Kind.Petals: p.amount = Random.Range(4, 13); break;
                case Kind.Jackpot: p.amount = 60; break;
                case Kind.Common: p.flower = Pick(FlowerRarity.Pospolity); p.amount = 1; break;
                case Kind.Rare: p.flower = Pick(FlowerRarity.Rzadki); p.amount = 1; break;
                case Kind.VeryRare: p.flower = Pick(FlowerRarity.BardzoRzadki); p.amount = 1; gotVeryRare = true; break;
                default: p.amount = 1; break;
            }
            prizes.Add(p);
        }
        D.chestPity = gotVeryRare ? 0 : D.chestPity + 1;
        // Najlepsza nagroda na końcu - napięcie rośnie z każdą kartą.
        prizes.Sort((a, b) => Value(a).CompareTo(Value(b)));
        return prizes;
    }

    static int Value(Prize p) =>
        p.kind == Kind.Jackpot ? 6 : p.kind == Kind.VeryRare ? 5 : p.kind == Kind.Charm ? 4 :
        p.kind == Kind.Freeze ? 3 : p.kind == Kind.Rare ? 2 : p.kind == Kind.Common ? 1 : 0;

    public static FlowerData Pick(FlowerRarity rarity)
    {
        var now = GameClock.Now;
        var pool = Farm.Database.flowers.FindAll(f => GardenLevel.CanFind(f) && f.rarity == rarity && f.InSeason(now));
        if (pool.Count == 0) pool = Farm.Database.flowers.FindAll(f => GardenLevel.CanFind(f) && f.InSeason(now));
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    static void Grant(Prize p)
    {
        switch (p.kind)
        {
            case Kind.Petals:
            case Kind.Jackpot: Farm.AddPetals(p.amount); break;
            case Kind.Freeze: D.streakFreezes += p.amount; break;
            case Kind.Charm: if (ExpeditionManager.Instance != null) ExpeditionManager.Instance.ActivateCharm(); break;
            default: if (p.flower != null) Farm.AddItem(p.flower.id, ItemType.Nasiono, p.amount); break;
        }
    }

    static Color ColorOf(Prize p) =>
        p.kind == Kind.Jackpot || p.kind == Kind.VeryRare ? Theme.Purple :
        p.kind == Kind.Charm || p.kind == Kind.Freeze || p.kind == Kind.Rare ? Theme.Blue : Theme.Green;

    static string LabelOf(Prize p)
    {
        switch (p.kind)
        {
            case Kind.Petals: return "+" + L.Petals(p.amount);
            case Kind.Jackpot: return L.T("JACKPOT!") + "\n+" + L.Petals(p.amount);
            case Kind.Freeze: return L.T("Streak freeze");
            case Kind.Charm: return L.T("Lucky Charm");
            default: return p.flower != null ? $"{p.amount}x {L.Name(p.flower)}\n<size=75%>{L.Rarity(p.flower.rarity)}</size>" : "";
        }
    }

    // ---------------- OKIENKO OTWIERANIA ----------------

    public static void Open()
    {
        var d = Dialog.Show(L.T("Garden chest"), null);
        if (d == null) return;
        d.Title.text = L.F("Garden chests: {0}", D.chests);

        var stage = UiKit.Rect("Stage", d.Content);
        UiKit.Size(stage, 520);

        var glow = UiKit.Panel(stage, Theme.Yellow, "Glow", false);
        glow.sprite = UiKit.Glow;
        glow.raycastTarget = false;
        glow.rectTransform.sizeDelta = new Vector2(560, 560);
        glow.color = new Color(1f, 0.85f, 0.3f, 0.35f);

        var chest = BuildChest(stage, 300);
        var cards = UiKit.HStack(d.Content, 18, "Prizes");
        UiKit.Size(cards, 260);

        var hint = UiKit.Label(d.Content, D.chests > 0 ? L.T("Tap the chest to open it!") : L.T("No chests right now."), 36, Theme.TextMuted);
        UiKit.Size(hint, 60);

        var buttons = UiKit.HStack(d.Content, 20, "Buttons");
        UiKit.Size(buttons, 110);
        UiKit.Btn(buttons.transform, L.T("Chances"), Theme.Gray, ShowOdds, 110, 36);
        UiKit.Btn(buttons.transform, L.T("Close"), Theme.Blue, d.Close, 110, 36);

        bool opening = false;
        var tap = chest.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() =>
        {
            if (opening || D.chests <= 0) return;
            opening = true;
            d.StartCoroutine(OpenRoutine(d, chest, glow.rectTransform, cards.transform, hint, () => opening = false));
        });
        if (D.chests > 0) d.StartCoroutine(Idle(chest, () => opening));
    }

    // Skrzynka podryguje, żeby zachęcić do dotknięcia.
    static IEnumerator Idle(RectTransform chest, System.Func<bool> stop)
    {
        float t = 0;
        while (chest != null && !stop())
        {
            t += Time.unscaledDeltaTime;
            float wob = (t % 1.6f) < 0.4f ? Mathf.Sin(t * 40f) * 4f : 0f;
            chest.localRotation = Quaternion.Euler(0, 0, wob);
            yield return null;
        }
    }

    static IEnumerator OpenRoutine(Dialog d, RectTransform chest, RectTransform glow, Transform cards, TMP_Text hint, System.Action done)
    {
        D.chests--;
        D.chestsOpened++;
        var prizes = Roll();
        foreach (var p in prizes) Grant(p);
        Farm.Save();
        Analytics.Event("chest_opened", "best", prizes[prizes.Count - 1].kind.ToString());
        foreach (Transform c in cards) Object.Destroy(c.gameObject);
        hint.text = "";

        // 1. Potrząsanie coraz mocniej
        GameFeel.Play(Sfx.Chest);
        for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.9f;
            chest.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 12f * k);
            chest.localScale = Vector3.one * (1f + 0.08f * k);
            glow.localScale = Vector3.one * (1f + k * 0.6f);
            if (Random.value < 0.1f) GameFeel.Haptic(8);
            yield return null;
        }
        chest.localRotation = Quaternion.identity;

        // 2. Wybuch
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Ring(chest, Color.white);
        Fx.Burst(chest, UiKit.Star, Theme.Yellow, 22, 44, 600, 700);
        bool big = Value(prizes[prizes.Count - 1]) >= 5;
        if (big) Fx.Confetti(90);
        SetOpen(chest, true);
        chest.localScale = Vector3.one;

        // 3. Karty nagród, jedna po drugiej
        foreach (var p in prizes)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            var card = UiKit.Panel(cards, ColorOf(p), "Card");
            var lbl = UiKit.Label(card.transform, LabelOf(p), 34, Color.white, true);
            UiKit.Stretch(lbl.rectTransform, 14);
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 20;
            lbl.fontSizeMax = 34;
            if (p.flower != null && p.flower.icon != null)
            {
                var icon = UiKit.Panel(card.transform, Color.white, "Icon", false);
                icon.sprite = p.flower.icon;
                icon.preserveAspect = true;
                var irt = icon.rectTransform;
                irt.anchorMin = new Vector2(0.2f, 0.45f);
                irt.anchorMax = new Vector2(0.8f, 0.95f);
                irt.offsetMin = irt.offsetMax = Vector2.zero;
                lbl.rectTransform.anchorMax = new Vector2(1, 0.48f);
            }
            d.StartCoroutine(UiKit.PopIn(card.transform, 0.25f));
            GameFeel.Play(Sfx.Pop);
            GameFeel.Play(Value(p) >= 3 ? Sfx.Perfect : Sfx.Coin, true);
            if (Value(p) >= 5) Fx.Burst((RectTransform)card.transform, UiKit.Star, Theme.Yellow, 16, 36, 420, 500);
        }

        yield return new WaitForSecondsRealtime(0.4f);
        d.Title.text = L.F("Garden chests: {0}", D.chests);
        hint.text = D.chests > 0 ? L.T("Tap the chest to open the next one!") : L.T("Get more chests: walk, keep your streak, finish journal goals.");
        SetOpen(chest, false);
        Farm.Changed();
        done();
        if (D.chests > 0) d.StartCoroutine(Idle(chest, () => false));
    }

    // Skrzynka z prostych kształtów: drewniany spód, wieko, złote okucie i kłódka.
    static RectTransform BuildChest(Transform parent, float size)
    {
        var root = UiKit.Rect("Chest", parent);
        root.sizeDelta = new Vector2(size, size * 0.85f);

        var body = UiKit.Panel(root, Theme.Hex(0xA0642D), "Body");
        var brt = body.rectTransform;
        brt.anchorMin = new Vector2(0, 0);
        brt.anchorMax = new Vector2(1, 0.62f);
        brt.offsetMin = brt.offsetMax = Vector2.zero;

        var lid = UiKit.Panel(root, Theme.Hex(0xC07A36), "Lid");
        var lrt = lid.rectTransform;
        lrt.anchorMin = new Vector2(-0.03f, 0.55f);
        lrt.anchorMax = new Vector2(1.03f, 0.95f);
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;

        foreach (var x in new[] { 0.18f, 0.82f })
        {
            var band = UiKit.Panel(root, Theme.Yellow, "Band", false);
            var r = band.rectTransform;
            r.anchorMin = new Vector2(x - 0.04f, 0);
            r.anchorMax = new Vector2(x + 0.04f, 0.95f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        var lockImg = UiKit.Panel(root, Theme.Yellow, "Lock", false);
        lockImg.sprite = UiKit.Circle;
        var k = lockImg.rectTransform;
        k.anchorMin = k.anchorMax = new Vector2(0.5f, 0.58f);
        k.sizeDelta = new Vector2(size * 0.22f, size * 0.22f);

        foreach (var img in root.GetComponentsInChildren<Image>()) img.raycastTarget = false;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);   // łapie dotyk w całym obszarze skrzynki
        lid.transform.SetAsLastSibling();
        lockImg.transform.SetAsLastSibling();

        // Ładna grafika skrzynki, gdy jest w Resources/Icons; kształty zostają jako zapas.
        var closed = Icons.Get("chest_closed");
        if (closed != null)
        {
            foreach (Transform child in root) child.gameObject.SetActive(false);
            var art = UiKit.Panel(root, Color.white, "Art", false);
            art.sprite = closed;
            art.preserveAspect = true;
            art.raycastTarget = false;
            var art_rt = art.rectTransform;
            art_rt.anchorMin = new Vector2(-0.2f, -0.25f);
            art_rt.anchorMax = new Vector2(1.2f, 1.25f);
            art_rt.offsetMin = art_rt.offsetMax = Vector2.zero;
        }
        return root;
    }

    // Otwarta / zamknięta skrzynka (grafika albo podniesione wieko).
    static void SetOpen(RectTransform chest, bool open)
    {
        var art = chest.Find("Art");
        var img = art != null ? art.GetComponent<Image>() : null;
        if (img != null)
        {
            var sprite = Icons.Get(open ? "chest_open" : "chest_closed");
            if (sprite != null) img.sprite = sprite;
            return;
        }
        var lid = chest.Find("Lid") as RectTransform;
        if (lid == null) return;
        lid.anchoredPosition += new Vector2(0, open ? 90 : -90);
        lid.localRotation = open ? Quaternion.Euler(0, 0, -18) : Quaternion.identity;
    }

    // Uczciwość: szanse widoczne dla każdego.
    static void ShowOdds()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(L.T("Each chest has 3 prizes. Chance for each prize:")).Append("\n\n");
        foreach (var e in Table) sb.Append($"{Percent(e.weight)}% - {KindName(e.kind)}\n");
        sb.Append("\n").Append(L.F("A very rare seed is guaranteed at least every {0} chests.", PityLimit));
        sb.Append("\n").Append(L.T("Chests can't be bought with real money."));
        Dialog.Show(L.T("Chances"), sb.ToString(), Dialog.Btn(L.T("Got it!"), Theme.Green));
    }

    static string KindName(Kind k)
    {
        switch (k)
        {
            case Kind.Petals: return L.T("Petals (4-12)");
            case Kind.Common: return L.T("Common seed");
            case Kind.Rare: return L.T("Rare seed");
            case Kind.VeryRare: return L.T("Very rare seed");
            case Kind.Freeze: return L.T("Streak freeze");
            case Kind.Charm: return L.T("Lucky Charm");
            default: return L.T("Jackpot: 60 petals");
        }
    }

    // Przycisk ze skrzynką na farmie (z licznikiem). Podryguje, gdy jest co otworzyć.
    public static RectTransform BuildButton(Transform parent)
    {
        var holder = UiKit.Rect("ChestButton", parent);
        var chest = BuildChest(holder, 120);
        chest.anchorMin = chest.anchorMax = new Vector2(0.5f, 0.5f);
        var b = holder.gameObject.AddComponent<Button>();
        var hit = holder.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        b.targetGraphic = hit;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { ClaimFree(); Open(); });

        var badge = UiKit.Panel(holder, Theme.Red, "Badge", false);
        badge.sprite = UiKit.Circle;
        badge.raycastTarget = false;
        var brt = badge.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
        brt.sizeDelta = new Vector2(52, 52);
        brt.anchoredPosition = new Vector2(-12, -12);
        var count = UiKit.Label(badge.transform, "", 30, Color.white, true);
        count.name = "Count";
        UiKit.Stretch(count.rectTransform);
        holder.gameObject.AddComponent<ChestButtonView>().Init(chest, badge.gameObject, count);
        return holder;
    }
}

// Odświeża licznik na przycisku skrzynki i animuje go, gdy jest nagroda.
public class ChestButtonView : MonoBehaviour
{
    RectTransform chest;
    GameObject badge;
    TMP_Text count;
    float t;

    public void Init(RectTransform chest, GameObject badge, TMP_Text count)
    {
        this.chest = chest;
        this.badge = badge;
        this.count = count;
    }

    void Update()
    {
        if (chest == null) return;
        int n = Chests.Count + (Chests.FreeAvailable ? 1 : 0);
        badge.SetActive(n > 0);
        string s = n > 9 ? "9+" : n.ToString();
        if (count.text != s) count.text = s;
        t += Time.unscaledDeltaTime;
        float wob = n > 0 && (t % 2f) < 0.45f ? Mathf.Sin(t * 35f) * 7f : 0f;
        chest.localRotation = Quaternion.Euler(0, 0, wob);
        chest.localScale = Vector3.one * (n > 0 ? 1f + 0.04f * Mathf.Sin(t * 3f) : 0.9f);
    }
}
