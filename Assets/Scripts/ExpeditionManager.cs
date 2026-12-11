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

    [SerializeField] float searchEveryMeters = 200f; // co ile metrów szukamy kwiatka
    [Range(0, 1)] [SerializeField] float findChance = 0.4f;
    [Range(0, 1)] [SerializeField] float charmFindBonus = 0.25f; // dodatkowa szansa z Lucky Charm
    [SerializeField] int maxPerDay = 5;
    [SerializeField] int kmReward = 10;            // płatki za każdy przebyty kilometr
    [SerializeField] float maxWalkSpeed = 4f;      // m/s; szybciej = jazda autem, nie liczymy

    public GpsState Gps { get; private set; } = GpsState.Off;
    public float SearchEveryMeters => searchEveryMeters;
    // Pasek postępu pokazuje drogę do następnego pełnego kilometra.
    public float NextKmMeters => (D.expeditionKm + 1) * 1000f;
    public bool CharmActive => D.expeditionCharm;
    public bool CharmReady => D.luckyCharmReady;

    FarmManager Farm => FarmManager.Instance;
    SaveData D => Farm.Data;

    bool hasFix;
    double lastLat, lastLon, lastTimestamp;

    public bool Active => D.expeditionActive;
    public float Meters => D.expeditionMeters;
    public IReadOnlyList<string> Finds => D.expeditionFinds;

    public int ExpeditionsLeftToday =>
        maxPerDay - (D.expeditionDay == GameClock.Today ? D.expeditionsToday : 0);

    // Im dłużej idziesz, tym rzadsze kwiaty: 0 = do 1 km, 1 = do 3 km, 2 = dalej.
    public int Tier
    {
        get
        {
            int t = D.expeditionMeters < 1000 ? 0 : D.expeditionMeters < 3000 ? 1 : 2;
            if (D.expeditionCharm) t++;
            return Mathf.Min(t, 2);
        }
    }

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
        D.expeditionKm = 0;
        D.expeditionNextFind = searchEveryMeters;
        D.expeditionFinds.Clear();
        D.expeditionCharm = D.luckyCharmReady;
        D.luckyCharmReady = false;

        StartCoroutine(StartGps());
        Farm.Message(D.expeditionCharm
            ? "Expedition started with a Lucky Charm! Rare flowers are easier to find."
            : "Expedition started! The longer you walk, the rarer the flowers.");
        Farm.Changed();
        Farm.Save();
    }

    public void StopExpedition()
    {
        if (!Active) return;
        Farm.Message($"Expedition ended: {Mathf.RoundToInt(D.expeditionMeters)} m walked, {D.expeditionFinds.Count} seeds found.");
        D.expeditionActive = false;
        D.expeditionCharm = false;
        StopGps();
        Farm.Changed();
        Farm.Save();
    }

    // Lucky Charm kupiony w sklepie: działa na trwającą wyprawę albo na następną.
    public bool ActivateCharm()
    {
        if (D.expeditionCharm || D.luckyCharmReady) { Farm.Message("You already have an active Lucky Charm."); return false; }
        if (Active) { D.expeditionCharm = true; Farm.Message("Lucky Charm active for this expedition!"); }
        else { D.luckyCharmReady = true; Farm.Message("Lucky Charm ready - it will work on your next expedition!"); }
        return true;
    }

    public void AddDistance(float meters)
    {
        if (!Active || meters <= 0) return;
        int tierBefore = Tier;
        D.expeditionMeters += meters;

        while (D.expeditionMeters >= D.expeditionNextFind)
        {
            Search();
            D.expeditionNextFind += searchEveryMeters;
        }

        while (D.expeditionMeters >= (D.expeditionKm + 1) * 1000f)
        {
            D.expeditionKm++;
            Farm.AddPetals(kmReward);
            Farm.Message($"{D.expeditionKm} km walked! +{kmReward} petals");
        }

        if (Tier > tierBefore)
            Farm.Message(Tier == 2 ? "You reached the wild lands - very rare flowers appear more often!"
                                   : "You are far from home - rare flowers appear more often!");
        Farm.Changed();
        Farm.Save();
    }

    void Search()
    {
        float chance = findChance + (D.expeditionCharm ? charmFindBonus : 0f);
        if (Random.value > chance) return;   // nic nie znaleziono - bez komunikatu, żeby nie spamować

        var f = PickFlower(Tier);
        if (f == null) return;
        Farm.AddItem(f.id, ItemType.Nasiono, 1);
        D.expeditionFinds.Add(f.id);
        Farm.Message($"You found {f.displayName} seeds! ({RarityName(f.rarity)})");
    }

    // Szanse na rzadkość zależą od poziomu (tier): pospolity / rzadki / bardzo rzadki.
    static readonly float[][] RarityOdds =
    {
        new[] { 0.75f, 0.22f, 0.03f },
        new[] { 0.60f, 0.32f, 0.08f },
        new[] { 0.45f, 0.40f, 0.15f },
    };

    public FlowerData PickFlower(int tier)
    {
        var all = Farm.Database.flowers;
        if (all.Count == 0) return null;

        var odds = RarityOdds[Mathf.Clamp(tier, 0, 2)];
        float roll = Random.value;
        var rarity = roll < odds[0] ? FlowerRarity.Pospolity
                   : roll < odds[0] + odds[1] ? FlowerRarity.Rzadki
                   : FlowerRarity.BardzoRzadki;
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
