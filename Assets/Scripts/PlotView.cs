using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Jedna grządka na ekranie. Siedzi na prefabie "PlotView".
public class PlotView : MonoBehaviour
{
    [SerializeField] Image flowerImage;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text statusText;
    [SerializeField] TMP_Text heartsText;
    [SerializeField] Button actionButton;
    [SerializeField] TMP_Text actionText;
    [SerializeField] Sprite emptySoilSprite;   // pusta grządka: sama ziemia

    [Header("Kolory przycisku (zależą od stanu grządki)")]
    [SerializeField] Image actionBg;
    [SerializeField] Color plantColor   = new Color32(0x3D, 0x9B, 0xFF, 255); // niebieski - Posadź
    [SerializeField] Color waterColor   = new Color32(0x5B, 0xC2, 0x36, 255); // zielony - Podlej
    [SerializeField] Color harvestColor = new Color32(0xFF, 0xB8, 0x1C, 255); // żółty - Zbierz
    [SerializeField] Color removeColor  = new Color32(0xE0, 0x43, 0x4F, 255); // czerwony - Usuń
    [SerializeField] Color waitColor    = new Color32(0x6B, 0x7A, 0x99, 255); // szary - Wróć jutro
    [SerializeField] Color boostColor   = new Color32(0x9B, 0x5D, 0xE5, 255); // fioletowy - Przyspiesz za płatki

    int index;
    float confirmUntil;   // "Grow now" wymaga drugiego kliknięcia, żeby nie wydać płatków przez pomyłkę
    FarmUI ui;
    Sprite placeholderSprite; // kółko pokazywane, gdy kwiat nie ma jeszcze grafik
    int lastStage = -1;
    bool lastWatered;
    Coroutine bounce;
    float idleTime;

    public int Index => index;
    public RectTransform ActionRect => (RectTransform)actionButton.transform;
    public RectTransform FlowerRect => flowerImage.rectTransform;

    public void Setup(int plotIndex, FarmUI farmUI)
    {
        index = plotIndex;
        ui = farmUI;
        placeholderSprite = flowerImage.sprite;
        actionButton.onClick.AddListener(OnAction);

        // Dotknięcie samej roślinki działa jak przycisk akcji.
        var tap = flowerImage.GetComponent<Button>();
        if (tap == null) tap = flowerImage.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(OnFlowerTap);
        flowerImage.raycastTarget = true;
    }

    public void Refresh()
    {
        var farm = FarmManager.Instance;
        if (index >= farm.Data.plots.Count) return;
        var p = farm.Data.plots[index];
        actionButton.interactable = true;

        if (p.IsEmpty)
        {
            nameText.text = L.F("Plot {0}", index + 1);
            statusText.text = L.T("Empty");
            ShowHearts(0, false);
            flowerImage.enabled = emptySoilSprite != null;
            flowerImage.sprite = emptySoilSprite;
            flowerImage.color = Color.white;
            flowerImage.rectTransform.localScale = Vector3.one;
            FlowerArt.Hide(flowerImage);
            SetAction(L.T("Plant"), plantColor);
            lastStage = -1;
            return;
        }

        var f = farm.Flower(p);
        if (f == null) { farm.ClearPlot(index); return; }
        int stage = farm.GetStage(p);
        nameText.text = L.Name(f);
        ShowHearts(p.hearts, true);
        ShowFlower(f, stage, p.dead);

        bool watered = farm.WateredToday(p);
        // Roślina "podskakuje", gdy urośnie albo zostanie podlana.
        if ((lastStage >= 0 && stage != lastStage) || (watered && !lastWatered && lastStage >= 0)) Bounce();
        lastStage = stage;
        lastWatered = watered;

        if (p.dead)
        {
            statusText.text = L.T("Withered...");
            SetAction(L.T("Revive or remove"), removeColor);
        }
        else if (farm.IsBloomed(p))
        {
            statusText.text = L.T("Blooming!");
            SetAction(L.T("Harvest"), harvestColor);
        }
        else
        {
            string water = watered ? L.T("Watered today") : $"<color={Theme.BlueHex}>{L.T("Thirsty!")}</color>";
            statusText.text = L.F("Day {0}/{1}", p.daysWatered, farm.BloomDays(p)) + "\n" + water;
            if (!watered) SetAction(L.T("Water"), waterColor);
            else if (Time.unscaledTime < confirmUntil) SetAction(L.T("Tap again to confirm"), boostColor);
            else SetAction(L.F("Grow now: {0}", L.Petals(farm.GrowNowPrice(f))), boostColor);
        }
    }

    // Serca zdrowia jako 3 małe obrazki (font nie ma znaku serca).
    Image[] heartIcons;

    void ShowHearts(int hearts, bool visible)
    {
        if (heartIcons == null)
        {
            heartsText.text = "";
            var row = UiKit.HStack(heartsText.transform, 6, "Hearts");
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleCenter;
            UiKit.Stretch((RectTransform)row.transform);
            heartIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var img = UiKit.Panel(row.transform, Theme.Red, "Heart", false);
                img.sprite = UiKit.Heart;
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(34, 34);
                heartIcons[i] = img;
            }
        }
        for (int i = 0; i < 3; i++)
        {
            heartIcons[i].gameObject.SetActive(visible);
            heartIcons[i].color = i < hearts ? Theme.Red : Theme.Hex(0xD9C6A3);
        }
    }

    void Update()
    {
        // Po 3 sekundach bez drugiego kliknięcia wracamy do zwykłego napisu.
        if (confirmUntil > 0 && Time.unscaledTime >= confirmUntil) { confirmUntil = 0; Refresh(); }

        // Spragniona roślina lekko się kołysze, kwitnąca "oddycha" - widać od razu, co wymaga uwagi.
        var farm = FarmManager.Instance;
        if (farm == null || index >= farm.Data.plots.Count || bounce != null) return;
        var p = farm.Data.plots[index];
        idleTime += Time.unscaledDeltaTime;
        var t = flowerImage.rectTransform;
        if (!pivotFixed) { pivotFixed = true; SetPivotKeepPlace(t, new Vector2(0.5f, 0.12f)); }   // kołysanie od ziemi, nie od środka
        if (farm.IsThirsty(p)) t.localRotation = Quaternion.Euler(0, 0, 4f * Mathf.Sin(idleTime * 2.2f));
        else if (lastStage >= 1 && !p.dead)   // lekki wiatr: każda grządka w trochę innym rytmie
            t.localRotation = Quaternion.Euler(0, 0, 1.6f * Mathf.Sin(idleTime * 1.3f + index * 1.7f));
        else if (t.localRotation != Quaternion.identity) t.localRotation = Quaternion.identity;
        if (farm.IsBloomed(p))
            t.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(idleTime * 3f));
    }

    bool pivotFixed;

    static void SetPivotKeepPlace(RectTransform t, Vector2 pivot)
    {
        Vector2 size = t.rect.size;
        Vector2 delta = pivot - t.pivot;
        t.pivot = pivot;
        t.anchoredPosition += new Vector2(delta.x * size.x * t.localScale.x, delta.y * size.y * t.localScale.y);
    }

    void SetAction(string text, Color color)
    {
        actionText.text = text;
        if (actionBg != null) actionBg.color = color;
    }

    // Jeśli kwiat ma grafiki etapów, pokazujemy je. Jak nie - kolorowe kółko, które rośnie.
    void ShowFlower(FlowerData f, int stage, bool dead)
    {
        flowerImage.enabled = true;
        bool hasArt = f.growthStages != null && stage < f.growthStages.Length && f.growthStages[stage] != null;
        if (hasArt)
        {
            FlowerArt.Hide(flowerImage);
            flowerImage.sprite = f.growthStages[stage];
            flowerImage.color = dead ? Color.gray : Color.white;
            if (bounce == null) flowerImage.rectTransform.localScale = Vector3.one;
        }
        else
        {
            // Bez grafik: kwiatek rysowany z kształtów (obrazek-host jest przezroczysty, ale łapie dotyk).
            flowerImage.sprite = placeholderSprite;
            flowerImage.color = new Color(1, 1, 1, 0);
            if (bounce == null) flowerImage.rectTransform.localScale = Vector3.one;
            FlowerArt.Draw(flowerImage, f, stage, dead);
        }
    }

    void Bounce()
    {
        if (!isActiveAndEnabled) return;
        if (bounce != null) StopCoroutine(bounce);
        bounce = StartCoroutine(BounceRoutine());
    }

    IEnumerator BounceRoutine()
    {
        var t = flowerImage.rectTransform;
        Vector3 baseScale = t.localScale.x > 0.95f ? Vector3.one : t.localScale;
        for (float a = 0; a < 1f; a += Time.unscaledDeltaTime / 0.35f)
        {
            float s = 1f + 0.18f * Mathf.Sin(a * Mathf.PI) * (1f - a * 0.5f);
            t.localScale = new Vector3(baseScale.x * (2f - s), baseScale.y * s, 1f);
            yield return null;
        }
        t.localScale = baseScale;
        bounce = null;
    }

    void OnDisable()
    {
        bounce = null;
        flowerImage.rectTransform.localRotation = Quaternion.identity;
    }

    // Dotknięcie roślinki: to samo co przycisk, ale bez "Grow now" (żeby nie wydać płatków przypadkiem).
    void OnFlowerTap()
    {
        var farm = FarmManager.Instance;
        if (farm.CanGrowNow(farm.Data.plots[index])) { Bounce(); GameFeel.Play(Sfx.Tap); return; }
        OnAction();
    }

    void OnAction()
    {
        var farm = FarmManager.Instance;
        var p = farm.Data.plots[index];
        if (p.IsEmpty) ui.OpenSeedPicker(index);
        else if (p.dead) AskRevive(farm, p);
        else if (farm.IsBloomed(p)) farm.Harvest(index);
        else if (farm.CanGrowNow(p))
        {
            if (Time.unscaledTime < confirmUntil) { confirmUntil = 0; farm.GrowNow(index); }
            else { confirmUntil = Time.unscaledTime + 3f; Refresh(); }
        }
        else ui.OpenWaterGame(index);
    }

    // Uschnięta roślina: uratuj za płatki, za reklamę albo usuń.
    void AskRevive(FarmManager farm, PlotSave p)
    {
        var f = farm.Flower(p);
        int price = farm.RevivePrice(f);
        int plot = index;
        var ads = AdsManager.Instance;
        var choices = new System.Collections.Generic.List<Dialog.Choice>
        {
            Dialog.Btn(L.F("Revive: {0}", L.Petals(price)), Theme.Green, () => farm.Revive(plot)),
        };
        if (ads != null && ads.CanShowAd)
            choices.Add(Dialog.Btn(L.T("Revive: watch an ad"), Theme.Blue,
                () => ads.ShowRewarded(() => farm.Revive(plot, true))));
        choices.Add(Dialog.Btn(L.T("Remove plant"), Theme.Red, () => farm.ClearPlot(plot)));

        Dialog.Show(L.F("{0} withered", L.Name(f)),
            L.T("Plants without water lose health. Revive it and it keeps all its growth - or clear the plot."),
            choices.ToArray());
    }
}
