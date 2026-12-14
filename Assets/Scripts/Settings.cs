using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Okienka "z boku" gry: ustawienia, kalendarz serii, prośba o ocenę w sklepie.
public static class Settings
{
    // Adres polityki prywatności (wymagany przez Google Play).
    // Plik jest w docs/privacy-policy.html - wystarczy włączyć GitHub Pages albo wrzucić go na dowolną stronę
    // i wpisać tu jego adres.
    public const string PrivacyUrl = "https://koniar123.github.io/Mobile_Game/privacy-policy.html";

    static readonly int[] ReminderHours = { 8, 10, 12, 15, 18, 20, 21, -1 };

    static FarmManager Farm => FarmManager.Instance;

    // Adres społeczności (np. serwer Discord albo grupa na Facebooku). Pusty = wiersz się nie pokazuje.
    public const string CommunityUrl = "";

    // ---------------- MENU ----------------

    // Menu pod przyciskiem w górnym pasku.
    public static void OpenMenu()
    {
        var d = Dialog.Show(L.T("Menu"), null);
        if (d == null) return;
        Button b;
        TMP_Text t;
        int ready = Journal.ReadyCount;
        int chests = Chests.Count + (Chests.FreeAvailable ? 1 : 0);
        d.AddRow(chests > 0 ? L.F("Garden chests: {0}", chests) : L.T("Garden chests"), L.T("Open"),
                 chests > 0 ? Theme.Yellow : Theme.Gray, () => { d.Close(); Chests.ClaimFree(); Chests.Open(); }, out b, out t);
        int pass = GardenPass.ReadyCount;
        d.AddRow(pass > 0 ? L.F("My garden: level and Season Pass ({0} to claim!)", pass) : L.T("My garden: level and Season Pass"),
                 L.T("Open"), pass > 0 ? Theme.Green : Theme.Blue, () => { d.Close(); GardenPass.Open(); }, out b, out t);
        if (GardenLevel.Unlocked(GardenLevel.JournalLevel))
            d.AddRow(ready > 0 ? L.F("Gardener's journal ({0} to claim!)", ready) : L.T("Gardener's journal"),
                     L.T("Open"), ready > 0 ? Theme.Green : Theme.Blue, () => { d.Close(); Journal.Open(); }, out b, out t);
        d.AddRow(L.T("Garden looks"), L.T("Open"), Theme.Pink, () => { d.Close(); Skins.Open(); }, out b, out t);
        int rank = Rivals.HasFriends ? Rivals.MyRank : 0;
        d.AddRow(rank > 0 ? L.F("Friends race (you are #{0})", rank) : L.T("Friends race"), L.T("Open"), Theme.Yellow,
                 () => { d.Close(); Rivals.Open(); }, out b, out t);
        d.AddRow(L.F("Invite friends - your code: <b>{0}</b>", Share.MyCode), L.T("Share"), Theme.Purple, Share.Invite, out b, out t);
        if (!Farm.Data.friendCodeUsed)
            d.AddRow(L.T("Got a code from a friend?"), L.T("Enter"), Theme.Green, () => { d.Close(); Share.EnterCode(); }, out b, out t);
        if (!string.IsNullOrEmpty(CommunityUrl))
            d.AddRow(L.T("Join the community"), L.T("Open"), Theme.Blue, () => Application.OpenURL(CommunityUrl), out b, out t);
        d.AddRow(L.T("Settings"), L.T("Open"), Theme.Gray, () => { d.Close(); Open(); }, out b, out t);
    }

    // ---------------- USTAWIENIA ----------------

    public static void Open()
    {
        var d = Dialog.Show(L.T("Settings"), null);
        if (d == null) return;

        AddToggle(d, L.T("Sound effects"), () => GameFeel.SoundOn, v => GameFeel.SoundOn = v);
        AddToggle(d, L.T("Vibration"), () => GameFeel.HapticsOn, v => GameFeel.HapticsOn = v);
        AddToggle(d, L.T("Large text"), () => UiKit.LargeText, v => UiKit.LargeText = v);

        Button reminder;
        TMP_Text reminderLabel;
        d.AddRow(L.T("Daily reminder"), ReminderText(), Theme.Blue, null, out reminder, out reminderLabel);
        reminder.onClick.AddListener(() =>
        {
            int i = System.Array.IndexOf(ReminderHours, ReminderManager.Hour);
            ReminderManager.Hour = ReminderHours[(i + 1) % ReminderHours.Length];
            SetButtonText(reminder, ReminderText());
        });

        Button lang;
        TMP_Text langLabel;
        d.AddRow(L.T("Language"), L.PL ? "Polski" : "English", Theme.Blue, null, out lang, out langLabel);
        lang.onClick.AddListener(() =>
        {
            L.Current = L.PL ? L.Lang.EN : L.Lang.PL;
            d.Close();
            Open();   // otwieramy od nowa już w nowym języku
        });

        Button b;
        TMP_Text t;
        d.AddRow(L.T("Privacy policy"), L.T("Open"), Theme.Gray, () => Application.OpenURL(PrivacyUrl), out b, out t);
        d.AddRow(L.T("Like the game? Rate it!"), L.T("Rate"), Theme.Yellow, OpenStorePage, out b, out t);
        d.AddRow(L.T("Start a new farm"), L.T("Reset"), Theme.Red, ConfirmReset, out b, out t);

        d.AddText(L.F("Version {0}", Application.version), 26);
    }

    static void AddToggle(Dialog d, string text, System.Func<bool> get, System.Action<bool> set)
    {
        Button button;
        TMP_Text label;
        d.AddRow(text, get() ? L.T("On") : L.T("Off"), get() ? Theme.Green : Theme.Gray, null, out button, out label);
        button.onClick.AddListener(() =>
        {
            set(!get());
            SetButtonText(button, get() ? L.T("On") : L.T("Off"));
            button.targetGraphic.color = get() ? Theme.Green : Theme.Gray;
        });
    }

    static string ReminderText()
    {
        int h = ReminderManager.Hour;
        return h < 0 ? L.T("Off") : $"{h}:00";
    }

    static void SetButtonText(Button b, string text)
    {
        var t = b.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = text;
    }

    static void ConfirmReset()
    {
        Dialog.Show(L.T("Start over?"),
            L.T("Your whole farm, flowers, petals and streak will be deleted. This can't be undone."),
            Dialog.Btn(L.T("Delete everything"), Theme.Red, () => Farm.ResetGame()),
            Dialog.Btn(L.T("Cancel")));
    }

    // ---------------- OCENA W SKLEPIE ----------------

    public static void OpenStorePage()
    {
        Farm.Data.rateAsked = true;
        Farm.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.OpenURL("market://details?id=" + Application.identifier);
#else
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
#endif
    }

    // Prośba o ocenę w dobrym momencie (np. tydzień serii) - tylko raz.
    public static void MaybeAskForRating()
    {
        if (Farm.Data.rateAsked) return;
        Farm.Data.rateAsked = true;
        Farm.Save();
        Dialog.Show(L.T("Enjoying Flower Farm?"),
            L.T("A short review helps a lot - more players means more flowers and updates!"),
            Dialog.Btn(L.T("Rate the game"), Theme.Green, OpenStorePage),
            Dialog.Btn(L.T("Not now")));
    }

    // ---------------- KALENDARZ SERII ----------------

    public static void OpenStreak()
    {
        var d = Farm.Data;
        int streak = Farm.CurrentStreak;
        int next = FarmManager.NextMilestone(streak);
        int bonus = FarmManager.StreakBonusPercent(streak);

        string body = L.F("Best streak: {0}", L.Days(d.bestStreak)) + "\n" +
                      L.F("Market bonus now: +{0}%", bonus) + "\n" +
                      L.F("Next gift at {0} - rare seeds!", L.Days(next)) + "\n" +
                      L.F("Streak freezes: {0} (each protects your streak and plants for one missed day)", d.streakFreezes);

        var dialog = Dialog.Show(L.F("Streak: {0}", L.Days(streak)), body);
        if (dialog == null) return;

        // Ostatnie 7 dni: zielone kółko = dzień z opieką.
        var row = UiKit.HStack(dialog.Content, 12, "Week");
        UiKit.Size(row, 130);
        for (int i = 6; i >= 0; i--)
        {
            int day = GameClock.Today - i;
            bool cared = d.careDays.Contains(day);
            var cell = UiKit.VStack(row.transform, 6, 0, "Day");
            var dot = UiKit.Panel(cell.transform, cared ? Theme.Green : Theme.CardDark, "Dot", false);
            dot.sprite = UiKit.Circle;
            dot.preserveAspect = true;
            UiKit.Size(dot, 70);
            var label = UiKit.Label(cell.transform, L.WeekdayShort(GameClock.DayToDate(day)), 28,
                                    i == 0 ? Theme.Accent : Theme.TextMuted, true);
            UiKit.Size(label, 40);
        }

        // Thresholds of the market bonus.
        dialog.AddText(L.T("Market bonus: 3 days +5%, 7 days +10%, 14 days +20%, 30 days +30%"), 28);

        if (Farm.CanRepairStreak)
        {
            Button b;
            TMP_Text t;
            dialog.AddRow(L.F("Your {0} streak can still be saved!", L.Days(d.lostStreak)),
                L.Petals(Farm.StreakRepairPrice), Theme.Green, () => { if (Farm.RepairStreak()) dialog.Close(); }, out b, out t);
            var ads = AdsManager.Instance;
            if (ads != null && ads.CanShowAd)
                dialog.AddRow(L.T("...or watch an ad to repair it"), L.T("Watch ad"), Theme.Blue,
                    () => ads.ShowRewarded(() => { Farm.RepairStreak(true); dialog.Close(); }), out b, out t);
        }
    }

    // Okienko zaraz po stracie serii.
    public static void OfferStreakRepair(int lost)
    {
        if (!Farm.CanRepairStreak) return;
        var ads = AdsManager.Instance;
        var choices = new System.Collections.Generic.List<Dialog.Choice>
        {
            Dialog.Btn(L.F("Repair: {0}", L.Petals(Farm.StreakRepairPrice)), Theme.Green, () => Farm.RepairStreak()),
        };
        if (ads != null && ads.CanShowAd)
            choices.Add(Dialog.Btn(L.T("Repair: watch an ad"), Theme.Blue, () => ads.ShowRewarded(() => Farm.RepairStreak(true))));
        choices.Add(Dialog.Btn(L.T("Start again")));
        Dialog.Show(L.T("Your streak ended"),
            L.F("You missed a day and lost your {0} streak. You can repair it today or tomorrow.", L.Days(lost)),
            choices.ToArray());
    }
}
