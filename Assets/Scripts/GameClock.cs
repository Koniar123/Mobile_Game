using System;

// Jeden "zegar" gry. Liczymy w DNIACH, bo najważniejsze jest codzienne podlewanie.
//  - DebugOffsetTicks: przyciski testowe przeskakują do następnego dnia,
//  - NetworkOffsetTicks: poprawka z czasu serwera (TimeSync), gdy zegar telefonu jest przestawiony,
//  - FloorTicks: czas gry nigdy nie cofa się poniżej najpóźniejszego widzianego momentu,
//    więc cofnięcie daty w telefonie nie pozwala podlać "wczorajszych" roślin drugi raz.
public static class GameClock
{
    public static long DebugOffsetTicks;
    public static long NetworkOffsetTicks;
    public static long FloorTicks;

    // Czas bez "podłogi" (do porównania z czasem z sieci).
    public static long UnclampedTicks => DateTime.Now.Ticks + DebugOffsetTicks + NetworkOffsetTicks;

    public static DateTime Now
    {
        get
        {
            var now = DateTime.Now.AddTicks(DebugOffsetTicks + NetworkOffsetTicks);
            return now.Ticks < FloorTicks ? new DateTime(FloorTicks) : now;
        }
    }

    // Numer dzisiejszego dnia (zmienia się o północy czasu lokalnego).
    public static int Today => (int)(Now.Date - new DateTime(2024, 1, 1)).TotalDays;

    public static DateTime DayToDate(int day) => new DateTime(2024, 1, 1).AddDays(day);

    public static void SkipDays(int days) => DebugOffsetTicks += TimeSpan.FromDays(days).Ticks;
}
