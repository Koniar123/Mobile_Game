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
        // Napis o krokomierzu jest też przyciskiem "włącz liczenie kroków w tle".
        gpsText.raycastTarget = true;
        var trackButton = gpsText.gameObject.AddComponent<Button>();
        trackButton.transition = Selectable.Transition.None;
        trackButton.onClick.AddListener(() =>
        {
            var e = ExpeditionManager.Instance;
            if (e != null && !e.Active && !e.WalkTracking) e.EnableWalkTracking();
        });
        // Opis wyprawy bywa długi (cel dzienny, kwiaty sezonowe) - zmniejsza się, zamiast wychodzić poza kartę.
        foreach (var t in new[] { statusText, findsText })
        {
            float size = t.fontSize;
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Min(22, size);
        }
    }

    void OnEnable()
    {
        farm = FarmManager.Instance;
        exp = ExpeditionManager.Instance;
        if (farm == null || exp == null) return;
        farm.OnChanged += Refresh;
        L.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (farm != null) farm.OnChanged -= Refresh;
        L.OnChanged -= Refresh;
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
        // Bez wyprawy pasek pokazuje dzisiejszy spacer względem celu dziennego.
        if (!active) progress = Mathf.Clamp01(exp.WalkedToday / ExpeditionManager.DailyGoalMeters);
        progressFill.anchorMax = new Vector2(progress, 1f);
        distanceText.text = active
            ? L.F("{0} m walked", Mathf.RoundToInt(exp.Meters))
            : L.F("{0} m today", Mathf.RoundToInt(exp.WalkedToday));

        string[] zones =
        {
            L.T("Near home: mostly common flowers"),
            L.T("Far away: more rare flowers!"),
            L.T("Wild lands: very rare flowers!"),
        };
        string charm = exp.CharmActive ? $"\n<color={Theme.PurpleHex}>{L.T("Lucky Charm active!")}</color>"
                     : exp.CharmReady ? $"\n<color={Theme.PurpleHex}>{L.T("Lucky Charm ready for this expedition")}</color>" : "";
        if (active)
            statusText.text = $"{zones[exp.Tier]}{charm}\n<color={Theme.AccentHex}>" +
                (exp.UsingSteps ? L.T("You can lock your phone - your steps still count.") : L.T("Keep the app open while you walk.")) + "</color>";
        else
            statusText.text = L.T("Walk to find seeds. The longer you walk, the rarer the flowers (1 km, 3 km).") + "\n" +
                L.T("Chests for 1, 3 and 5 km every day!") + charm;

        // Dzienny cel spaceru.
        string goal = exp.GoalClaimedToday
            ? $"<color={Theme.GreenHex}>{L.T("Daily walk goal done - see you tomorrow!")}</color>"
            : L.F("Daily goal: {0} / {1} m - reward: 2 seeds", Mathf.RoundToInt(exp.WalkedToday), Mathf.RoundToInt(ExpeditionManager.DailyGoalMeters));
        statusText.text += "\n" + goal;

        // Kwiaty sezonowe dostępne teraz.
        var season = FlowerData.SeasonOf(GameClock.Now);
        var seasonal = farm.Database.flowers.FindAll(f => f != null && f.season == season);
        if (seasonal.Count > 0)
        {
            var names = seasonal.ConvertAll(f => L.Name(f));
            statusText.text += "\n" + L.F("{0} flowers to find now: {1}", L.Season(season), string.Join(", ", names));
        }

        startButton.gameObject.SetActive(!active);
        startButtonText.text = L.T("Start expedition");
        stopButton.gameObject.SetActive(active);
        testWalkButton.interactable = active;

        var sb = new StringBuilder();
        if (exp.Finds.Count == 0) sb.Append(active ? L.T("Nothing found yet... keep walking!") : L.T("Finds from your last expedition will show up here."));
        else
        {
            sb.Append(active ? L.F("Found so far ({0}):", exp.Finds.Count) : L.F("Last expedition finds ({0}):", exp.Finds.Count));
            foreach (var f in farm.Database.flowers)
            {
                if (f == null) continue;
                int count = 0;
                foreach (var id in exp.Finds) if (id == f.id) count++;
                if (count > 0) sb.Append($"\n- {L.Name(f)} x{count} ({L.Rarity(f.rarity)})");
            }
        }
        findsText.text = sb.ToString();
    }

    string GpsLabel()
    {
        if (!exp.Active)
            return exp.WalkTracking
                ? L.T("Steps count all day. An expedition adds GPS and Lucky Charm.")
                : $"<u>{L.T("Tap here to count your steps all day")}</u>";
        if (exp.UsingSteps) return L.T("Step counter: counting your steps");
        switch (exp.Gps)
        {
            case ExpeditionManager.GpsState.Starting: return L.T("GPS: searching for signal...");
            case ExpeditionManager.GpsState.Running: return L.T("GPS: tracking your walk");
            case ExpeditionManager.GpsState.Unavailable:
                return Application.isEditor ? L.T("GPS: not available in the editor (use the TEST button)") : L.T("GPS: turn on location in your phone settings");
            default: return L.T("GPS: off");
        }
    }
}
