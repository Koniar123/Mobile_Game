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
    [SerializeField] Button miniGameButton;     // "Bad weather?" - minigierka w domu
    [SerializeField] MiniGame miniGame;

    FarmManager farm;
    ExpeditionManager exp;

    void Awake()
    {
        startButton.onClick.AddListener(() => ExpeditionManager.Instance.StartExpedition());
        stopButton.onClick.AddListener(() => ExpeditionManager.Instance.StopExpedition());
        testWalkButton.onClick.AddListener(() => ExpeditionManager.Instance.DebugWalk(250f));
        testWalkButton.gameObject.SetActive(Application.isEditor || Debug.isDebugBuild);
        if (miniGameButton != null) miniGameButton.onClick.AddListener(() => miniGame.Open());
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
        float kmStart = exp.NextKmMeters - 1000f;
        float progress = Mathf.Clamp01((exp.Meters - kmStart) / 1000f);
        progressFill.anchorMax = new Vector2(active ? progress : 0f, 1f);
        distanceText.text = active
            ? $"{Mathf.RoundToInt(exp.Meters)} m walked"
            : "0 m";

        string[] zones = { "Near home: mostly common flowers", "Far away: more rare flowers!", "Wild lands: very rare flowers!" };
        string charm = exp.CharmActive ? "\n<color=#C77DFF>Lucky Charm active!</color>"
                     : exp.CharmReady ? "\n<color=#C77DFF>Lucky Charm ready for this expedition</color>" : "";
        if (active)
            statusText.text = $"{zones[exp.Tier]}{charm}\n<color=#FFC93C>" +
                (exp.UsingSteps ? "You can lock your phone - your steps still count." : "Keep the app open while you walk.") + "</color>";
        else
            statusText.text = $"Walk to find seeds. The longer you walk, the rarer the flowers (1 km, 3 km).{charm}";

        startButton.gameObject.SetActive(!active);
        startButtonText.text = "Start expedition";
        stopButton.gameObject.SetActive(active);
        testWalkButton.interactable = active;

        var sb = new StringBuilder();
        if (exp.Finds.Count == 0) sb.Append(active ? "Nothing found yet... keep walking!" : "Finds from your last expedition will show up here.");
        else
        {
            sb.Append(active ? $"Found so far ({exp.Finds.Count}):" : $"Last expedition finds ({exp.Finds.Count}):");
            foreach (var f in farm.Database.flowers)
            {
                if (f == null) continue;
                int count = 0;
                foreach (var id in exp.Finds) if (id == f.id) count++;
                if (count > 0) sb.Append($"\n- {f.displayName} x{count} ({ExpeditionManager.RarityName(f.rarity)})");
            }
        }
        findsText.text = sb.ToString();
    }

    string GpsLabel()
    {
        if (!exp.Active) return "Your steps are counted only during an expedition.";
        if (exp.UsingSteps) return "Step counter: counting your steps";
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
