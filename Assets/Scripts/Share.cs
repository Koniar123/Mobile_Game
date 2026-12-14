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

    // Zaproszenie z aktualnymi osiągnięciami gracza i kodem prezentowym dla znajomego.
    // Zapraszający dostaje skrzynkę (raz dziennie), znajomy po wpisaniu kodu - 2 skrzynki i płatki.
    public static void Invite()
    {
        var farm = FarmManager.Instance;
        var d = farm.Data;
        Text(L.F("I'm growing a flower farm by going for real walks! My streak: {0}, flowers found: {1}. Join me:",
                 L.Days(d.bestStreak), d.atlas.Count) + "\n" + StoreLink + "\n" +
             L.F("Enter my code {0} in the game menu for a gift: 2 chests and {1}!", MyCode, L.Petals(FriendGiftPetals)) + "\n" +
             L.F("Then let's race: who walks more this week? This week I have {0} points!", Rivals.MyWeekXp));
        d.invitesSent++;
        if (d.shareRewardDay != GameClock.Today)
        {
            d.shareRewardDay = GameClock.Today;
            Chests.Give(1, L.T("Thanks for inviting a friend! +1 garden chest"));
        }
        farm.Save();
    }

    // ---------------- KOD OD ZNAJOMEGO ----------------

    public const int FriendGiftPetals = 50;
    const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // bez 0/O i 1/I - łatwo przepisać

    // Własny kod gracza: 5 losowych znaków + 1 znak kontrolny (literówki są od razu wykrywane).
    public static string MyCode
    {
        get
        {
            string code = PlayerPrefs.GetString("friend_code", "");
            if (code.Length == 6) return code;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 5; i++) sb.Append(Alphabet[Random.Range(0, Alphabet.Length)]);
            sb.Append(Check(sb.ToString()));
            code = sb.ToString();
            PlayerPrefs.SetString("friend_code", code);
            PlayerPrefs.Save();
            return code;
        }
    }

    static char Check(string five)
    {
        int sum = 7;
        for (int i = 0; i < five.Length; i++) sum = sum * 31 + Alphabet.IndexOf(five[i]) * (i + 3);
        return Alphabet[((sum % Alphabet.Length) + Alphabet.Length) % Alphabet.Length];
    }

    public static bool IsValid(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length != 6) return false;
        foreach (char c in code) if (Alphabet.IndexOf(c) < 0) return false;
        return Check(code.Substring(0, 5)) == code[5];
    }

    // Okienko z polem na kod (raz na grę).
    public static void EnterCode()
    {
        var farm = FarmManager.Instance;
        if (farm.Data.friendCodeUsed) { farm.Message(L.T("You already used a friend's code.")); return; }
        Dialog dialog = null;
        TMPro.TMP_InputField field = null;
        dialog = Dialog.Show(L.T("Friend's code"), L.F("Got a code from a friend? Enter it for 2 chests and {0}!", L.Petals(FriendGiftPetals)),
            Dialog.Btn(L.T("Get gift"), Theme.Green, () => Redeem(field != null ? field.text : "", dialog), true),
            Dialog.Btn(L.T("Cancel")));
        if (dialog != null) field = UiKit.InputField(dialog.Content, "ABC123", 6);
    }

    static void Redeem(string raw, Dialog dialog)
    {
        var farm = FarmManager.Instance;
        string code = (raw ?? "").Trim().ToUpperInvariant().Replace('0', 'O').Replace('1', 'I');
        code = code.Replace('O', 'Q').Replace('I', 'J');   // litery, których nie ma w kodach - najczęstsze pomyłki
        if (!IsValid(code) || code == MyCode)
        {
            GameFeel.Play(Sfx.Error, true);
            farm.Message(code == MyCode ? L.T("That's your own code - send it to a friend!") : L.T("This code doesn't look right. Check it and try again."));
            return;
        }
        farm.Data.friendCodeUsed = true;
        Rivals.AddFriend(code, true);   // od razu ścigamy się z osobą, która nas zaprosiła
        farm.AddPetals(FriendGiftPetals);
        Chests.Give(2);
        Analytics.Event("friend_code_used");
        Fx.Confetti();
        GameFeel.Play(Sfx.LevelUp, true);
        farm.Message(L.F("Gift from a friend: 2 chests and {0}!", L.Petals(FriendGiftPetals)));
        farm.Save();
        if (dialog != null) dialog.Close();
    }

    public static void RareFind(FlowerData f)
    {
        Text(L.F("I just found a very rare {0} on a walk in Flower Farm!", L.Name(f)) + "\n" + StoreLink);
    }
}
