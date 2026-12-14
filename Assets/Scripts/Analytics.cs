#if FIREBASE_ANALYTICS
using System.Collections.Generic;
#endif
using UnityEngine;

// Pomiar zdarzeń w grze: gdzie gracze odpadają (samouczek), czy wracają następnego dnia, co kupują.
// Bez tego nie wiadomo, co poprawić - doświadczenie innych twórców: dopiero dane z ~1000 graczy
// pokazały, że trzeba poprawić samouczek i trudność początku gry.
//
// Domyślnie zdarzenia trafiają tylko do konsoli. Żeby wysyłać je do Firebase:
//  1. Zaimportuj Firebase Analytics (FirebaseAnalytics.unitypackage) i dodaj google-services.json.
//  2. Player Settings > Other Settings > Scripting Define Symbols: dopisz FIREBASE_ANALYTICS.
public static class Analytics
{
#if FIREBASE_ANALYTICS
    static bool ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(t =>
        {
            ready = t.Result == Firebase.DependencyStatus.Available;
        });
    }
#endif

    // data: pary klucz, wartość, np. Event("buy", "item", "plot", "price", 20)
    public static void Event(string name, params object[] data)
    {
#if FIREBASE_ANALYTICS
        if (!ready) return;
        var p = new List<Firebase.Analytics.Parameter>();
        for (int k = 0; k + 1 < data.Length; k += 2)
        {
            string key = data[k].ToString();
            object value = data[k + 1];
            if (value is int i) p.Add(new Firebase.Analytics.Parameter(key, i));
            else if (value is float f) p.Add(new Firebase.Analytics.Parameter(key, f));
            else p.Add(new Firebase.Analytics.Parameter(key, value?.ToString() ?? ""));
        }
        Firebase.Analytics.FirebaseAnalytics.LogEvent(name, p.ToArray());
#else
        if (!Debug.isDebugBuild) return;
        var sb = new System.Text.StringBuilder("[Analytics] ").Append(name);
        for (int k = 0; k + 1 < data.Length; k += 2) sb.Append(' ').Append(data[k]).Append('=').Append(data[k + 1]);
        Debug.Log(sb.ToString());
#endif
    }

    // Kroki samouczka - lejek "ilu graczy doszło do którego kroku".
    public static void Tutorial(int step) => Event("tutorial_step", "step", step);
}
