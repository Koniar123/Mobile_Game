using System;

namespace FarmGame.Core
{
    /// <summary>
    /// Jedno źródło "prawdziwego" czasu w grze. Wszystkie timery liczą się od czasu UTC,
    /// więc roślina rośnie także wtedy, gdy gra jest zamknięta.
    /// DebugOffsetTicks pozwala w edytorze "przewinąć czas" (np. +1h) bez czekania.
    /// </summary>
    public static class GameClock
    {
        public static long DebugOffsetTicks;

        public static DateTime UtcNow => DateTime.UtcNow.AddTicks(DebugOffsetTicks);
        public static long NowTicks => UtcNow.Ticks;

        public static long Seconds(double s) => TimeSpan.FromSeconds(s).Ticks;
        public static long Minutes(double m) => TimeSpan.FromMinutes(m).Ticks;
        public static double ToSeconds(long ticks) => TimeSpan.FromTicks(ticks).TotalSeconds;

        /// <summary>"1h 05m", "12m 30s", "45s".</summary>
        public static string FormatDuration(double seconds)
        {
            if (seconds < 0) seconds = 0;
            var t = TimeSpan.FromSeconds(Math.Ceiling(seconds));
            if (t.TotalDays >= 1) return $"{(int)t.TotalDays}d {t.Hours}h";
            if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
            if (t.TotalMinutes >= 1) return $"{t.Minutes}m {t.Seconds:00}s";
            return $"{t.Seconds}s";
        }
    }
}
