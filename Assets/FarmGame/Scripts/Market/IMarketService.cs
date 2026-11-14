using System;
using System.Collections.Generic;
using FarmGame.Core;

namespace FarmGame.Market
{
    /// <summary>
    /// Rynek. Teraz działa LocalMarketService (symulowani gracze-boty, offline).
    /// Żeby prawdziwi gracze handlowali między sobą, wystarczy napisać drugą implementację
    /// (np. OnlineMarketService na Unity Gaming Services / Firebase / własnym serwerze)
    /// i podmienić ją w GameManager - UI się nie zmienia.
    /// </summary>
    public interface IMarketService
    {
        event Action<string> Notification;

        int GetSellPrice(string plantId, Rarity rarity);   // skup - natychmiastowa sprzedaż
        int GetSeedPrice(string plantId);                   // cena nasion w sklepie (zmienia się z rynkiem)
        float GetTrend(string plantId);                     // -1..1, do strzałek w UI
        int SuggestedListingPrice(string plantId, Rarity rarity, int count);

        IReadOnlyList<MarketListing> Listings { get; }      // oferty innych graczy
        IReadOnlyList<MarketListing> MyListings { get; }
        IReadOnlyList<TradeOffer> TradeOffers { get; }

        ActionResult SellToMarket(string plantId, Rarity rarity, int count);
        ActionResult CreateListing(string plantId, Rarity rarity, int count, int price);
        ActionResult CancelListing(string listingId);
        ActionResult BuyListing(string listingId);
        ActionResult AcceptTrade(string offerId);

        void Tick(long nowTicks);
    }
}
