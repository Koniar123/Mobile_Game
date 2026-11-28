using System;

// Jeden "zegar" gry. Liczymy w DNIACH, bo najważniejsze jest codzienne podlewanie.
// DebugOffsetTicks pozwala w testach przeskoczyć do następnego dnia.
public static class GameClock
{
    public static long DebugOffsetTicks;

    public static DateTime Now => DateTime.Now.AddTicks(DebugOffsetTicks);

    // Numer dzisiejszego dnia (zmienia się o północy czasu lokalnego).
    public static int Today => (int)(Now.Date - new DateTime(2024, 1, 1)).TotalDays;

    public static void SkipDays(int days) => DebugOffsetTicks += TimeSpan.FromDays(days).Ticks;
}