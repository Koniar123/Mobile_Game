using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Dziennik ogrodnika": cele bez końca (zbieraj, sprzedawaj, chodź, podlewaj idealnie...).
// Każdy cel ma kolejne poziomy z coraz większym progiem i nagrodą - zawsze jest następny krok.
// Wzorowane na osiągnięciach z Pikmin Bloom i Hay Day.
public static class Journal
{
    class Goal
    {
        public string text;                  // np. "Harvest {0} flowers"
        public Func<SaveData, int> value;
        public Func<int, int> threshold;     // próg dla poziomu (0, 1, 2...)
        public Func<int, string> format;     // jak pokazać próg w tekście
    }

    static int Grow(int first, int level)
    {
        // 1x, 3x, 7.5x, 15x, 30x, 60x... - szybko na początku, potem coraz dłuższe wyzwania
        double f = level == 0 ? 1 : level == 1 ? 3 : 7.5 * Math.Pow(2, level - 2);
        return Mathf.Max(1, Mathf.RoundToInt((float)(first * f)));
    }

    static readonly int[] StreakSteps = { 3, 7, 14, 30, 60, 100, 180, 365, 500, 730, 1000 };

    static readonly Goal[] Goals =
    {
        new Goal { text = "Harvest {0} flowers",          value = d => d.totalHarvested,             threshold = l => Grow(10, l) },
        new Goal { text = "Sell or deliver {0} flowers",  value = d => d.totalSold,                  threshold = l => Grow(20, l) },
        new Goal { text = "Walk {0} km",                  value = d => (int)(d.totalMeters / 1000f), threshold = l => Grow(2, l) },
        new Goal { text = "Water perfectly {0} times",    value = d => d.totalPerfect,               threshold = l => Grow(5, l) },
        new Goal { text = "Deliver {0} customer orders",  value = d => d.ordersCompleted,            threshold = l => Grow(3, l) },
        new Goal { text = "Reach a {0} streak",           value = d => d.bestStreak,
                   threshold = l => l < StreakSteps.Length ? StreakSteps[l] : 365 * (l - StreakSteps.Length + 3),
                   format = n => L.Days(n) },
        new Goal { text = "Discover {0} species",         value = d => d.atlas.Count,
                   threshold = l => Mathf.Min(3 + 3 * l, int.MaxValue) },
        new Goal { text = "Find {0} golden flowers",      value = d => d.goldenFound,                threshold = l => Grow(1, l) },
    };

    static FarmManager Farm => FarmManager.Instance;

    static int Level(int goal)
    {
        var levels = Farm.Data.journalLevels;
        while (levels.Count < Goals.Length) levels.Add(0);
        return levels[goal];
    }

    // Atlas ma skończoną liczbę gatunków - po odkryciu wszystkich ten cel się kończy.
    static bool Finished(int goal)
    {
        if (Goals[goal].text != "Discover {0} species") return false;
        return Goals[goal].threshold(Level(goal)) > Farm.Database.flowers.Count;
    }

    static bool Ready(int goal) => !Finished(goal) && Goals[goal].value(Farm.Data) >= Goals[goal].threshold(Level(goal));

    public static int Reward(int level) => 20 + 15 * level;
    static bool SeedReward(int level) => level % 3 == 2;   // co 3. poziom także rzadkie nasiono

    public static int ReadyCount
    {
        get
        {
            if (Farm == null || Farm.Data == null) return 0;
            int n = 0;
            for (int i = 0; i < Goals.Length; i++) if (Ready(i)) n++;
            return n;
        }
    }

    static void Claim(int goal)
    {
        if (!Ready(goal)) return;
        int level = Level(goal);
        Farm.Data.journalLevels[goal] = level + 1;
        Farm.AddPetals(Reward(level));
        string seed = "";
        if (SeedReward(level) && ExpeditionManager.Instance != null)
        {
            var f = ExpeditionManager.Instance.PickFlower(2);
            if (f != null) { Farm.AddItem(f.id, ItemType.Nasiono, 1); seed = " + " + L.Name(f); }
        }
        Chests.Give(1);
        GardenLevel.Add(GardenLevel.XpJournal);
        Fx.Confetti(50);
        GameFeel.Play(Sfx.LevelUp, true);
        Farm.Message(L.F("Journal goal complete! +{0}{1}", L.Petals(Reward(level)), seed) + " + " + L.T("garden chest"));
        Farm.Save();
        Farm.Changed();
    }

    // ---------------- OKIENKO ----------------

    public static void Open()
    {
        var d = Dialog.Show(L.T("Gardener's journal"), L.T("Goals never end - every level has a bigger reward."));
        if (d == null) return;
        Fill(d);
    }

    static void Fill(Dialog d)
    {
        foreach (Transform child in d.Content) UnityEngine.Object.Destroy(child.gameObject);
        var list = UiKit.ScrollList(d.Content, 900);

        for (int i = 0; i < Goals.Length; i++)
        {
            int goal = i;
            var g = Goals[i];
            int level = Level(i);
            int target = g.threshold(level);
            int have = g.value(Farm.Data);
            string targetText = g.format != null ? g.format(target) : target.ToString();
            string title = Finished(i)
                ? $"<color={Theme.GreenHex}>{L.F(g.text, g.format != null ? g.format(have) : have.ToString())}</color>"
                : L.F(g.text, targetText);
            string sub = Finished(i)
                ? L.T("All done!")
                : L.F("Level {0} - progress {1}/{2} - reward: {3}", level + 1, Mathf.Min(have, target), target,
                      L.Petals(Reward(level)) + (SeedReward(level) ? " + " + L.T("rare seed") : ""));

            bool ready = Ready(i);
            var row = UiKit.Panel(list, Theme.Row, "Goal");
            UiKit.Size(row, 170);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(28, 20, 14, 14);
            h.spacing = 18;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;

            var label = UiKit.Label(row.transform, $"<b>{title}</b>\n<size=80%><color={Theme.Hex(0x7A6250).ToHexTag()}>{sub}</color></size>",
                                    32, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
            label.enableAutoSizing = true;
            label.fontSizeMin = 22;
            label.fontSizeMax = 32;
            UiKit.Size(label, -1, -1, 1);

            if (ready)
            {
                var b = UiKit.Btn(row.transform, L.T("Claim"), Theme.Green, () => { Claim(goal); Fill(d); }, 110, 36);
                UiKit.Size(b, 110, 200, 0);
            }
        }
    }

    static string ToHexTag(this Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
}
