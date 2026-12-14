using UnityEngine;

// Udostępnianie (systemowe okienko Androida "Udostępnij": Messenger, WhatsApp, Instagram...).
// Polecenie od znajomego to najtańszy sposób na nowych graczy.
public static class Share
{
    public static string StoreLink => "https://play.google.com/store/apps/details?id=" + Application.identifier;

    public static void Text(string text)
    {
        Analytics.Event("share");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, L.T("Share")))
                    activity.Call("startActivity", chooser);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("Share failed: " + e.Message); }
#else
        GUIUtility.systemCopyBuffer = text;
        Debug.Log("[Share] " + text);
#endif
    }

    // Zaproszenie z aktualnymi osiągnięciami gracza - konkretne liczby ciekawią bardziej niż reklama.
    public static void Invite()
    {
        var d = FarmManager.Instance.Data;
        Text(L.F("I'm growing a flower farm by going for real walks! My streak: {0}, flowers found: {1}. Join me:",
                 L.Days(d.bestStreak), d.atlas.Count) + "\n" + StoreLink);
    }

    public static void RareFind(FlowerData f)
    {
        Text(L.F("I just found a very rare {0} on a walk in Flower Farm!", L.Name(f)) + "\n" + StoreLink);
    }
}
