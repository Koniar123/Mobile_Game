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

    void Start()
    {
        farm = FarmManager.Instance;
        farm.OnChanged += Refresh;
        farm.OnMessage += ShowToast;

        buyPlotButton.onClick.AddListener(farm.BuyPlot);
        nextDayButton.onClick.AddListener(farm.DebugNextDay);
        resetButton.onClick.AddListener(farm.DebugResetGame);

        bool testMode = Application.isEditor || Debug.isDebugBuild;
        nextDayButton.gameObject.SetActive(testMode);
        resetButton.gameObject.SetActive(testMode);

        toastPanel.SetActive(false);
        seedPicker.Close();
        Refresh();
        ShowStartTips();
    }

    // Przy pierwszym uruchomieniu krótki samouczek, potem codziennie podpowiedź z rynku.
    void ShowStartTips()
    {
        var d = farm.Data;
        if (!d.tipsShown)
        {
            ShowToast("Welcome to your Flower Farm!");
            ShowToast("Tap Plant on an empty plot to sow seeds.");
            ShowToast("Water every day - flowers grow only on watered days.");
            ShowToast("Seeds are found on walks - go on an expedition!");
            ShowToast("Sell your harvest at the Market - that's how you earn petals!");
            d.tipsShown = true;
            farm.Save();
        }
        else if (farm.DemandFlower != null)
        {
            ShowToast($"Today's market demand: {farm.DemandFlower.displayName} (2x price)");
        }
    }

    void OnDestroy()
    {
        if (farm == null) return;
        farm.OnChanged -= Refresh;
        farm.OnMessage -= ShowToast;
    }

    void Update()
    {
        AnimatePetals();

        if (toastTimer > 0)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0)
            {
                if (toastQueue.Count > 0) ShowNext();
                else toastPanel.SetActive(false);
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
        }
        foreach (var v in plotViews) v.Refresh();

        if (shownPetals < 0) { shownPetals = d.petals; petalsText.text = $"{d.petals} petals"; }
        streakText.text = $"Streak: {farm.CurrentStreak} days";
        dateText.text = GameClock.Now.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        buyPlotText.text = $"Buy plot ({farm.NextPlotPrice} petals)";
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
            petalsText.text = $"{Mathf.RoundToInt(shownPetals)} petals";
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
    }
}