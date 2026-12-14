using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Tablica zamówień na rynku: codziennie 3 zamówienia od klientów na bukiety.
// Zamówienie płaci dużo lepiej niż zwykła sprzedaż, a największe daje też nasiono.
// Dzięki temu warto sadzić różne kwiaty, a nie tylko najszybsze.
public static class Orders
{
    public const int PerDay = 3;

    static readonly string[] Customers =
    {
        "Grandma Rose", "Florist Anna", "Lilac Café", "Mr. Baker", "Wedding planner",
        "Teacher Ola", "Little Zosia", "The library", "Flower shop", "Neighbour Jan",
    };

    static FarmManager Farm => FarmManager.Instance;
    static SaveData D => Farm.Data;

    static readonly List<OrderSave> none = new List<OrderSave>();

    // Zamówienia odblokowują się na poziomie ogrodu 4 - nowy gracz uczy się najpierw podstaw.
    public static bool Unlocked => GardenLevel.Unlocked(GardenLevel.OrdersLevel);

    public static List<OrderSave> Today
    {
        get
        {
            if (!Unlocked) return none;
            EnsureToday();
            return D.orders;
        }
    }

    public static int OpenCount
    {
        get { int n = 0; foreach (var o in Today) if (!o.done) n++; return n; }
    }

    public static void EnsureToday()
    {
        if (D.ordersDay == GameClock.Today && D.orders.Count > 0) return;
        D.ordersDay = GameClock.Today;
        D.orders.Clear();

        // Losowanie zależne od dnia - po ponownym uruchomieniu gry zamówienia są te same.
        var rnd = new System.Random(GameClock.Today * 31337 + 7);
        var pool = Pool();
        if (pool.Count == 0) return;

        var usedCustomers = new List<int>();
        for (int k = 0; k < PerDay; k++)
        {
            var order = new OrderSave();
            int c;
            do c = rnd.Next(Customers.Length); while (usedCustomers.Contains(c) && usedCustomers.Count < Customers.Length);
            usedCustomers.Add(c);
            order.customer = Customers[c];

            int lines = k == PerDay - 1 && pool.Count > 1 ? 2 : 1;   // ostatnie zamówienie to większy bukiet
            int value = 0;
            for (int i = 0; i < lines; i++)
            {
                FlowerData f;
                int guard = 0;
                do f = pool[rnd.Next(pool.Count)];
                while (order.lines.Exists(l => l.flowerId == f.id) && ++guard < 10);
                if (order.lines.Exists(l => l.flowerId == f.id)) continue;

                int count = f.rarity == FlowerRarity.Pospolity ? 2 + rnd.Next(3)
                          : f.rarity == FlowerRarity.Rzadki ? 1 + rnd.Next(2) : 1;
                order.lines.Add(new OrderLine { flowerId = f.id, count = count });
                value += count * f.sellPrice;
            }
            order.reward = Mathf.RoundToInt(value * 1.8f) + 4 * (k + 1);
            order.seedReward = k == PerDay - 1;
            D.orders.Add(order);
        }
    }

    // Kwiaty, które gracz już zna (atlas) i może wyhodować. Na początku - pospolite.
    static List<FlowerData> Pool()
    {
        var now = GameClock.Now;
        var known = Farm.Database.flowers.FindAll(f => f != null && D.atlas.Contains(f.id) && f.InSeason(now));
        if (known.Count >= 2) return known;
        var commons = Farm.Database.flowers.FindAll(f => f != null && f.rarity == FlowerRarity.Pospolity && f.season == FlowerSeason.AllYear);
        foreach (var f in known) if (!commons.Contains(f)) commons.Add(f);
        return commons;
    }

    public static bool CanDeliver(OrderSave o)
    {
        if (o.done) return false;
        foreach (var l in o.lines)
            if (Farm.CountItem(l.flowerId, ItemType.Kwiat) < l.count) return false;
        return true;
    }

    public static string Describe(OrderSave o, bool showOwned = true)
    {
        var sb = new StringBuilder();
        foreach (var l in o.lines)
        {
            var f = Farm.Database.Get(l.flowerId);
            if (f == null) continue;
            if (sb.Length > 0) sb.Append(", ");
            int have = Farm.CountItem(l.flowerId, ItemType.Kwiat);
            string part = $"{l.count}x {L.Name(f)}";
            if (showOwned && !o.done)
                part += have >= l.count ? $" <color={Theme.GreenHex}>({have})</color>" : $" <color={Theme.RedHex}>({have})</color>";
            sb.Append(part);
        }
        return sb.ToString();
    }

    public static string RewardText(OrderSave o) =>
        L.Petals(o.reward) + (o.seedReward ? " + " + L.T("rare seed") : "");

    public static FlowerData FirstFlower(OrderSave o) =>
        o.lines.Count > 0 ? Farm.Database.Get(o.lines[0].flowerId) : null;

    public static void Deliver(OrderSave o)
    {
        if (o.done) return;
        if (!CanDeliver(o))
        {
            GameFeel.Play(Sfx.Error, true);
            Farm.Message(L.T("You don't have all the flowers for this order yet."));
            return;
        }

        foreach (var l in o.lines) { Farm.TakeItem(l.flowerId, ItemType.Kwiat, l.count); D.totalSold += l.count; }
        o.done = true;
        D.ordersCompleted++;
        GardenLevel.Add(GardenLevel.XpOrder);
        Analytics.Event("order_delivered", "total", D.ordersCompleted);
        Farm.AddPetals(o.reward);

        string seedName = "";
        if (o.seedReward && ExpeditionManager.Instance != null)
        {
            var seed = ExpeditionManager.Instance.PickFlower(1);
            if (seed != null)
            {
                Farm.AddItem(seed.id, ItemType.Nasiono, 1);
                seedName = " + " + L.Name(seed);
            }
        }
        GameFeel.Play(Sfx.Coin, true);
        Farm.NotifySold(o.reward);
        Farm.Message(L.F("{0} is happy! +{1}{2}", L.T(o.customer), L.Petals(o.reward), seedName));
        if (OpenCount == 0) Farm.Message(L.T("All orders done for today - new ones tomorrow!"));
        Farm.Changed();
        Farm.Save();
    }
}
