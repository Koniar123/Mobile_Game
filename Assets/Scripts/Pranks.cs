using System.Collections.Generic;
using UnityEngine;

// Psikusy między znajomymi - pomysł z Coin Mastera (napady, zemsta, tarcze) przerobiony na łagodny ogród:
//  - Wysyłasz znajomemu kreta, ślimaka albo wronę. Zwierzak podkrada mu kilka płatków, a ty dostajesz nagrodę.
//  - Znajomy po otwarciu gry widzi "Lisek 31 wysłał kreta! -10 płatków" i przycisk ZEMSTA (darmowa).
//  - Strach na wróble (tarcza, max 3) zatrzymuje psikus. Dostajesz go za cel spaceru albo kupujesz za płatki.
//  - Psikusy są ograniczone: 2 dziennie + 1 za każdy przebyty dziś kilometr (max 5). Spacer = więcej psikusów.
//  - Odpoczywający ogród (dzień "mało energii") jest chroniony - wtedy można tylko kibicować.
//  - Straty są małe i ograniczone (max 30 płatków dziennie), nigdy nie zabierają kwiatów ani postępu.
// Do psikusa można dołączyć zaczepkę z listy (bez wolnego tekstu - bezpieczne dla dzieci).
public static class Pranks
{
    public const int Steal = 10;            // tyle płatków traci ofiara
    public const int Reward = 8;            // tyle dostaje psotnik
    public const int BlockedReward = 2;     // pocieszenie, gdy strach na wróble zatrzymał psikus
    public const int MaxLossPerDay = 30;
    public const int MaxScarecrows = 3;
    public const int ScarecrowPrice = 40;
    const int BasePerDay = 2, MaxPerDay = 5;

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    static readonly string[] Critters = { "a mole", "a snail", "a crow" };

    public static readonly string[] Taunts =
    {
        "Catch me if you can!",
        "My garden is prettier!",
        "See you on the walk!",
        "Revenge is sweet!",
        "Too slow, gardener!",
        "Hehe, oops!",
    };

    // ---------------- ENERGIA I TARCZE ----------------

    static void EnsureDay()
    {
        if (D.prankDay == GameClock.Today) return;
        D.prankDay = GameClock.Today;
        D.pranksUsed = 0;
        D.prankLossToday = 0;
    }

    public static int PerDay
    {
        get
        {
            var e = ExpeditionManager.Instance;
            int km = e != null ? (int)(e.WalkedToday / 1000f) : 0;
            return Mathf.Min(MaxPerDay, BasePerDay + km) + (RaceBoost.ExtraRaidsToday ? RaceBoost.ExtraRaids : 0);
        }
    }

    public static int Left { get { EnsureDay(); return Mathf.Max(0, PerDay - D.pranksUsed); } }

    // Zemsta: na każdego, kto zrobił nam psikus, jedna darmowa (nie zużywa dziennego limitu).
    public static bool CanRevenge(string code) => D.revengeFrom.Contains(code);

    public static void GiveScarecrow(string reason = null)
    {
        if (D.scarecrows >= MaxScarecrows) return;
        D.scarecrows++;
        if (reason != null) Farm.Message(reason);
        Farm.Save();
    }

    public static void BuyScarecrow()
    {
        if (D.scarecrows >= MaxScarecrows) { Farm.Message(L.F("You already have {0} scarecrows - that's the maximum.", MaxScarecrows)); return; }
        if (!Farm.SpendPetals(ScarecrowPrice)) return;
        D.scarecrows++;
        GameFeel.Play(Sfx.Coin, true);
        Farm.Message(L.T("Scarecrow placed! It will stop the next raid."));
        Rivals.MarkDirty();
        Farm.Save();
    }

    // ---------------- WYSYŁANIE ----------------

    // Najpierw sprawdzamy, czy znajomy ma stracha na wróble albo odpoczywa (dane z serwera).
    public static void Send(RivalSave r, int taunt, System.Action done)
    {
        EnsureDay();
        bool revenge = CanRevenge(r.code);
        if (!revenge && Left <= 0)
        {
            Farm.Message(L.T("No raids left today - walk 1 km to get another one!"));
            return;
        }
        Online.Get("players/" + r.code, null, data =>
        {
            var p = MiniJson.Obj(data);
            if (p == null) return;
            if (MiniJson.I(p, "rest") == GameClock.Today)
            {
                Farm.Message(L.F("{0} is resting today - their garden is protected. Send a cheer instead!", Rivals.Display(r)));
                return;
            }
            bool blocked = MiniJson.I(p, "shield") > 0;
            int critter = Random.Range(0, Critters.Length);
            Online.Send("PUT", "players/" + r.code + "/pranks/" + Share.MyCode, new Dictionary<string, object>
            {
                { "d", GameClock.Today }, { "c", critter }, { "t", taunt }, { "b", blocked },
            }, _ =>
            {
                if (revenge) D.revengeFrom.Remove(r.code); else D.pranksUsed++;
                int reward = blocked ? BlockedReward : Reward;
                Farm.AddPetals(reward);
                Analytics.Event("prank", "blocked", blocked ? 1 : 0, "revenge", revenge ? 1 : 0);
                if (blocked)
                {
                    GameFeel.Play(Sfx.Error, true);
                    Farm.Message(L.F("Oh no! {0}'s scarecrow chased {1} away. +{2}", Rivals.Display(r), L.T(Critters[critter]), L.Petals(reward)));
                }
                else
                {
                    GameFeel.Play(Sfx.Coin, true);
                    Fx.Confetti(40);
                    Farm.Message(L.F("You sent {0} to {1}'s garden! +{2}", L.T(Critters[critter]), Rivals.Display(r), L.Petals(reward)));
                }
                Farm.Save();
                done?.Invoke();
            }, e => Farm.Message(L.T("No internet connection - try again later.")));
        }, e => Farm.Message(L.T("No internet connection - try again later.")));
    }

    // Okienko: wybór zaczepki przed wysłaniem.
    public static void Ask(RivalSave r, System.Action done)
    {
        bool revenge = CanRevenge(r.code);
        var choices = new List<Dialog.Choice>();
        for (int i = 0; i < Taunts.Length; i++)
        {
            int t = i;
            choices.Add(Dialog.Btn("\"" + L.T(Taunts[i]) + "\"", i % 2 == 0 ? Theme.Accent : Theme.Purple, () => Send(r, t, done)));
        }
        choices.Add(Dialog.Btn(L.T("Cancel")));
        Dialog.Show(revenge ? L.F("Revenge on {0}!", Rivals.Display(r)) : L.F("Raid {0}", Rivals.Display(r)),
            (revenge ? L.T("Revenge is free!") : L.F("Raids left today: {0}", Left)) + "\n" + L.T("Pick a message to send with your critter:"),
            choices.ToArray());
    }

    // ---------------- ODBIERANIE ----------------

    // Wołane przy pobieraniu danych z serwera. Zbiera wszystko w jedno okienko "Gdy cię nie było".
    public static void Handle(Dictionary<string, object> mine, List<string> news)
    {
        var pranks = mine != null && mine.TryGetValue("pranks", out var o) ? MiniJson.Obj(o) : null;
        if (pranks == null || pranks.Count == 0) return;
        EnsureDay();
        foreach (var kv in pranks)
        {
            var p = MiniJson.Obj(kv.Value);
            if (p == null) continue;
            string code = kv.Key;
            var r = Rivals.Find(code);
            string who = r != null ? Rivals.Display(r) : L.T("A friend");
            string critter = L.T(Critters[Mathf.Clamp(MiniJson.I(p, "c"), 0, Critters.Length - 1)]);
            int taunt = MiniJson.I(p, "t");
            string line;
            bool blocked = p.TryGetValue("b", out var b) && b is bool bb && bb;
            if (blocked && D.scarecrows > 0)
            {
                D.scarecrows--;
                line = L.F("Your scarecrow stopped {0} sent by {1}!", critter, who);
            }
            else
            {
                int loss = Mathf.Min(Steal, MaxLossPerDay - D.prankLossToday, D.petals);
                loss = Mathf.Max(0, loss);
                D.prankLossToday += loss;
                D.petals -= loss;
                line = loss > 0 ? L.F("{0} sent {1} to your garden! -{2}", who, critter, L.Petals(loss))
                                : L.F("{0} sent {1}, but it found nothing to take!", who, critter);
            }
            if (taunt >= 0 && taunt < Taunts.Length) line += $"\n<i>{who}: \"{L.T(Taunts[taunt])}\"</i>";
            news.Add(line);
            if (!D.revengeFrom.Contains(code) && Rivals.IsFriend(code)) D.revengeFrom.Add(code);
        }
        Online.Send("DELETE", "players/" + Share.MyCode + "/pranks", null);
        Farm.Changed();
    }
}
