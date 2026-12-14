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

    // Pierwszy przycisk nasiona - samouczek go podświetla.
    public RectTransform FirstSeedButton { get; private set; }

    void Awake() => closeButton.onClick.AddListener(Close);

    public void Open(int plot)
    {
        plotIndex = plot;
        gameObject.SetActive(true);
        FirstSeedButton = null;

        foreach (Transform child in listParent) Destroy(child.gameObject);

        var farm = FarmManager.Instance;
        bool any = false;
        foreach (var f in farm.Database.flowers)
        {
            if (f == null) continue;
            int count = farm.CountItem(f.id, ItemType.Nasiono);
            if (count <= 0) continue;
            any = true;

            var button = Instantiate(seedButtonPrefab, listParent);
            if (FirstSeedButton == null) FirstSeedButton = (RectTransform)button.transform;
            string days = Tutorial.WantsFastBloom ? L.T("blooms right away!") : L.Days(f.daysToBloom);
            button.GetComponentInChildren<TMP_Text>().text = $"{L.Name(f)}  (x{count})  -  {days}";
            var icon = button.transform.Find("Icon");
            if (icon != null && f.icon != null) icon.GetComponent<Image>().sprite = f.icon;
            string id = f.id;
            button.onClick.AddListener(() =>
            {
                farm.Plant(plotIndex, id);
                Close();
            });
        }
        emptyText.text = L.T("No seeds - find them on expeditions, in Garden Rush or watch an ad in the Shop!");
        emptyText.gameObject.SetActive(!any);
    }

    public void Close() => gameObject.SetActive(false);
}
