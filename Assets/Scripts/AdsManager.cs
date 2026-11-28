using Unity.Services.LevelPlay;
using UnityEngine;

// Reklamy z nagrodą (Unity LevelPlay): "Watch ad: +20 petals", maksymalnie kilka razy dziennie.
// Siedzi na GameManager. Przycisk w sklepie woła WatchAdForPetals().
//  - W edytorze LevelPlay pokazuje własną testową reklamę (działa z każdym kluczem).
//  - Na telefonie potrzebny jest prawdziwy App Key i Ad Unit ID z panelu LevelPlay.
public class AdsManager : MonoBehaviour
{
    [SerializeField] string appKey = "29ff475cd";
    [Tooltip("Ad Unit ID reklamy typu Rewarded z panelu LevelPlay")]
    [SerializeField] string rewardedAdUnitId = "sa44se3gxpix0os1";
    [SerializeField] int rewardPetals = 20;
    [SerializeField] int maxAdsPerDay = 5;

    LevelPlayRewardedAd rewardedAd;

    FarmManager Farm => FarmManager.Instance;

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
        rewardedAd.OnAdClosed += info => rewardedAd.LoadAd();                // od razu ładujemy następną
        rewardedAd.OnAdLoadFailed += error => Invoke(nameof(LoadAgain), 15f); // spróbujemy za chwilę
        rewardedAd.OnAdDisplayFailed += (info, error) =>
        {
            Farm.Message("The ad couldn't be shown. Try again later.");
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

    // Podpinane pod On Click przycisku "Watch ad".
    public void WatchAdForPetals()
    {
        if (AdsLeftToday <= 0) { Farm.Message("No more ads today. Come back tomorrow!"); return; }
        if (rewardedAd == null || !rewardedAd.IsAdReady()) { Farm.Message("No ad available right now. Try again in a moment."); return; }
        rewardedAd.ShowAd();
    }

    void GiveReward()
    {
        var d = Farm.Data;
        if (d.adsDay != GameClock.Today) { d.adsDay = GameClock.Today; d.adsWatched = 0; }
        d.adsWatched++;
        Farm.AddPetals(rewardPetals);
        Farm.Save();
        Farm.Message($"+{rewardPetals} petals for watching! ({AdsLeftToday} ads left today)");
    }

    void OnDestroy() => rewardedAd?.DestroyAd();
}
