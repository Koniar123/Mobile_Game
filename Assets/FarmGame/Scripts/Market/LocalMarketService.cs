using System;
using System.Collections.Generic;
using System.Linq;
using FarmGame.Core;

namespace FarmGame.Market
{
    /// <summary>
    /// Rynek offline: ceny falują co godzinę (prawdziwy czas), boty wystawiają oferty,
    /// kupują Twoje oferty (im taniej, tym szybciej) i proponują wymiany plonów jak kart.
    /// </summary>
    public class LocalMarketService : IMarketService
    {
        const double StepMinutes = 10;
        const double ListingsRefreshMinutes = 30;
        const double TradeOfferHours = 6;
        const int MaxTradeOffers = 3;
        const int NpcListingsCount = 6;
        const int MaxCatchUpSteps = 36;

        static readonly string[] BotNames =
        {
            "Zosia_Ogrodniczka", "FarmerJanek", "PanMarchewka", "Basia123", "RolnikRoku",
            "Kasia_Truskawka", "DziadekZbyszek", "AgroMaster", "Ola_Dynia", "Grzesiu_Pomidor",
        };

        public event Action<string> Notification;

        readonly FarmService farm;
        readonly SaveData data;
        readonly Random rng = new Random();

        public LocalMarketService(FarmService farm)
        {
            this.farm = farm;
            data = farm.Data;
        }

        public IReadOnlyList<MarketListing> Listings => data.marketListings;
        public IReadOnlyList<MarketListing> MyListings => data.myListings;
        public IReadOnlyList<TradeOffer> TradeOffers => data.tradeOffers;

        // ---------- Ceny ----------
        static long HourIndex(long ticks) => ticks / TimeSpan.TicksPerHour;

        static uint Hash(string s, long salt)
        {
            uint h = 2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            h ^= (uint)salt; h *= 16777619;
            h ^= (uint)(salt >> 32); h *= 16777619;
            return h;
        }

        /// <summary>Mnożnik ceny 0.7 - 1.3, stały w obrębie godziny, różny dla każdej rośliny.</summary>
        static double PriceFactor(string plantId, long hour)
        {
            double phase = Hash(plantId, 0) % 1000 / 1000.0 * Math.PI * 2;
            double wave = Math.Sin(hour * 0.35 + phase) * 0.2;
            double noise = (Hash(plantId, hour) % 1000 / 1000.0 - 0.5) * 0.2;
            return 1.0 + wave + noise;
        }

        double Factor(string plantId) => PriceFactor(plantId, HourIndex(GameClock.NowTicks));

        public float GetTrend(string plantId)
        {
            long h = HourIndex(GameClock.NowTicks);
            return (float)Math.Max(-1, Math.Min(1, (PriceFactor(plantId, h) - PriceFactor(plantId, h - 1)) * 5));
        }

        public int GetSellPrice(string plantId, Rarity rarity)
        {
            var def = farm.Get(plantId);
            if (def == null) return 0;
            return Math.Max(1, (int)Math.Round(def.baseSellPrice * RarityInfo.PriceMultiplier[(int)rarity] * Factor(plantId)));
        }

        public int GetSeedPrice(string plantId)
        {
            var def = farm.Get(plantId);
            if (def == null) return 0;
            return Math.Max(1, (int)Math.Round(def.seedPrice * (0.5 + 0.5 * Factor(plantId))));
        }

        public int SuggestedListingPrice(string plantId, Rarity rarity, int count) =>
            (int)Math.Round(GetSellPrice(plantId, rarity) * count * 1.25);

        // ---------- Akcje gracza ----------
        public ActionResult SellToMarket(string plantId, Rarity rarity, int count)
        {
            int price = GetSellPrice(plantId, rarity) * count;
            if (!farm.TakeCrop(plantId, rarity, count)) return ActionResult.Fail("Nie masz tylu plonów.");
            data.coins += price;
            farm.NotifyChanged();
            return ActionResult.Success($"Sprzedano za {price} monet.");
        }

        public ActionResult CreateListing(string plantId, Rarity rarity, int count, int price)
        {
            if (count <= 0 || price <= 0) return ActionResult.Fail("Nieprawidłowa ilość lub cena.");
            if (data.myListings.Count >= 5) return ActionResult.Fail("Możesz mieć maks. 5 ofert naraz.");
            if (!farm.TakeCrop(plantId, rarity, count)) return ActionResult.Fail("Nie masz tylu plonów.");
            data.myListings.Add(new MarketListing
            {
                listingId = NewId(), sellerName = "Ty", plantId = plantId, rarity = rarity,
                count = count, price = price, createdTicks = GameClock.NowTicks,
            });
            farm.NotifyChanged();
            return ActionResult.Success("Wystawiono ofertę na rynku.");
        }

        public ActionResult CancelListing(string listingId)
        {
            var l = data.myListings.FirstOrDefault(x => x.listingId == listingId);
            if (l == null) return ActionResult.Fail("Oferta już nie istnieje.");
            data.myListings.Remove(l);
            farm.AddCrop(l.plantId, l.rarity, l.count);
            farm.NotifyChanged();
            return ActionResult.Success("Oferta wycofana, plony wróciły do magazynu.");
        }

        public ActionResult BuyListing(string listingId)
        {
            var l = data.marketListings.FirstOrDefault(x => x.listingId == listingId);
            if (l == null) return ActionResult.Fail("Ktoś był szybszy - oferta zniknęła.");
            if (data.coins < l.price) return ActionResult.Fail($"Brakuje monet ({l.price}).");
            data.coins -= l.price;
            data.marketListings.Remove(l);
            farm.AddCrop(l.plantId, l.rarity, l.count);
            farm.NotifyChanged();
            return ActionResult.Success($"Kupiono od {l.sellerName}!");
        }

        public ActionResult AcceptTrade(string offerId)
        {
            var o = data.tradeOffers.FirstOrDefault(x => x.offerId == offerId);
            if (o == null) return ActionResult.Fail("Oferta wymiany wygasła.");
            if (!farm.TakeCrop(o.wantPlantId, o.wantRarity, o.wantCount))
                return ActionResult.Fail("Nie masz wymaganych plonów.");
            farm.AddCrop(o.givePlantId, o.giveRarity, o.giveCount);
            data.tradeOffers.Remove(o);
            farm.NotifyChanged();
            return ActionResult.Success($"Wymiana z {o.traderName} zakończona!");
        }

        // ---------- Symulacja w czasie ----------
        public void Tick(long now)
        {
            long step = GameClock.Minutes(StepMinutes);
            if (data.lastMarketTickTicks == 0 || now < data.lastMarketTickTicks)
            {
                data.lastMarketTickTicks = now;
                RefreshNpcListings(now);
                while (data.tradeOffers.Count < MaxTradeOffers) AddTradeOffer(now);
                farm.NotifyChanged();
                return;
            }

            long steps = (now - data.lastMarketTickTicks) / step;
            if (steps <= 0) return;

            bool changed = false;
            for (long i = 0; i < Math.Min(steps, MaxCatchUpSteps); i++)
                changed |= SimulateStep(data.lastMarketTickTicks + (i + 1) * step);
            data.lastMarketTickTicks += steps * step;

            if (now - data.lastListingsRefreshTicks >= GameClock.Minutes(ListingsRefreshMinutes))
            {
                RefreshNpcListings(now);
                changed = true;
            }
            if (changed) farm.NotifyChanged();
        }

        bool SimulateStep(long at)
        {
            bool changed = false;

            // Boty kupują oferty gracza.
            foreach (var l in data.myListings.ToList())
            {
                double fair = Math.Max(1, SuggestedListingPrice(l.plantId, l.rarity, l.count));
                double chance = Math.Max(0.02, Math.Min(0.6, 1.2 - l.price / fair)) * 0.5;
                if (rng.NextDouble() < chance)
                {
                    data.myListings.Remove(l);
                    data.coins += l.price;
                    var def = farm.Get(l.plantId);
                    Notification?.Invoke($"{BotNames[rng.Next(BotNames.Length)]} kupił(a) Twoje {l.count}x {def?.displayName} za {l.price} monet!");
                    changed = true;
                }
            }

            // Wygasające i nowe oferty wymiany.
            changed |= data.tradeOffers.RemoveAll(o => o.expiresTicks <= at) > 0;
            if (data.tradeOffers.Count < MaxTradeOffers && rng.NextDouble() < 0.25)
            {
                AddTradeOffer(at);
                changed = true;
            }
            return changed;
        }

        List<PlantDefinition> AvailablePlants() =>
            farm.Plants.Where(p => p.unlockLevel <= farm.Level + 2).ToList();

        void RefreshNpcListings(long now)
        {
            data.lastListingsRefreshTicks = now;
            data.marketListings.Clear();
            var pool = AvailablePlants();
            for (int i = 0; i < NpcListingsCount; i++)
            {
                var def = pool[rng.Next(pool.Count)];
                var rarity = RarityInfo.Roll(rng);
                int count = 1 + rng.Next(3);
                int price = (int)Math.Round(GetSellPrice(def.id, rarity) * count * (1.1 + rng.NextDouble() * 0.5));
                data.marketListings.Add(new MarketListing
                {
                    listingId = NewId(), sellerName = BotNames[rng.Next(BotNames.Length)],
                    plantId = def.id, rarity = rarity, count = count, price = price, createdTicks = now,
                });
            }
        }

        void AddTradeOffer(long now)
        {
            var pool = AvailablePlants();
            var give = pool[rng.Next(pool.Count)];
            var giveRarity = (Rarity)Math.Min((int)Rarity.Legendary, (int)RarityInfo.Roll(rng) + 1);

            // Bot chce najczęściej czegoś, co gracz faktycznie ma - wtedy wymiana jest realna.
            string wantId;
            Rarity wantRarity;
            if (data.crops.Count > 0 && rng.NextDouble() < 0.7)
            {
                var c = data.crops[rng.Next(data.crops.Count)];
                wantId = c.plantId;
                wantRarity = c.rarity;
            }
            else
            {
                wantId = pool[rng.Next(pool.Count)].id;
                wantRarity = Rarity.Common;
            }

            double giveValue = farm.Get(give.id).baseSellPrice * RarityInfo.PriceMultiplier[(int)giveRarity];
            double wantUnit = farm.Get(wantId).baseSellPrice * RarityInfo.PriceMultiplier[(int)wantRarity];
            int wantCount = Math.Max(1, (int)Math.Round(giveValue * (0.9 + rng.NextDouble() * 0.4) / wantUnit));

            data.tradeOffers.Add(new TradeOffer
            {
                offerId = NewId(), traderName = BotNames[rng.Next(BotNames.Length)],
                givePlantId = give.id, giveRarity = giveRarity, giveCount = 1,
                wantPlantId = wantId, wantRarity = wantRarity, wantCount = wantCount,
                expiresTicks = now + TimeSpan.FromHours(TradeOfferHours).Ticks,
            });
        }

        static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 10);
    }
}
