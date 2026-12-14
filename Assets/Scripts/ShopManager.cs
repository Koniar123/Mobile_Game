using UnityEngine;

// Sklep: zakupy za prawdziwe pieniądze (paczki płatków) i za płatki (nasiona, zamrożenie serii).
// Siedzi na obiekcie GameManager. Przyciski wywołują te metody przez On Click / On Purchase.
public class ShopManager : MonoBehaviour
{
    [SerializeField] int streakFreezePrice = 25;
    [SerializeField] int luckyCharmPrice = 30;
    [SerializeField] int mysterySeedsPrice = 40;

    FarmManager Farm => FarmManager.Instance;

    // Wywoływane przez przycisk IAP PO udanym zakupie za prawdziwe pieniądze.
    public void GrantPetals(int amount)
    {
        Farm.AddPetals(amount);
        Farm.Save();
        GameFeel.Play(Sfx.Coin, true);
        Farm.Message(L.F("Thank you! +{0}", L.Petals(amount)));
    }

    public void BuyStreakFreeze()
    {
        if (!Farm.SpendPetals(streakFreezePrice)) return;
        Farm.Data.streakFreezes++;
        Farm.Save();
        Farm.Changed();
        Farm.Message(L.F("Streak freeze bought! You have {0}. It protects your streak and your plants for one missed day.", Farm.Data.streakFreezes));
    }

    // Lucky Charm: lepsze szanse na rzadkie kwiaty na całej wyprawie.
    public void BuyLuckyCharm()
    {
        var exp = ExpeditionManager.Instance;
        if (exp == null) return;
        if (exp.CharmActive || exp.CharmReady) { Farm.Message(L.T("You already have an active Lucky Charm.")); return; }
        if (!Farm.SpendPetals(luckyCharmPrice)) return;
        exp.ActivateCharm();
        Farm.Save();
        Farm.Changed();
    }

    // Mystery Seeds: 3 losowe nasiona z dużą szansą na rzadkie gatunki.
    public void BuyMysterySeeds()
    {
        var exp = ExpeditionManager.Instance;
        if (exp == null) return;
        if (!Farm.SpendPetals(mysterySeedsPrice)) return;

        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 3; i++)
        {
            var f = exp.PickFlower(2);
            if (f == null) continue;
            Farm.AddItem(f.id, ItemType.Nasiono, 1);
            names.Add(L.Name(f));
        }
        Farm.Save();
        GameFeel.Play(Sfx.Seed, true);
        Farm.Message(L.F("Mystery seeds: {0}!", string.Join(", ", names)));
    }

    // ---------------- PAKIET STARTOWY ----------------

    public const string StarterPackId = "starter_pack";
    public const int StarterPetals = 800;
    public const int StarterFreezes = 3, StarterSeeds = 3, StarterChests = 2;

    // Jednorazowa oferta: płatki, Lucky Charm, rzadkie nasiona i zamrożenia serii.
    public void GrantStarterPack()
    {
        var d = Farm.Data;
        if (d.starterPackBought) return;
        d.starterPackBought = true;
        Farm.AddPetals(StarterPetals);
        d.streakFreezes += StarterFreezes;
        d.chests += StarterChests;
        var exp = ExpeditionManager.Instance;
        if (exp != null)
        {
            if (!exp.CharmActive && !exp.CharmReady) exp.ActivateCharm();
            for (int i = 0; i < StarterSeeds; i++)
            {
                var f = exp.PickFlower(2);
                if (f != null) Farm.AddItem(f.id, ItemType.Nasiono, 1);
            }
        }
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(80);
        Farm.Message(L.T("Starter pack unlocked - have fun in your garden!"));
        Farm.Save();
        Farm.Changed();
        if (starterButton != null) Destroy(starterButton.gameObject);
    }

    // Wyraźny przycisk pakietu startowego w sklepie (znika po zakupie).
    UnityEngine.UI.Button starterButton;

    public void BuildStarterButton()
    {
        if (Farm.Data.starterPackBought || starterButton != null) return;
        var pages = GameObject.Find("Canvas/SafeArea/Pages");
        var card = pages != null ? pages.transform.Find("Page_Sklep/Card") : null;
        var anchor = card != null ? card.Find("PacksTitle") : null;
        if (anchor == null) return;
        starterButton = UiKit.Btn(card, L.T("Starter pack - best deal!"), Theme.Yellow, ShowStarterPack, 120, 38, "StarterPackButton");
        starterButton.transform.SetSiblingIndex(anchor.GetSiblingIndex());
        var sprite = Icons.Get("chest_open");
        if (sprite != null)
        {
            var icon = UiKit.Panel(starterButton.transform, Color.white, "Icon", false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = new Vector2(0, -0.1f);
            irt.anchorMax = new Vector2(0, 1.1f);
            irt.pivot = new Vector2(0, 0.5f);
            irt.sizeDelta = new Vector2(130, 0);
            irt.anchoredPosition = new Vector2(10, 0);
            var text = starterButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (text != null) { text.rectTransform.offsetMin = new Vector2(140, text.rectTransform.offsetMin.y); text.transform.SetAsLastSibling(); }
        }
    }

    public void MaybeOfferStarterPack()
    {
        var d = Farm.Data;
        var iap = GetComponent<IapManager>();
        if (d.starterPackBought || iap == null || !iap.IsReady || Tutorial.Active) return;
        if (d.careDays.Count < 2 || GameClock.Today - d.starterOfferDay < 3) return;
        d.starterOfferDay = GameClock.Today;
        Farm.Save();
        ShowStarterPack();
    }

    public void ShowStarterPack()
    {
        var iap = GetComponent<IapManager>();
        string price = iap != null && !Application.isEditor ? iap.PriceOf(StarterPackId) : null;
        if (string.IsNullOrEmpty(price)) price = IapManager.Fallback(StarterPackId);
        Dialog.Show(L.T("Starter pack"),
            L.F("One-time offer for new gardeners:\n\n+{0}\n+ {1} rare seeds\n+ {2} garden chests\n+ {3} streak freezes\n+ Lucky Charm\n\nMuch better value than petal packs - only once!",
                L.Petals(StarterPetals), StarterSeeds, StarterChests, StarterFreezes),
            Dialog.Btn(string.IsNullOrEmpty(price) ? L.T("Buy") : L.F("Buy for {0}", price), Theme.Green,
                () => { if (iap != null) iap.BuyPack(StarterPackId); }),
            Dialog.Btn(L.T("Maybe later")));
    }
}
