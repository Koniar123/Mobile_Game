using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Tłumaczenia gry: angielski (teksty w kodzie) i polski (słownik poniżej).
//   L.T("Market")                       -> "Rynek"
//   L.F("Sold {0}x {1}", 3, name)       -> "Sprzedano 3x ..."
//   L.Name(flower), L.Desc(flower)      -> polska nazwa / opis kwiatu
//   L.Petals(5)                         -> "5 płatków" (z polską odmianą)
// Język wybiera się w ustawieniach. Domyślnie: język telefonu.
public static partial class L
{
    public enum Lang { EN, PL }

    const string Key = "settings_language";
    static Lang? current;

    public static event Action OnChanged;

    public static Lang Current
    {
        get
        {
            if (current == null)
            {
                int saved = PlayerPrefs.GetInt(Key, -1);
                current = saved >= 0 ? (Lang)saved
                        : Application.systemLanguage == SystemLanguage.Polish ? Lang.PL : Lang.EN;
            }
            return current.Value;
        }
        set
        {
            current = value;
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
            LocalizeScene();
            OnChanged?.Invoke();
        }
    }

    public static bool PL => Current == Lang.PL;

    public static string T(string en)
    {
        if (string.IsNullOrEmpty(en) || !PL) return en;
        return Polish.TryGetValue(en, out var pl) ? pl : en;
    }

    public static string F(string en, params object[] args)
    {
        try { return string.Format(T(en), args); }
        catch (FormatException) { return string.Format(en, args); }
    }

    // ---------------- ODMIANA LICZEBNIKÓW ----------------

    // Polska odmiana: 1 płatek, 2-4 płatki, 5+ płatków (ale 12-14 płatków, 22 płatki).
    public static string Plural(int n, string one, string few, string many)
    {
        int abs = Math.Abs(n);
        if (abs == 1) return one;
        int last = abs % 10, lastTwo = abs % 100;
        return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? few : many;
    }

    public static string Petals(int n) =>
        PL ? $"{n} {Plural(n, "płatek", "płatki", "płatków")}" : $"{n} {(n == 1 ? "petal" : "petals")}";

    public static string Days(int n) =>
        PL ? $"{n} {Plural(n, "dzień", "dni", "dni")}" : $"{n} {(n == 1 ? "day" : "days")}";

    public static string Seeds(int n) =>
        PL ? $"{n} {Plural(n, "nasiono", "nasiona", "nasion")}" : $"{n} {(n == 1 ? "seed" : "seeds")}";

    public static string Flowers(int n) =>
        PL ? $"{n} {Plural(n, "kwiat", "kwiaty", "kwiatów")}" : $"{n} {(n == 1 ? "flower" : "flowers")}";

    // ---------------- KWIATY ----------------

    public static string Name(FlowerData f)
    {
        if (f == null) return "";
        if (PL && FlowerNames.TryGetValue(f.id, out var n)) return n[0];
        return f.displayName;
    }

    public static string Desc(FlowerData f)
    {
        if (f == null) return "";
        if (PL && FlowerNames.TryGetValue(f.id, out var n)) return n[1];
        return f.description;
    }

    public static string Rarity(FlowerRarity r) =>
        r == FlowerRarity.Pospolity ? T("Common") : r == FlowerRarity.Rzadki ? T("Rare") : T("Very rare");

    public static string Category(FlowerCategory c)
    {
        switch (c)
        {
            case FlowerCategory.Polne: return T("Meadow");
            case FlowerCategory.Lesne: return T("Forest");
            case FlowerCategory.Wodne: return T("Wetland");
            case FlowerCategory.Miejskie: return T("City");
            case FlowerCategory.Gorskie: return T("Mountain");
            default: return T("Exotic");
        }
    }

    public static string Season(FlowerSeason s)
    {
        switch (s)
        {
            case FlowerSeason.Winter: return T("Winter");
            case FlowerSeason.Spring: return T("Spring");
            case FlowerSeason.Summer: return T("Summer");
            case FlowerSeason.Autumn: return T("Autumn");
            default: return T("All year");
        }
    }

    public static string Date(DateTime d)
    {
        if (!PL) return d.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        string[] months = { "sty", "lut", "mar", "kwi", "maj", "cze", "lip", "sie", "wrz", "paź", "lis", "gru" };
        return $"{d.Day} {months[d.Month - 1]} {d.Year}";
    }

    public static string WeekdayShort(DateTime d)
    {
        string[] en = { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };
        string[] pl = { "Nd", "Pn", "Wt", "Śr", "Cz", "Pt", "So" };
        return (PL ? pl : en)[(int)d.DayOfWeek];
    }

    // ---------------- TEKSTY NA SCENIE ----------------

    // Teksty wpisane na scenie (tytuły, przyciski) tłumaczymy, zapamiętując angielski oryginał.
    static readonly Dictionary<TMP_Text, string> originals = new Dictionary<TMP_Text, string>();

    public static void LocalizeScene()
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (!originals.TryGetValue(t, out var en))
            {
                en = t.text;
                if (string.IsNullOrEmpty(en) || !Polish.ContainsKey(en)) continue;   // tekst ustawiany z kodu
                originals[t] = en;
            }
            // Tekst zmieniony w międzyczasie przez kod zostawiamy w spokoju.
            if (t.text != en && (!Polish.TryGetValue(en, out var pl) || t.text != pl)) continue;
            t.text = T(en);
        }
    }
}
