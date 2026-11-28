using UnityEngine;

// Sklep: zakupy za prawdziwe pieniądze (paczki płatków) i za płatki (nasiona, zamrożenie serii).
// Siedzi na obiekcie GameManager. Przyciski wywołują te metody przez On Click / On Purchase.
public class ShopManager : MonoBehaviour
{
    [SerializeField] int streakFreezePrice = 100;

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
}