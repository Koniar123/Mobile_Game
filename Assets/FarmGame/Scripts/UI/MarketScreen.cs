using System;
using System.Collections.Generic;
using FarmGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FarmGame.UI
{
    /// <summary>Zakładka "Rynek": ceny, oferty innych graczy, moje oferty i wymiany plonów.</summary>
    public class MarketScreen : UIScreen
    {
        static readonly string[] SubTabs = { "Ceny", "Oferty", "Moje", "Wymiany" };
        readonly List<Button> subTabButtons = new List<Button>();
        RectTransform list;
        int sub;
        long lastHour = -1;

        protected override void Build()
        {
            var tabsRow = UIKit.Rect("SubTabs", Root);
            tabsRow.anchorMin = new Vector2(0, 1); tabsRow.anchorMax = Vector2.one; tabsRow.pivot = new Vector2(0.5f, 1);
            tabsRow.offsetMin = new Vector2(0, -120); tabsRow.offsetMax = Vector2.zero;
            UIKit.HLayout(tabsRow, 10, 14).childForceExpandWidth = true;
            for (int i = 0; i < SubTabs.Length; i++)
            {
                int idx = i;
                subTabButtons.Add(UIKit.Button(tabsRow, SubTabs[i], () => { sub = idx; Refresh(); },
                    Theme.Tab, Theme.FontSmall, Theme.Text));
            }

            var body = UIKit.Rect("Body", Root);
            UIKit.Stretch(body, 0, 0, 0, 120);
            list = UIKit.ScrollList(body, out _);
        }

        public override void OnSecond()
        {
            // Ceny zmieniają się co pełną godzinę.
            long hour = GameClock.NowTicks / TimeSpan.TicksPerHour;
            if (hour != lastHour) Refresh();
        }

        public override void Refresh()
        {
            lastHour = GameClock.NowTicks / TimeSpan.TicksPerHour;
            for (int i = 0; i < subTabButtons.Count; i++)
                subTabButtons[i].image.color = i == sub ? Theme.TabActive : Theme.Tab;

            UIKit.Clear(list);
            switch (sub)
            {
                case 0: Prices(); break;
                case 1: Listings(); break;
                case 2: MyListings(); break;
                case 3: Trades(); break;
            }
        }

        string Item(string plantId, Rarity r, int count) =>
            $"{count}x {Game.Farm.Get(plantId)?.displayName} ({RarityInfo.Name(r)})";

        void Info(string text) =>
            UIKit.Label(list, text, Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);

        void Prices()
        {
            Info("Ceny skupu zmieniają się co godzinę (prawdziwy czas). Sprzedawaj, gdy cena rośnie!\nCena dotyczy zwykłej jakości - rzadsze plony są warte więcej.");
            var market = Game.Market;
            foreach (var def in Game.Farm.Plants)
            {
                var row = UIKit.Row(list, 120, Theme.Card);
                UIKit.ColorSwatch(row, def.color, 80, def.icon);
                UIKit.Size(UIKit.Label(row, $"{def.displayName}\nNasiona: {market.GetSeedPrice(def.id)}"), flexW: 1);

                float trend = market.GetTrend(def.id);
                var tr = UIKit.Label(row, trend > 0.15f ? "rośnie" : trend < -0.15f ? "spada" : "stabilnie",
                    Theme.FontSmall, TextAnchor.MiddleCenter,
                    trend > 0.15f ? Theme.Good : trend < -0.15f ? Theme.Bad : Theme.TextMuted);
                UIKit.Size(tr, w: 170, flexW: 0);

                var price = UIKit.Label(row, $"{market.GetSellPrice(def.id, Rarity.Common)}", Theme.FontBig,
                    TextAnchor.MiddleRight, Theme.Button, FontStyle.Bold);
                UIKit.Size(price, w: 140, flexW: 0);
            }
        }

        void Listings()
        {
            Info("Oferty innych graczy. Odświeżają się co 30 minut.\n(Na razie to symulowani gracze - patrz PROJEKT.md, jak podpiąć prawdziwy serwer.)");
            foreach (var l in Game.Market.Listings)
            {
                var row = UIKit.Row(list, 150, Theme.Card);
                var frame = UIKit.ColorSwatch(row, RarityInfo.Colors[(int)l.rarity], 90);
                UIKit.Size(UIKit.Label(row, $"{Item(l.plantId, l.rarity, l.count)}\nod: {l.sellerName}", Theme.FontSmall), flexW: 1);
                string id = l.listingId;
                var b = UIKit.Button(row, $"Kup\n{l.price}", () => Game.Run(Game.Market.BuyListing(id)), Theme.Button, Theme.FontSmall);
                b.interactable = Game.Farm.Data.coins >= l.price;
                UIKit.Size(b, w: 200, flexW: 0);
            }
        }

        void MyListings()
        {
            Info("Twoje oferty (maks. 5). Tańsze oferty znajdują kupca szybciej.\nAby wystawić coś nowego: Magazyn > Wystaw.");
            if (Game.Market.MyListings.Count == 0) Info("Nie masz żadnych ofert.");
            long now = GameClock.NowTicks;
            foreach (var l in Game.Market.MyListings)
            {
                var row = UIKit.Row(list, 150, Theme.Card);
                UIKit.ColorSwatch(row, RarityInfo.Colors[(int)l.rarity], 90);
                UIKit.Size(UIKit.Label(row,
                    $"{Item(l.plantId, l.rarity, l.count)}\n{l.price} monet, wystawione {GameClock.FormatDuration(GameClock.ToSeconds(now - l.createdTicks))} temu",
                    Theme.FontSmall), flexW: 1);
                string id = l.listingId;
                var b = UIKit.Button(row, "Wycofaj", () => Game.Run(Game.Market.CancelListing(id)), Theme.ButtonDanger, Theme.FontSmall);
                UIKit.Size(b, w: 200, flexW: 0);
            }
        }

        void Trades()
        {
            Info("Wymiana plonów jak kart: oddajesz swoje, dostajesz coś rzadszego. Oferty wygasają po kilku godzinach.");
            if (Game.Market.TradeOffers.Count == 0) Info("Brak ofert wymiany - zajrzyj później.");
            long now = GameClock.NowTicks;
            foreach (var o in Game.Market.TradeOffers)
            {
                int have = Game.Farm.CropCount(o.wantPlantId, o.wantRarity);
                var row = UIKit.Row(list, 210, Theme.Card);
                UIKit.ColorSwatch(row, RarityInfo.Colors[(int)o.giveRarity], 90);
                UIKit.Size(UIKit.Label(row,
                    $"{o.traderName} daje: {Item(o.givePlantId, o.giveRarity, o.giveCount)}\n" +
                    $"Chce: {Item(o.wantPlantId, o.wantRarity, o.wantCount)} (masz {have})\n" +
                    $"Wygasa za {GameClock.FormatDuration(GameClock.ToSeconds(o.expiresTicks - now))}",
                    Theme.FontSmall), flexW: 1);
                string id = o.offerId;
                var b = UIKit.Button(row, "Wymień", () => Game.Run(Game.Market.AcceptTrade(id)), Theme.Growth, Theme.FontSmall);
                b.interactable = have >= o.wantCount;
                UIKit.Size(b, w: 200, flexW: 0);
            }
        }
    }
}
