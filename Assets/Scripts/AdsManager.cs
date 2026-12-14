using System;
using Unity.Services.LevelPlay;
using UnityEngine;

// Reklamy z nagrodą (Unity LevelPlay). Gracz zawsze sam decyduje, czy chce obejrzeć reklamę.
// Nagrody: darmowe nasiono (przycisk w sklepie), podwojenie zbioru, uratowanie rośliny, naprawa serii.
// Siedzi na GameManager.
//  - W edytorze LevelPlay pokazuje własną testową reklamę (działa z każdym kluczem).
//  - Na telefonie potrzebny jest prawdziwy App Key i Ad Unit ID z panelu LevelPlay.
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance { get; private set; }

    [SerializeField] string appKey = "29ff475cd";
    [Tooltip("Ad Unit ID reklamy typu Rewarded z panelu LevelPlay")]
    [SerializeField] string rewardedAdUnitId = "sa44se3gxpix0os1";
    [SerializeField] int maxAdsPerDay = 6;

    LevelPlayRewardedAd rewardedAd;
    Action pendingReward;   // co dać po obejrzeniu bieżącej reklamy

    FarmManager Farm => FarmManager.Instance;

    void Awake() => Instance = this;

    void Start()
    {
        // W edytorze LevelPlay i tak pokazuje testową reklamę, więc ID może być dowolne.
        if (string.IsNullOrEmpty(rewardedAdUnitId) && Application.isEditor) rewardedAdUnitId = "editor-test";
        if (string.IsNullOrEmpty(rewardedAdUnitId))
        {
            Debug.LogWarning("AdsManager: wpisz Rewarded Ad Unit ID w Inspectorze, inaczej reklamy nie zadziałają.");
            return;
        }

        if (Debug.isDebugBuild) LevelPlay.SetMetaData("is_test_suite", "enable");
        LevelPlay.OnInitSuccess += _ => CreateRewardedAd();
        LevelPlay.OnInitFailed += error => Debug.LogWarning("LevelPlay init failed: " + error.ErrorMessage);
        LevelPlay.Init(appKey);
    }

    void CreateRewardedAd()
    {
        rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);
        rewardedAd.OnAdRewarded += (info, reward) => GiveReward();
        // Uwaga: LevelPlay nie gwarantuje kolejności "rewarded" i "closed", więc tu NIE kasujemy nagrody.
        rewardedAd.OnAdClosed += info => rewardedAd.LoadAd();                       // od razu ładujemy następną
        rewardedAd.OnAdLoadFailed += error => Invoke(nameof(LoadAgain), 15f);           // spróbujemy za chwilę
        rewardedAd.OnAdDisplayFailed += (info, error) =>
        {
            pendingReward = null;
            Farm.Message(L.T("The ad couldn't be shown. Try again later."));
            rewardedAd.LoadAd();
        };
        rewardedAd.LoadAd();
    }

    void LoadAgain() => rewardedAd?.LoadAd();

    public int AdsLeftToday
    {
        get
        {
            var d = Farm.Data;
            return d.adsDay == GameClock.Today ? Mathf.Max(0, maxAdsPerDay - d.adsWatched) : maxAdsPerDay;
        }
    }

    // Czy można teraz zaproponować reklamę (jest gotowa i nie skończył się dzienny limit).
    public bool CanShowAd => AdsLeftToday > 0 && rewardedAd != null && rewardedAd.IsAdReady();

    // Pokazuje reklamę, a po jej obejrzeniu wywołuje onReward.
    public void ShowRewarded(Action onReward)
    {
        if (AdsLeftToday <= 0) { Farm.Message(L.T("No more ads today. Come back tomorrow!")); return; }
        if (rewardedAd == null || !rewardedAd.IsAdReady()) { Farm.Message(L.T("No ad available right now. Try again in a moment.")); return; }
        pendingReward = onReward;
        rewardedAd.ShowAd();
    }

    // Podpinane pod On Click przycisku "Watch ad" w sklepie: darmowe nasiono.
    public void WatchAdForPetals() => ShowRewarded(GiveSeed);

    void GiveReward()
    {
        var d = Farm.Data;
        if (d.adsDay != GameClock.Today) { d.adsDay = GameClock.Today; d.adsWatched = 0; }
        d.adsWatched++;
        Analytics.Event("ad_rewarded", "today", d.adsWatched);
        var reward = pendingReward;
        pendingReward = null;
        reward?.Invoke();
        Farm.Save();
        Farm.Changed();
    }

    void GiveSeed()
    {
        // Płatki są tylko z plonów - reklama daje losowe nasiono.
        var seed = ExpeditionManager.Instance != null ? ExpeditionManager.Instance.PickFlower(0) : null;
        if (seed != null)
        {
            Farm.AddItem(seed.id, ItemType.Nasiono, 1);
            GameFeel.Play(Sfx.Seed, true);
        }
        Farm.Message(seed != null
            ? L.F("Free seed: {0}! ({1} ads left today)", L.Name(seed), AdsLeftToday)
            : L.F("Thanks for watching! ({0} ads left today)", AdsLeftToday));
    }

    void OnDestroy() => rewardedAd?.DestroyAd();
}
