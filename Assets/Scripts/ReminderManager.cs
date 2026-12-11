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
    [SerializeField] int reminderHour = 18;     // o której przypominać (czas lokalny)

    const string ChannelId = "watering";

    IEnumerator Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
            ChannelId, "Watering reminders", "Reminds you to water your flowers", Importance.Default));

        // Android 13+ wymaga zgody na powiadomienia.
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

        bool hasPlants = farm.Data.plots.Exists(p => !p.IsEmpty && !p.dead);
        bool caredToday = farm.Data.lastCareDay == GameClock.Today;
        int streak = farm.CurrentStreak;

        // Najbliższe przypomnienie: dziś o 18:00 (jeśli jeszcze nie podlewałeś), inaczej jutro.
        DateTime now = DateTime.Now;
        DateTime first = now.Date.AddHours(reminderHour);
        if (caredToday || now >= first) first = first.AddDays(1);

        string title = hasPlants ? "Your flowers are thirsty!" : "Your farm is waiting";
        string text = hasPlants
            ? (streak > 0 ? $"Water them today to keep your {streak}-day streak!" : "Water them today so they can grow.")
            : "Plant some seeds and start a new streak!";
        Send(title, text, first);

        // Drugie, na wypadek gdyby gracz zignorował pierwsze.
        Send("Don't lose your flowers!", "Plants without water lose health. Come back and take care of them.",
             first.AddDays(1));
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
