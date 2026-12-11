using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Zakładka "Market": sprzedaż zebranych kwiatów za płatki.
public class MarketPage : MonoBehaviour
{
    [SerializeField] Transform listParent;
    [SerializeField] ItemRow rowPrefab;
    [SerializeField] TMP_Text demandText;
    [SerializeField] TMP_Text bonusText;
    [SerializeField] TMP_Text emptyText;

    FarmManager farm;
    readonly List<ItemRow> rows = new List<ItemRow>();

    void OnEnable()
    {
        farm = FarmManager.Instance;
        if (farm == null) return;
        farm.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (farm != null) farm.OnChanged -= Refresh;
    }

    void Refresh()
    {
        if (farm == null || farm.Data == null) return;

        var demand = farm.DemandFlower;
        demandText.text = demand != null
            ? $"Today's demand: <color=#FFC93C>{demand.displayName}</color> sells for 2x!"
            : "";
        int bonus = Mathf.RoundToInt((farm.StreakBonus - 1f) * 100f);
        bonusText.text = bonus > 0
            ? $"Streak bonus: +{bonus}% to all prices"
            : "Water your plants every day to get a streak bonus!";

        int used = 0;
        foreach (var f in farm.Database.flowers)
        {
            if (f == null) continue;
            int count = farm.CountItem(f.id, ItemType.Kwiat);
            if (count <= 0) continue;

            if (used >= rows.Count) rows.Add(Instantiate(rowPrefab, listParent));
            var row = rows[used++];
            row.gameObject.SetActive(true);

            int price = farm.SellPrice(f);
            string hot = f == demand ? "  (2x today!)" : "";
            row.Set(f, f.displayName, $"{price} petals each{hot}", "x" + count);
            string id = f.id;
            row.SetButtons("Sell 1", () => farm.SellFlowers(id, 1),
                           "Sell all", () => farm.SellFlowers(id, int.MaxValue));
        }

        for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        emptyText.gameObject.SetActive(used == 0);
    }
}
