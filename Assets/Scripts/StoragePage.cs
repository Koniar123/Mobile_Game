using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Zakładka "Storage": nasiona, kwiaty i atlas znalezionych gatunków.
public class StoragePage : MonoBehaviour
{
    enum Mode { Seeds, Flowers, Atlas }

    [SerializeField] Transform listParent;
    [SerializeField] ItemRow rowPrefab;
    [SerializeField] TMP_Text summaryText;
    [SerializeField] TMP_Text emptyText;
    [SerializeField] Button seedsButton;
    [SerializeField] Button flowersButton;
    [SerializeField] Button atlasButton;
    [SerializeField] Color activeColor = new Color32(0xFF, 0xC9, 0x3C, 255);
    [SerializeField] Color idleColor = new Color32(0x3D, 0x9B, 0xFF, 255);

    Mode mode = Mode.Seeds;
    FarmManager farm;
    readonly List<ItemRow> rows = new List<ItemRow>();

    void Awake()
    {
        seedsButton.onClick.AddListener(() => SetMode(Mode.Seeds));
        flowersButton.onClick.AddListener(() => SetMode(Mode.Flowers));
        atlasButton.onClick.AddListener(() => SetMode(Mode.Atlas));
    }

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

    void SetMode(Mode m)
    {
        mode = m;
        Refresh();
    }

    void Refresh()
    {
        if (farm == null || farm.Data == null) return;
        Paint(seedsButton, mode == Mode.Seeds);
        Paint(flowersButton, mode == Mode.Flowers);
        Paint(atlasButton, mode == Mode.Atlas);

        int used = 0;
        var flowers = farm.Database.flowers;

        if (mode == Mode.Atlas)
        {
            foreach (var f in flowers)
            {
                if (f == null) continue;
                bool known = farm.Data.atlas.Contains(f.id);
                var row = Row(used++);
                if (known)
                    row.Set(f, f.displayName, $"{CategoryName(f.category)} - {ExpeditionManager.RarityName(f.rarity)}\n{f.description}", "");
                else
                    row.Set(f, "???", "Not discovered yet. Look for it on expeditions!", "", false);
            }
            summaryText.text = $"Atlas: {farm.Data.atlas.Count}/{flowers.Count} species discovered";
        }
        else
        {
            var type = mode == Mode.Seeds ? ItemType.Nasiono : ItemType.Kwiat;
            int total = 0;
            foreach (var f in flowers)
            {
                if (f == null) continue;
                int count = farm.CountItem(f.id, type);
                if (count <= 0) continue;
                total += count;
                string info = type == ItemType.Nasiono
                    ? $"Seeds - blooms in {f.daysToBloom} days"
                    : $"Flowers - sells for {farm.SellPrice(f)} petals";
                Row(used++).Set(f, f.displayName, info, "x" + count);
            }
            summaryText.text = type == ItemType.Nasiono ? $"Seeds in storage: {total}" : $"Flowers in storage: {total}";
            emptyText.text = type == ItemType.Nasiono
                ? "No seeds. Buy them in the Shop or find them on expeditions!"
                : "No flowers yet. Harvest blooming plants on your farm!";
        }

        for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        emptyText.gameObject.SetActive(used == 0);
    }

    ItemRow Row(int index)
    {
        if (index >= rows.Count) rows.Add(Instantiate(rowPrefab, listParent));
        var row = rows[index];
        row.gameObject.SetActive(true);
        return row;
    }

    void Paint(Button b, bool active)
    {
        if (b.targetGraphic != null) b.targetGraphic.color = active ? activeColor : idleColor;
    }

    public static string CategoryName(FlowerCategory c)
    {
        switch (c)
        {
            case FlowerCategory.Polne: return "Meadow";
            case FlowerCategory.Lesne: return "Forest";
            case FlowerCategory.Wodne: return "Wetland";
            case FlowerCategory.Miejskie: return "City";
            case FlowerCategory.Gorskie: return "Mountain";
            default: return "Exotic";
        }
    }
}
