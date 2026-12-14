using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Wygląd stron Sklep / Rynek / Wyprawa / Magazyn: kolorowy nagłówek z dużą ilustracją
// i krótkim opisem, a w sklepie kafelki z obrazkami zamiast płaskich przycisków.
// Wszystko dokładane z kodu do istniejącej sceny - gdy czegoś brakuje, strona po prostu zostaje jak była.
public static class PageDecor
{
    struct Page { public string name, icon, subtitle; public int color; }

    static readonly Page[] Pages =
    {
        new Page { name = "Page_Sklep",   icon = "tab_shop",    color = 0xF08A3C, subtitle = "Helpers and treats for your garden" },
        new Page { name = "Page_Rynek",   icon = "tab_market",  color = 0xE0603F, subtitle = "Sell flowers and fill orders" },
        new Page { name = "Page_Wyprawa", icon = "tab_explore", color = 0x2A9D8F, subtitle = "Walk outside to find new seeds" },
        new Page { name = "Page_Magazyn", icon = "tab_storage", color = 0xA8703E, subtitle = "Your seeds and flowers" },
    };

    static readonly List<KeyValuePair<TMP_Text, string>> subtitles = new List<KeyValuePair<TMP_Text, string>>();
    static bool hooked;

    public static void Apply()
    {
        var pages = GameObject.Find("Canvas/SafeArea/Pages");
        if (pages == null) return;
        foreach (var p in Pages)
        {
            var page = pages.transform.Find(p.name);
            var card = page != null ? page.Find("Card") : null;
            if (card == null || card.Find("Banner") != null) continue;
            Banner(card, p);
            // Wyprawa: nagłówek ma już ilustrację - rząd kwiatków chowamy, żeby zmieściły się przyciski.
            if (p.name == "Page_Wyprawa")
            {
                var ill = card.Find("Illustration");
                if (ill != null) ill.gameObject.SetActive(false);
            }
        }

        var shop = pages.transform.Find("Page_Sklep/Card");
        if (shop != null)
        {
            Tiles(shop.Find("SpecialRow"), new[] { "BuyStreakFreeze", "BuyLuckyCharm", "BuyMysterySeeds" },
                  new[] { "shop_freeze", "shop_charm", "shop_mystery" });
            Tiles(shop.Find("PackRow"), new[] { "Pack_petals_small", "Pack_petals_medium", "Pack_petals_large" },
                  new[] { "pack_small", "pack_medium", "pack_large" });
            WideIcon(shop.Find("UpgradesButton"), "shop_upgrades");
            WideIcon(shop.Find("WatchAdButton"), "shop_ad");
            if (shop.GetComponent<FitTiles>() == null)
                shop.gameObject.AddComponent<FitTiles>().rows = new[] { shop.Find("SpecialRow"), shop.Find("PackRow") };
        }

        if (!hooked)
        {
            hooked = true;
            L.OnChanged += () =>
            {
                foreach (var s in subtitles) if (s.Key != null) s.Key.text = L.T(s.Value);
            };
        }
    }

    // Kolorowy pas z ilustracją po lewej, tytułem strony i jednym zdaniem opisu.
    static void Banner(Transform card, Page p)
    {
        var title = card.Find("Title");
        var titleText = title != null ? title.GetComponent<TMP_Text>() : null;
        var sprite = Icons.Get(p.icon);

        var banner = UiKit.Rect("Banner", card);
        banner.SetSiblingIndex(title != null ? title.GetSiblingIndex() : 0);
        var le = banner.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 160;
        le.flexibleWidth = 1;

        Color c = Theme.Hex(p.color);
        var bg = UiKit.Panel(banner, c, "Background");
        bg.raycastTarget = false;
        UiKit.Stretch(bg.rectTransform);

        // Jaśniejsza "poświata" i kilka kropek - żeby pas nie był płaski.
        var glow = UiKit.Panel(banner, new Color(1, 1, 1, 0.18f), "Glow", false);
        glow.sprite = UiKit.Glow;
        glow.raycastTarget = false;
        var grt = glow.rectTransform;
        grt.anchorMin = grt.anchorMax = new Vector2(0.14f, 0.5f);
        grt.sizeDelta = new Vector2(300, 300);
        for (int i = 0; i < 5; i++)
        {
            var dot = UiKit.Panel(banner, new Color(1, 1, 1, 0.12f), "Dot", false);
            dot.sprite = UiKit.Circle;
            dot.raycastTarget = false;
            var drt = dot.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.55f + 0.1f * i, i % 2 == 0 ? 0.82f : 0.18f);
            drt.sizeDelta = Vector2.one * (18 + 10 * (i % 3));
        }

        if (sprite != null)
        {
            var icon = UiKit.Panel(banner, Color.white, "Illustration", false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0, 0.5f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(150, 150);
            irt.anchoredPosition = new Vector2(100, 2);
            icon.gameObject.AddComponent<Floaty>();
        }

        float left = sprite != null ? 190 : 30;
        if (titleText != null)
        {
            title.SetParent(banner, false);
            var tle = title.GetComponent<LayoutElement>();
            if (tle != null) tle.ignoreLayout = true;
            var trt = titleText.rectTransform;
            trt.anchorMin = new Vector2(0, 0.46f);
            trt.anchorMax = new Vector2(1, 1);
            trt.offsetMin = new Vector2(left, 0);
            trt.offsetMax = new Vector2(-24, -10);
            titleText.color = Color.white;
            UiKit.Outline(titleText);
            titleText.alignment = TextAlignmentOptions.BottomLeft;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMax = Mathf.Max(48, titleText.fontSize);
            titleText.fontSizeMin = 30;
        }

        var sub = UiKit.Label(banner, L.T(p.subtitle), 28, new Color(1, 1, 1, 0.92f));
        sub.name = "Subtitle";
        sub.alignment = TextAlignmentOptions.TopLeft;
        sub.enableAutoSizing = true;
        sub.fontSizeMax = 28;
        sub.fontSizeMin = 18;
        var srt = sub.rectTransform;
        srt.anchorMin = new Vector2(0, 0);
        srt.anchorMax = new Vector2(1, 0.46f);
        srt.offsetMin = new Vector2(left, 10);
        srt.offsetMax = new Vector2(-24, -4);
        subtitles.Add(new KeyValuePair<TMP_Text, string>(sub, p.subtitle));
    }

    // Przyciski w rzędzie stają się wysokimi kafelkami: obrazek u góry, napis na dole.
    static void Tiles(Transform row, string[] buttons, string[] icons)
    {
        if (row == null) return;
        const float height = 250;
        var rle = row.GetComponent<LayoutElement>();
        if (rle == null) rle = row.gameObject.AddComponent<LayoutElement>();
        rle.minHeight = rle.preferredHeight = height;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null) { hlg.childControlHeight = true; hlg.childForceExpandHeight = true; }

        for (int i = 0; i < buttons.Length; i++)
        {
            var b = row.Find(buttons[i]);
            var sprite = Icons.Get(icons[i]);
            if (b == null || sprite == null || b.Find("Icon") != null) continue;
            var le = b.GetComponent<LayoutElement>();
            if (le != null) le.minHeight = le.preferredHeight = height;

            var icon = UiKit.Panel(b, Color.white, "Icon", false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = new Vector2(0.12f, 0.42f);
            irt.anchorMax = new Vector2(0.88f, 0.96f);
            irt.offsetMin = irt.offsetMax = Vector2.zero;

            var text = b.GetComponentInChildren<TMP_Text>(true);
            if (text == null) continue;
            var trt = text.rectTransform;
            trt.anchorMin = new Vector2(0, 0);
            trt.anchorMax = new Vector2(1, 0.44f);
            trt.offsetMin = new Vector2(8, 8);
            trt.offsetMax = new Vector2(-8, 0);
            text.enableAutoSizing = true;
            text.fontSizeMax = Mathf.Min(text.fontSize, 30);
            text.fontSizeMin = 16;
            text.alignment = TextAlignmentOptions.Center;
            text.transform.SetAsLastSibling();
        }
    }

    // Szeroki przycisk: ikonka po lewej, napis obok.
    static void WideIcon(Transform button, string iconName)
    {
        var sprite = Icons.Get(iconName);
        if (button == null || sprite == null || button.Find("Icon") != null) return;
        var icon = UiKit.Panel(button, Color.white, "Icon", false);
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var irt = icon.rectTransform;
        irt.anchorMin = new Vector2(0, 0.08f);
        irt.anchorMax = new Vector2(0, 0.92f);
        irt.pivot = new Vector2(0, 0.5f);
        irt.sizeDelta = new Vector2(100, 0);
        irt.anchoredPosition = new Vector2(18, 0);
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.rectTransform.offsetMin = new Vector2(Mathf.Max(text.rectTransform.offsetMin.x, 120), text.rectTransform.offsetMin.y);
            text.transform.SetAsLastSibling();
        }
    }
}

// Pilnuje, żeby zawartość karty mieściła się w ramce: gdy jest za wysoka (mały / szeroki ekran),
// zmniejsza kafelki w podanych rzędach (od 230 do 140 jednostek).
public class FitTiles : MonoBehaviour
{
    public Transform[] rows;
    const float Max = 230, Min = 140;
    float lastAvailable = -1, lastPreferred = -1;

    void LateUpdate()
    {
        var rt = (RectTransform)transform;
        float available = rt.rect.height;
        float preferred = LayoutUtility.GetPreferredHeight(rt);
        if (Mathf.Approximately(available, lastAvailable) && Mathf.Approximately(preferred, lastPreferred)) return;
        lastAvailable = available;
        lastPreferred = preferred;

        int count = 0;
        float current = Max;
        foreach (var r in rows)
        {
            var le = r != null ? r.GetComponent<LayoutElement>() : null;
            if (le == null) continue;
            count++;
            current = le.preferredHeight;
        }
        if (count == 0 || available <= 0) return;

        float overflow = preferred - available;
        float target = Mathf.Clamp(current - overflow / count, Min, Max);
        if (Mathf.Abs(target - current) < 1f) return;
        foreach (var r in rows)
        {
            if (r == null) continue;
            SetHeight(r, target);
            foreach (Transform b in r) SetHeight(b, target);
        }
        LayoutRebuilder.MarkLayoutForRebuild(rt);
    }

    static void SetHeight(Transform t, float h)
    {
        var le = t.GetComponent<LayoutElement>();
        if (le != null) le.minHeight = le.preferredHeight = h;
    }
}

// Ilustracja w nagłówku lekko unosi się i kołysze.
public class Floaty : MonoBehaviour
{
    RectTransform rt;
    Vector2 basePos;
    float phase;

    void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
        phase = Random.value * 6f;
    }

    void Update()
    {
        float t = Time.unscaledTime + phase;
        rt.anchoredPosition = basePos + new Vector2(0, 6f * Mathf.Sin(t * 1.6f));
        rt.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(t * 1.1f));
    }
}
