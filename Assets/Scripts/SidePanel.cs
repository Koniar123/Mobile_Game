using UnityEngine;
using UnityEngine.UIElements;

// Wysuwany panel boczny (UI Toolkit): obrazek bohatera, imię i ekwipunek.
// Siedzi na obiekcie "SidePanel" razem z komponentem UIDocument.
[RequireComponent(typeof(UIDocument))]
public class SidePanel : MonoBehaviour
{
    [SerializeField] string heroName = "Farmer Kacper";
    [SerializeField] Texture2D heroImage;          // opcjonalnie; bez obrazka pokazujemy pierwszą literę imienia
    [SerializeField] bool startOpen;

    VisualElement dim, drawer, heroImageBox, inventoryList;
    Label heroLetter, heroNameLabel, heroStats, emptyLabel;
    Button toggle;
    bool open;
    FarmManager farm;

    public bool IsOpen => open;

    void Start()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        dim = root.Q("dim");
        drawer = root.Q("drawer");
        heroImageBox = root.Q("hero-image");
        heroLetter = root.Q<Label>("hero-letter");
        heroNameLabel = root.Q<Label>("hero-name");
        heroStats = root.Q<Label>("hero-stats");
        inventoryList = root.Q<ScrollView>("inventory");
        emptyLabel = root.Q<Label>("inventory-empty");
        toggle = root.Q<Button>("toggle");

        toggle.clicked += Toggle;
        dim.RegisterCallback<ClickEvent>(_ => SetOpen(false));

        farm = FarmManager.Instance;
        if (farm != null) farm.OnChanged += Refresh;

        SetHero(heroName, heroImage);
        SetOpen(startOpen);
        Refresh();
    }

    void OnDestroy()
    {
        if (farm != null) farm.OnChanged -= Refresh;
    }

    public void Toggle() => SetOpen(!open);

    public void SetOpen(bool value)
    {
        open = value;
        drawer.EnableInClassList("sp-drawer--open", open);
        dim.EnableInClassList("sp-dim--visible", open);
        toggle.text = open ? "<" : ">";
        if (open) Refresh();
    }

    public void SetHero(string name, Texture2D image)
    {
        heroName = string.IsNullOrWhiteSpace(name) ? "Farmer" : name;
        heroImage = image;
        heroNameLabel.text = heroName;

        if (heroImage != null)
        {
            heroImageBox.style.backgroundImage = new StyleBackground(heroImage);
            heroLetter.style.display = DisplayStyle.None;
        }
        else
        {
            heroImageBox.style.backgroundImage = StyleKeyword.Null;
            heroLetter.style.display = DisplayStyle.Flex;
            heroLetter.text = heroName.Substring(0, 1).ToUpper();
        }
    }

    void Refresh()
    {
        if (farm == null || farm.Data == null) return;
        var data = farm.Data;

        heroStats.text = $"Streak: {farm.CurrentStreak} days   |   {data.petals} petals\n" +
                         $"Plots: {data.plots.Count}   |   Species found: {data.atlas.Count}";

        inventoryList.Clear();
        int shown = 0;
        foreach (var item in data.items)
        {
            if (item.count <= 0) continue;
            var flower = farm.Database.Get(item.flowerId);
            if (flower == null) continue;
            inventoryList.Add(CreateRow(flower, item));
            shown++;
        }
        emptyLabel.style.display = shown == 0 ? DisplayStyle.Flex : DisplayStyle.None;
    }

    static VisualElement CreateRow(FlowerData flower, ItemStack item)
    {
        var row = new VisualElement();
        row.AddToClassList("sp-item");

        var icon = new VisualElement();
        icon.AddToClassList("sp-item-icon");
        icon.style.backgroundColor = flower.color;
        if (flower.icon != null) icon.style.backgroundImage = new StyleBackground(flower.icon);
        row.Add(icon);

        var texts = new VisualElement();
        texts.AddToClassList("sp-item-texts");
        var name = new Label(flower.displayName);
        name.AddToClassList("sp-item-name");
        var type = new Label(item.type == ItemType.Nasiono ? "Seeds" : "Flowers");
        type.AddToClassList("sp-item-type");
        texts.Add(name);
        texts.Add(type);
        row.Add(texts);

        var count = new Label("x" + item.count);
        count.AddToClassList("sp-item-count");
        row.Add(count);
        return row;
    }
}
