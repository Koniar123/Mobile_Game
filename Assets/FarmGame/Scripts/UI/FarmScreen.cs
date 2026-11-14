using System.Collections.Generic;
using FarmGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FarmGame.UI
{
    /// <summary>Zakładka "Farma": siatka grządek z timerami, podlewaniem i zbiorami.</summary>
    public class FarmScreen : UIScreen
    {
        class PlotCard
        {
            public Image plant;
            public Text title, status;
            public BarView growth, water;
            public Button primary, speedUp;
            public Text primaryText;
        }

        RectTransform grid;
        readonly List<PlotCard> cards = new List<PlotCard>();
        Button buyPlotButton;

        protected override void Build()
        {
            var list = UIKit.ScrollList(Root, out _);
            UIKit.Label(list, "Twoja farma - wszystko rośnie w prawdziwym czasie, nawet gdy gra jest wyłączona.",
                Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);

            grid = UIKit.Rect("Grid", list);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(505, 620);
            g.spacing = new Vector2(20, 20);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            g.childAlignment = TextAnchor.UpperCenter;

            buyPlotButton = UIKit.Button(list, "", () => Game.Run(Game.Farm.BuyPlot()), Theme.ButtonAlt);
            UIKit.Size(buyPlotButton, h: 120);
        }

        void RebuildCards()
        {
            UIKit.Clear(grid);
            cards.Clear();
            for (int i = 0; i < Game.Farm.Data.plots.Count; i++)
                cards.Add(CreateCard(i));
        }

        PlotCard CreateCard(int index)
        {
            var c = new PlotCard();
            var bg = UIKit.Panel(grid, Theme.Card, $"Plot{index}");
            UIKit.VLayout(bg, 10, 18);

            c.title = UIKit.Label(bg, "", Theme.FontNormal, TextAnchor.MiddleCenter, Theme.Text, FontStyle.Bold);
            UIKit.Size(c.title, h: 50);

            var soil = UIKit.Panel(bg.transform, Theme.Soil, "Soil");
            UIKit.Size(soil, h: 190);
            c.plant = UIKit.Panel(soil.transform, Color.clear, "Plant");
            c.plant.preserveAspect = true;
            var prt = c.plant.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0, 15);

            c.status = UIKit.Label(bg, "", Theme.FontSmall, TextAnchor.MiddleCenter, Theme.TextMuted);
            UIKit.Size(c.status, h: 80);

            UIKit.Label(bg, "Wzrost", 22, TextAnchor.LowerLeft, Theme.TextMuted);
            c.growth = UIKit.Bar(bg, Theme.Growth, 18);
            UIKit.Label(bg, "Woda", 22, TextAnchor.LowerLeft, Theme.TextMuted);
            c.water = UIKit.Bar(bg, Theme.Water, 18);

            c.primary = UIKit.Button(bg, "", () => OnPrimary(index));
            UIKit.Size(c.primary, h: 80);
            c.primaryText = UIKit.ButtonText(c.primary);

            c.speedUp = UIKit.Button(bg, $"+1h za {FarmService.SpeedUpGemCost} diament",
                () => Game.Run(Game.Farm.SpeedUp(index, GameClock.NowTicks)), Theme.ButtonGem, Theme.FontSmall);
            UIKit.Size(c.speedUp, h: 60);
            return c;
        }

        public override void Refresh()
        {
            if (cards.Count != Game.Farm.Data.plots.Count) RebuildCards();
            UpdateCards();

            bool canBuy = Game.Farm.Data.plots.Count < FarmService.MaxPlots;
            buyPlotButton.gameObject.SetActive(canBuy);
            UIKit.ButtonText(buyPlotButton).text = $"Kup nową grządkę ({Game.Farm.NextPlotPrice} monet)";
        }

        public override void OnSecond() => UpdateCards();

        void UpdateCards()
        {
            long now = GameClock.NowTicks;
            var farm = Game.Farm;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                var p = farm.Data.plots[i];
                var def = farm.Get(p.plantId);
                var state = PlotLogic.GetState(p, def, now);
                float progress = PlotLogic.GrowthProgress(p, def);

                c.growth.Set(progress);
                c.water.Set(PlotLogic.WaterLevel(p, def, now));
                c.speedUp.gameObject.SetActive(state == PlotState.Growing || state == PlotState.NeedsWater);

                // Roślina: grafika etapu wzrostu, a gdy jej brak - kolorowy kwadrat rosnący z postępem.
                if (def != null)
                {
                    c.title.text = def.displayName;
                    var stage = PickStage(def, progress);
                    c.plant.sprite = stage;
                    c.plant.color = state == PlotState.Withered ? new Color(0.45f, 0.35f, 0.2f)
                        : stage != null ? Color.white : def.color;
                    float size = Mathf.Lerp(30, 160, progress);
                    c.plant.rectTransform.sizeDelta = new Vector2(size, size);
                }
                else
                {
                    c.title.text = $"Grządka {i + 1}";
                    c.plant.color = Color.clear;
                }

                switch (state)
                {
                    case PlotState.Empty:
                        c.status.text = "Pusta grządka";
                        SetPrimary(c, "Posadź", Theme.Button);
                        break;
                    case PlotState.Growing:
                        double toReady = PlotLogic.SecondsToReady(p, def);
                        double toDry = PlotLogic.SecondsToDry(p, now);
                        c.status.text = toReady <= toDry
                            ? $"Gotowa za {GameClock.FormatDuration(toReady)}"
                            : $"Gotowa za {GameClock.FormatDuration(toReady)}\nWoda na {GameClock.FormatDuration(toDry)}";
                        SetPrimary(c, "Podlej", Theme.ButtonAlt);
                        break;
                    case PlotState.NeedsWater:
                        c.status.text = $"Sucho! Nie rośnie.\nUschnie za {GameClock.FormatDuration(PlotLogic.SecondsToWither(p, def, now))}";
                        SetPrimary(c, "Podlej!", Theme.Water);
                        break;
                    case PlotState.Ready:
                        c.status.text = "Gotowa do zbioru!";
                        SetPrimary(c, "Zbierz", Theme.Growth);
                        break;
                    case PlotState.Withered:
                        c.status.text = "Roślina uschła";
                        SetPrimary(c, "Usuń", Theme.ButtonDanger);
                        break;
                }
            }
        }

        static Sprite PickStage(PlantDefinition def, float progress)
        {
            if (def.growthStages != null && def.growthStages.Length > 0)
            {
                int idx = Mathf.Min(def.growthStages.Length - 1, (int)(progress * def.growthStages.Length));
                return def.growthStages[idx];
            }
            return progress >= 1f ? def.icon : null;
        }

        static void SetPrimary(PlotCard c, string label, Color color)
        {
            c.primaryText.text = label;
            c.primary.image.color = color;
        }

        void OnPrimary(int index)
        {
            long now = GameClock.NowTicks;
            var farm = Game.Farm;
            switch (farm.GetState(index, now))
            {
                case PlotState.Empty: OpenSeedPicker(index); break;
                case PlotState.Growing:
                case PlotState.NeedsWater: Game.Run(farm.Water(index, now)); break;
                case PlotState.Ready: Game.Run(farm.Harvest(index, now)); break;
                case PlotState.Withered: Game.Run(farm.ClearPlot(index)); break;
            }
        }

        void OpenSeedPicker(int plot)
        {
            var list = Ui.OpenModal("Co posadzić?");
            var farm = Game.Farm;
            bool any = false;
            foreach (var def in farm.Plants)
            {
                int count = farm.SeedCount(def.id);
                if (count <= 0) continue;
                any = true;
                var row = UIKit.Row(list, 130, Theme.Card);
                UIKit.ColorSwatch(row, def.color, 90, def.icon);
                var info = UIKit.Label(row,
                    $"{def.displayName}  x{count}\nRośnie {GameClock.FormatDuration(def.growMinutes * 60)}, woda co {GameClock.FormatDuration(def.waterEveryMinutes * 60)}",
                    Theme.FontSmall);
                UIKit.Size(info, flexW: 1);
                string id = def.id;
                var b = UIKit.Button(row, "Posadź", () =>
                {
                    Game.Run(farm.Plant(plot, id, GameClock.NowTicks));
                    Ui.CloseModal();
                });
                UIKit.Size(b, w: 220, flexW: 0);
            }

            if (!any)
            {
                UIKit.Label(list, "Nie masz żadnych nasion. Kup je w sklepie.", Theme.FontNormal);
                var b = UIKit.Button(list, "Idź do sklepu", Ui.ShowShop);
                UIKit.Size(b, h: 110);
            }
        }
    }
}
