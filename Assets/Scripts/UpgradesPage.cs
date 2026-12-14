using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Okno "Garden upgrades": lista stałych ulepszeń kupowanych za płatki.
public class UpgradesPage : MonoBehaviour
{
    [SerializeField] Transform listParent;
    [SerializeField] ItemRow rowPrefab;
    [SerializeField] Button closeButton;
    [SerializeField] TMP_Text headerText;
    [SerializeField] Sprite[] icons;             // w kolejności Upgrades.Id

    readonly List<ItemRow> rows = new List<ItemRow>();
    FarmManager farm;

    void Awake()
    {
        closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    public void Open()
    {
        farm = FarmManager.Instance;
        gameObject.SetActive(true);
        farm.OnChanged -= Refresh;
        farm.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (farm != null) farm.OnChanged -= Refresh;
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy) return;
        while (rows.Count < Upgrades.Count) rows.Add(Instantiate(rowPrefab, listParent));

        int total = Upgrades.Count * Upgrades.MaxLevel;
        headerText.text = $"<b>{Upgrades.Title}</b>  -  " + L.F("garden level {0}/{1}", Upgrades.TotalLevels, total) + "\n" +
                          L.F("You have {0}", L.Petals(farm.Data.petals));

        for (int i = 0; i < Upgrades.Count; i++)
        {
            var id = (Upgrades.Id)i;
            var row = rows[i];
            int lvl = Upgrades.Level(id);
            row.Set(null, Upgrades.Name(id), Upgrades.Description(id), L.F("Lv {0}/{1}", lvl, Upgrades.MaxLevel));
            if (icons != null && i < icons.Length && icons[i] != null) row.SetIcon(icons[i]);

            if (Upgrades.IsMax(id)) row.SetButtons(null, null);
            else
            {
                int cost = Upgrades.Cost(id);
                row.SetButtons(L.Petals(cost), () => Upgrades.Buy(id));
            }
        }
    }
}
