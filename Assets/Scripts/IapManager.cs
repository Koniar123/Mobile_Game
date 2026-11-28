using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

// Zakupy za prawdziwe pieniądze (Unity IAP 5): paczki płatków.
// Siedzi na GameManager obok ShopManager. Przyciski wołają BuyPack("petals_small") itd.
//  - W edytorze działa sklep testowy (okienko Buy / Cancel, nikt nie płaci).
//  - W Development Build na telefonie też sklep testowy (żeby dało się pokazać zakupy bez Google Play).
//  - W normalnym buildzie: Google Play (działa dopiero, gdy gra jest w Google Play Console).
public class IapManager : MonoBehaviour
{
    [Serializable]
    public class PetalPack
    {
        public string productId;
        public int petals;
    }

    [SerializeField] List<PetalPack> packs = new List<PetalPack>
    {
        new PetalPack { productId = "petals_small", petals = 100 },
        new PetalPack { productId = "petals_medium", petals = 600 },
        new PetalPack { productId = "petals_large", petals = 1300 },
    };
    [SerializeField] bool fakeStoreInDevelopmentBuilds = true;

    StoreController store;
    ShopManager shop;
    bool ready;

    async void Start()
    {
        shop = GetComponent<ShopManager>();
        try
        {
            if (fakeStoreInDevelopmentBuilds && Debug.isDebugBuild && !Application.isEditor)
                UnityIAPServices.SetStoreAsDefault("fake");

            try { await UnityServices.InitializeAsync(); }
            catch (Exception e) { Debug.LogWarning("Unity Services init failed: " + e.Message); }

            store = UnityIAPServices.StoreController();
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseFailed += order => Message("Purchase cancelled or failed.");
            store.OnStoreDisconnected += d => { ready = false; Debug.LogWarning("Store disconnected: " + d.message); };
            store.OnProductsFetched += products => { ready = true; store.FetchPurchases(); };
            store.OnProductsFetchFailed += f => Debug.LogWarning("Products fetch failed: " + f.FailureReason);

            await store.Connect();
            store.FetchProducts(packs.Select(p => new ProductDefinition(p.productId, ProductType.Consumable)).ToList());
        }
        catch (Exception e)
        {
            Debug.LogWarning("In-app purchases are not available: " + e.Message);
        }
    }

    // Podpinane pod On Click przycisków paczek, z parametrem np. "petals_small".
    public void BuyPack(string productId)
    {
        if (!ready || store == null) { Message("The store is not available right now."); return; }
        store.PurchaseProduct(productId);
    }

    // Zakup przeszedł: najpierw dajemy płatki, potem potwierdzamy sklepowi.
    void OnPurchasePending(PendingOrder order)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            var pack = packs.Find(p => p.productId == item.Product.definition.id);
            if (pack != null) shop.GrantPetals(pack.petals * Mathf.Max(1, item.Quantity));
        }
        store.ConfirmPurchase(order);
    }

    static void Message(string text) => FarmManager.Instance.Message(text);
}
