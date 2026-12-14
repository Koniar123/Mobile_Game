using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Zadbaj też o siebie" - haczyk dla ludzi, którym czasem ciężko wstać z łóżka (wzór: aplikacja Finch).
// Gra nie ocenia: w dzień "mało energii" cele są mniejsze, a każda drobna rzecz (szklanka wody,
// otwarte okno) jest nagradzana jak sukces - bo nim jest. Opieka nad kwiatami = opieka nad sobą.
public static class SelfCare
{
    public const int TasksPerDay = 4;
    const int PetalsPerTask = 3;

    // Drobne zadania - każde da się zrobić w minutę, nawet w gorszy dzień.
    static readonly string[] Tasks =
    {
        "Drink a glass of water",
        "Open a window for a minute",
        "Stretch for 30 seconds",
        "Eat something green",
        "Step outside, even for a minute",
        "Send a message to someone you like",
        "Make your bed (half counts too)",
        "Take 5 slow, deep breaths",
        "Wash your face",
        "Put one thing back where it belongs",
        "Listen to one song you love",
        "Look out the window for a moment",
    };

    // Miłe słowa zależnie od energii - "też tak mam", bez oceniania.
    static readonly string[][] KindWords =
    {
        new[] {
            "Low battery days happen. Watering one flower is already a win.",
            "You opened the game. That counts. Seriously.",
            "Slow day? The daisies are slow too, and they still bloom.",
        },
        new[] {
            "Nice to see you! Small steps, every day - that's the whole secret.",
            "Your garden is happy you're here.",
            "A little care today, a lot of flowers tomorrow.",
        },
        new[] {
            "Full power! Let's go find something rare today!",
            "Great energy! Maybe a longer walk today?",
            "You're on fire today. Your flowers can feel it.",
        },
    };

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    public static bool NeedsCheckIn => Farm != null && D.checkInDay != GameClock.Today && !Tutorial.Active;
    public static bool LowEnergyToday => Farm != null && Farm.Data != null && D.checkInDay == GameClock.Today && D.energy == 0;

    public static string KindWord(int energy)
    {
        var pool = KindWords[Mathf.Clamp(energy, 0, 2)];
        return L.T(pool[Random.Range(0, pool.Length)]);
    }

    public static string ReminderLine(bool hasPlants) =>
        hasPlants ? L.T("Your flowers miss you. Drink some water too, okay?")
                  : L.T("Your garden is waiting - no pressure, one seed is enough.");

    // ---------------- PYTANIE O ENERGIĘ ----------------

    public static void CheckIn()
    {
        Dialog.Create(L.T("How's your energy today?"), L.T("No wrong answers. Your goals will fit your day."), false,
            Dialog.Btn(L.T("Low battery"), Theme.Blue, () => Answer(0)),
            Dialog.Btn(L.T("Okay"), Theme.Green, () => Answer(1)),
            Dialog.Btn(L.T("Full power!"), Theme.Yellow, () => Answer(2)));
    }

    static void Answer(int energy)
    {
        D.checkInDay = GameClock.Today;
        D.energy = energy;
        Rivals.MarkDirty();   // "odpoczywający" ogród jest chroniony przed psikusami
        Analytics.Event("check_in", "energy", energy);
        Farm.Message(KindWord(energy));
        if (energy == 0) Farm.Message(L.T("Gentle day: today's walk goal is just 500 m."));
        Farm.Save();
        Farm.Changed();
    }

    // ---------------- DROBNE ZADANIA ----------------

    static void EnsureToday()
    {
        if (D.selfCareDay == GameClock.Today) return;
        D.selfCareDay = GameClock.Today;
        D.selfCareDone = 0;
        D.selfCareBonus = false;
    }

    // Dzisiejsze zadania - te same przez cały dzień (losowanie zależne od dnia).
    static List<int> TodayTasks()
    {
        var rnd = new System.Random(GameClock.Today * 4517 + 3);
        var list = new List<int>();
        while (list.Count < TasksPerDay)
        {
            int i = rnd.Next(Tasks.Length);
            if (!list.Contains(i)) list.Add(i);
        }
        return list;
    }

    public static int LeftToday
    {
        get
        {
            if (Farm == null || Farm.Data == null || Tutorial.Active) return 0;
            EnsureToday();
            int left = 0;
            for (int k = 0; k < TasksPerDay; k++) if ((D.selfCareDone & (1 << k)) == 0) left++;
            return left;
        }
    }

    public static void Open()
    {
        EnsureToday();
        var d = Dialog.Show(L.T("Take care of yourself too"),
            L.T("Tiny things for you, not for the game. Tick them off when you do them."));
        if (d == null) return;
        Fill(d);
    }

    static void Fill(Dialog d)
    {
        foreach (Transform c in d.Content) Object.Destroy(c.gameObject);
        var tasks = TodayTasks();
        for (int k = 0; k < tasks.Count; k++)
        {
            int slot = k;
            bool done = (D.selfCareDone & (1 << k)) != 0;
            Button b;
            TMP_Text t;
            string label = done ? $"<color={Theme.GreenHex}><s>{L.T(Tasks[tasks[k]])}</s></color>" : L.T(Tasks[tasks[k]]);
            d.AddRow(label, done ? L.T("Done!") : "+" + L.Petals(PetalsPerTask), done ? Theme.Gray : Theme.Green,
                () => { if (Tick(slot, d)) Fill(d); }, out b, out t);
            if (done) b.interactable = false;
        }
        d.AddText(D.selfCareBonus ? L.T("All done today - you're doing great.")
                                  : L.T("Do all 4 for a garden chest!"), 30);
    }

    static bool Tick(int slot, Dialog d)
    {
        EnsureToday();
        if ((D.selfCareDone & (1 << slot)) != 0) return false;
        D.selfCareDone |= 1 << slot;
        D.selfCareTotal++;
        GardenLevel.Add(GardenLevel.XpSelfCare);
        Farm.AddPetals(PetalsPerTask);
        GameFeel.Play(Sfx.Coin, true);
        if (d != null) Fx.Burst(d.Window, UiKit.Heart, Theme.Pink, 10, 34, 320, 500);
        Analytics.Event("self_care_task", "slot", slot);
        if (LeftToday == 0 && !D.selfCareBonus)
        {
            D.selfCareBonus = true;
            Fx.Confetti(60);
            Chests.Give(1, L.T("You took care of yourself today. +1 garden chest!"));
        }
        Farm.Save();
        Farm.Changed();
        return true;
    }

    // ---------------- PRZYCISK NA FARMIE ----------------

    public static RectTransform BuildButton(Transform parent)
    {
        var holder = UiKit.Rect("SelfCareButton", parent);
        var bg = UiKit.Panel(holder, Color.white, "Bg", false);
        bg.sprite = UiKit.Circle;
        UiKit.Stretch(bg.rectTransform);
        var heart = UiKit.Panel(holder, Theme.Pink, "Heart", false);
        heart.sprite = UiKit.Heart;
        heart.raycastTarget = false;
        UiKit.Stretch(heart.rectTransform, 30);
        var b = holder.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(Open);

        var badge = UiKit.Panel(holder, Theme.Red, "Badge", false);
        badge.sprite = UiKit.Circle;
        badge.raycastTarget = false;
        var brt = badge.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
        brt.sizeDelta = new Vector2(52, 52);
        brt.anchoredPosition = new Vector2(-12, -12);
        var count = UiKit.Label(badge.transform, "", 30, Color.white, true);
        UiKit.Stretch(count.rectTransform);
        holder.gameObject.AddComponent<SelfCareButtonView>().Init((RectTransform)heart.transform, badge.gameObject, count);
        return holder;
    }
}

// Serce "bije", dopóki są dziś niezrobione zadania.
public class SelfCareButtonView : MonoBehaviour
{
    RectTransform heart;
    GameObject badge;
    TMP_Text count;
    float t;

    public void Init(RectTransform heart, GameObject badge, TMP_Text count)
    {
        this.heart = heart;
        this.badge = badge;
        this.count = count;
    }

    void Update()
    {
        if (heart == null) return;
        int left = SelfCare.LeftToday;
        badge.SetActive(left > 0);
        string s = left.ToString();
        if (count.text != s) count.text = s;
        t += Time.unscaledDeltaTime;
        float beat = left > 0 ? Mathf.Max(0, Mathf.Sin(t * 6f)) * Mathf.Max(0, Mathf.Sin(t * 1.5f)) : 0f;
        heart.localScale = Vector3.one * (1f + 0.12f * beat);
    }
}
