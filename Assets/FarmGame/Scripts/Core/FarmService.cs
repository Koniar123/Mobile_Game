using System;
using System.Collections.Generic;
using System.Linq;

namespace FarmGame.Core
{
    public readonly struct ActionResult
    {
        public readonly bool Ok;
        public readonly string Message;
        ActionResult(bool ok, string msg) { Ok = ok; Message = msg; }
        public static ActionResult Success(string msg = null) => new ActionResult(true, msg);
        public static ActionResult Fail(string msg) => new ActionResult(false, msg);
    }

    /// <summary>
    /// Cała logika farmy i ekwipunku. Nie zależy od UI - UI tylko woła metody i słucha eventu Changed.
    /// </summary>
    public class FarmService
    {
        public const int MaxPlots = 12;
        public const int SpeedUpGemCost = 1;
        public const double SpeedUpMinutes = 60;

        public SaveData Data { get; }
        public IReadOnlyList<PlantDefinition> Plants => plants;
        public event Action Changed;

        readonly List<PlantDefinition> plants;
        readonly Dictionary<string, PlantDefinition> byId;
        readonly Random rng;

        public FarmService(SaveData data, List<PlantDefinition> plantDefs)
        {
            Data = data;
            plants = plantDefs;
            byId = plantDefs.ToDictionary(p => p.id);
            rng = new Random(data.rngSeed ^ Environment.TickCount);
        }

        public PlantDefinition Get(string id) =>
            id != null && byId.TryGetValue(id, out var d) ? d : null;

        public void NotifyChanged() => Changed?.Invoke();

        // ---------- Poziom ----------
        public int Level => 1 + (int)Math.Floor(Math.Sqrt(Data.xp / 20.0));
        public int XpForLevel(int level) => 20 * (level - 1) * (level - 1);

        // ---------- Grządki ----------
        public void TickAll(long now)
        {
            foreach (var p in Data.plots) PlotLogic.Advance(p, Get(p.plantId), now);
        }

        public PlotState GetState(int plot, long now) =>
            PlotLogic.GetState(Data.plots[plot], Get(Data.plots[plot].plantId), now);

        public int NextPlotPrice => 50 * (1 << Math.Max(0, Data.plots.Count - 4));

        public ActionResult BuyPlot()
        {
            if (Data.plots.Count >= MaxPlots) return ActionResult.Fail("Masz już maksymalną liczbę grządek.");
            int price = NextPlotPrice;
            if (Data.coins < price) return ActionResult.Fail($"Brakuje monet ({price}).");
            Data.coins -= price;
            Data.plots.Add(new PlotData());
            NotifyChanged();
            return ActionResult.Success("Nowa grządka!");
        }

        public ActionResult Plant(int plot, string plantId, long now)
        {
            var p = Data.plots[plot];
            var def = Get(plantId);
            if (def == null) return ActionResult.Fail("Nieznana roślina.");
            if (!p.IsEmpty) return ActionResult.Fail("Grządka jest zajęta.");
            if (Level < def.unlockLevel) return ActionResult.Fail($"Wymagany poziom {def.unlockLevel}.");
            if (!TakeSeed(plantId)) return ActionResult.Fail($"Nie masz nasion: {def.displayName}.");
            PlotLogic.Plant(p, def, now);
            NotifyChanged();
            return ActionResult.Success($"Posadzono: {def.displayName}");
        }

        public ActionResult Water(int plot, long now)
        {
            var p = Data.plots[plot];
            var def = Get(p.plantId);
            if (p.IsEmpty || p.withered) return ActionResult.Fail("Nie ma czego podlać.");
            PlotLogic.Water(p, def, now);
            NotifyChanged();
            return ActionResult.Success($"Podlano: {def.displayName}");
        }

        public ActionResult Harvest(int plot, long now)
        {
            var p = Data.plots[plot];
            var def = Get(p.plantId);
            PlotLogic.Advance(p, def, now);
            if (PlotLogic.GetState(p, def, now) != PlotState.Ready)
                return ActionResult.Fail("Roślina jeszcze nie urosła.");

            int amount = 1 + (rng.NextDouble() < 0.3 ? 1 : 0);
            var rarity = RarityInfo.Roll(rng);
            AddCrop(def.id, rarity, amount);
            Data.xp += def.xpOnHarvest;
            p.Clear();
            NotifyChanged();
            return ActionResult.Success($"Zebrano {amount}x {def.displayName} ({RarityInfo.Name(rarity)})");
        }

        public ActionResult ClearPlot(int plot)
        {
            Data.plots[plot].Clear();
            NotifyChanged();
            return ActionResult.Success("Grządka wyczyszczona.");
        }

        /// <summary>Punkt monetyzacji: diament przyspiesza wzrost o godzinę i podlewa roślinę.</summary>
        public ActionResult SpeedUp(int plot, long now)
        {
            var p = Data.plots[plot];
            var def = Get(p.plantId);
            var state = PlotLogic.GetState(p, def, now);
            if (state != PlotState.Growing && state != PlotState.NeedsWater)
                return ActionResult.Fail("Tej rośliny nie da się przyspieszyć.");
            if (Data.gems < SpeedUpGemCost) return ActionResult.Fail("Brakuje diamentów.");
            Data.gems -= SpeedUpGemCost;
            PlotLogic.Water(p, def, now);
            p.grownSeconds = Math.Min(def.growMinutes * 60.0, p.grownSeconds + SpeedUpMinutes * 60.0);
            NotifyChanged();
            return ActionResult.Success("Przyspieszono o 1h!");
        }

        // ---------- Nasiona ----------
        public int SeedCount(string plantId) => Data.seeds.FirstOrDefault(s => s.plantId == plantId)?.count ?? 0;

        public void AddSeeds(string plantId, int count)
        {
            var s = Data.seeds.FirstOrDefault(x => x.plantId == plantId);
            if (s == null) Data.seeds.Add(s = new SeedStack { plantId = plantId });
            s.count += count;
        }

        bool TakeSeed(string plantId)
        {
            var s = Data.seeds.FirstOrDefault(x => x.plantId == plantId);
            if (s == null || s.count <= 0) return false;
            s.count--;
            if (s.count == 0) Data.seeds.Remove(s);
            return true;
        }

        public ActionResult BuySeeds(string plantId, int count, int unitPrice)
        {
            var def = Get(plantId);
            if (def == null) return ActionResult.Fail("Nieznana roślina.");
            if (Level < def.unlockLevel) return ActionResult.Fail($"Wymagany poziom {def.unlockLevel}.");
            int total = unitPrice * count;
            if (Data.coins < total) return ActionResult.Fail($"Brakuje monet ({total}).");
            Data.coins -= total;
            AddSeeds(plantId, count);
            NotifyChanged();
            return ActionResult.Success($"Kupiono {count}x nasiona: {def.displayName}");
        }

        // ---------- Plony (karty) ----------
        public int CropCount(string plantId, Rarity r) =>
            Data.crops.FirstOrDefault(c => c.plantId == plantId && c.rarity == r)?.count ?? 0;

        public void AddCrop(string plantId, Rarity r, int count)
        {
            var c = Data.crops.FirstOrDefault(x => x.plantId == plantId && x.rarity == r);
            if (c == null) Data.crops.Add(c = new CropStack { plantId = plantId, rarity = r });
            c.count += count;
        }

        public bool TakeCrop(string plantId, Rarity r, int count)
        {
            var c = Data.crops.FirstOrDefault(x => x.plantId == plantId && x.rarity == r);
            if (c == null || c.count < count) return false;
            c.count -= count;
            if (c.count == 0) Data.crops.Remove(c);
            return true;
        }
    }
}
