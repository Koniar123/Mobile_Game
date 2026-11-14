using FarmGame.Core;
using FarmGame.Services;
using UnityEngine;

namespace FarmGame.UI
{
    /// <summary>Zakładka "Sklep": nasiona za monety oraz punkty monetyzacji (reklama, diamenty).</summary>
    public class ShopScreen : UIScreen
    {
        RectTransform list;

        protected override void Build() => list = UIKit.ScrollList(Root, out _);

        public override void Refresh()
        {
            UIKit.Clear(list);
            var farm = Game.Farm;
            var market = Game.Market;

            UIKit.Header(list, "Nasiona");
            foreach (var def in farm.Plants)
            {
                bool locked = farm.Level < def.unlockLevel;
                var row = UIKit.Row(list, 150, locked ? Theme.CardDark : Theme.Card);
                UIKit.ColorSwatch(row, locked ? Color.gray : def.color, 90, def.icon);
                UIKit.Size(UIKit.Label(row,
                    $"{def.displayName}  (masz {farm.SeedCount(def.id)})\n" +
                    $"Rośnie {GameClock.FormatDuration(def.growMinutes * 60)}, woda co {GameClock.FormatDuration(def.waterEveryMinutes * 60)}",
                    Theme.FontSmall, TextAnchor.MiddleLeft, locked ? Theme.TextMuted : Theme.Text), flexW: 1);

                if (locked)
                {
                    UIKit.Size(UIKit.Label(row, $"Poziom {def.unlockLevel}", Theme.FontSmall, TextAnchor.MiddleCenter, Theme.TextMuted),
                        w: 200, flexW: 0);
                    continue;
                }

                int price = market.GetSeedPrice(def.id);
                string id = def.id;
                var b1 = UIKit.Button(row, $"1 szt.\n{price}", () => Game.Run(farm.BuySeeds(id, 1, price)), Theme.Button, Theme.FontSmall);
                UIKit.Size(b1, w: 160, flexW: 0);
                var b5 = UIKit.Button(row, $"5 szt.\n{price * 5}", () => Game.Run(farm.BuySeeds(id, 5, price)), Theme.Button, Theme.FontSmall);
                UIKit.Size(b5, w: 160, flexW: 0);
            }

            UIKit.Header(list, "Diamenty");
            var mon = Game.Monetization;
            if (mon.IsStub)
                UIKit.Label(list, "Tryb testowy: reklamy i płatności są udawane, nic nie jest pobierane.",
                    Theme.FontSmall, TextAnchor.MiddleLeft, Theme.Bad);

            var ad = UIKit.Button(list, $"Obejrzyj reklamę: +{GemPacks.RewardedAdGems} diamenty", () =>
                mon.ShowRewardedAd(ok =>
                {
                    if (!ok) { Game.ShowToast("Reklama niedostępna."); return; }
                    farm.Data.gems += GemPacks.RewardedAdGems;
                    farm.NotifyChanged();
                    Game.ShowToast($"+{GemPacks.RewardedAdGems} diamenty!");
                }), Theme.ButtonGem);
            UIKit.Size(ad, h: 120);

            foreach (var pack in GemPacks.All)
            {
                var p = pack;
                var b = UIKit.Button(list, $"{p.gems} diamentów - {p.priceLabel}", () =>
                    mon.BuyGems(p, ok =>
                    {
                        if (!ok) { Game.ShowToast("Zakup anulowany."); return; }
                        farm.Data.gems += p.gems;
                        farm.NotifyChanged();
                        Game.ShowToast($"+{p.gems} diamentów!");
                    }), Theme.ButtonGem);
                UIKit.Size(b, h: 110);
            }

            UIKit.Label(list, "Diamenty przyspieszają rośliny (+1h wzrostu za 1 diament).",
                Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);
        }
    }
}
