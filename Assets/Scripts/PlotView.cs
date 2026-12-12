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

    public void Setup(int plotIndex, FarmUI farmUI)
    {
        index = plotIndex;
        ui = farmUI;
        placeholderSprite = flowerImage.sprite;
        actionButton.onClick.AddListener(OnAction);
    }

    public void Refresh()
    {
        var farm = FarmManager.Instance;
        var p = farm.Data.plots[index];
        actionButton.interactable = true;

        if (p.IsEmpty)
        {
            nameText.text = $"Plot {index + 1}";
            statusText.text = "Empty";
            heartsText.text = "";
            flowerImage.enabled = emptySoilSprite != null;
            flowerImage.sprite = emptySoilSprite;
            flowerImage.color = Color.white;
            flowerImage.rectTransform.localScale = Vector3.one;
            SetAction("Plant", plantColor);
            return;
        }

        var f = farm.Flower(p);
        int stage = farm.GetStage(p);
        nameText.text = f.displayName;
        heartsText.text = $"Health: {p.hearts}/3";
        ShowFlower(f, stage, p.dead);

        if (p.dead)
        {
            statusText.text = "Withered...";
            SetAction("Remove", removeColor);
        }
        else if (farm.IsBloomed(p))
        {
            statusText.text = "Blooming!";
            SetAction("Harvest", harvestColor);
        }
        else
        {
            bool watered = farm.WateredToday(p);
            string water = watered ? "Watered today" : "Thirsty!";
            statusText.text = $"Day {p.daysWatered}/{f.daysToBloom}\n{water}";
            if (!watered) SetAction("Water", waterColor);
            else if (Time.unscaledTime < confirmUntil) SetAction("Tap again to confirm", boostColor);
            else SetAction($"Grow now: {farm.GrowNowPrice(f)} petals", boostColor);
        }
    }

    void Update()
    {
        // Po 3 sekundach bez drugiego kliknięcia wracamy do zwykłego napisu.
        if (confirmUntil > 0 && Time.unscaledTime >= confirmUntil) { confirmUntil = 0; Refresh(); }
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
            flowerImage.sprite = f.growthStages[stage];
            flowerImage.color = dead ? Color.gray : Color.white;
            flowerImage.rectTransform.localScale = Vector3.one;
        }
        else
        {
            flowerImage.sprite = placeholderSprite;
            flowerImage.color = dead ? new Color(0.4f, 0.3f, 0.2f) : f.color;
            flowerImage.rectTransform.localScale = Vector3.one * (0.3f + 0.175f * stage);
        }
    }

    void OnAction()
    {
        var farm = FarmManager.Instance;
        var p = farm.Data.plots[index];
        if (p.IsEmpty) ui.OpenSeedPicker(index);
        else if (p.dead) farm.ClearPlot(index);
        else if (farm.IsBloomed(p)) farm.Harvest(index);
        else if (farm.CanGrowNow(p))
        {
            if (Time.unscaledTime < confirmUntil) { confirmUntil = 0; farm.GrowNow(index); }
            else { confirmUntil = Time.unscaledTime + 3f; Refresh(); }
        }
        else ui.OpenWaterGame(index);
    }
}
