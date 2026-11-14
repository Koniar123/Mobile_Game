using System.Linq;
using FarmGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FarmGame.UI
{
    /// <summary>Zakładka "Magazyn": nasiona i zebrane plony (karty z rzadkością).</summary>
    public class InventoryScreen : UIScreen
    {
        RectTransform list;

        protected override void Build() => list = UIKit.ScrollList(Root, out _);

        public override void Refresh()
        {
            UIKit.Clear(list);
            var farm = Game.Farm;

            UIKit.Header(list, "Plony (karty)");
            if (farm.Data.crops.Count == 0)
                UIKit.Label(list, "Pusto. Zbierz coś z farmy albo kup na rynku.", Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);

            foreach (var c in farm.Data.crops.OrderBy(c => c.plantId).ThenByDescending(c => c.rarity).ToList())
                CropRow(c);

            UIKit.Header(list, "Nasiona");
            if (farm.Data.seeds.Count == 0)
                UIKit.Label(list, "Brak nasion - kup je w sklepie.", Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);
            foreach (var s in farm.Data.seeds)
            {
                var def = farm.Get(s.plantId);
                var row = UIKit.Row(list, 100, Theme.CardDark);
                UIKit.ColorSwatch(row, def.color, 60, def.icon);
                UIKit.Size(UIKit.Label(row, $"{def.displayName}  x{s.count}"), flexW: 1);
            }
        }

        void CropRow(CropStack c)
        {
            var farm = Game.Farm;
            var market = Game.Market;
            var def = farm.Get(c.plantId);
            string id = c.plantId;
            var rarity = c.rarity;

            var row = UIKit.Row(list, 150, Theme.Card);
            var frame = UIKit.Panel(row, RarityInfo.Colors[(int)rarity], "Rarity");
            UIKit.Size(frame, w: 110, h: 110, flexW: 0);
            var sw = UIKit.Panel(frame.transform, def.icon != null ? Color.white : def.color, "Icon");
            sw.sprite = def.icon;
            UIKit.Stretch(sw.rectTransform, 10, 10, 10, 10);

            var label = UIKit.Label(row, $"{def.displayName}  x{c.count}\n{RarityInfo.Name(rarity)}", Theme.FontSmall);
            label.color = RarityInfo.Colors[(int)rarity];
            UIKit.Size(label, flexW: 1);

            int price = market.GetSellPrice(id, rarity);
            var sell = UIKit.Button(row, $"Sprzedaj\n{price}", () => Game.Run(market.SellToMarket(id, rarity, 1)),
                Theme.Button, Theme.FontSmall);
            UIKit.Size(sell, w: 190, flexW: 0);

            var list2 = UIKit.Button(row, "Wystaw", () => OpenListingDialog(Ui, Game, id, rarity), Theme.ButtonAlt, Theme.FontSmall);
            UIKit.Size(list2, w: 170, flexW: 0);
        }

        /// <summary>Okno wystawiania oferty na rynku (ilość i cena przyciskami +/-).</summary>
        public static void OpenListingDialog(MainUI ui, GameManager game, string plantId, Rarity rarity)
        {
            var farm = game.Farm;
            var market = game.Market;
            var def = farm.Get(plantId);
            int have = farm.CropCount(plantId, rarity);
            if (have <= 0) return;

            int count = 1;
            int price = market.SuggestedListingPrice(plantId, rarity, count);

            var list = ui.OpenModal("Wystaw na rynku");
            UIKit.Label(list, $"{def.displayName} ({RarityInfo.Name(rarity)}) - masz {have}", Theme.FontNormal);
            var info = UIKit.Label(list, "", Theme.FontNormal, TextAnchor.MiddleCenter, Theme.Button, FontStyle.Bold);
            UIKit.Size(info, h: 140);
            var hint = UIKit.Label(list, "", Theme.FontSmall, TextAnchor.MiddleCenter, Theme.TextMuted);
            UIKit.Size(hint, h: 90);

            void Redraw()
            {
                int fair = market.SuggestedListingPrice(plantId, rarity, count);
                info.text = $"Ilość: {count}\nCena: {price} monet";
                string speed = price <= fair * 0.9 ? "sprzeda się szybko"
                    : price <= fair * 1.1 ? "cena rynkowa"
                    : price <= fair * 1.4 ? "drogo - może potrwać"
                    : "bardzo drogo - pewnie nikt nie kupi";
                hint.text = $"Sugerowana cena: {fair} ({speed})\nSkup zapłaciłby: {market.GetSellPrice(plantId, rarity) * count}";
            }

            void Stepper(string label, System.Action minus, System.Action plus)
            {
                var row = UIKit.Row(list, 120);
                var m = UIKit.Button(row, "-", () => { minus(); Redraw(); }, Theme.ButtonAlt, Theme.FontBig);
                UIKit.Size(m, w: 200, flexW: 0);
                UIKit.Size(UIKit.Label(row, label, Theme.FontNormal, TextAnchor.MiddleCenter), flexW: 1);
                var p = UIKit.Button(row, "+", () => { plus(); Redraw(); }, Theme.ButtonAlt, Theme.FontBig);
                UIKit.Size(p, w: 200, flexW: 0);
            }

            Stepper("Ilość",
                () => { if (count > 1) { count--; price = market.SuggestedListingPrice(plantId, rarity, count); } },
                () => { if (count < have) { count++; price = market.SuggestedListingPrice(plantId, rarity, count); } });
            Stepper("Cena",
                () => price = Mathf.Max(1, price - Mathf.Max(1, price / 10)),
                () => price += Mathf.Max(1, price / 10));

            var ok = UIKit.Button(list, "Wystaw ofertę", () =>
            {
                game.Run(market.CreateListing(plantId, rarity, count, price));
                ui.CloseModal();
            }, Theme.Growth);
            UIKit.Size(ok, h: 120);
            Redraw();
        }
    }
}
