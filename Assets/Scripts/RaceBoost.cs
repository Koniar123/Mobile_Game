using UnityEngine;

// Rywalizacja, która zachęca do wydawania płatków (a więc i do kupowania paczek):
//  - Dopalacz wyścigu: x1.5 punktów wyścigu do końca dnia. Za płatki, najwyżej 2 razy w tygodniu,
//    żeby gracz bez wydatków nadal mógł wygrać spacerami (płatki da się też po prostu zarobić).
//  - Znajomi widzą, że ktoś ma dziś dopalacz ("dopalacz!") - to presja, żeby odpowiedzieć tym samym.
//  - Dodatkowe naloty: +3 naloty dziś za płatki (raz dziennie).
//  - Gdy ktoś nas wyprzeda albo to ostatni dzień tygodnia i strata jest mała - okienko z dopalaczem.
//    Brak płatków -> od razu przycisk do sklepu z paczkami.
public static class RaceBoost
{
    public const float Multiplier = 1.5f;
    public const int Price = 120;
    public const int PerWeek = 2;
    public const int ExtraRaids = 3;
    public const int ExtraRaidsPrice = 60;

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    public static bool Active => Farm != null && Farm.Data != null && D.boostDay == GameClock.Today;

    public static int LeftThisWeek
    {
        get
        {
            if (D.boostWeek != Rivals.Week) { D.boostWeek = Rivals.Week; D.boostsUsed = 0; }
            return Mathf.Max(0, PerWeek - D.boostsUsed);
        }
    }

    public static int Apply(int xp) => Active ? Mathf.RoundToInt(xp * Multiplier) : xp;

    public static bool ExtraRaidsToday => Farm != null && Farm.Data != null && D.extraRaidsDay == GameClock.Today;

    // Kupno dopalacza. Gdy brakuje płatków - propozycja paczki w sklepie.
    public static void Buy(System.Action done = null)
    {
        if (Active) { Farm.Message(L.T("Your race booster is already working today!")); return; }
        if (LeftThisWeek <= 0) { Farm.Message(L.F("You used both boosters this week ({0}). New ones on Monday!", PerWeek)); return; }
        if (D.petals < Price) { OfferPetals(Price); return; }
        Farm.SpendPetals(Price);
        D.boostDay = GameClock.Today;
        D.boostsUsed++;
        GameFeel.Play(Sfx.LevelUp, true);
        Fx.Confetti(40);
        Farm.Message(L.F("Race booster on! x{0} race points until midnight.", Multiplier.ToString("0.0")));
        Analytics.Event("race_boost", "rank", Rivals.MyRank);
        Rivals.MarkDirty();
        Farm.Save();
        done?.Invoke();
    }

    public static void BuyExtraRaids(System.Action done = null)
    {
        if (ExtraRaidsToday) { Farm.Message(L.T("You already bought extra raids today.")); return; }
        if (D.petals < ExtraRaidsPrice) { OfferPetals(ExtraRaidsPrice); return; }
        Farm.SpendPetals(ExtraRaidsPrice);
        D.extraRaidsDay = GameClock.Today;
        GameFeel.Play(Sfx.Coin, true);
        Farm.Message(L.F("+{0} raids for today!", ExtraRaids));
        Analytics.Event("extra_raids");
        Farm.Save();
        done?.Invoke();
    }

    // Za mało płatków: od razu prowadzimy do paczek (to tu zarabiamy).
    public static void OfferPetals(int needed)
    {
        GameFeel.Play(Sfx.Error, true);
        Dialog.Show(L.T("Not enough petals"),
            L.F("You need {0}, you have {1}. Get more petals in the shop - or earn them by harvesting and walking.", L.Petals(needed), L.Petals(D.petals)),
            Dialog.Btn(L.T("Go to shop"), Theme.Green, OpenShop),
            Dialog.Btn(L.T("Later")));
    }

    public static void OpenShop()
    {
        var tabs = Object.FindAnyObjectByType<TabBar>();
        if (tabs == null) return;
        foreach (var d in Object.FindObjectsByType<Dialog>(FindObjectsSortMode.None)) d.Close();
        tabs.SelectByName("Tab_Sklep");
    }

    // Okienko "ktoś cię wyprzedził" / "ostatni dzień" z przyciskiem dopalacza.
    public static void OfferComeback(string title, string body)
    {
        if (Dialog.OpenCount > 0 || Tutorial.Active || Active || LeftThisWeek <= 0) { Farm.Message(body); return; }
        Analytics.Event("race_boost_offer");
        Dialog.Show(title, body + "\n\n" + L.F("Race booster: x{0} race points for the rest of today.", Multiplier.ToString("0.0")),
            Dialog.Btn(L.F("Boost ({0})", L.Petals(Price)), Theme.Accent, () => Buy()),
            Dialog.Btn(L.T("Not now")));
    }
}
