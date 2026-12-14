using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

// Zakupy za prawdziwe pieniądze (Unity IAP 5): paczki płatków, złota przepustka sezonu i wyglądy ogrodu.
// Produkty do założenia w Google Play Console (Monetyzacja > Produkty w aplikacji):
//   petals_small/medium/large, starter_pack, season_pass - "jednorazowe, zużywalne" (można kupić znowu)
//   skin_sakura, skin_night, skin_winter, skin_ocean, skins_all - "niezużywalne" (kupuje się raz, wracają po reinstalacji)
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
    readonly Dictionary<string, Product> products = new Dictionary<string, Product>();

    public bool IsReady => ready && store != null;

    // Cena w walucie gracza (np. "4,99 zł"), gdy sklep już ją podał.
    public string PriceOf(string productId) =>
        products.TryGetValue(productId, out var p) && p != null && p.metadata != null ? p.metadata.localizedPriceString : null;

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
            store.OnPurchaseFailed += order => Message(L.T("Purchase cancelled or failed."));
            store.OnStoreDisconnected += d => { ready = false; Debug.LogWarning("Store disconnected: " + d.message); };
            store.OnProductsFetched += fetched =>
            {
                foreach (var p in fetched) if (p != null && p.definition != null) products[p.definition.id] = p;
                ready = true;
                store.FetchPurchases();
            };
            store.OnProductsFetchFailed += f => Debug.LogWarning("Products fetch failed: " + f.FailureReason);
            // Przywracanie kupionych wcześniej wyglądów (np. po reinstalacji albo na nowym telefonie).
            store.OnPurchasesFetched += orders =>
            {
                if (orders == null || orders.ConfirmedOrders == null) return;
                foreach (var order in orders.ConfirmedOrders)
                    foreach (var item in order.CartOrdered.Items())
                        if (Skins.IsProduct(item.Product.definition.id)) Skins.GrantProduct(item.Product.definition.id, false);
            };

            await store.Connect();
            var definitions = packs.Select(p => new ProductDefinition(p.productId, ProductType.Consumable)).ToList();
            definitions.Add(new ProductDefinition(ShopManager.StarterPackId, ProductType.Consumable));
            definitions.Add(new ProductDefinition(GardenPass.ProductId, ProductType.Consumable));
            definitions.Add(new ProductDefinition(Skins.BundleId, ProductType.NonConsumable));
            foreach (var skin in Skins.All)
                if (!string.IsNullOrEmpty(skin.productId)) definitions.Add(new ProductDefinition(skin.productId, ProductType.NonConsumable));
            store.FetchProducts(definitions);
        }
        catch (Exception e)
        {
            Debug.LogWarning("In-app purchases are not available: " + e.Message);
        }
    }

    // Podpinane pod On Click przycisków paczek, z parametrem np. "petals_small".
    public void BuyPack(string productId)
    {
        if (!ready || store == null) { Message(L.T("The store is not available right now.")); return; }
        store.PurchaseProduct(productId);
    }

    // Zakup przeszedł: najpierw dajemy płatki, potem potwierdzamy sklepowi.
    void OnPurchasePending(PendingOrder order)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            string id = item.Product.definition.id;
            Analytics.Event("purchase", "product", id);
            if (id == ShopManager.StarterPackId) { shop.GrantStarterPack(); continue; }
            if (id == GardenPass.ProductId) { GardenPass.GrantPremium(); continue; }
            if (Skins.IsProduct(id)) { Skins.GrantProduct(id, true); continue; }
            var pack = packs.Find(p => p.productId == id);
            if (pack != null) shop.GrantPetals(pack.petals * Mathf.Max(1, item.Quantity));
        }
        store.ConfirmPurchase(order);
    }

    static void Message(string text) => FarmManager.Instance.Message(text);
}
