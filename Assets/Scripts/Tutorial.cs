using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Samouczek przy pierwszym uruchomieniu: podświetla przycisk, który trzeba kliknąć,
// i prowadzi przez pełny cykl gry w minutę: posadź -> zbierz -> sprzedaj.
// Pierwsza roślina kwitnie od razu (PlotSave.fastBloom), żeby gracz od razu poczuł nagrodę.
// Tworzy się sam - nie trzeba nic dodawać na scenie.
public class Tutorial : MonoBehaviour
{
    public const int Done = 99;
    const int Welcome = 0, Plant = 1, HarvestStep = 2, GoMarket = 3, Sell = 4, Finish = 5;

    static Tutorial instance;

    RectTransform ring, bubble;
    TMP_Text bubbleText;
    Dialog openDialog;
    float pulse;

    static SaveData D => FarmManager.Instance != null ? FarmManager.Instance.Data : null;

    public static bool Active => D != null && D.tutorialStep < Done;

    // Czy następna posadzona roślina ma zakwitnąć od razu (tylko pierwsza w samouczku).
    public static bool WantsFastBloom
    {
        get
        {
            var d = D;
            if (d == null || d.tutorialStep < Plant || d.tutorialStep > HarvestStep) return false;
            return !d.plots.Exists(p => p.fastBloom);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("Tutorial");
        instance = go.AddComponent<Tutorial>();
    }

    void Start()
    {
        var farm = FarmManager.Instance;
        if (farm == null) { enabled = false; return; }
        farm.OnHarvested += (plot, f, n) => { if (D.tutorialStep == HarvestStep) SetStep(GoMarket); };
        farm.OnSold += total => { if (D.tutorialStep == Sell || D.tutorialStep == GoMarket) SetStep(Finish); };
        BuildCoach();
    }

    void SetStep(int step)
    {
        D.tutorialStep = step;
        Analytics.Tutorial(step);
        FarmManager.Instance.Save();
    }

    void Skip()
    {
        SetStep(Done);
        HideCoach();
        if (openDialog != null) openDialog.Close();
    }

    // ---------------- PRZEBIEG ----------------

    void Update()
    {
        if (!Active) { HideCoach(); return; }
        if (Dialog.OpenCount > 0 && openDialog == null) { HideCoach(); return; }

        switch (D.tutorialStep)
        {
            case Welcome:
                if (openDialog == null)
                {
                    HideCoach();
                    openDialog = Dialog.Create(L.T("Welcome to your Flower Farm!"),
                        L.T("Grow flowers, take care of them every day and go for walks to find rare seeds.\nLet's plant your first flower!"),
                        false,
                        Dialog.Btn(L.T("Let's go!"), Theme.Green, () => { openDialog = null; SetStep(Plant); }),
                        Dialog.Btn(L.T("Skip tutorial"), Theme.Gray, () => { openDialog = null; Skip(); }));
                }
                break;

            case Plant:
                if (D.plots.Exists(p => p.fastBloom)) { SetStep(HarvestStep); break; }
                var picker = FindAnyObjectByType<SeedPicker>();
                if (picker != null && picker.isActiveAndEnabled && picker.FirstSeedButton != null)
                    Point(picker.FirstSeedButton, L.T("Pick a seed to plant it."));
                else
                    Point(PlotButton(p => p.IsEmpty), L.T("Tap <b>Plant</b> to sow your first seed."));
                break;

            case HarvestStep:
                var farm = FarmManager.Instance;
                if (!D.plots.Exists(p => p.fastBloom)) { SetStep(GoMarket); break; }
                Point(PlotButton(p => farm.IsBloomed(p)), L.T("Wow, it's blooming already! Tap <b>Harvest</b>."));
                break;

            case GoMarket:
                var market = FindAnyObjectByType<MarketPage>();
                if (market != null && market.isActiveAndEnabled) { SetStep(Sell); break; }
                Point(TabButton("Tab_Rynek"), L.T("Sell your flowers at the <b>Market</b>."));
                break;

            case Sell:
                var row = FindAnyObjectByType<MarketPage>();
                Point(row != null && row.isActiveAndEnabled ? row.FirstSellButton : TabButton("Tab_Rynek"),
                      row != null && row.isActiveAndEnabled ? L.T("Tap <b>Sell all</b> to earn petals.") : L.T("Sell your flowers at the <b>Market</b>."));
                break;

            case Finish:
                if (openDialog == null)
                {
                    HideCoach();
                    openDialog = Dialog.Create(L.T("You're a gardener now!"),
                        L.T("Petals buy new plots and garden upgrades.") + "\n\n- " +
                        L.T("Water your plants every day - they grow only on watered days.") + "\n- " +
                        L.T("Walk with your phone in your pocket - your real steps find new seeds and chests.") + "\n- " +
                        L.T("Check the Market every day for customer orders."),
                        false,
                        Dialog.Btn(L.T("Open my first chest!"), Theme.Yellow, () =>
                        {
                            openDialog = null;
                            SetStep(Done);
                            Chests.Give(1);
                            Chests.Open();
                            // Krokomierz to serce gry - prosimy o zgodę od razu, kiedy gracz wie, po co.
                            if (ExpeditionManager.Instance != null) ExpeditionManager.Instance.EnableWalkTracking();
                        }));
                }
                break;
        }

        AnimateRing();
    }

    RectTransform PlotButton(System.Predicate<PlotSave> match)
    {
        var farm = FarmManager.Instance;
        foreach (var v in FindObjectsByType<PlotView>(FindObjectsSortMode.None))
        {
            if (v.Index < farm.Data.plots.Count && match(farm.Data.plots[v.Index]))
                return v.ActionRect;
        }
        return null;
    }

    static RectTransform TabButton(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == name) return (RectTransform)b.transform;
        return null;
    }

    // ---------------- PODŚWIETLENIE ----------------

    void BuildCoach()
    {
        var root = UiKit.Root;
        if (root == null) return;

        var ringImg = UiKit.Panel(root, new Color(1f, 0.79f, 0.24f, 0.45f), "TutorialRing");
        ringImg.raycastTarget = false;
        ring = ringImg.rectTransform;
        ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f);

        var bubbleImg = UiKit.Panel(root, Theme.Hex(0x4A3428, 0.96f), "TutorialBubble");
        bubbleImg.raycastTarget = false;
        bubble = bubbleImg.rectTransform;
        bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
        bubble.sizeDelta = new Vector2(860, 200);
        bubbleText = UiKit.Label(bubble, "", 38, Color.white);
        UiKit.Stretch(bubbleText.rectTransform, 28);
        bubbleText.rectTransform.offsetMin = new Vector2(28, 56);
        bubbleText.enableAutoSizing = true;
        bubbleText.fontSizeMin = 26;
        bubbleText.fontSizeMax = 38;

        var skip = UiKit.Label(bubble, L.T("Skip tutorial"), 26, Theme.Hex(0xF1E2C6));
        skip.raycastTarget = true;
        var srt = skip.rectTransform;
        srt.anchorMin = new Vector2(0, 0);
        srt.anchorMax = new Vector2(1, 0);
        srt.pivot = new Vector2(0.5f, 0);
        srt.sizeDelta = new Vector2(0, 48);
        srt.anchoredPosition = new Vector2(0, 8);
        skip.alignment = TextAlignmentOptions.Bottom;
        var skipButton = skip.gameObject.AddComponent<Button>();
        skipButton.transition = Selectable.Transition.None;
        skipButton.onClick.AddListener(Skip);
        bubbleImg.raycastTarget = false;
        HideCoach();
    }

    void Point(RectTransform target, string text)
    {
        if (ring == null) return;
        if (target == null || !target.gameObject.activeInHierarchy) { HideCoach(); return; }

        var root = UiKit.Root;
        ring.SetAsLastSibling();
        bubble.SetAsLastSibling();
        ring.gameObject.SetActive(true);
        bubble.gameObject.SetActive(true);
        if (bubbleText.text != text) bubbleText.text = text;

        // Pozycja celu w układzie warstwy z okienkami.
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = root.InverseTransformPoint(corners[2]);
        Vector2 center = (min + max) / 2f;
        Vector2 size = max - min;
        ring.anchoredPosition = center;
        ring.sizeDelta = size + new Vector2(36, 36);

        // Dymek nad celem, gdy cel jest w dolnej połowie ekranu, inaczej pod nim.
        float half = root.rect.height / 2f;
        bool above = center.y < 0;
        float y = above ? max.y + 40 + bubble.sizeDelta.y / 2 : min.y - 40 - bubble.sizeDelta.y / 2;
        y = Mathf.Clamp(y, -half + 140, half - 140);
        float x = Mathf.Clamp(center.x, -root.rect.width / 2 + 450, root.rect.width / 2 - 450);
        bubble.anchoredPosition = new Vector2(x, y);
    }

    void AnimateRing()
    {
        if (ring == null || !ring.gameObject.activeSelf) return;
        pulse += Time.unscaledDeltaTime * 3f;
        float s = 1f + 0.05f * Mathf.Sin(pulse);
        ring.localScale = new Vector3(s, s, 1);
    }

    void HideCoach()
    {
        if (ring != null) ring.gameObject.SetActive(false);
        if (bubble != null) bubble.gameObject.SetActive(false);
    }
}
