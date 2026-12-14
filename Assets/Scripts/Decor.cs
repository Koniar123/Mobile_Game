using UnityEngine;
using UnityEngine.UI;

// Ozdoby ogrodu: nagroda za ukończenie sezonu (co miesiąc inna) i za poziom 50.
// Kolekcjonerski cel: 12 ozdób sezonowych + 12 złotych + statua Legendarnego Ogrodnika.
// Grafiki: wrzuć obrazek do Resources/Decor/<id> (np. Resources/Decor/m3.png) - zastąpi rysunek z kształtów.
public static class Decor
{
    public const string LegendId = "legend";
    public static int Total => 12 * 2 + 1;

    enum Shape { Ring, Heart, Star, Ball, Drop, Wings }

    struct Def { public string name; public Color color; public Shape shape; }

    static readonly Def[] Months =
    {
        new Def { name = "Snow Lantern",       color = Theme.Hex(0xBFE6FF), shape = Shape.Ball },
        new Def { name = "Heart Arch",         color = Theme.Hex(0xFF7EB6), shape = Shape.Heart },
        new Def { name = "Bird House",         color = Theme.Hex(0xC98A4B), shape = Shape.Drop },
        new Def { name = "Rain Bell",          color = Theme.Hex(0x5AB4FF), shape = Shape.Drop },
        new Def { name = "Flower Arch",        color = Theme.Hex(0xB57CFF), shape = Shape.Ring },
        new Def { name = "Sun Dial",           color = Theme.Hex(0xFFC93C), shape = Shape.Star },
        new Def { name = "Butterfly Fountain", color = Theme.Hex(0x4FD1C5), shape = Shape.Wings },
        new Def { name = "Star Lamp",          color = Theme.Hex(0xFF9F43), shape = Shape.Star },
        new Def { name = "Apple Basket",       color = Theme.Hex(0xE0434F), shape = Shape.Ball },
        new Def { name = "Pumpkin Lantern",    color = Theme.Hex(0xF08A24), shape = Shape.Ball },
        new Def { name = "Leaf Wreath",        color = Theme.Hex(0xC9762B), shape = Shape.Ring },
        new Def { name = "Winter Star",        color = Theme.Hex(0xE8F4FF), shape = Shape.Star },
    };

    // id: "m1".."m12" (zwykła), "m1g".."m12g" (złota z przepustki), "legend".
    public static string MonthId(int month, bool golden) => "m" + month + (golden ? "g" : "");

    static bool Parse(string id, out int month, out bool golden)
    {
        month = 0; golden = false;
        if (string.IsNullOrEmpty(id) || id[0] != 'm') return false;
        golden = id.EndsWith("g");
        string num = golden ? id.Substring(1, id.Length - 2) : id.Substring(1);
        return int.TryParse(num, out month) && month >= 1 && month <= 12;
    }

    public static string Name(string id)
    {
        if (id == LegendId) return L.T("Golden Gardener statue");
        if (!Parse(id, out int m, out bool golden)) return id;
        string n = L.T(Months[m - 1].name);
        return golden ? L.F("Golden {0}", n) : n;
    }

    public static bool Owned(string id) => FarmManager.Instance.Data.decorations.Contains(id);

    public static void Give(string id)
    {
        var d = FarmManager.Instance.Data;
        if (d.decorations.Contains(id)) return;
        d.decorations.Add(id);
        Analytics.Event("decoration", "id", id);
    }

    static Image Part(RectTransform root, float size, Sprite s, Color c, float w, float h, Vector2 pos, float rot = 0)
    {
        var img = UiKit.Panel(root, c, "Part", false);
        img.sprite = s;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(w * size, h * size);
        rt.anchoredPosition = pos * size;
        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return img;
    }

    // Ikonka ozdoby z prostych kształtów (albo obrazek z Resources, jeśli jest).
    public static RectTransform Icon(Transform parent, string id, float size, bool owned = true)
    {
        var root = UiKit.Rect("Decor_" + id, parent);
        root.sizeDelta = new Vector2(size, size);
        UiKit.Size(root, size, size);

        var art = Resources.Load<Sprite>("Decor/" + id);
        Color color; Shape shape; bool golden = false;
        if (id == LegendId) { color = Theme.Yellow; shape = Shape.Star; golden = true; }
        else if (Parse(id, out int m, out golden)) { color = Months[m - 1].color; shape = Months[m - 1].shape; }
        else { color = Theme.Gray; shape = Shape.Ball; }
        if (!owned) color = new Color(0.55f, 0.5f, 0.45f, 0.45f);

        if (owned) Part(root, size, UiKit.Glow, new Color(golden ? 1f : color.r, golden ? 0.85f : color.g, golden ? 0.3f : color.b, 0.55f), 1.1f, 1.1f, Vector2.zero);
        if (art != null) { Part(root, size, art, owned ? Color.white : color, 0.9f, 0.9f, Vector2.zero); return root; }

        Color dark = Theme.Darker(color, 0.8f);
        switch (shape)
        {
            case Shape.Ring:
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    Part(root, size, UiKit.Petal, i % 2 == 0 ? color : dark, 0.26f, 0.36f, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.27f, -i * 45f);
                }
                break;
            case Shape.Heart: Part(root, size, UiKit.Heart, color, 0.7f, 0.7f, Vector2.zero); break;
            case Shape.Star: Part(root, size, UiKit.Star, color, 0.75f, 0.75f, Vector2.zero); break;
            case Shape.Drop:
                Part(root, size, UiKit.Petal, dark, 0.5f, 0.66f, new Vector2(0, 0.02f), 180f);
                Part(root, size, UiKit.Circle, color, 0.36f, 0.36f, new Vector2(0, -0.12f));
                break;
            case Shape.Wings:
                Part(root, size, UiKit.Petal, color, 0.34f, 0.52f, new Vector2(-0.16f, 0.04f), 35f);
                Part(root, size, UiKit.Petal, color, 0.34f, 0.52f, new Vector2(0.16f, 0.04f), -35f);
                Part(root, size, UiKit.Circle, dark, 0.12f, 0.36f, new Vector2(0, 0));
                break;
            default:
                Part(root, size, UiKit.Circle, color, 0.62f, 0.62f, Vector2.zero);
                Part(root, size, UiKit.Circle, new Color(1, 1, 1, 0.45f), 0.18f, 0.18f, new Vector2(-0.12f, 0.12f));
                break;
        }
        if (golden && owned)
        {
            Part(root, size, UiKit.Star, Theme.Yellow, 0.26f, 0.26f, new Vector2(0.3f, 0.3f));
            Part(root, size, UiKit.Star, Theme.Yellow, 0.16f, 0.16f, new Vector2(-0.32f, -0.26f));
        }
        return root;
    }
}
