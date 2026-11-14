using System;

namespace FarmGame.Core
{
    public enum PlotState { Empty, Growing, NeedsWater, Ready, Withered }

    /// <summary>
    /// Czysta logika wzrostu (bez Unity) - łatwo ją testować.
    /// Roślina rośnie tylko wtedy, gdy ma wodę. Jedno podlanie starcza na waterEveryMinutes.
    /// Jeśli stoi sucha dłużej niż witherAfterDryMinutes (i nie jest gotowa), usycha.
    /// </summary>
    public static class PlotLogic
    {
        public static void Plant(PlotData p, PlantDefinition def, long now)
        {
            p.Clear();
            p.plantId = def.id;
            p.plantedTicks = now;
            p.lastUpdateTicks = now;
            p.waterUntilTicks = now + GameClock.Minutes(def.waterEveryMinutes); // nasiona sadzimy podlane
        }

        public static void Advance(PlotData p, PlantDefinition def, long now)
        {
            if (p.IsEmpty || p.withered || def == null) return;

            long wetEnd = Math.Min(now, p.waterUntilTicks);
            if (wetEnd > p.lastUpdateTicks)
                p.grownSeconds += GameClock.ToSeconds(wetEnd - p.lastUpdateTicks);

            double total = def.growMinutes * 60.0;
            if (p.grownSeconds >= total)
            {
                p.grownSeconds = total;
            }
            else if (now > p.waterUntilTicks &&
                     GameClock.ToSeconds(now - p.waterUntilTicks) > def.witherAfterDryMinutes * 60.0)
            {
                p.withered = true;
            }

            if (now > p.lastUpdateTicks) p.lastUpdateTicks = now;
        }

        public static void Water(PlotData p, PlantDefinition def, long now)
        {
            Advance(p, def, now);
            if (p.IsEmpty || p.withered) return;
            p.waterUntilTicks = now + GameClock.Minutes(def.waterEveryMinutes);
        }

        public static PlotState GetState(PlotData p, PlantDefinition def, long now)
        {
            if (p.IsEmpty || def == null) return PlotState.Empty;
            if (p.withered) return PlotState.Withered;
            if (p.grownSeconds >= def.growMinutes * 60.0) return PlotState.Ready;
            if (now >= p.waterUntilTicks) return PlotState.NeedsWater;
            return PlotState.Growing;
        }

        public static float GrowthProgress(PlotData p, PlantDefinition def)
        {
            if (p.IsEmpty || def == null) return 0f;
            return (float)Math.Min(1.0, p.grownSeconds / (def.growMinutes * 60.0));
        }

        public static float WaterLevel(PlotData p, PlantDefinition def, long now)
        {
            if (p.IsEmpty || def == null) return 0f;
            double left = GameClock.ToSeconds(p.waterUntilTicks - now);
            return (float)Math.Max(0, Math.Min(1, left / (def.waterEveryMinutes * 60.0)));
        }

        public static double SecondsToReady(PlotData p, PlantDefinition def) =>
            p.IsEmpty || def == null ? 0 : Math.Max(0, def.growMinutes * 60.0 - p.grownSeconds);

        public static double SecondsToDry(PlotData p, long now) =>
            Math.Max(0, GameClock.ToSeconds(p.waterUntilTicks - now));

        public static double SecondsToWither(PlotData p, PlantDefinition def, long now) =>
            Math.Max(0, GameClock.ToSeconds(p.waterUntilTicks - now) + def.witherAfterDryMinutes * 60.0);

        /// <summary>Kiedy roślina będzie gotowa (jeśli wystarczy jej wody) - null, jeśli wcześniej wyschnie.</summary>
        public static DateTime? ReadyAtUtc(PlotData p, PlantDefinition def, long now)
        {
            if (GetState(p, def, now) != PlotState.Growing) return null;
            double toReady = SecondsToReady(p, def);
            if (toReady > SecondsToDry(p, now)) return null;
            return new DateTime(now, DateTimeKind.Utc).AddSeconds(toReady);
        }
    }
}
