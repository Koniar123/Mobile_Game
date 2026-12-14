using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Wyścig znajomych: co tydzień (od poniedziałku) kto zbierze więcej punktów ogrodu - za podlewanie,
// zbiory, zamówienia i przede wszystkim za spacery (1 punkt = 100 m). Uczucie "muszę go dogonić":
//  - lista z miejscami i paskami, "Ola ma 35 pkt przewagi - to ok. 3,5 km spaceru",
//  - komunikat, gdy ktoś nas wyprzedzi, i podsumowanie tygodnia z podium i nagrodami,
//  - "kibicowanie" (kwiatek dla znajomego, raz dziennie), top 50 ogrodników tygodnia.
// Znajomych dodaje się kodem (tym samym co kod prezentowy). Dodanie działa w obie strony.
// Pseudonimy są tylko z listy (bezpieczne dla dzieci); prawdziwe imię znajomego można wpisać
// sobie lokalnie - widzi je tylko ten telefon.
public static class Rivals
{
    public const int MaxFriends = 30;
    public const int WinChests = 2, SecondChests = 1;
    const int CheerPetals = 3, MaxCheersPerDay = 5;
    const float PushEvery = 90f, PullEvery = 300f;

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;
    static string Me => Share.MyCode;

    public static int Week => GameClock.Today / 7;   // dzień 0 (1.01.2024) to poniedziałek
    public static int DaysLeft => 7 - GameClock.Today % 7;
    public static bool Online => global::Online.Configured;

    public static event Action OnUpdated;

    // ---------------- PSEUDONIMY ----------------

    static readonly string[] Creatures =
    {
        "Bee", "Ladybug", "Hedgehog", "Butterfly", "Sparrow", "Snail", "Bunny", "Frog",
        "Robin", "Squirrel", "Owl", "Fox", "Duck", "Mole", "Cricket", "Dragonfly",
    };

    // Zapis "3-27" = stworzonko nr 3 i numer 27. Tłumaczy się samo na język oglądającego.
    public static string NickName(string raw)
    {
        var parts = (raw ?? "").Split('-');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int c) || c < 0 || c >= Creatures.Length) return L.T("Gardener");
        return L.T(Creatures[c]) + " " + parts[1];
    }

    static string NewNick() => UnityEngine.Random.Range(0, Creatures.Length) + "-" + UnityEngine.Random.Range(10, 100);

    static string MyNick
    {
        get { if (string.IsNullOrEmpty(D.nickname)) D.nickname = NewNick(); return D.nickname; }
    }

    // Jak pokazać znajomego: lokalne imię (jeśli wpisane) albo jego pseudonim.
    public static string Display(RivalSave r) => !string.IsNullOrEmpty(r.label) ? r.label : NickName(r.nick);

    public static bool IsFriend(string code) => D.friends.Contains(code);
    public static void MarkDirty() => dirty = true;

    public static RivalSave Find(string code) => D.rivals.Find(r => r.code == code);

    // ---------------- PUNKTY TYGODNIA ----------------

    static bool dirty;

    public static void AddXp(int xp)
    {
        if (Farm == null || Farm.Data == null) return;
        EnsureWeek();
        D.weekXp += RaceBoost.Apply(xp);
        dirty = true;
    }

    public static int MyWeekXp { get { EnsureWeek(); return D.weekXp; } }

    // Nowy tydzień: zapamiętujemy wynik poprzedniego i rozliczamy go (z sieci albo z ostatnich znanych wyników).
    static void EnsureWeek()
    {
        if (D.weekId == Week) return;
        if (D.weekId >= 0 && D.weekXp > 0) { D.settleWeek = D.weekId; D.settleXp = D.weekXp; }
        D.weekId = Week;
        D.weekXp = 0;
        Farm.Save();
    }

    // ---------------- SYNCHRONIZACJA ----------------

    static float nextPush, nextPull;
    static readonly HashSet<string> followSynced = new HashSet<string>();

    public static void Start()
    {
        if (Farm == null || Farm.Data == null) return;
        if (UnityEngine.Object.FindAnyObjectByType<RivalsClock>() != null) return;   // zegar już chodzi
        var go = new GameObject("RivalsClock");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<RivalsClock>();
        Farm.OnChanged += MarkDirty;   // zdjęcie ogrodu dla odwiedzających zmienia się razem z farmą
        EnsureWeek();
        if (!Online) return;
        dirty = true;
        Push();
        Pull();
    }

    public static void Tick(bool force = false)
    {
        if (!Online || Farm == null || Farm.Data == null) return;
        EnsureWeek();
        if ((dirty || force) && (force || Time.realtimeSinceStartup >= nextPush)) Push();
        if (Time.realtimeSinceStartup >= nextPull) Pull();
    }

    static void Push()
    {
        nextPush = Time.realtimeSinceStartup + PushEvery;
        dirty = false;
        var me = new Dictionary<string, object>
        {
            { "uid", global::Online.Uid }, { "nick", MyNick }, { "level", GardenLevel.Level },
            { "streak", Farm.CurrentStreak }, { "species", D.atlas.Count }, { "km", (int)(D.totalMeters / 1000f) },
            { "week", Week }, { "weekXp", D.weekXp }, { "day", GameClock.Today },
            { "shield", D.scarecrows }, { "rest", SelfCare.LowEnergyToday ? GameClock.Today : -1 },
            { "garden", Visits.Snapshot() }, { "skin", D.skin }, { "boost", D.boostDay },
        };
        // Najpierw logowanie (uid znany dopiero po nim), potem zapis.
        global::Online.Get("players/" + Me + "/uid", null, _ =>
        {
            me["uid"] = global::Online.Uid;
            global::Online.Send("PATCH", "players/" + Me, me, null, e => { dirty = true; });
            global::Online.Send("PUT", "weekly/" + Week + "/" + Me,
                new Dictionary<string, object> { { "nick", MyNick }, { "xp", D.weekXp }, { "level", GardenLevel.Level } });
        }, e => { dirty = true; });
    }

    // Pobranie: kto nas dodał, kto nam kibicował, wyniki znajomych. Potem rozliczenie tygodnia i komunikaty.
    public static void Pull(Action done = null)
    {
        nextPull = Time.realtimeSinceStartup + PullEvery;
        if (!Online) { done?.Invoke(); return; }
        global::Online.Get("players/" + Me, null, data =>
        {
            var mine = MiniJson.Obj(data);
            var news = new List<string>();
            HandleFollowers(mine);
            HandleCheers(mine, news);
            Pranks.Handle(mine, news);
            Visits.Handle(mine, news);
            if (news.Count > 0) ShowNews(news);
            int left = D.friends.Count;
            if (left == 0) { Finish(done); return; }
            foreach (var code in D.friends.ToArray())
            {
                string c = code;
                global::Online.Get("players/" + c, null, p =>
                {
                    Store(c, MiniJson.Obj(p));
                    // Znajomy dodany bez internetu - raz na sesję dopisujemy się u niego (potrzebne do psikusów).
                    if (p != null && followSynced.Add(c)) global::Online.Send("PUT", "players/" + c + "/followers/" + Me, true);
                    if (--left == 0) Finish(done);
                }, e => { if (--left == 0) Finish(done); });
            }
        }, e => done?.Invoke());
    }

    static void Store(string code, Dictionary<string, object> p)
    {
        if (p == null) return;
        var r = Find(code);
        if (r == null) { r = new RivalSave { code = code }; D.rivals.Add(r); }
        int week = MiniJson.I(p, "week");
        if (r.week >= 0 && week != r.week) { r.lastWeek = r.week; r.lastWeekXp = r.weekXp; }   // do podsumowania tygodnia
        r.nick = MiniJson.S(p, "nick");
        r.level = MiniJson.I(p, "level");
        r.streak = MiniJson.I(p, "streak");
        r.species = MiniJson.I(p, "species");
        r.km = MiniJson.I(p, "km");
        r.week = week;
        r.weekXp = MiniJson.I(p, "weekXp");
        r.boostDay = p.ContainsKey("boost") ? MiniJson.I(p, "boost") : -1;
    }

    static void Finish(Action done)
    {
        SettleWeekIfNeeded();
        Nudge();
        Farm.Save();
        OnUpdated?.Invoke();
        done?.Invoke();
    }

    // Ktoś wpisał nasz kod - dodajemy go z powrotem (wyścig działa w obie strony).
    static void HandleFollowers(Dictionary<string, object> mine)
    {
        var followers = mine != null && mine.TryGetValue("followers", out var f) ? MiniJson.Obj(f) : null;
        if (followers == null) return;
        foreach (var code in followers.Keys)
        {
            if (D.friends.Contains(code) || code == Me || D.friends.Count >= MaxFriends || !Share.IsValid(code)) continue;
            D.friends.Add(code);
            Farm.Message(L.T("A friend added you - you are now racing each other!"));
        }
    }

    // "Gdy cię nie było" - jedno okienko z psikusami i kibicowaniem, z przyciskami zemsty.
    static void ShowNews(List<string> news)
    {
        GameFeel.Play(Sfx.Tap, true);
        var d = Dialog.Show(L.T("While you were away..."), string.Join("\n\n", news));
        if (d == null) return;
        foreach (var code in D.revengeFrom.ToArray())
        {
            var r = Find(code);
            if (r == null) continue;
            d.AddRow(L.F("Get back at {0}!", Display(r)), L.T("Revenge!"), Theme.Red, () => { d.Close(); Pranks.Ask(r, null); }, out _, out _);
        }
        foreach (var code in Visits.RecentHelpers.ToArray())
        {
            var r = Find(code);
            if (r == null || Visits.HelpedToday(code)) continue;
            d.AddRow(L.F("Visit {0}'s garden", Display(r)), L.T("Visit"), Theme.Green, () => { d.Close(); Visits.Open(r); }, out _, out _);
        }
        d.AddRow(L.T("Protect your garden"), L.F("Scarecrows: {0}", D.scarecrows), Theme.Gray, null, out var b, out _);
        if (b != null) b.interactable = false;
    }

    static void HandleCheers(Dictionary<string, object> mine, List<string> news)
    {
        var cheers = mine != null && mine.TryGetValue("cheers", out var c) ? MiniJson.Obj(c) : null;
        if (cheers == null || cheers.Count == 0) return;
        if (D.cheersGotDay != GameClock.Today) { D.cheersGotDay = GameClock.Today; D.cheersGot = 0; }
        foreach (var kv in cheers)
        {
            var r = Find(kv.Key);
            string who = r != null ? Display(r) : L.T("A friend");
            if (D.cheersGot < MaxCheersPerDay) { D.cheersGot++; Farm.AddPetals(CheerPetals); }
            news.Add(L.F("{0} cheered you on! +{1}", who, L.Petals(CheerPetals)));
        }
        GameFeel.Play(Sfx.Coin, true);
        global::Online.Send("DELETE", "players/" + Me + "/cheers", null);
    }

    // ---------------- RANKING ----------------

    class Entry { public string name; public int xp, level, streak; public bool me, boosted; public RivalSave rival; }

    static List<Entry> Ranking()
    {
        var list = new List<Entry> { new Entry { name = NickName(MyNick), xp = MyWeekXp, level = GardenLevel.Level, streak = Farm.CurrentStreak, me = true, boosted = RaceBoost.Active } };
        foreach (var code in D.friends)
        {
            var r = Find(code);
            if (r == null) continue;
            list.Add(new Entry { name = Display(r), xp = r.week == Week ? r.weekXp : 0, level = r.level, streak = r.streak, rival = r,
                                 boosted = r.boostDay == GameClock.Today });
        }
        list.Sort((a, b) => b.xp != a.xp ? b.xp.CompareTo(a.xp) : (a.me ? -1 : b.me ? 1 : 0));
        return list;
    }

    public static int MyRank
    {
        get
        {
            var list = Ranking();
            return list.FindIndex(e => e.me) + 1;
        }
    }

    public static bool HasFriends => D.friends.Count > 0;

    // Komunikaty "ktoś cię wyprzedził" i raz dziennie "kto prowadzi".
    static void Nudge()
    {
        if (D.friends.Count == 0) return;
        var list = Ranking();
        int rank = list.FindIndex(e => e.me) + 1;
        if (D.rivalLastRank > 0 && rank > D.rivalLastRank && rank - 2 >= 0)
        {
            var ahead = list[rank - 2];
            RaceBoost.OfferComeback(L.T("You were overtaken!"),
                L.F("{0} overtook you in the friends race! ({1} vs {2} points)", ahead.name, ahead.xp, MyWeekXp));
        }
        else if (DaysLeft == 1 && rank > 1 && D.lastDayOfferWeek != Week && list[rank - 2].xp - MyWeekXp <= Mathf.Max(60, MyWeekXp / 4))
        {
            // Ostatni dzień tygodnia, a do wyższego miejsca brakuje niewiele - najlepszy moment na dopalacz.
            D.lastDayOfferWeek = Week;
            var ahead = list[rank - 2];
            RaceBoost.OfferComeback(L.T("Last day of the race!"),
                L.F("Only {0} points behind {1} - you can still take place {2}!", ahead.xp - MyWeekXp, ahead.name, rank - 1));
        }
        else if (D.rivalNudgeDay != GameClock.Today)
        {
            D.rivalNudgeDay = GameClock.Today;
            Farm.Message(Motivation(list));
        }
        D.rivalLastRank = rank;
    }

    static string Motivation(List<Entry> list)
    {
        if (list.Count < 2) return L.T("Add friends and race them every week!");
        int rank = list.FindIndex(e => e.me);
        if (rank == 0)
        {
            int lead = list[0].xp - list[1].xp;
            return L.F("You lead the friends race! {0} is {1} points behind - keep going!", list[1].name, lead);
        }
        int diff = list[rank - 1].xp - list[rank].xp + 1;
        float km = diff * GardenLevel.MetersPerXp / 1000f;
        return L.F("{0} is {1} points ahead of you - that's about {2} km of walking!", list[rank - 1].name, diff, km.ToString("0.#"));
    }

    // Podsumowanie poprzedniego tygodnia z podium i nagrodami.
    static void SettleWeekIfNeeded()
    {
        if (D.settleWeek < 0) return;
        int week = D.settleWeek, xp = D.settleXp;
        D.settleWeek = -1;
        var scores = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(NickName(MyNick) + "*", xp) };
        foreach (var code in D.friends)
        {
            var r = Find(code);
            if (r == null) continue;
            // Wynik znajomego z tamtego tygodnia (jeśli zdążył zagrać po zmianie tygodnia, ma już nowy - wtedy bierzemy z tabeli tygodnia).
            int fx = r.week == week ? r.weekXp : r.lastWeek == week ? r.lastWeekXp : 0;
            if (fx > 0) scores.Add(new KeyValuePair<string, int>(Display(r), fx));
        }
        if (scores.Count < 2) return;   // nie było z kim się ścigać
        scores.Sort((a, b) => b.Value.CompareTo(a.Value));
        int place = scores.FindIndex(s => s.Key.EndsWith("*")) + 1;

        int chests = place == 1 ? WinChests : place == 2 ? SecondChests : 0;
        if (chests > 0) Chests.Give(chests);
        if (place == 1) D.weeklyWins++;
        Analytics.Event("friends_week", "place", place, "players", scores.Count);

        var lines = new List<string>();
        for (int i = 0; i < Mathf.Min(3, scores.Count); i++)
            lines.Add($"{i + 1}. {scores[i].Key.TrimEnd('*')} - {scores[i].Value}");
        string title = place == 1 ? L.T("You won the week!") : L.F("Week over - place {0}", place);
        string body = string.Join("\n", lines) + "\n\n" +
            (place == 1 ? L.F("Prize: {0} garden chests. Can you defend the crown?", WinChests)
           : place == 2 ? L.T("Prize: 1 garden chest. So close - take the crown this week!")
           : L.T("A new week has started - time for revenge!"));
        if (place == 1) Fx.Confetti(100);
        GameFeel.Play(place == 1 ? Sfx.LevelUp : Sfx.Coin, true);
        Dialog.Show(title, body, Dialog.Btn(L.T("Let's go!"), Theme.Yellow));
    }

    // ---------------- ZNAJOMI ----------------

    public static void AddFriend(string raw, bool quiet, Action<bool> done = null)
    {
        string code = (raw ?? "").Trim().ToUpperInvariant();
        if (!Share.IsValid(code)) { if (!quiet) Farm.Message(L.T("This code doesn't look right. Check it and try again.")); done?.Invoke(false); return; }
        if (code == Me) { if (!quiet) Farm.Message(L.T("That's your own code - send it to a friend!")); done?.Invoke(false); return; }
        if (D.friends.Contains(code)) { if (!quiet) Farm.Message(L.T("You are already racing this friend.")); done?.Invoke(true); return; }
        if (D.friends.Count >= MaxFriends) { Farm.Message(L.F("You can race up to {0} friends.", MaxFriends)); done?.Invoke(false); return; }
        if (!Online)
        {
            D.friends.Add(code);   // dodamy na serwerze, gdy będzie połączenie
            Farm.Save();
            done?.Invoke(true);
            return;
        }
        global::Online.Get("players/" + code, null, p =>
        {
            var data = MiniJson.Obj(p);
            if (data == null) { if (!quiet) Farm.Message(L.T("No gardener with this code yet - ask your friend to open the game once.")); done?.Invoke(false); return; }
            D.friends.Add(code);
            Store(code, data);
            global::Online.Send("PUT", "players/" + code + "/followers/" + Me, true);
            Farm.Save();
            GameFeel.Play(Sfx.LevelUp, true);
            Farm.Message(L.F("{0} joined your friends race!", NickName(MiniJson.S(data, "nick"))));
            Analytics.Event("friend_added");
            OnUpdated?.Invoke();
            done?.Invoke(true);
        }, e => { if (!quiet) Farm.Message(L.T("No internet connection - try again later.")); done?.Invoke(false); });
    }

    public static void Cheer(RivalSave r)
    {
        if (D.cheerDay != GameClock.Today) { D.cheerDay = GameClock.Today; D.cheered.Clear(); }
        if (D.cheered.Contains(r.code)) return;
        D.cheered.Add(r.code);
        global::Online.Send("PUT", "players/" + r.code + "/cheers/" + Me, GameClock.Today);
        GameFeel.Play(Sfx.Coin, true);
        Farm.Message(L.F("You cheered on {0}!", Display(r)));
        Farm.Save();
    }

    // ---------------- OKNO ----------------

    static Dialog open;

    public static void Open()
    {
        var d = Dialog.Show(L.T("Friends race"), null);
        if (d == null) return;
        open = d;
        d.OnClosed += () => { if (open == d) open = null; };
        Fill(d);
        if (Online) Pull(() => { if (open == d) Fill(d); });
    }

    static void Fill(Dialog d)
    {
        foreach (Transform child in d.Content) UnityEngine.Object.Destroy(child.gameObject);
        var list = Ranking();

        d.AddText(L.F("This week: {0} points. Ends in {1}.", MyWeekXp, L.Days(DaysLeft)) + "\n" +
                  L.F("1st place: {0} chests, 2nd place: 1 chest. Walking gives the most points!", WinChests), 28);
        if (Online)
        {
            var shield = UiKit.HStack(d.Content, 14, "Pranks");
            UiKit.Size(shield, 90);
            var st = UiKit.Label(shield.transform, L.F("Raids left today: {0} (+1 per km walked)", Pranks.Left) + "\n" +
                                 L.F("Scarecrows protecting you: {0}/{1}", D.scarecrows, Pranks.MaxScarecrows), 26, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
            UiKit.Size(st, -1, -1, 1);
            var buy = UiKit.Btn(shield.transform, L.F("Scarecrow: {0}", L.Petals(Pranks.ScarecrowPrice)), Theme.Gray,
                () => { Pranks.BuyScarecrow(); if (open != null) Fill(open); }, 90, 26);
            UiKit.Size(buy, 90, 300, 0);
            buy.interactable = D.scarecrows < Pranks.MaxScarecrows;
        }
        var boosts = UiKit.HStack(d.Content, 14, "Boosts");
        UiKit.Size(boosts, 100);
        var boostBtn = UiKit.Btn(boosts.transform,
            RaceBoost.Active ? L.T("Booster active today!") : L.F("Race booster x1.5 ({0}) - {1} left this week", L.Petals(RaceBoost.Price), RaceBoost.LeftThisWeek),
            RaceBoost.Active ? Theme.Gray : Theme.Accent, () => RaceBoost.Buy(() => { if (open != null) Fill(open); }), 100, 26);
        boostBtn.interactable = !RaceBoost.Active && RaceBoost.LeftThisWeek > 0;
        if (Online)
        {
            var raids = UiKit.Btn(boosts.transform,
                RaceBoost.ExtraRaidsToday ? L.T("Extra raids bought") : L.F("+{0} raids ({1})", RaceBoost.ExtraRaids, L.Petals(RaceBoost.ExtraRaidsPrice)),
                RaceBoost.ExtraRaidsToday ? Theme.Gray : Theme.Red, () => RaceBoost.BuyExtraRaids(() => { if (open != null) Fill(open); }), 100, 26);
            UiKit.Size(raids, 100, 300, 0);
            raids.interactable = !RaceBoost.ExtraRaidsToday;
        }
        if (!Online) d.AddText(L.T("The friends race needs an internet connection (coming soon)."), 28, Theme.Red);
        else d.AddText(Motivation(list), 30, Theme.Accent);

        var scroll = UiKit.ScrollList(d.Content, 640, 10);
        int top = Mathf.Max(1, list[0].xp);
        for (int i = 0; i < list.Count; i++) Row(scroll, list[i], i + 1, top);

        var buttons = UiKit.HStack(d.Content, 14, "Buttons");
        UiKit.Size(buttons, 110);
        UiKit.Btn(buttons.transform, L.T("Add friend"), Theme.Green, () => AskCode(), 110, 34);
        UiKit.Btn(buttons.transform, L.T("Invite"), Theme.Purple, Share.Invite, 110, 34);
        if (Online) UiKit.Btn(buttons.transform, L.T("Top 50"), Theme.Blue, OpenTop, 110, 34);

        var me = UiKit.HStack(d.Content, 14, "Me");
        UiKit.Size(me, 90);
        var meText = UiKit.Label(me.transform, L.F("You: <b>{0}</b> - code <b>{1}</b>", NickName(MyNick), Me), 28, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
        UiKit.Size(meText, -1, -1, 1);
        var change = UiKit.Btn(me.transform, L.T("New nickname"), Theme.Gray, () => { D.nickname = NewNick(); dirty = true; Farm.Save(); Fill(d); }, 90, 28);
        UiKit.Size(change, 90, 260, 0);
    }

    static void Row(Transform parent, Entry e, int rank, int top)
    {
        var row = UiKit.Panel(parent, e.me ? Theme.Hex(0xFFF1C2) : Theme.Row, "Rival");
        UiKit.Size(row, 130);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(16, 16, 12, 12);
        h.spacing = 14;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleLeft;

        // Medal z miejscem
        Color medal = rank == 1 ? Theme.Yellow : rank == 2 ? Theme.Hex(0xC9D3DD) : rank == 3 ? Theme.Hex(0xE0A36B) : Theme.CardDark;
        var badge = UiKit.Panel(row.transform, medal, "Medal", false);
        badge.sprite = rank == 1 ? UiKit.Star : UiKit.Circle;
        UiKit.Size(badge, 90, 90, 0);
        var num = UiKit.Label(badge.transform, rank.ToString(), 36, Theme.Text, true);
        UiKit.Stretch(num.rectTransform);

        var col = UiKit.VStack(row.transform, 4, 0, "Info");
        UiKit.Size(col, -1, -1, 1);
        string name = e.me ? L.F("{0} (you)", e.name) : e.name;
        string boost = e.boosted ? $"  <color={Theme.AccentHex}><size=75%>{L.T("BOOSTED!")}</size></color>" : "";
        var label = UiKit.Label(col.transform, $"<b>{name}</b>  <size=75%>{L.F("Lv {0}, streak {1}", e.level, e.streak)}</size>{boost}", 30, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
        UiKit.Size(label, 50);
        var track = UiKit.Panel(col.transform, Theme.CardDark, "Track");
        UiKit.Size(track, 30);
        var fill = UiKit.Panel(track.transform, e.me ? Theme.Accent : Theme.Green, "Fill");
        var frt = fill.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(Mathf.Clamp01(e.xp / (float)top), 1);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        var pts = UiKit.Label(track.transform, L.F("{0} pts", e.xp), 22, Theme.Text, true);
        UiKit.Stretch(pts.rectTransform);

        if (e.rival != null)
        {
            var r = e.rival;
            // Odwiedziny: podlej roślinkę znajomego albo zostaw serduszko (kibicowanie jest w środku).
            bool helped = Visits.HelpedToday(r.code);
            var visit = UiKit.Btn(row.transform, helped ? L.T("Visited") : L.T("Visit"), helped ? Theme.Gray : Theme.Green,
                () => Visits.Open(r), 90, 28);
            UiKit.Size(visit, 90, 170, 0);
            visit.interactable = Online;
            bool revenge = Pranks.CanRevenge(r.code);
            var prank = UiKit.Btn(row.transform, revenge ? L.T("Revenge!") : L.T("Raid"), revenge ? Theme.Red : Theme.Accent,
                () => Pranks.Ask(r, () => { if (open != null) Fill(open); }), 90, 28);
            UiKit.Size(prank, 90, 170, 0);
            prank.interactable = Online && (revenge || Pranks.Left > 0);
            // Dotknięcie imienia: własna nazwa znajomego (np. "Ola").
            label.raycastTarget = true;
            var tap = label.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => AskLabel(r));
        }
    }

    static void AskCode()
    {
        Dialog dialog = null;
        TMP_InputField field = null;
        dialog = Dialog.Show(L.T("Add friend"), L.T("Enter your friend's code (in their game: Menu > Friends race)."),
            Dialog.Btn(L.T("Add"), Theme.Green, () => AddFriend(field != null ? field.text : "", false, ok =>
            {
                if (ok && dialog != null) dialog.Close();
                if (ok && open != null) Fill(open);
            }), true),
            Dialog.Btn(L.T("Cancel")));
        if (dialog != null) field = UiKit.InputField(dialog.Content, "ABC123", 6);
    }

    // Lokalne imię znajomego (np. "Ola") - widoczne tylko na tym telefonie.
    public static void AskLabel(RivalSave r)
    {
        Dialog dialog = null;
        TMP_InputField field = null;
        dialog = Dialog.Show(L.T("Friend's name"), L.T("Only you will see this name."),
            Dialog.Btn(L.T("Save"), Theme.Green, () =>
            {
                r.label = field != null ? field.text.Trim() : "";
                Farm.Save();
                if (open != null) Fill(open);
            }),
            Dialog.Btn(L.T("Cancel")));
        if (dialog != null) { field = UiKit.InputField(dialog.Content, NickName(r.nick), 16); field.text = r.label ?? ""; }
    }

    // Top 50 ogrodników tygodnia na całym świecie.
    static void OpenTop()
    {
        var d = Dialog.Show(L.T("Top 50 gardeners this week"), L.T("Loading..."));
        if (d == null) return;
        global::Online.Get("weekly/" + Week, "orderBy=%22xp%22&limitToLast=50", data =>
        {
            if (d == null) return;
            var all = MiniJson.Obj(data);
            var rows = new List<KeyValuePair<string, Dictionary<string, object>>>();
            if (all != null) foreach (var kv in all) rows.Add(new KeyValuePair<string, Dictionary<string, object>>(kv.Key, MiniJson.Obj(kv.Value)));
            rows.Sort((a, b) => MiniJson.I(b.Value, "xp").CompareTo(MiniJson.I(a.Value, "xp")));
            d.Body.text = rows.Count == 0 ? L.T("Nobody yet - be the first!") : "";
            var scroll = UiKit.ScrollList(d.Content, 900, 6);
            for (int i = 0; i < rows.Count; i++)
            {
                string code = rows[i].Key;
                var r = Find(code);
                bool me = code == Me, friend = r != null && D.friends.Contains(code);
                string name = me ? L.F("{0} (you)", NickName(MyNick)) : friend ? Display(r) : NickName(MiniJson.S(rows[i].Value, "nick"));
                var t = UiKit.Label(scroll, $"{i + 1}. {name} - {MiniJson.I(rows[i].Value, "xp")}", 30,
                                    me ? Theme.Accent : friend ? Theme.Green : Theme.Text, me || friend, TextAlignmentOptions.MidlineLeft);
                UiKit.Size(t, 50);
            }
        }, e => { if (d != null) d.Body.text = L.T("No internet connection - try again later."); });
    }
}

// Zegar wyścigu: co jakiś czas wysyła i pobiera wyniki, przy wyjściu z gry od razu zapisuje.
public class RivalsClock : MonoBehaviour
{
    float t;

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (t < 5f) return;
        t = 0;
        Rivals.Tick();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Rivals.Tick(true);
    }
}
