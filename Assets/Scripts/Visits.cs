using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Odwiedziny w ogrodzie znajomego.
//  - Każdy gracz wysyła do bazy "zdjęcie" swojego ogrodu (co rośnie, jaki etap, kiedy podlane, wygląd ogrodu).
//  - Wchodzisz do ogrodu znajomego, oglądasz jego grządki i możesz podlać mu JEDNĄ spragnioną roślinkę dziennie.
//    Gdy nic nie jest spragnione - zostawiasz serduszko.
//  - Znajomy po otwarciu gry widzi "Ola podlała Twoją różę!" (dostaje płatki) i przycisk "Odwiedź".
//  - Podlewanie przez znajomego NIE liczy się do serii (seria to Twoja własna opieka), ale roślina rośnie.
//  - Za pomoc dostajesz płatki i punkty ogrodu (max kilka razy dziennie), a znajomy - prezent.
public static class Visits
{
    public const int HelperPetals = 5;     // dla odwiedzającego, który podlał
    public const int HeartPetals = 2;      // dla odwiedzającego, który zostawił serduszko
    public const int GiftPetals = 3;       // dla właściciela ogrodu
    public const int RewardedPerDay = 3;   // tyle odwiedzin dziennie daje nagrodę
    public const int MaxHelpPerDay = 3;    // tyle roślin dziennie mogą podlać Ci znajomi

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;
    static string Me => Share.MyCode;

    // Kto nam ostatnio pomógł - do przycisków "Odwiedź" w okienku wiadomości.
    public static readonly List<string> RecentHelpers = new List<string>();

    static void EnsureDay()
    {
        if (D.visitDay == GameClock.Today) return;
        D.visitDay = GameClock.Today;
        D.visitedToday.Clear();
        D.helpGotToday = 0;
    }

    public static bool HelpedToday(string code) { EnsureDay(); return D.visitedToday.Contains(code); }

    // ---------------- ZDJĘCIE MOJEGO OGRODU ----------------

    public static List<object> Snapshot()
    {
        var list = new List<object>();
        foreach (var p in D.plots)
        {
            // Pusta grządka też ma pole - Firebase usuwa puste obiekty, a dziury zmieniłyby listę w słownik.
            if (p.IsEmpty) { list.Add(new Dictionary<string, object> { { "e", 1 } }); continue; }
            list.Add(new Dictionary<string, object>
            {
                { "f", p.flowerId }, { "s", Farm.GetStage(p) }, { "w", p.lastWateredDay },
                { "b", Farm.IsBloomed(p) ? 1 : 0 }, { "x", p.dead ? 1 : 0 },
            });
        }
        return list;
    }

    // ---------------- POMOC OD ZNAJOMYCH (u właściciela) ----------------

    public static void Handle(Dictionary<string, object> mine, List<string> news)
    {
        var help = mine != null && mine.TryGetValue("help", out var h) ? MiniJson.Obj(h) : null;
        if (help == null || help.Count == 0) return;
        EnsureDay();
        RecentHelpers.Clear();
        foreach (var kv in help)
        {
            var e = MiniJson.Obj(kv.Value);
            if (e == null) continue;
            var r = Rivals.Find(kv.Key);
            string who = r != null ? Rivals.Display(r) : L.T("A friend");
            int plot = MiniJson.I(e, "p");
            int day = MiniJson.I(e, "d");
            string id = MiniJson.S(e, "f");
            if (!RecentHelpers.Contains(kv.Key) && r != null) RecentHelpers.Add(kv.Key);

            bool watered = false;
            if (plot >= 0 && plot < D.plots.Count && day == GameClock.Today && D.helpGotToday < MaxHelpPerDay)
            {
                var p = D.plots[plot];
                if (p.flowerId == id && Farm.WaterByFriend(plot)) { watered = true; D.helpGotToday++; }
            }
            var f = Farm.Database.Get(id);
            Farm.AddPetals(GiftPetals);
            if (plot < 0) news.Add(L.F("{0} visited your garden and left a heart! +{1}", who, L.Petals(GiftPetals)));
            else if (watered) news.Add(L.F("{0} watered your {1}! +{2}", who, f != null ? L.Name(f) : "?", L.Petals(GiftPetals)));
            else news.Add(L.F("{0} visited your garden and wanted to help! +{1}", who, L.Petals(GiftPetals)));
        }
        GameFeel.Play(Sfx.Water, true);
        Online.Send("DELETE", "players/" + Me + "/help", null);
    }

    // ---------------- ODWIEDZINY (u odwiedzającego) ----------------

    class Plot { public string f; public int s, w; public bool bloomed, dead; }

    static Dialog open;

    public static void Open(RivalSave r)
    {
        if (r == null) return;
        var d = Dialog.Show(L.F("{0}'s garden", Rivals.Display(r)), L.T("Loading the garden..."));
        if (d == null) return;
        open = d;
        d.OnClosed += () => { if (open == d) open = null; };
        if (!Rivals.Online) { d.Body.text = L.T("Visiting needs an internet connection."); return; }
        Online.Get("players/" + r.code, null, data =>
        {
            if (open != d) return;
            var p = MiniJson.Obj(data);
            if (p == null) { d.Body.text = L.T("This garden could not be loaded. Try again later."); return; }
            Fill(d, r, p);
        }, e => { if (open == d) d.Body.text = L.T("This garden could not be loaded. Try again later."); });
    }

    static void Fill(Dialog d, RivalSave r, Dictionary<string, object> p)
    {
        foreach (Transform child in d.Content) Object.Destroy(child.gameObject);
        var plots = new List<Plot>();
        var raw = p.TryGetValue("garden", out var g) ? AsList(g) : null;
        if (raw != null)
            foreach (var o in raw)
            {
                var e = MiniJson.Obj(o);
                if (e == null || string.IsNullOrEmpty(MiniJson.S(e, "f"))) { plots.Add(null); continue; }
                plots.Add(new Plot { f = MiniJson.S(e, "f"), s = MiniJson.I(e, "s"), w = MiniJson.I(e, "w"),
                                     bloomed = MiniJson.I(e, "b") == 1, dead = MiniJson.I(e, "x") == 1 });
            }

        int level = MiniJson.I(p, "level"), streak = MiniJson.I(p, "streak");
        bool helped = HelpedToday(r.code);
        int thirsty = 0;
        foreach (var pl in plots) if (IsThirsty(pl)) thirsty++;

        d.Body.text = L.F("Level {0}, streak {1}", level, L.Days(streak)) + "\n" +
            (helped ? L.T("You already helped here today - come back tomorrow!")
             : thirsty > 0 ? L.T("Tap a thirsty plant to water it (one per day).")
             : L.T("Everything is watered! Leave a heart instead."));

        // Ogród w kolorach wybranego przez znajomego wyglądu.
        var skin = Skins.All.Find(s => s.id == MiniJson.S(p, "skin"));
        var garden = UiKit.Panel(d.Content, skin != null ? skin.background : Theme.Background, "Garden");
        UiKit.Size(garden, 760);
        var scroll = UiKit.ScrollList(garden.transform, 740, 14);
        var srt = (RectTransform)scroll.parent;
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(14, 10); srt.offsetMax = new Vector2(-14, -10);

        if (plots.Count == 0)
            UiKit.Label(scroll, L.T("Nothing growing here yet."), 32, Theme.TextMuted);

        HorizontalLayoutGroup row = null;
        for (int i = 0; i < plots.Count; i++)
        {
            if (i % 3 == 0)
            {
                row = UiKit.HStack(scroll, 14, "Row");
                UiKit.Size(row, 280);
                row.childForceExpandWidth = true;
            }
            PlotCard(row.transform, r, plots, i, skin, helped);
        }
        if (plots.Count % 3 != 0)
            for (int i = plots.Count % 3; i < 3; i++) UiKit.Size(UiKit.Rect("Spacer", row.transform), 280);

        var buttons = UiKit.HStack(d.Content, 14, "Buttons");
        UiKit.Size(buttons, 110);
        if (!helped && thirsty == 0)
            UiKit.Btn(buttons.transform, L.T("Leave a heart"), Theme.Pink, () => Help(d, r, -1, null, null), 110, 32, "HeartButton");
        bool cheered = D.cheerDay == GameClock.Today && D.cheered.Contains(r.code);
        Button cheer = null;
        cheer = UiKit.Btn(buttons.transform, cheered ? L.T("Cheered") : L.T("Cheer"), cheered ? Theme.Gray : Theme.Accent,
            () =>
            {
                Rivals.Cheer(r);
                cheer.interactable = false;
                var t = cheer.GetComponentInChildren<TMP_Text>();
                if (t != null) t.text = L.T("Cheered");
            }, 110, 32);
        cheer.interactable = !cheered;
        UiKit.Btn(buttons.transform, L.T("Rename"), Theme.Gray, () => Rivals.AskLabel(r), 110, 32);
    }

    // Firebase zwraca listę albo (gdy są dziury) słownik "0","1",... - obsługujemy oba.
    static List<object> AsList(object o)
    {
        if (o is List<object> list) return list;
        var dict = MiniJson.Obj(o);
        if (dict == null) return null;
        var result = new List<object>();
        for (int i = 0; i < 40; i++) result.Add(dict.TryGetValue(i.ToString(), out var v) ? v : null);
        while (result.Count > 0 && result[result.Count - 1] == null) result.RemoveAt(result.Count - 1);
        return result;
    }

    static bool IsThirsty(Plot p) => p != null && !p.dead && !p.bloomed && p.w != GameClock.Today;

    static void PlotCard(Transform parent, RivalSave r, List<Plot> plots, int index, Skins.Skin skin, bool helped)
    {
        var pl = plots[index];
        var card = UiKit.Panel(parent, skin != null ? skin.plot : Theme.Card, "Plot");
        var f = pl != null ? Farm.Database.Get(pl.f) : null;

        var art = UiKit.Panel(card.transform, Color.white, "Flower", false);
        art.raycastTarget = false;
        art.preserveAspect = true;
        var art_rt = art.rectTransform;
        art_rt.anchorMin = new Vector2(0.08f, 0.24f);
        art_rt.anchorMax = new Vector2(0.92f, 0.98f);
        art_rt.offsetMin = art_rt.offsetMax = Vector2.zero;
        if (f == null) art.color = new Color(1, 1, 1, 0);
        else
        {
            int stage = Mathf.Clamp(pl.s, 0, 4);
            bool hasArt = f.growthStages != null && stage < f.growthStages.Length && f.growthStages[stage] != null;
            if (hasArt) { art.sprite = f.growthStages[stage]; art.color = pl.dead ? Color.gray : Color.white; }
            else { art.color = new Color(1, 1, 1, 0); FlowerArt.Draw(art, f, stage, pl.dead); }
        }

        string status = f == null ? L.T("Empty") : pl.dead ? L.T("Wilted") : pl.bloomed ? L.T("Blooming!")
                      : IsThirsty(pl) ? L.T("Thirsty!") : L.T("Watered");
        Color sc = IsThirsty(pl) ? Theme.Blue : pl.bloomed ? Theme.Green : Theme.TextMuted;
        var label = UiKit.Label(card.transform, status, 26, sc, true);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = new Vector2(1, 0.24f);
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;

        if (IsThirsty(pl) && !helped && open != null)
        {
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = card;
            var dlg = open;
            b.onClick.AddListener(() => Help(dlg, r, index, pl, card.rectTransform));
            // Kropla nad spragnioną roślinką - podskakuje, zachęca do dotknięcia.
            var drop = UiKit.Panel(card.transform, Theme.Blue, "Drop", false);
            drop.sprite = UiKit.Petal;
            drop.raycastTarget = false;
            var drt = drop.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.85f, 0.88f);
            drt.sizeDelta = new Vector2(34, 46);
            drt.localRotation = Quaternion.Euler(0, 0, 180);
            drop.gameObject.AddComponent<Floaty>();
        }
    }

    // Podlanie (plot >= 0) albo serduszko (plot = -1).
    static void Help(Dialog d, RivalSave r, int plot, Plot pl, RectTransform at)
    {
        if (HelpedToday(r.code)) return;
        D.visitedToday.Add(r.code);
        D.visitsTotal++;
        bool rewarded = D.visitedToday.Count <= RewardedPerDay;
        int petals = plot >= 0 ? HelperPetals : HeartPetals;
        Online.Send("PUT", "players/" + r.code + "/help/" + Me, new Dictionary<string, object>
        {
            { "d", GameClock.Today }, { "p", plot }, { "f", pl != null ? pl.f : "" },
        });

        if (at != null)
        {
            Fx.Burst(at, UiKit.Petal, Theme.Blue, 14, 26, 300, 900, true);
            GameFeel.Play(Sfx.Water, true);
        }
        else if (d != null)
        {
            Fx.Burst(d.Window, UiKit.Heart, Theme.Pink, 12, 34, 320, 500);
            GameFeel.Play(Sfx.Perfect, true);
        }
        if (rewarded)
        {
            Farm.AddPetals(petals);
            GardenLevel.Add(GardenLevel.XpSelfCare);
            Farm.Message(plot >= 0 ? L.F("You watered {0}'s plant! +{1}", Rivals.Display(r), L.Petals(petals))
                                   : L.F("You left a heart for {0}! +{1}", Rivals.Display(r), L.Petals(petals)));
        }
        else Farm.Message(plot >= 0 ? L.F("You watered {0}'s plant!", Rivals.Display(r)) : L.F("You left a heart for {0}!", Rivals.Display(r)));
        Analytics.Event("garden_visit_help", "kind", plot >= 0 ? "water" : "heart");
        Farm.Changed();
        Farm.Save();
        if (d == null || open != d) return;
        // Okno zostaje otwarte (widać animację) - tylko blokujemy dalszą pomoc.
        d.Body.text = plot >= 0 ? L.F("Thank you for watering! {0} will see it next time.", Rivals.Display(r))
                                : L.F("Heart sent! {0} will see it next time.", Rivals.Display(r));
        foreach (var b in d.Content.GetComponentsInChildren<Button>())
            if (b.name == "Plot" || b.name == "HeartButton") b.interactable = false;
        foreach (var t in d.Content.GetComponentsInChildren<Floaty>()) Object.Destroy(t.gameObject);
        if (at != null)
        {
            var label = at.GetComponentInChildren<TMP_Text>();
            if (label != null) { label.text = L.T("Watered"); label.color = Theme.Green; }
        }
    }
}
