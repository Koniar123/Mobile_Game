using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Główny interfejs farmy. Siedzi na obiekcie Canvas.
public class FarmUI : MonoBehaviour
{
    [Header("Górny pasek")]
    [SerializeField] TMP_Text petalsText;
    [SerializeField] TMP_Text streakText;
    [SerializeField] TMP_Text dateText;

    [Header("Grządki")]
    [SerializeField] Transform plotsParent;     // Content w Scroll View (z Grid Layout Group)
    [SerializeField] PlotView plotPrefab;
    [SerializeField] Button buyPlotButton;
    [SerializeField] TMP_Text buyPlotText;
    [SerializeField] SeedPicker seedPicker;
    [SerializeField] WaterGame waterGame;

    [Header("Komunikaty")]
    [SerializeField] GameObject toastPanel;
    [SerializeField] TMP_Text toastText;
    [SerializeField] float toastSeconds = 3f;

    [Header("Testy (widoczne tylko w edytorze)")]
    [SerializeField] Button nextDayButton;
    [SerializeField] Button resetButton;

    readonly List<PlotView> plotViews = new List<PlotView>();
    readonly Queue<string> toastQueue = new Queue<string>();
    float toastTimer;
    FarmManager farm;
    float shownPetals = -1;     // licznik płatków "dobiega" do prawdziwej wartości
    float petalsPunch;          // krótkie powiększenie licznika, gdy płatków przybywa

    Button waterAllButton;
    TMP_Text waterAllText;
    RectTransform buyPlotRect;
    Vector2 buyAnchorMax, buyOffsetMax;
    Coroutine toastAnim;
    GameObject menuBadge;     // czerwona kropka: w dzienniku czeka nagroda
    int lastJournalReady = -1;

    void Start()
    {
        farm = FarmManager.Instance;
        farm.OnChanged += Refresh;
        farm.OnMessage += ShowToast;
        farm.OnHarvested += OnHarvested;
        farm.OnSold += OnSold;
        farm.OnStreakLost += OnStreakLost;
        farm.OnStreakMilestone += OnStreakMilestone;
        farm.OnPlanted += OnPlanted;
        farm.OnWatered += OnWatered;
        farm.OnPlotBought += OnPlotBought;
        farm.OnGolden += OnGolden;
        L.OnChanged += OnLanguageChanged;
        ExpeditionManager.OnRareFind += OnRareFind;

        buyPlotButton.onClick.AddListener(farm.BuyPlot);
        nextDayButton.onClick.AddListener(farm.DebugNextDay);
        resetButton.onClick.AddListener(farm.DebugResetGame);

        bool testMode = Application.isEditor || Debug.isDebugBuild;
        nextDayButton.gameObject.SetActive(testMode);
        resetButton.gameObject.SetActive(testMode);

        // Wygląd i język tekstów ze sceny.
        Safe(L.LocalizeScene, "LocalizeScene");
        Safe(UiKit.StyleScene, "StyleScene");

        // Najpierw rdzeń gry: grządki muszą powstać zawsze, nawet gdy któryś dodatek się wyłoży.
        toastPanel.SetActive(false);
        Safe(seedPicker.Close, "SeedPicker");
        Safe(Refresh, "Refresh (plots)");

        // Dodatki - każdy osobno, żeby błąd w jednym nie zatrzymał reszty.
        Safe(GardenLevel.Init, "GardenLevel.Init");
        Safe(GardenPass.EnsureSeason, "GardenPass");
        Safe(BuildMenuButton, "MenuButton");
        Safe(BuildLevelPill, "LevelPill");
        Safe(BuildStreakButton, "StreakButton");
        Safe(BuildChestButton, "ChestButton");      // najpierw: robi miejsce po bokach dolnego przycisku
        Safe(BuildWaterAllButton, "WaterAllButton");
        Safe(UiKit.ApplyTextSize, "TextSize");
        Safe(Refresh, "Refresh (extras)");
        Safe(CreateLivingGarden, "LivingGarden");
        Safe(StylePills, "Pills");
        Safe(PageDecor.Apply, "PageDecor");
        Safe(() => { var sm = FindAnyObjectByType<ShopManager>(); if (sm != null) sm.BuildStarterButton(); }, "StarterButton");
        Safe(Skins.Apply, "Skins");
        GardenLevel.OnLevelUp += OnGardenLevelUp;
        Rivals.OnUpdated += UpdateRaceButton;
        Safe(Rivals.Start, "Rivals");
        StartCoroutine(StartOfDay());
    }

    // Uruchamia krok startu; błąd ląduje w konsoli zamiast przerywać całe Start().
    static void Safe(System.Action step, string name)
    {
        try { step(); }
        catch (System.Exception e) { Debug.LogError("[FarmUI] " + name + " failed: " + e); }
    }

    void CreateLivingGarden()
    {
        var scroll = plotsParent.GetComponentInParent<ScrollRect>();
        LivingGarden.Create(scroll != null ? scroll.transform.parent : plotsParent.parent);
    }

    void OnDestroy()
    {
        GardenLevel.OnLevelUp -= OnGardenLevelUp;
        Rivals.OnUpdated -= UpdateRaceButton;
        L.OnChanged -= OnLanguageChanged;
        ExpeditionManager.OnRareFind -= OnRareFind;
        if (farm == null) return;
        farm.OnChanged -= Refresh;
        farm.OnMessage -= ShowToast;
        farm.OnHarvested -= OnHarvested;
        farm.OnSold -= OnSold;
        farm.OnStreakLost -= OnStreakLost;
        farm.OnGolden -= OnGolden;
        farm.OnStreakMilestone -= OnStreakMilestone;
        farm.OnPlanted -= OnPlanted;
        farm.OnWatered -= OnWatered;
        farm.OnPlotBought -= OnPlotBought;
    }

    void OnLanguageChanged()
    {
        Refresh();
        foreach (var v in plotViews) v.Refresh();
    }

    // ---------------- PRZYCISKI DODAWANE Z KODU ----------------

    // Przycisk menu (ustawienia) w górnym pasku: trzy kreski.
    void BuildMenuButton()
    {
        var topBar = petalsText.transform.parent != null ? petalsText.transform.parent.parent : null;
        if (topBar == null) return;
        var b = UiKit.Btn(topBar, "", Theme.CardDark, Settings.OpenMenu, 110, 40, "MenuButton");
        UiKit.Size(b, 110, 110, 0);
        var lines = UiKit.VStack(b.transform, 12, 0, "Icon");
        lines.childAlignment = TextAnchor.MiddleCenter;
        lines.childForceExpandWidth = false;
        var lrt = (RectTransform)lines.transform;
        UiKit.Stretch(lrt, 30);
        for (int i = 0; i < 3; i++)
        {
            var bar = UiKit.Panel(lines.transform, Theme.Text, "Bar");
            UiKit.Size(bar, 9, 50);
            bar.raycastTarget = false;
        }

        var badge = UiKit.Panel(b.transform, Theme.Red, "Badge", false);
        badge.sprite = UiKit.Circle;
        badge.raycastTarget = false;
        var brt = badge.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
        brt.sizeDelta = new Vector2(34, 34);
        brt.anchoredPosition = new Vector2(-10, -10);
        menuBadge = badge.gameObject;
        menuBadge.SetActive(false);
    }

    // ---------------- POZIOM OGRODU (zamiast daty w górnym pasku) ----------------

    TMP_Text levelText;
    RectTransform levelFill;
    GameObject levelBadge;

    // Pastylka "Poz. 7" z paskiem postępu. Dotknięcie otwiera "Mój ogród" (poziom, przepustka, ozdoby).
    void BuildLevelPill()
    {
        var drt = dateText.rectTransform;
        var b = UiKit.Btn(drt.parent, "", Theme.Card, GardenPass.Open, 100, 34, "LevelPill");
        var rt = (RectTransform)b.transform;
        rt.SetSiblingIndex(drt.GetSiblingIndex());
        var le = b.GetComponent<LayoutElement>();
        le.flexibleWidth = 1;
        le.minWidth = 150;
        dateText.gameObject.SetActive(false);

        levelText = b.GetComponentInChildren<TMP_Text>();
        levelText.color = Theme.Text;
        levelText.rectTransform.offsetMin = new Vector2(12, 22);

        var track = UiKit.Panel(b.transform, Theme.CardDark, "Track");
        track.raycastTarget = false;
        var trt = track.rectTransform;
        trt.anchorMin = new Vector2(0.1f, 0.1f);
        trt.anchorMax = new Vector2(0.9f, 0.26f);
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        var fill = UiKit.Panel(track.transform, Theme.Green, "Fill");
        fill.raycastTarget = false;
        levelFill = fill.rectTransform;
        levelFill.anchorMin = Vector2.zero;
        levelFill.offsetMin = levelFill.offsetMax = Vector2.zero;

        var badge = UiKit.Panel(b.transform, Theme.Red, "Badge", false);
        badge.sprite = UiKit.Circle;
        badge.raycastTarget = false;
        var brt = badge.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
        brt.sizeDelta = new Vector2(30, 30);
        brt.anchoredPosition = new Vector2(-8, -8);
        levelBadge = badge.gameObject;
    }

    void UpdateLevelPill()
    {
        if (levelText == null) return;
        GardenLevel.Progress(out int have, out int need);
        levelText.text = L.F("Level {0}", GardenLevel.Level);
        levelFill.anchorMax = new Vector2(need > 0 ? Mathf.Clamp01(have / (float)need) : 1f, 1f);
        levelBadge.SetActive(GardenPass.ReadyCount > 0);
    }

    void OnGardenLevelUp(int level)
    {
        if (levelText != null) Fx.Ring((RectTransform)levelText.transform.parent, Theme.Yellow);
    }

    // Dziennik: kropka na menu i komunikat, gdy nowy cel jest do odebrania.
    void UpdateJournalBadge()
    {
        int ready = Journal.ReadyCount;
        if (menuBadge != null) menuBadge.SetActive(ready > 0);
        if (lastJournalReady >= 0 && ready > lastJournalReady && !Tutorial.Active)
            ShowToast(L.T("Journal goal complete! Claim your reward in the menu."));
        lastJournalReady = ready;
    }

    // Dotknięcie licznika serii otwiera kalendarz serii.
    void BuildStreakButton()
    {
        var pill = streakText.transform.parent;
        if (pill == null) return;
        var b = pill.GetComponent<Button>();
        if (b == null) b = pill.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(Settings.OpenStreak);
    }

    // "Podlej wszystkie" obok "Kup grządkę" - pojawia się, gdy spragnionych roślin jest kilka.
    void BuildWaterAllButton()
    {
        buyPlotRect = (RectTransform)buyPlotButton.transform;
        buyAnchorMax = buyPlotRect.anchorMax;
        buyOffsetMax = buyPlotRect.offsetMax;

        waterAllButton = Instantiate(buyPlotButton, buyPlotButton.transform.parent);
        waterAllButton.name = "WaterAllButton";
        waterAllButton.onClick = new Button.ButtonClickedEvent();
        waterAllButton.onClick.AddListener(() => farm.WaterAll());
        waterAllText = waterAllButton.GetComponentInChildren<TMP_Text>();
        foreach (var t in new[] { waterAllText, buyPlotText })
        {
            if (t == null) continue;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = 22;
            t.enableAutoSizing = true;   // węższe przyciski - tekst sam się zmniejsza
        }
        if (waterAllButton.targetGraphic != null) waterAllButton.targetGraphic.color = Theme.Green;

        var rt = (RectTransform)waterAllButton.transform;
        rt.anchorMin = new Vector2(0.5f, rt.anchorMin.y);
        rt.anchorMax = new Vector2(1f, rt.anchorMax.y);
        rt.offsetMin = new Vector2(10, rt.offsetMin.y);
        rt.offsetMax = new Vector2(buyOffsetMax.x, rt.offsetMax.y);
        waterAllButton.gameObject.SetActive(false);
    }

    // Dół farmy: [serce "zadbaj o siebie"] [Kup grządkę / Podlej wszystkie] [skrzynka].
    // Przyciski po bokach dolnego paska, żeby nie zasłaniały grządek.
    void BuildChestButton()
    {
        var buy = (RectTransform)buyPlotButton.transform;
        buy.offsetMin = new Vector2(190, buy.offsetMin.y);
        buy.offsetMax = new Vector2(-190, buy.offsetMax.y);
        float y = buy.anchoredPosition.y + buy.rect.height / 2f;   // środek dolnego przycisku

        var chest = Chests.BuildButton(buyPlotButton.transform.parent);
        chest.anchorMin = chest.anchorMax = new Vector2(1, 0);
        chest.pivot = new Vector2(1, 0.5f);
        chest.sizeDelta = new Vector2(160, 150);
        chest.anchoredPosition = new Vector2(-20, y);

        BuildRaceButton(buyPlotButton.transform.parent, y + 170);

        var care = SelfCare.BuildButton(buyPlotButton.transform.parent);
        care.anchorMin = care.anchorMax = new Vector2(0, 0);
        care.pivot = new Vector2(0, 0.5f);
        care.sizeDelta = new Vector2(150, 150);
        care.anchoredPosition = new Vector2(20, y);
    }

    // Puchar nad skrzynką: wyścig znajomych, z naszym miejscem ("#2").
    TMP_Text raceText;

    void BuildRaceButton(Transform parent, float y)
    {
        var b = UiKit.Btn(parent, "", Theme.Yellow, Rivals.Open, 130, 34, "RaceButton");
        Destroy(b.GetComponent<LayoutElement>());
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(130, 130);
        rt.anchoredPosition = new Vector2(-35, y);
        var cup = UiKit.Panel(b.transform, Theme.Hex(0xE0A020), "Cup", false);
        var trophy = Icons.Get("trophy");
        cup.sprite = trophy != null ? trophy : UiKit.Star;
        if (trophy != null) { cup.color = Color.white; cup.preserveAspect = true; }
        cup.raycastTarget = false;
        cup.rectTransform.sizeDelta = trophy != null ? new Vector2(96, 96) : new Vector2(80, 80);
        cup.rectTransform.anchoredPosition = new Vector2(0, 10);
        raceText = b.GetComponentInChildren<TMP_Text>();
        raceText.transform.SetAsLastSibling();
        raceText.rectTransform.offsetMin = new Vector2(0, 4);
        raceText.alignment = TextAlignmentOptions.Bottom;
        raceText.fontSizeMax = 30;
        UpdateRaceButton();
    }

    void UpdateRaceButton()
    {
        if (raceText == null) return;
        raceText.text = Rivals.HasFriends ? "#" + Rivals.MyRank : "VS";
    }

    void LayoutBottomButtons(int thirsty)
    {
        if (waterAllButton == null) return;
        bool split = thirsty >= 2;
        waterAllButton.gameObject.SetActive(split);
        if (split)
        {
            buyPlotRect.anchorMax = new Vector2(0.5f, buyAnchorMax.y);
            buyPlotRect.offsetMax = new Vector2(-10, buyOffsetMax.y);
            waterAllText.text = L.F("Water all ({0})", thirsty);
        }
        else
        {
            buyPlotRect.anchorMax = buyAnchorMax;
            buyPlotRect.offsetMax = buyOffsetMax;
        }
    }

    // ---------------- POCZĄTEK DNIA ----------------

    // Przy pierwszym uruchomieniu samouczek (Tutorial), potem codzienne podpowiedzi i oferty.
    IEnumerator StartOfDay()
    {
        yield return null;   // niech scena się poukłada
        if (Tutorial.Active) yield break;

        // Pytanie o energię - raz dziennie, zanim pojawi się cokolwiek innego.
        if (SelfCare.NeedsCheckIn)
        {
            SelfCare.CheckIn();
            while (Dialog.OpenCount > 0) yield return null;
        }

        if (farm.CanRepairStreak && farm.Data.lostStreakDay == GameClock.Today - 1)
            Settings.OfferStreakRepair(farm.Data.lostStreak);

        string next = GardenLevel.NextUnlockHint(GardenLevel.Level);
        if (!string.IsNullOrEmpty(next) && GardenLevel.Level < 10) ShowToast(next);

        if (farm.DemandFlower != null)
            ShowToast(L.F("Today's market demand: {0} (2x price)", L.Name(farm.DemandFlower)));
        int orders = Orders.OpenCount;
        if (orders > 0) ShowToast(L.F("New customer orders at the Market: {0}", orders));
        int dead = farm.Data.plots.FindAll(p => !p.IsEmpty && p.dead).Count;
        if (dead > 0) ShowToast(L.T("Some plants withered - tap them to revive."));

        var shop = farm.GetComponent<ShopManager>();
        var iap = farm.GetComponent<IapManager>();
        if (shop == null || iap == null) yield break;
        float wait = 0;
        while (!iap.IsReady && wait < 15f) { wait += 0.5f; yield return new WaitForSecondsRealtime(0.5f); }
        yield return new WaitForSecondsRealtime(1.5f);
        if (Dialog.OpenCount == 0) shop.MaybeOfferStarterPack();
    }

    // ---------------- ZDARZENIA ----------------

    RectTransform PlotRect(int plot) => plot >= 0 && plot < plotViews.Count ? plotViews[plot].FlowerRect : null;

    void OnPlanted(int plot) => Fx.Plant(PlotRect(plot));

    void OnWatered(int plot, int quality)
    {
        Fx.Water(PlotRect(plot));
        if (quality >= 2) Fx.Perfect(PlotRect(plot));
    }

    void OnPlotBought()
    {
        Fx.Confetti();
        Fx.Ring((RectTransform)buyPlotButton.transform, Theme.Yellow);
    }

    void OnHarvested(int plot, FlowerData f, int count)
    {
        if (f != null) Fx.Harvest(PlotRect(plot), f.color == Color.white ? Theme.Pink : f.color, count);
        // Kwiaty lecą do zakładki "Storage".
        if (plot < plotViews.Count && f != null && f.icon != null)
            FlyFx.Fly(f.icon, Color.white, plotViews[plot].FlowerRect, FindTab("Tab_Magazyn"), count);

        // Podwój zbiór za reklamę - maksymalnie 2 razy dziennie, nigdy w samouczku.
        var ads = AdsManager.Instance;
        var d = farm.Data;
        if (d.doubleHarvestDay != GameClock.Today) { d.doubleHarvestDay = GameClock.Today; d.doubleHarvestUsed = 0; }
        if (Tutorial.Active || ads == null || !ads.CanShowAd || count < 2 || d.doubleHarvestUsed >= 2) return;
        d.doubleHarvestUsed++;   // liczymy propozycje, nie tylko zgody - inaczej okienko wyskakiwałoby po każdym zbiorze
        StartCoroutine(OfferDoubleHarvest(f, count));
    }

    IEnumerator OfferDoubleHarvest(FlowerData f, int count)
    {
        yield return new WaitForSecondsRealtime(0.9f);
        if (Dialog.OpenCount > 0) yield break;
        var ads = AdsManager.Instance;
        Dialog.Show(L.T("Great harvest!"),
            L.F("Watch a short ad to get +{0}x {1}.", count, L.Name(f)),
            Dialog.Btn(L.T("Double it!"), Theme.Green, () => ads.ShowRewarded(() => farm.GiveBonusFlowers(f, count))),
            Dialog.Btn(L.T("No thanks")));
    }

    // Złoty kwiat - najbardziej "wow" moment zwykłego dnia: złoty wybuch, konfetti i płatki do licznika.
    void OnGolden(int plot, FlowerData f, int petals)
    {
        var at = PlotRect(plot);
        Fx.Burst(at, UiKit.Star, Theme.Yellow, 24, 34, 520, 700);
        Fx.Ring(at, Theme.Yellow);
        Fx.FloatText(at, L.T("GOLDEN!"), Theme.Yellow);
        Fx.Confetti(70);
        OnSold(petals);
    }

    void OnSold(int total)
    {
        soldFrame = Time.frameCount;
        var pill = petalsText.transform.parent as RectTransform;
        var from = FindTab("Tab_Rynek");
        if (pill != null && from != null) FlyPetals(from, pill, total);
        if (pill != null) Fx.Coins(pill, total);
    }

    int soldFrame = -10;
    int lastPetals = -1;

    // Płatki lecą do licznika: ze sprzedaży z Rynku, a z każdej innej nagrody - ze środka ekranu.
    void FlyPetals(RectTransform from, RectTransform pill, int amount)
    {
        var sprite = Icons.Get("petal");
        FlyFx.Fly(sprite != null ? sprite : UiKit.Petal, sprite != null ? Color.white : Theme.Pink,
                  from, pill, Mathf.Clamp(amount / 5, 2, 8), 64);
    }

    void CheckPetalsGain()
    {
        int now = farm.Data.petals;
        int gained = lastPetals >= 0 ? now - lastPetals : 0;
        lastPetals = now;
        if (gained <= 0 || Time.frameCount - soldFrame <= 1) return;
        var pill = petalsText.transform.parent as RectTransform;
        if (pill == null || UiKit.Root == null) return;
        FlyPetals(UiKit.Root, pill, gained);
        GameFeel.Play(Sfx.Coin);
    }

    // Ikonki płatka i płomienia zamiast kolorowych kółek w górnym pasku.
    void StylePills()
    {
        PillIcon(petalsText.transform.parent, "petal");
        PillIcon(streakText.transform.parent, "flame");
    }

    static void PillIcon(Transform pill, string iconName)
    {
        var sprite = Icons.Get(iconName);
        var t = pill != null ? pill.Find("Icon") : null;
        var img = t != null ? t.GetComponent<Image>() : null;
        if (img == null || sprite == null) return;
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.color = Color.white;
        img.preserveAspect = true;
        img.transform.localScale = Vector3.one * 1.25f;
    }

    void OnStreakLost(int lost) => StartCoroutine(Delayed(1f, () => Settings.OfferStreakRepair(lost)));

    void OnStreakMilestone(int streak)
    {
        // 7 dni: prośba o ocenę (gracz jest zadowolony). Dalsze kamienie milowe: pochwal się znajomym.
        if (streak == 7) StartCoroutine(Delayed(2.5f, () => { if (Dialog.OpenCount == 0) Settings.MaybeAskForRating(); }));
        else if (streak >= 14) StartCoroutine(Delayed(2.5f, () =>
        {
            if (Dialog.OpenCount > 0) return;
            Dialog.Show(L.F("{0} streak!", L.Days(streak)),
                L.T("That's real dedication. Show your friends what you're growing!"),
                Dialog.Btn(L.T("Share"), Theme.Purple, () => Share.Text(
                    L.F("My Flower Farm streak: {0}! Can you beat it?", L.Days(streak)) + "\n" + Share.StoreLink)),
                Dialog.Btn(L.T("Not now")));
        }));
    }

    // Bardzo rzadkie nasiono z wyprawy - duża chwila, warto ją świętować (i się nią pochwalić).
    void OnRareFind(FlowerData f)
    {
        StartCoroutine(Delayed(0.6f, () =>
        {
            var d = Dialog.Show(L.T("Very rare find!"), L.F("You found {0} seeds. Only a few gardeners ever see one!", L.Name(f)),
                Dialog.Btn(L.T("Share"), Theme.Purple, () => Share.RareFind(f)),
                Dialog.Btn(L.T("Great!"), Theme.Green));
            if (d != null && f.icon != null)
            {
                var img = UiKit.Panel(d.Content, Color.white, "Icon", false);
                img.sprite = f.icon;
                img.preserveAspect = true;
                UiKit.Size(img, 220);
            }
            GameFeel.Play(Sfx.LevelUp, true);
            Fx.Confetti(80);
        }));
    }

    static IEnumerator Delayed(float seconds, System.Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        action();
    }

    static RectTransform FindTab(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == name) return (RectTransform)b.transform;
        return null;
    }

    // ---------------- ODŚWIEŻANIE ----------------

    void Update()
    {
        AnimatePetals();
        if (toastTimer > 0)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0)
            {
                if (toastQueue.Count > 0) ShowNext();
                else HideToast();
            }
        }
    }

    void Refresh()
    {
        var d = farm.Data;

        // Gdy liczba grządek się zmieni (np. kupno nowej), tworzymy widoki od nowa.
        if (plotViews.Count != d.plots.Count)
        {
            foreach (var v in plotViews) Destroy(v.gameObject);
            plotViews.Clear();
            for (int i = 0; i < d.plots.Count; i++)
            {
                var view = Instantiate(plotPrefab, plotsParent);
                view.Setup(i, this);
                plotViews.Add(view);
            }
            Safe(UiKit.StyleScene, "StyleScene");
            Safe(Skins.ApplyPlots, "Skins.ApplyPlots");
        }
        Safe(CheckPetalsGain, "PetalsFly");
        foreach (var v in plotViews)
        {
            try { v.Refresh(); }
            catch (System.Exception e) { Debug.LogError("[FarmUI] plot refresh failed: " + e); }
        }

        if (shownPetals < 0) { shownPetals = d.petals; petalsText.text = L.Petals(d.petals); }
        else if (Mathf.RoundToInt(shownPetals) == d.petals) petalsText.text = L.Petals(d.petals);
        int streak = farm.CurrentStreak;
        streakText.text = L.F("Streak: {0}", L.Days(streak));
        dateText.text = L.Date(GameClock.Now);
        Safe(UpdateLevelPill, "LevelPill");
        Safe(UpdateRaceButton, "RaceButton");

        buyPlotButton.interactable = farm.CanBuyPlot;
        buyPlotText.text = farm.CanBuyPlot
            ? L.F("Buy plot ({0})", L.Petals(farm.NextPlotPrice))
            : L.T("All plots unlocked!");

        int thirsty = d.plots.FindAll(p => farm.IsThirsty(p)).Count;
        LayoutBottomButtons(thirsty);
        UpdateJournalBadge();
    }

    void AnimatePetals()
    {
        if (farm == null || farm.Data == null || shownPetals < 0) return;
        int target = farm.Data.petals;
        if (Mathf.RoundToInt(shownPetals) != target)
        {
            if (target > shownPetals) petalsPunch = 1f;
            // Duże zmiany liczą się szybciej, małe - widać każdy płatek.
            float speed = Mathf.Max(20f, Mathf.Abs(target - shownPetals) * 4f);
            shownPetals = Mathf.MoveTowards(shownPetals, target, speed * Time.unscaledDeltaTime);
            petalsText.text = L.Petals(Mathf.RoundToInt(shownPetals));
        }
        if (petalsPunch > 0)
        {
            petalsPunch = Mathf.Max(0, petalsPunch - Time.unscaledDeltaTime * 4f);
            petalsText.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(petalsPunch * Mathf.PI));
        }
    }

    public void OpenSeedPicker(int plotIndex) => seedPicker.Open(plotIndex);
    public void OpenWaterGame(int plotIndex)
    {
        if (waterGame != null) waterGame.Open(plotIndex);
        else FarmManager.Instance.Water(plotIndex);
    }

    // ---------------- KOMUNIKATY ----------------

    // Komunikaty ustawiają się w kolejce, żeby jeden nie zasłaniał drugiego.
    void ShowToast(string message)
    {
        if (toastPanel.activeSelf && toastText.text == message) { toastTimer = toastSeconds; return; }
        if (toastQueue.Contains(message)) return;
        if (toastQueue.Count >= 5) toastQueue.Dequeue();
        toastQueue.Enqueue(message);
        if (!toastPanel.activeSelf) ShowNext();
    }

    void ShowNext()
    {
        toastText.text = toastQueue.Dequeue();
        toastPanel.SetActive(true);
        // Gdy w kolejce coś czeka, pokazujemy krócej.
        toastTimer = toastQueue.Count > 0 ? toastSeconds * 0.7f : toastSeconds;
        if (toastAnim != null) StopCoroutine(toastAnim);
        toastAnim = StartCoroutine(SlideToast(true));
    }

    void HideToast()
    {
        if (toastAnim != null) StopCoroutine(toastAnim);
        toastAnim = StartCoroutine(SlideToast(false));
    }

    // Komunikat wjeżdża z góry i płynnie się pojawia / znika.
    IEnumerator SlideToast(bool show)
    {
        var group = toastPanel.GetComponent<CanvasGroup>();
        if (group == null) group = toastPanel.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var t = toastPanel.transform;
        float time = show ? 0.22f : 0.18f;
        for (float a = 0; a < 1f; a += Time.unscaledDeltaTime / time)
        {
            float e = show ? 1f - (1f - a) * (1f - a) : a * a;
            group.alpha = show ? e : 1f - e;
            float s = show ? Mathf.Lerp(0.9f, 1f, e) : Mathf.Lerp(1f, 0.95f, e);
            t.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        group.alpha = show ? 1f : 0f;
        t.localScale = Vector3.one;
        if (!show) toastPanel.SetActive(false);
        toastAnim = null;
    }
}
