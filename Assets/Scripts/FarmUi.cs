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

    [Header("Komunikaty")]
    [SerializeField] GameObject toastPanel;
    [SerializeField] TMP_Text toastText;
    [SerializeField] float toastSeconds = 3f;

    [Header("Testy (widoczne tylko w edytorze)")]
    [SerializeField] Button nextDayButton;
    [SerializeField] Button resetButton;

    readonly List<PlotView> plotViews = new List<PlotView>();
    float toastTimer;
    FarmManager farm;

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
    }

    void OnDestroy()
    {
        if (farm == null) return;
        farm.OnChanged -= Refresh;
        farm.OnMessage -= ShowToast;
    }

    void Update()
    {
        if (toastTimer > 0)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0) toastPanel.SetActive(false);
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

        petalsText.text = $"{d.petals} petals";
        streakText.text = $"Streak: {farm.CurrentStreak} days";
        dateText.text = GameClock.Now.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        buyPlotText.text = $"Buy plot ({farm.NextPlotPrice} petals)";
    }

    public void OpenSeedPicker(int plotIndex) => seedPicker.Open(plotIndex);

    void ShowToast(string message)
    {
        toastText.text = message;
        toastPanel.SetActive(true);
        toastTimer = toastSeconds;
    }
}