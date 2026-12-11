using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Okienko "Co posadzić?" - lista nasion, które masz w magazynie.
public class SeedPicker : MonoBehaviour
{
    [SerializeField] Transform listParent;      // Content w Scroll View
    [SerializeField] Button seedButtonPrefab;   // prefab przycisku z tekstem
    [SerializeField] Button closeButton;
    [SerializeField] TMP_Text emptyText;        // "Nie masz nasion"

    int plotIndex;

    void Awake() => closeButton.onClick.AddListener(Close);

    public void Open(int plot)
    {
        plotIndex = plot;
        gameObject.SetActive(true);

        foreach (Transform child in listParent) Destroy(child.gameObject);

        var farm = FarmManager.Instance;
        bool any = false;
        foreach (var f in farm.Database.flowers)
        {
            int count = farm.CountItem(f.id, ItemType.Nasiono);
            if (count <= 0) continue;
            any = true;

            var button = Instantiate(seedButtonPrefab, listParent);
            button.GetComponentInChildren<TMP_Text>().text = $"{f.displayName}  (x{count})  -  {f.daysToBloom} days";
            var icon = button.transform.Find("Icon");
            if (icon != null && f.icon != null) icon.GetComponent<Image>().sprite = f.icon;
            string id = f.id;
            button.onClick.AddListener(() =>
            {
                farm.Plant(plotIndex, id);
                Close();
            });
        }
        emptyText.gameObject.SetActive(!any);
    }

    public void Close() => gameObject.SetActive(false);
}