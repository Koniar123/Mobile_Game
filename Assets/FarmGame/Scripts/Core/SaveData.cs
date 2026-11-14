using System;
using System.Collections.Generic;

namespace FarmGame.Core
{
    [Serializable]
    public class PlotData
    {
        public string plantId;
        public long plantedTicks;
        public long lastUpdateTicks;
        public long waterUntilTicks;
        public double grownSeconds;
        public bool withered;

        public bool IsEmpty => string.IsNullOrEmpty(plantId);

        public void Clear()
        {
            plantId = null;
            plantedTicks = lastUpdateTicks = waterUntilTicks = 0;
            grownSeconds = 0;
            withered = false;
        }
    }

    [Serializable]
    public class SeedStack
    {
        public string plantId;
        public int count;
    }

    /// <summary>Zebrany plon. Ma rzadkość, więc działa jak "karta" do wymiany.</summary>
    [Serializable]
    public class CropStack
    {
        public string plantId;
        public Rarity rarity;
        public int count;
    }

    [Serializable]
    public class MarketListing
    {
        public string listingId;
        public string sellerName;
        public string plantId;
        public Rarity rarity;
        public int count;
        public int price; // cena za całą ofertę
        public long createdTicks;
    }

    [Serializable]
    public class TradeOffer
    {
        public string offerId;
        public string traderName;
        public string givePlantId;
        public Rarity giveRarity;
        public int giveCount;
        public string wantPlantId;
        public Rarity wantRarity;
        public int wantCount;
        public long expiresTicks;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins = 60;
        public int gems = 5;
        public int xp;
        public List<PlotData> plots = new List<PlotData>();
        public List<SeedStack> seeds = new List<SeedStack>();
        public List<CropStack> crops = new List<CropStack>();
        public List<MarketListing> myListings = new List<MarketListing>();
        public List<MarketListing> marketListings = new List<MarketListing>();
        public List<TradeOffer> tradeOffers = new List<TradeOffer>();
        public long lastMarketTickTicks;
        public long lastListingsRefreshTicks;
        public long debugOffsetTicks;
        public int rngSeed;

        public static SaveData NewGame()
        {
            var d = new SaveData { rngSeed = Environment.TickCount };
            for (int i = 0; i < 4; i++) d.plots.Add(new PlotData());
            d.seeds.Add(new SeedStack { plantId = "cress", count = 3 });
            d.seeds.Add(new SeedStack { plantId = "radish", count = 2 });
            return d;
        }
    }
}
