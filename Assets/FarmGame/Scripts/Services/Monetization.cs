using System;
using UnityEngine;

namespace FarmGame.Services
{
    /// <summary>
    /// Punkty monetyzacji: reklama z nagrodą i zakup diamentów.
    /// Teraz działa StubMonetizationService (zawsze "sukces", nic nie pobiera).
    /// Docelowo: Unity LevelPlay (reklamy) + Unity IAP (Google Play Billing) - patrz PROJEKT.md.
    /// </summary>
    public interface IMonetizationService
    {
        bool IsStub { get; }
        void ShowRewardedAd(Action<bool> onFinished);
        void BuyGems(GemPack pack, Action<bool> onFinished);
    }

    [Serializable]
    public struct GemPack
    {
        public string productId;
        public int gems;
        public string priceLabel;
    }

    public static class GemPacks
    {
        public static readonly GemPack[] All =
        {
            new GemPack { productId = "gems_small",  gems = 20,  priceLabel = "4,99 zł" },
            new GemPack { productId = "gems_medium", gems = 60,  priceLabel = "12,99 zł" },
            new GemPack { productId = "gems_large",  gems = 150, priceLabel = "27,99 zł" },
        };

        public const int RewardedAdGems = 2;
    }

    public class StubMonetizationService : IMonetizationService
    {
        public bool IsStub => true;

        public void ShowRewardedAd(Action<bool> onFinished)
        {
            Debug.Log("[Monetyzacja STUB] Udaję obejrzenie reklamy z nagrodą.");
            onFinished?.Invoke(true);
        }

        public void BuyGems(GemPack pack, Action<bool> onFinished)
        {
            Debug.Log($"[Monetyzacja STUB] Udaję zakup {pack.productId} ({pack.priceLabel}).");
            onFinished?.Invoke(true);
        }
    }
}
