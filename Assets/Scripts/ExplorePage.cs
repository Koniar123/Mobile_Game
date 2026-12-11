using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Zakładka "Explore": start/stop wyprawy, postęp drogi i znalezione kwiaty.
public class ExplorePage : MonoBehaviour
{
    [SerializeField] TMP_Text statusText;
    [SerializeField] TMP_Text distanceText;
    [SerializeField] RectTransform progressFill;
    [SerializeField] TMP_Text findsText;
    [SerializeField] TMP_Text gpsText;
    [SerializeField] Button startButton;
    [SerializeField] TMP_Text startButtonText;
    [SerializeField] Button stopButton;
    [SerializeField] Button testWalkButton;

    FarmManager farm;
    ExpeditionManager exp;

    void Awake()
    {
        startButton.onClick.AddListener(() => ExpeditionManager.Instance.StartExpedition());
        stopButton.onClick.AddListener(() => ExpeditionManager.Instance.StopExpedition());
        testWalkButton.onClick.AddListener(() => ExpeditionManager.Instance.DebugWalk(100f));
        testWalkButton.gameObject.SetActive(Application.isEditor || Debug.isDebugBuild);
    }

    void OnEnable()
    {
        farm = FarmManager.Instance;
        exp = ExpeditionManager.Instance;
        if (farm == null || exp == null) return;
        farm.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (farm != null) farm.OnChanged -= Refresh;
    }

    void Update()
    {
        // Stan GPS zmienia się sam z siebie, więc odświeżamy jego opis co klatkę.
        if (exp != null) gpsText.text = GpsLabel();
    }

    void Refresh()
    {
        if (farm == null || exp == null || farm.Data == null) return;

        bool active = exp.Active;
        float progress = Mathf.Clamp01(exp.Meters / exp.GoalMeters);
        progressFill.anchorMax = new Vector2(active ? progress : 0f, 1f);
        distanceText.text = active
            ? $"{Mathf.RoundToInt(exp.Meters)} / {Mathf.RoundToInt(exp.GoalMeters)} m"
            : $"0 / {Mathf.RoundToInt(exp.GoalMeters)} m";

        int left = exp.ExpeditionsLeftToday;
        if (active)
            statusText.text = $"Expedition in progress! Every {Mathf.RoundToInt(exp.SearchEveryMeters)} m you search for flowers.\n<color=#FFC93C>Keep the app open while you walk.</color>";
        else if (left > 0)
            statusText.text = $"Go for a real walk and find wild flower seeds.\nExpeditions left today: {left}";
        else
            statusText.text = "You are tired after today's walks.\nCome back tomorrow for new expeditions!";

        startButton.gameObject.SetActive(!active);
        startButton.interactable = left > 0;
        startButtonText.text = left > 0 ? "Start expedition" : "No expeditions left";
        stopButton.gameObject.SetActive(active);
        testWalkButton.interactable = active;

        var sb = new StringBuilder();
        if (exp.Finds.Count == 0) sb.Append(active ? "Nothing found yet..." : "Finds from your last expedition will show up here.");
        else
        {
            sb.Append(active ? "Found so far:" : "Last expedition finds:");
            foreach (var id in exp.Finds)
            {
                var f = farm.Database.Get(id);
                if (f != null) sb.Append($"\n- {f.displayName} seeds ({ExpeditionManager.RarityName(f.rarity)})");
            }
        }
        findsText.text = sb.ToString();
    }

    string GpsLabel()
    {
        if (!exp.Active) return "GPS is used only during an expedition.";
        switch (exp.Gps)
        {
            case ExpeditionManager.GpsState.Starting: return "GPS: searching for signal...";
            case ExpeditionManager.GpsState.Running: return "GPS: tracking your walk";
            case ExpeditionManager.GpsState.Unavailable:
                return Application.isEditor ? "GPS: not available in the editor (use the TEST button)" : "GPS: turn on location in your phone settings";
            default: return "GPS: off";
        }
    }
}
