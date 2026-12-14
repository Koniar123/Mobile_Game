using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

// Sprawdza prawdziwy czas w internecie (nagłówek "Date" odpowiedzi serwera).
// Gdy zegar telefonu jest przestawiony o ponad 10 minut, gra liczy dni według czasu z sieci.
// Bez internetu gra używa zegara telefonu (z ochroną przed cofaniem - GameClock.FloorTicks).
// Tworzy się sama - nie trzeba nic dodawać na scenie.
public class TimeSync : MonoBehaviour
{
    const string Url = "https://www.google.com/generate_204";
    static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(10);

    public static bool Synced { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("TimeSync");
        DontDestroyOnLoad(go);
        go.AddComponent<TimeSync>();
    }

    void Start() => StartCoroutine(Sync());

    void OnApplicationPause(bool paused)
    {
        if (!paused) StartCoroutine(Sync());
    }

    IEnumerator Sync()
    {
        using (var req = UnityWebRequest.Head(Url))
        {
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;

            string header = req.GetResponseHeader("Date");
            if (string.IsNullOrEmpty(header)) yield break;
            DateTime serverUtc;
            if (!DateTime.TryParse(header, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out serverUtc))
                yield break;

            var diff = serverUtc - DateTime.UtcNow;
            long offset = diff.Duration() > Tolerance ? diff.Ticks : 0;
            if (offset != GameClock.NetworkOffsetTicks)
            {
                GameClock.NetworkOffsetTicks = offset;
                if (offset != 0) Debug.LogWarning($"Phone clock is off by {diff.TotalHours:0.0} h - using network time.");
                if (FarmManager.Instance != null) FarmManager.Instance.OnClockChanged();
            }
            // Telefon miał kiedyś datę z przyszłości? Czas z sieci jest wiarygodny - zdejmujemy blokadę.
            if (GameClock.FloorTicks > GameClock.UnclampedTicks)
            {
                GameClock.FloorTicks = GameClock.UnclampedTicks;
                var farm = FarmManager.Instance;
                if (farm != null) { farm.Data.maxSeenTicks = GameClock.FloorTicks; farm.OnClockChanged(); }
            }
            Synced = true;
        }
    }
}
