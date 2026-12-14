using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Zakładka "Market": zamówienia od klientów (bukiety) i sprzedaż zebranych kwiatów za płatki.
public class MarketPage : MonoBehaviour
{
    [SerializeField] Transform listParent;
    [SerializeField] ItemRow rowPrefab;
    [SerializeField] TMP_Text demandText;
    [SerializeField] TMP_Text bonusText;
    [SerializeField] TMP_Text emptyText;

    FarmManager farm;
    readonly List<ItemRow> rows = new List<ItemRow>();

    // Przycisk "Sell all" pierwszego kwiatu - samouczek go podświetla.
    public RectTransform FirstSellButton { get; private set; }

    void OnEnable()
    {
        farm = FarmManager.Instance;
        if (farm == null) return;
        farm.OnChanged += Refresh;
        L.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (farm != null) farm.OnChanged -= Refresh;
        L.OnChanged -= Refresh;
    }

    void Refresh()
    {
        if (farm == null || farm.Data == null) return;

        var demand = farm.DemandFlower;
        demandText.text = demand != null
            ? L.F("Today's demand: <color={0}>{1}</color> sells for 2x!", Theme.AccentHex, L.Name(demand))
            : "";
        int bonus = Mathf.RoundToInt((farm.StreakBonus - 1f) * 100f);
        bonusText.text = bonus > 0
            ? L.F("Streak bonus: +{0}% to all prices", bonus)
            : L.T("Water your plants 3 days in a row to get a streak bonus!");

        int used = 0;
        FirstSellButton = null;

        // Zamówienia od klientów - na górze listy.
        foreach (var o in Orders.Today)
        {
            var order = o;
            var row = Row(used++);
            var f = Orders.FirstFlower(order);
            string title = L.F("Order: {0}", L.T(order.customer));
            if (order.done)
            {
                row.Set(f, title, $"<color={Theme.GreenHex}>{L.T("Delivered - thank you!")}</color>", "");
            }
            else
            {
                row.Set(f, title, Orders.Describe(order) + "\n" + L.F("Reward: {0}", Orders.RewardText(order)), "");
                bool ready = Orders.CanDeliver(order);
                row.SetButtons(ready ? L.T("Deliver") : L.T("Need more"), () => Orders.Deliver(order));
                row.SetButtonColors(ready ? Theme.Green : Theme.Gray, Theme.Blue);
            }
        }

        // Zwykła sprzedaż.
        foreach (var f in farm.Database.flowers)
        {
            if (f == null) continue;
            int count = farm.CountItem(f.id, ItemType.Kwiat);
            if (count <= 0) continue;

            var row = Row(used++);
            int price = farm.SellPrice(f);
            string hot = f == demand ? "  " + L.T("(2x today!)") : "";
            row.Set(f, L.Name(f), L.F("{0} each", L.Petals(price)) + hot, "x" + count);
            string id = f.id;
            row.SetButtons(L.T("Sell 1"), () => farm.SellFlowers(id, 1),
                           L.T("Sell all"), () => farm.SellFlowers(id, int.MaxValue));
            row.SetButtonColors(Theme.Green, Theme.Blue);
            if (FirstSellButton == null) FirstSellButton = row.ButtonBRect;
        }

        for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        bool noFlowers = FirstSellButton == null;
        emptyText.text = L.T("No flowers to sell yet. Harvest blooming plants on your farm!");
        emptyText.gameObject.SetActive(used == 0);
        if (noFlowers && used > 0) emptyText.gameObject.SetActive(false);
    }

    ItemRow Row(int index)
    {
        if (index >= rows.Count) rows.Add(Instantiate(rowPrefab, listParent));
        var row = rows[index];
        row.gameObject.SetActive(true);
        return row;
    }
}
