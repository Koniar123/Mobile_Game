using UnityEngine;

// Sklep: zakupy za prawdziwe pieniądze (paczki płatków) i za płatki (nasiona, zamrożenie serii).
// Siedzi na obiekcie GameManager. Przyciski wywołują te metody przez On Click / On Purchase.
public class ShopManager : MonoBehaviour
{
    [SerializeField] int streakFreezePrice = 100;
    [SerializeField] int luckyCharmPrice = 120;
    [SerializeField] int mysterySeedsPrice = 150;

    FarmManager Farm => FarmManager.Instance;

    // Wywoływane przez przycisk IAP PO udanym zakupie za prawdziwe pieniądze.
    public void GrantPetals(int amount)
    {
        Farm.AddPetals(amount);
        Farm.Save();
        Farm.Message($"Thank you! +{amount} petals");
    }

    public void BuyStreakFreeze()
    {
        if (!Farm.SpendPetals(streakFreezePrice)) return;
        Farm.Data.streakFreezes++;
        Farm.Save();
        Farm.Changed();
        Farm.Message($"Streak freeze bought! You have {Farm.Data.streakFreezes}.");
    }

    public void BuySeeds(FlowerData flower)
    {
        if (flower == null || flower.seedPrice <= 0) { Farm.Message("These seeds can't be bought in the shop."); return; }
        if (!Farm.SpendPetals(flower.seedPrice)) return;
        Farm.AddItem(flower.id, ItemType.Nasiono, 1);
        Farm.Save();
        Farm.Message($"Bought 1x {flower.displayName} seed");
    }

    // Lucky Charm: lepsze szanse na rzadkie kwiaty na całej wyprawie.
    public void BuyLuckyCharm()
    {
        var exp = ExpeditionManager.Instance;
        if (exp == null) return;
        if (exp.CharmActive || exp.CharmReady) { Farm.Message("You already have an active Lucky Charm."); return; }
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
            names.Add(f.displayName);
        }
        Farm.Save();
        Farm.Message("Mystery seeds: " + string.Join(", ", names) + "!");
    }
}
