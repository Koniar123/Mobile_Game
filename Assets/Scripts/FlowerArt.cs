using UnityEngine;
using UnityEngine.UI;

// Rysunek kwiatka z prostych kształtów - dla kwiatów, które nie mają jeszcze własnych grafik.
// Zamiast kolorowego kółka gracz widzi kopczyk ziemi, kiełek, liście, pąk i kwiat z płatkami.
// Każdy gatunek wygląda trochę inaczej (liczba i kształt płatków zależą od jego id).
public static class FlowerArt
{
    const string ArtName = "FlowerArt";

    public static void Hide(Image host)
    {
        var t = host.transform.Find(ArtName);
        if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
    }

    public static void Draw(Image host, FlowerData f, int stage, bool dead, bool golden = false)
    {
        string key = f.id + "|" + stage + "|" + dead + "|" + golden;
        var t = host.transform.Find(ArtName) as RectTransform;
        if (t != null && t.gameObject.activeSelf && t.GetChild(0).name == key) return;
        if (t != null)
        {
            t.name = "Old";                 // żeby Find w tej samej klatce już go nie znalazł
            t.gameObject.SetActive(false);
            Object.Destroy(t.gameObject);
        }

        var root = UiKit.Rect(ArtName, host.transform);
        UiKit.Stretch(root);
        UiKit.Rect(key, root);   // znacznik: co jest narysowane (żeby nie rysować co klatkę)

        int hash = Hash(f.id);
        Color petal = dead ? new Color(0.55f, 0.45f, 0.35f) : golden ? Theme.Yellow : f.color;
        Color leaf = dead ? new Color(0.5f, 0.42f, 0.3f) : Theme.Hex(0x4CAF50);
        Color stem = dead ? new Color(0.45f, 0.38f, 0.28f) : Theme.Hex(0x3E8E41);
        Color soil = Theme.Hex(0x8A5A34);

        // Kopczyk ziemi
        Part(root, UiKit.Circle, soil, 0.5f, 0.09f, 0.62f, 0.14f);
        Part(root, UiKit.Circle, Theme.Darker(soil, 0.85f), 0.5f, 0.07f, 0.5f, 0.08f);

        if (stage <= 0)
        {
            Part(root, UiKit.Petal, Theme.Hex(0xC98A4B), 0.5f, 0.17f, 0.1f, 0.12f, 90f);
            return;
        }

        float h = stage == 1 ? 0.18f : stage == 2 ? 0.34f : 0.5f;     // wysokość łodyżki
        float top = 0.12f + h;
        Part(root, null, stem, 0.5f, 0.12f + h / 2f, 0.045f, h);

        // Liście
        float leafSize = stage == 1 ? 0.12f : 0.17f;
        Part(root, UiKit.Petal, leaf, 0.42f, 0.12f + h * 0.45f, leafSize * 0.8f, leafSize, 55f);
        Part(root, UiKit.Petal, leaf, 0.58f, 0.12f + h * 0.45f, leafSize * 0.8f, leafSize, -55f);
        if (stage >= 3)
        {
            Part(root, UiKit.Petal, leaf, 0.4f, 0.12f + h * 0.2f, 0.15f, 0.2f, 60f);
            Part(root, UiKit.Petal, leaf, 0.6f, 0.12f + h * 0.2f, 0.15f, 0.2f, -60f);
        }
        if (stage <= 2) return;

        if (stage == 3)
        {
            // Pąk: zamknięte płatki w zielonym kielichu
            Part(root, UiKit.Petal, petal, 0.5f, top + 0.08f, 0.14f, 0.2f, 180f);
            Part(root, UiKit.Petal, leaf, 0.46f, top + 0.02f, 0.08f, 0.12f, 150f);
            Part(root, UiKit.Petal, leaf, 0.54f, top + 0.02f, 0.08f, 0.12f, 210f);
            return;
        }

        // Kwiat: płatki dookoła środka
        int petals = 5 + hash % 6;                          // 5-10 płatków
        float len = 0.16f + (hash / 7 % 4) * 0.025f;        // dłuższe albo krótsze
        float wide = 0.09f + (hash / 29 % 3) * 0.03f;       // węższe albo szersze
        float cy = top + 0.1f;
        Color inner = Color.Lerp(petal, Color.white, 0.35f);
        for (int i = 0; i < petals; i++)
        {
            float a = i * 360f / petals + (hash % 30);
            float rad = a * Mathf.Deg2Rad;
            Part(root, UiKit.Petal, i % 2 == 0 ? petal : Color.Lerp(petal, Theme.Darker(petal), 0.3f),
                 0.5f + Mathf.Sin(rad) * len * 0.55f, cy + Mathf.Cos(rad) * len * 0.55f, wide, len, -a + 180f);
        }
        if (hash % 3 == 0)   // niektóre gatunki mają drugi, mniejszy rząd płatków
            for (int i = 0; i < petals; i++)
            {
                float a = (i + 0.5f) * 360f / petals;
                float rad = a * Mathf.Deg2Rad;
                Part(root, UiKit.Petal, inner, 0.5f + Mathf.Sin(rad) * len * 0.3f, cy + Mathf.Cos(rad) * len * 0.3f, wide * 0.7f, len * 0.6f, -a + 180f);
            }
        Color center = dead ? Theme.Darker(petal) : (petal.r + petal.g > 1.6f ? Theme.Hex(0xE07B00) : Theme.Hex(0xFFD54A));
        Part(root, UiKit.Circle, center, 0.5f, cy, 0.11f, 0.11f);
        if (golden) Part(root, UiKit.Star, Color.white, 0.62f, cy + 0.12f, 0.1f, 0.1f);
    }

    static Image Part(RectTransform root, Sprite sprite, Color color, float x, float y, float w, float h, float rot = 0f)
    {
        var img = UiKit.Panel(root, color, "Part", sprite == null);
        if (sprite != null) img.sprite = sprite;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(x - w / 2f, y - h / 2f);
        rt.anchorMax = new Vector2(x + w / 2f, y + h / 2f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return img;
    }

    static int Hash(string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return Mathf.Abs(h);
    }
}
