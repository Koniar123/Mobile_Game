using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

// Przypomnienia o podlewaniu (powiadomienia na Androidzie).
// Przy każdym wyjściu z gry planujemy je od nowa, zależnie od tego, czy dziś już podlewałeś.
// Siedzi na GameManager.
public class ReminderManager : MonoBehaviour
{
    [SerializeField] int reminderHour = 18;     // domyślna godzina przypomnienia (czas lokalny)

    const string ChannelId = "watering";
    const string HourKey = "settings_reminder_hour";

    // Godzina przypomnienia z ustawień; -1 = przypomnienia wyłączone.
    public static int Hour
    {
        get => PlayerPrefs.GetInt(HourKey, 18);
        set { PlayerPrefs.SetInt(HourKey, value); PlayerPrefs.Save(); }
    }

    IEnumerator Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
            ChannelId, L.T("Watering reminders"), L.T("Reminds you to water your flowers"), Importance.Default));

        // Android 13+ wymaga zgody na powiadomienia. Pytamy dopiero po samouczku -
        // w pierwszych sekundach gry ludzie odruchowo odmawiają.
        while (Tutorial.Active) yield return new WaitForSecondsRealtime(1f);
        var request = new PermissionRequest();
        while (request.Status == PermissionStatus.RequestPending) yield return null;
#endif
        CancelAll();   // gracz jest w grze - stare przypomnienia są niepotrzebne
        yield break;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Schedule();
        else CancelAll();
    }

    void OnApplicationQuit() => Schedule();

    void Schedule()
    {
        var farm = FarmManager.Instance;
        if (farm == null || farm.Data == null) return;
        CancelAll();
        int hour = PlayerPrefs.HasKey(HourKey) ? Hour : reminderHour;
        if (hour < 0) return;   // gracz wyłączył przypomnienia

        bool hasPlants = farm.Data.plots.Exists(p => !p.IsEmpty && !p.dead);
        bool caredToday = farm.Data.lastCareDay == GameClock.Today;
        int streak = farm.CurrentStreak;

        // Najbliższe przypomnienie: dziś o 18:00 (jeśli jeszcze nie podlewałeś), inaczej jutro.
        DateTime now = DateTime.Now;
        DateTime first = now.Date.AddHours(hour);
        if (caredToday || now >= first) first = first.AddDays(1);

        bool blooming = farm.Data.plots.Exists(p => farm.IsBloomed(p));
        string title = blooming ? L.T("Your flowers are blooming!")
                     : hasPlants ? L.T("Your flowers are thirsty!") : L.T("Your farm is waiting");
        // Na zmianę: przypomnienie o serii i wiadomość "od Lili" (brzmi jak od znajomej, nie od aplikacji).
        string text = GameClock.Today % 2 == 0
            ? SelfCare.ReminderLine(hasPlants)
            : hasPlants
                ? (streak > 0 ? L.F("Water them today to keep your {0} streak!", L.Days(streak)) : L.T("Water them today so they can grow."))
                : L.T("Plant some seeds and start a new streak!");
        // Jedno przypomnienie dziennie wystarczy - więcej irytuje i ludzie wyłączają powiadomienia.
        Send(title, text, first);
    }

    void Send(string title, string text, DateTime when)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var n = new AndroidNotification(title, text, when);
        AndroidNotificationCenter.SendNotification(n, ChannelId);
#else
        Debug.Log($"[Reminder] {when:g}: {title} - {text}");
#endif
    }

    void CancelAll()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelAllScheduledNotifications();
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
#endif
    }
}
