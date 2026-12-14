using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

// Wyprawy: gracz naprawdę chodzi, a co kawałek drogi ma szansę znaleźć nasiona kwiatka.
// Drogę liczymy krokomierzem telefonu (działa też z ekranem wyłączonym i telefonem w kieszeni),
// a gdy telefon go nie ma - przez GPS (wtedy aplikacja musi być otwarta).
// Siedzi na GameManager obok FarmManager.
public class ExpeditionManager : MonoBehaviour
{
    public enum GpsState { Off, Starting, Running, Unavailable }

    public static ExpeditionManager Instance { get; private set; }

    [SerializeField] float searchEveryMeters = 200f; // co ile metrów szukamy kwiatka
    [Range(0, 1)] [SerializeField] float findChance = 0.4f;
    [Range(0, 1)] [SerializeField] float charmFindBonus = 0.25f; // dodatkowa szansa z Lucky Charm
    [SerializeField] float maxWalkSpeed = 4f;      // m/s; szybciej = jazda autem, nie liczymy
    [SerializeField] float stepLength = 0.7f;      // ile metrów to jeden krok
    [SerializeField] float maxStepsPerSecond = 3.5f; // więcej = potrząsanie telefonem, nie liczymy

    const string ActivityPermission = "android.permission.ACTIVITY_RECOGNITION";

    public GpsState Gps { get; private set; } = GpsState.Off;
    public bool UsingSteps { get; private set; }   // true = drogę liczy krokomierz
    public float SearchEveryMeters => Upgrades.SearchMeters(searchEveryMeters);   // Explorer Boots skracają dystans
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

    // Bardzo rzadkie znalezisko - UI pokazuje okienko z możliwością pochwalenia się.
    public static event System.Action<FlowerData> OnRareFind;

    void Start()
    {
        if (!Active) return;
        if (D.expeditionStartDay != GameClock.Today) StartCoroutine(EndStaleExpedition());
        else StartCoroutine(StartTracking());
    }

    // Wyprawa trwa najwyżej do końca dnia. Inaczej wystarczyłoby jej nie wyłączać
    // i stale mieć najrzadsze kwiaty. Kroki zrobione w kieszeni najpierw doliczamy.
    IEnumerator EndStaleExpedition()
    {
        yield return StartCoroutine(StartTracking());
        if (UsingSteps)
        {
            float wait = 3f;
            while (wait > 0 && D.expeditionLastSteps < 0) { nextStepRead = 0; ReadSteps(); wait -= 0.5f; yield return new WaitForSecondsRealtime(0.5f); }
            nextStepRead = 0;
            ReadSteps();
        }
        StopExpedition();
    }

    // ---------------- WYPRAWA ----------------

    public void StartExpedition()
    {
        if (Active) return;

        D.expeditionActive = true;
        D.expeditionMeters = 0;
        D.expeditionKm = 0;
        D.expeditionNextFind = SearchEveryMeters;
        D.expeditionFinds.Clear();
        D.expeditionCharm = D.luckyCharmReady;
        D.luckyCharmReady = false;
        D.expeditionLastSteps = -1;
        D.expeditionStartDay = GameClock.Today;

        StartCoroutine(StartTracking());
        Farm.Message(D.expeditionCharm
            ? L.T("Expedition started with a Lucky Charm! Rare flowers are easier to find.")
            : L.T("Expedition started! The longer you walk, the rarer the flowers."));
        Farm.Changed();
        Farm.Save();
    }

    public void StopExpedition()
    {
        if (!Active) return;
        Farm.Message(L.F("Expedition ended: {0} m walked, seeds found: {1}.", Mathf.RoundToInt(D.expeditionMeters), D.expeditionFinds.Count));
        Analytics.Event("expedition_end", "meters", Mathf.RoundToInt(D.expeditionMeters), "finds", D.expeditionFinds.Count,
                        "steps", UsingSteps ? 1 : 0);
        D.expeditionActive = false;
        D.expeditionCharm = false;
        D.expeditionLastSteps = -1;
        StopGps();
        StopSteps();
        Farm.Changed();
        Farm.Save();
    }

    // Lucky Charm kupiony w sklepie: działa na trwającą wyprawę albo na następną.
    public bool ActivateCharm()
    {
        if (D.expeditionCharm || D.luckyCharmReady) { Farm.Message(L.T("You already have an active Lucky Charm.")); return false; }
        if (Active) { D.expeditionCharm = true; Farm.Message(L.T("Lucky Charm active for this expedition!")); }
        else { D.luckyCharmReady = true; Farm.Message(L.T("Lucky Charm ready - it will work on your next expedition!")); }
        return true;
    }

    // ---------------- DZIENNY CEL SPACERU ----------------

    // Dzienny cel: ok. 2800 kroków, a w dzień "mało energii" tylko 500 m - mały cel lepszy niż żaden.
    public static float DailyGoalMeters => SelfCare.LowEnergyToday ? 500f : 2000f;

    public float WalkedToday => D.walkDay == GameClock.Today ? D.walkMetersToday : 0f;
    public bool GoalClaimedToday => D.walkDay == GameClock.Today && D.walkGoalClaimed;

    void CountDailyWalk(float meters)
    {
        if (D.walkDay != GameClock.Today)
        {
            D.walkDay = GameClock.Today;
            D.walkMetersToday = 0;
            D.walkGoalClaimed = false;
        }
        D.walkMetersToday += meters;
        if (D.walkGoalClaimed || D.walkMetersToday < DailyGoalMeters) return;

        // Cel osiągnięty: 2 nasiona, w tym jedno z wyższej półki.
        D.walkGoalClaimed = true;
        var names = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            var f = PickFlower(i == 0 ? 1 : 0);
            if (f == null) continue;
            Farm.AddItem(f.id, ItemType.Nasiono, 1);
            names.Add(L.Name(f));
        }
        GameFeel.Play(Sfx.LevelUp, true);
        Farm.Message(L.F("Daily walk goal reached! Gift: {0} seeds", string.Join(", ", names)));
    }

    // Dzienny limit drogi, która daje nagrody (~21 tys. kroków). Zdrowy rozsądek i ochrona przed oszukiwaniem
    // (np. telefon przyczepiony do psa albo do wiatraka). Powyżej limitu kroki się liczą, ale bez nagród.
    public const float DailyCapMeters = 15000f;

    public void AddDistance(float meters)
    {
        if (!Active || meters <= 0) return;
        float room = DailyCapMeters - WalkedToday;
        if (room <= 0)
        {
            if (D.stepCapDay != GameClock.Today)
            {
                D.stepCapDay = GameClock.Today;
                Farm.Message(L.T("Wow, you walked 15 km today! Rewards are back tomorrow - rest is good for you too."));
            }
            return;
        }
        meters = Mathf.Min(meters, room);
        int tierBefore = Tier;
        D.expeditionMeters += meters;
        D.totalMeters += meters;
        CountDailyWalk(meters);

        while (D.expeditionMeters >= D.expeditionNextFind)
        {
            Search();
            D.expeditionNextFind += SearchEveryMeters;
        }

        while (D.expeditionMeters >= (D.expeditionKm + 1) * 1000f)
        {
            D.expeditionKm++;
            Farm.Message(L.F("{0} km walked! Keep going for rarer flowers.", D.expeditionKm));
            Chests.Give(1, L.T("+1 garden chest for every kilometre!"));
        }

        if (Tier > tierBefore)
            Farm.Message(Tier == 2 ? L.T("You reached the wild lands - very rare flowers appear more often!")
                                   : L.T("You are far from home - rare flowers appear more often!"));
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
        GameFeel.Play(Sfx.Seed, true);
        Farm.Message(L.F("You found {0} seeds! ({1})", L.Name(f), L.Rarity(f.rarity)));
        if (f.rarity == FlowerRarity.BardzoRzadki) OnRareFind?.Invoke(f);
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
        // Kwiaty sezonowe tylko w swojej porze roku.
        var now = GameClock.Now;
        var pool = all.FindAll(f => f != null && f.rarity == rarity && f.InSeason(now));
        if (pool.Count == 0) pool = all.FindAll(f => f != null && f.InSeason(now));
        if (pool.Count == 0) pool = all.FindAll(f => f != null);
        return pool[Random.Range(0, pool.Count)];
    }

    public static string RarityName(FlowerRarity r) => L.Rarity(r);

    // Przycisk testowy - w edytorze nie ma GPS, więc "chodzimy" przyciskiem.
    public void DebugWalk(float meters) => AddDistance(meters);

    // ---------------- ŚLEDZENIE DROGI ----------------

    // Najpierw krokomierz (oszczędza baterię i działa w kieszeni), a jak go nie ma - GPS.
    IEnumerator StartTracking()
    {
        yield return StartCoroutine(StartSteps());
        if (!UsingSteps) yield return StartCoroutine(StartGps());
        Farm.Changed();
    }

    // ---------------- KROKOMIERZ ----------------

    IEnumerator StartSteps()
    {
        if (UsingSteps) yield break;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(ActivityPermission))
        {
            bool answered = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => answered = true;
            callbacks.PermissionDenied += _ => answered = true;
            Permission.RequestUserPermission(ActivityPermission, callbacks);
            float wait = 20f;
            while (!answered && wait > 0)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (!Permission.HasUserAuthorizedPermission(ActivityPermission)) yield break;
        }
#endif

        StepCounter counter = null;
        try
        {
            counter = StepCounter.current;
            if (counter != null && !counter.enabled) InputSystem.EnableDevice(counter);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Step counter unavailable: " + e.Message);
            counter = null;
        }
        if (counter == null || !counter.enabled) yield break;

        UsingSteps = true;
    }

    void StopSteps()
    {
        UsingSteps = false;
    }

    float nextStepRead;

    void ReadSteps()
    {
        // Czytamy co 2 s - częściej nie ma sensu, a każdy odczyt zapisuje grę.
        if (Time.unscaledTime < nextStepRead) return;
        nextStepRead = Time.unscaledTime + 2f;

        var counter = StepCounter.current;
        if (counter == null) return;
        int steps = counter.stepCounter.ReadValue();   // kroki od włączenia telefonu
        if (steps <= 0) return;                          // czujnik jeszcze nic nie podał

        long now = System.DateTime.UtcNow.Ticks;
        if (D.expeditionLastSteps < 0 || steps < D.expeditionLastSteps)
        {
            // Początek wyprawy albo telefon był zrestartowany - zaczynamy liczyć od teraz.
            D.expeditionLastSteps = steps;
            D.expeditionLastStepsTicks = now;
            return;
        }

        int delta = steps - D.expeditionLastSteps;
        if (delta <= 0) return;

        // Ochrona przed potrząsaniem telefonem: nie więcej kroków, niż da się zrobić w tym czasie.
        double seconds = System.Math.Max(0, (now - D.expeditionLastStepsTicks) / (double)System.TimeSpan.TicksPerSecond);
        int allowed = (int)(seconds * maxStepsPerSecond) + 10;
        D.expeditionLastSteps = steps;
        D.expeditionLastStepsTicks = now;
        AddDistance(Mathf.Min(delta, allowed) * stepLength);
    }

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
            if (!Application.isEditor) Farm.Message(L.T("Turn on location (GPS) to count your steps."));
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
        // W trybie GPS ekran nie może zgasnąć, bo wtedy GPS przestaje liczyć drogę.
        int sleep = Active && !UsingSteps ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        if (Screen.sleepTimeout != sleep) Screen.sleepTimeout = sleep;

        if (!Active) return;
        // Wyprawa z wczoraj (gra była otwarta przez północ) - kończymy ją.
        if (D.expeditionStartDay != GameClock.Today && !ending) { ending = true; StartCoroutine(EndToday()); return; }
        if (UsingSteps) { ReadSteps(); return; }
        if (Gps != GpsState.Running) return;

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

    bool ending;

    IEnumerator EndToday()
    {
        yield return StartCoroutine(EndStaleExpedition());
        ending = false;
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
        if (!paused) nextStepRead = 0;   // po powrocie od razu doliczamy kroki zrobione w kieszeni
        if (!paused && Active && !UsingSteps && Gps != GpsState.Running) StartCoroutine(StartTracking());
    }
}
