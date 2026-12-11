using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

// Wyprawy: gracz naprawdę chodzi (GPS), a co kawałek drogi ma szansę znaleźć nasiona kwiatka.
// Siedzi na GameManager obok FarmManager.
public class ExpeditionManager : MonoBehaviour
{
    public enum GpsState { Off, Starting, Running, Unavailable }

    public static ExpeditionManager Instance { get; private set; }

    [SerializeField] float goalMeters = 1000f;     // długość całej wyprawy
    [SerializeField] float searchEveryMeters = 150f; // co ile metrów szukamy kwiatka
    [Range(0, 1)] [SerializeField] float findChance = 0.7f;
    [SerializeField] int maxPerDay = 3;
    [SerializeField] int finishReward = 30;        // płatki za ukończenie wyprawy
    [SerializeField] float maxWalkSpeed = 4f;      // m/s; szybciej = jazda autem, nie liczymy

    public GpsState Gps { get; private set; } = GpsState.Off;
    public float GoalMeters => goalMeters;
    public float SearchEveryMeters => searchEveryMeters;

    FarmManager Farm => FarmManager.Instance;
    SaveData D => Farm.Data;

    bool hasFix;
    double lastLat, lastLon, lastTimestamp;

    public bool Active => D.expeditionActive;
    public float Meters => D.expeditionMeters;
    public IReadOnlyList<string> Finds => D.expeditionFinds;

    public int ExpeditionsLeftToday =>
        maxPerDay - (D.expeditionDay == GameClock.Today ? D.expeditionsToday : 0);

    void Awake() => Instance = this;

    void Start()
    {
        if (Active) StartCoroutine(StartGps());
    }

    // ---------------- WYPRAWA ----------------

    public void StartExpedition()
    {
        if (Active) return;
        if (ExpeditionsLeftToday <= 0) { Farm.Message("No more expeditions today - come back tomorrow!"); return; }

        if (D.expeditionDay != GameClock.Today) { D.expeditionDay = GameClock.Today; D.expeditionsToday = 0; }
        D.expeditionsToday++;
        D.expeditionActive = true;
        D.expeditionMeters = 0;
        D.expeditionNextFind = searchEveryMeters;
        D.expeditionFinds.Clear();

        StartCoroutine(StartGps());
        Farm.Message("Expedition started! Go for a walk to find flowers.");
        Farm.Changed();
        Farm.Save();
    }

    public void StopExpedition()
    {
        if (!Active) return;
        Finish(false);
    }

    public void AddDistance(float meters)
    {
        if (!Active || meters <= 0) return;
        D.expeditionMeters += meters;

        while (D.expeditionMeters >= D.expeditionNextFind && D.expeditionNextFind <= goalMeters)
        {
            Search();
            D.expeditionNextFind += searchEveryMeters;
        }

        if (D.expeditionMeters >= goalMeters) Finish(true);
        else Farm.Changed();
    }

    void Search()
    {
        if (Random.value <= findChance) FindFlower();
        else Farm.Message("You searched the area, but found nothing this time...");
    }

    void FindFlower()
    {
        var f = PickFlower();
        if (f == null) return;
        Farm.AddItem(f.id, ItemType.Nasiono, 1);
        D.expeditionFinds.Add(f.id);
        Farm.Message($"You found {f.displayName} seeds! ({RarityName(f.rarity)})");
    }

    void Finish(bool completed)
    {
        if (completed)
        {
            FindFlower();   // na mecie zawsze coś znajdziesz
            Farm.AddPetals(finishReward);
            Farm.Message($"Expedition complete! +{finishReward} petals, {D.expeditionFinds.Count} finds");
        }
        else
        {
            Farm.Message($"Expedition ended. You walked {Mathf.RoundToInt(D.expeditionMeters)} m.");
        }

        D.expeditionActive = false;
        StopGps();
        Farm.Changed();
        Farm.Save();
    }

    // Losujemy najpierw rzadkość (60% pospolity, 30% rzadki, 10% bardzo rzadki), potem gatunek.
    FlowerData PickFlower()
    {
        var all = Farm.Database.flowers;
        if (all.Count == 0) return null;

        float roll = Random.value;
        var rarity = roll < 0.6f ? FlowerRarity.Pospolity : roll < 0.9f ? FlowerRarity.Rzadki : FlowerRarity.BardzoRzadki;
        var pool = all.FindAll(f => f != null && f.rarity == rarity);
        if (pool.Count == 0) pool = all.FindAll(f => f != null);
        return pool[Random.Range(0, pool.Count)];
    }

    public static string RarityName(FlowerRarity r) =>
        r == FlowerRarity.Pospolity ? "Common" : r == FlowerRarity.Rzadki ? "Rare" : "Very rare";

    // Przycisk testowy - w edytorze nie ma GPS, więc "chodzimy" przyciskiem.
    public void DebugWalk(float meters) => AddDistance(meters);

    // ---------------- GPS ----------------

    IEnumerator StartGps()
    {
        if (Gps == GpsState.Running || Gps == GpsState.Starting) yield break;
        Gps = GpsState.Starting;
        hasFix = false;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            float wait = 20f;
            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) && wait > 0)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }
        }
#endif

        if (!TryStartLocation())
        {
            Gps = GpsState.Unavailable;
            if (!Application.isEditor) Farm.Message("Turn on location (GPS) to count your steps.");
            Farm.Changed();
            yield break;
        }

        float timeout = 20f;
        while (Input.location.status == LocationServiceStatus.Initializing && timeout > 0)
        {
            timeout -= 1f;
            yield return new WaitForSecondsRealtime(1f);
        }

        Gps = Input.location.status == LocationServiceStatus.Running ? GpsState.Running : GpsState.Unavailable;
        Farm.Changed();
    }

    bool TryStartLocation()
    {
        try
        {
            if (!Input.location.isEnabledByUser) return false;
            Input.location.Start(5f, 5f);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Location service unavailable: " + e.Message);
            return false;
        }
    }

    void StopGps()
    {
        try
        {
            if (Input.location.status != LocationServiceStatus.Stopped) Input.location.Stop();
        }
        catch (System.Exception) { }
        Gps = GpsState.Off;
    }

    void Update()
    {
        if (!Active || Gps != GpsState.Running) return;

        var p = Input.location.lastData;
        if (p.timestamp == lastTimestamp) return;
        if (p.horizontalAccuracy > 40f) return;   // za słaby sygnał

        if (!hasFix)
        {
            hasFix = true;
            Remember(p);
            return;
        }

        float meters = Distance(lastLat, lastLon, p.latitude, p.longitude);
        double seconds = p.timestamp - lastTimestamp;
        if (meters < 8f) return;                   // szum GPS - czekamy na większy ruch

        float speed = seconds > 0 ? (float)(meters / seconds) : 999f;
        if (speed <= maxWalkSpeed) AddDistance(meters);
        Remember(p);
    }

    void Remember(LocationInfo p)
    {
        lastLat = p.latitude;
        lastLon = p.longitude;
        lastTimestamp = p.timestamp;
    }

    // Odległość w metrach między dwoma punktami na Ziemi (wzór haversine).
    static float Distance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        double dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        double dLon = (lon2 - lon1) * Mathf.Deg2Rad;
        double a = System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
                   System.Math.Cos(lat1 * Mathf.Deg2Rad) * System.Math.Cos(lat2 * Mathf.Deg2Rad) *
                   System.Math.Sin(dLon / 2) * System.Math.Sin(dLon / 2);
        return (float)(R * 2 * System.Math.Atan2(System.Math.Sqrt(a), System.Math.Sqrt(1 - a)));
    }

    void OnApplicationPause(bool paused)
    {
        // Po powrocie do gry wznawiamy GPS (system mógł go wyłączyć).
        if (!paused && Active && Gps != GpsState.Running) StartCoroutine(StartGps());
    }
}
