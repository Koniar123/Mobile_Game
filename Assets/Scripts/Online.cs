using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Połączenie z serwerem: Firebase Realtime Database przez zwykłe zapytania HTTPS (bez dodatkowych wtyczek).
// Gracz loguje się anonimowo (bez e-maila i hasła) - Firebase daje mu tylko niewidoczny identyfikator.
//
// JAK WŁĄCZYĆ (szczegóły w docs/rywalizacja.md):
//  1. console.firebase.google.com -> projekt -> Authentication -> włącz "Anonymous".
//  2. Realtime Database -> utwórz bazę -> zakładka Rules -> wklej docs/firebase-rules.json.
//  3. Wpisz poniżej adres bazy i "Web API Key" (Ustawienia projektu -> Ogólne).
public class Online : MonoBehaviour
{
    public const string DatabaseUrl = "";   // np. "https://flower-farm-default-rtdb.europe-west1.firebasedatabase.app"
    public const string ApiKey = "";        // np. "AIzaSy..."

    public static bool Configured => DatabaseUrl.Length > 0 && ApiKey.Length > 0;

    static Online host;
    static string idToken;
    static float tokenUntil;
    static bool authing;

    public static string Uid => PlayerPrefs.GetString("fb_uid", "");

    static Online Host
    {
        get
        {
            if (host != null) return host;
            var go = new GameObject("Online");
            DontDestroyOnLoad(go);
            host = go.AddComponent<Online>();
            return host;
        }
    }

    // ---------------- ZAPYTANIA ----------------

    public static void Get(string path, string query, Action<object> ok, Action<string> fail = null)
    {
        if (!Configured) { fail?.Invoke("not configured"); return; }
        Host.StartCoroutine(Host.Request("GET", path, query, null, ok, fail));
    }

    // method: PUT (zastąp), PATCH (zmień część pól), DELETE (usuń).
    public static void Send(string method, string path, object body, Action<object> ok = null, Action<string> fail = null)
    {
        if (!Configured) { fail?.Invoke("not configured"); return; }
        Host.StartCoroutine(Host.Request(method, path, null, body, ok, fail));
    }

    IEnumerator Request(string method, string path, string query, object body, Action<object> ok, Action<string> fail)
    {
        string error = null;
        yield return EnsureAuth(e => error = e);
        if (error != null) { fail?.Invoke(error); yield break; }

        string url = DatabaseUrl.TrimEnd('/') + "/" + path + ".json?auth=" + idToken + (string.IsNullOrEmpty(query) ? "" : "&" + query);
        using (var req = new UnityWebRequest(url, method))
        {
            req.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(MiniJson.Write(body)));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.timeout = 15;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                if (req.responseCode == 401) tokenUntil = 0;   // token wygasł - następnym razem odnowimy
                fail?.Invoke(req.error);
                yield break;
            }
            ok?.Invoke(MiniJson.Parse(req.downloadHandler.text));
        }
    }

    // ---------------- LOGOWANIE ANONIMOWE ----------------

    IEnumerator EnsureAuth(Action<string> done)
    {
        while (authing) yield return null;
        if (!string.IsNullOrEmpty(idToken) && Time.realtimeSinceStartup < tokenUntil) { done(null); yield break; }
        authing = true;

        string refresh = PlayerPrefs.GetString("fb_refresh", "");
        UnityWebRequest req;
        if (refresh.Length > 0)
        {
            req = new UnityWebRequest("https://securetoken.googleapis.com/v1/token?key=" + ApiKey, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(refresh)));
            req.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
        }
        else
        {
            req = new UnityWebRequest("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + ApiKey, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}"));
            req.SetRequestHeader("Content-Type", "application/json");
        }
        req.downloadHandler = new DownloadHandlerBuffer();
        req.timeout = 15;
        yield return req.SendWebRequest();

        string error = null;
        if (req.result != UnityWebRequest.Result.Success)
        {
            error = req.error;
            if (refresh.Length > 0 && req.responseCode == 400) PlayerPrefs.DeleteKey("fb_refresh");   // zły token - zaloguj od nowa
        }
        else
        {
            var d = MiniJson.Obj(MiniJson.Parse(req.downloadHandler.text));
            // Odpowiedzi obu adresów różnią się nazwami pól.
            idToken = MiniJson.S(d, refresh.Length > 0 ? "id_token" : "idToken");
            string newRefresh = MiniJson.S(d, refresh.Length > 0 ? "refresh_token" : "refreshToken");
            string uid = MiniJson.S(d, refresh.Length > 0 ? "user_id" : "localId");
            if (newRefresh.Length > 0) PlayerPrefs.SetString("fb_refresh", newRefresh);
            if (uid.Length > 0) PlayerPrefs.SetString("fb_uid", uid);
            PlayerPrefs.Save();
            tokenUntil = Time.realtimeSinceStartup + 50 * 60;   // token jest ważny godzinę
            if (string.IsNullOrEmpty(idToken)) error = "no token";
        }
        req.Dispose();
        authing = false;
        done(error);
    }
}
