using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Wspólny wygląd gry i "klocki" do budowania okienek z kodu (bez ręcznego klikania sceny).
//  - Theme: paleta kolorów (ciepła, ogrodowa),
//  - zaokrąglone panele i przyciski (sprite rysowany w kodzie),
//  - czytelny font Nunito do zwykłego tekstu, Lilita One zostaje w nagłówkach i na przyciskach,
//  - ciemny tekst na jasnym tle bez czarnej obwódki.
public static class Theme
{
    public static readonly Color Background = Hex(0xCFE8B8);
    public static readonly Color Card = Hex(0xFFF6E5);
    public static readonly Color CardDark = Hex(0xF1E2C6);
    public static readonly Color Row = Hex(0xFFFFFF);
    public static readonly Color Text = Hex(0x4A3428);
    public static readonly Color TextMuted = Hex(0x7A6250);
    public static readonly Color Accent = Hex(0xD9822B);
    public static readonly Color Green = Hex(0x5BC236);
    public static readonly Color Blue = Hex(0x3D9BFF);
    public static readonly Color Yellow = Hex(0xFFC93C);
    public static readonly Color Red = Hex(0xE0434F);
    public static readonly Color Purple = Hex(0x2A8C8C);
    public static readonly Color Pink = Hex(0xF2784B);
    public static readonly Color Gray = Hex(0xB9A88F);
    public static readonly Color Dim = new Color(0.165f, 0.118f, 0.078f, 0.6f);

    // Kolory do tekstu z <color=...> (na jasnym tle).
    public const string AccentHex = "#D9822B";
    public const string GreenHex = "#3E9A1F";
    public const string BlueHex = "#2F7FD6";
    public const string PurpleHex = "#1F7A7A";
    public const string RedHex = "#D0343F";

    public static Color Hex(int rgb, float a = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

    public static Color Darker(Color c, float k = 0.75f) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    // Czy kolor jest ciemny (wtedy tekst nie potrzebuje obwódki).
    public static bool IsDark(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b < 0.5f;
}

public static class UiKit
{
    static Sprite rounded, circle, heart, petal, star, glow;
    static TMP_FontAsset headFont, bodyFont;
    static Material cleanHeadMaterial;
    static RectTransform root;

    // ---------------- ZASOBY ----------------

    public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(64, 26);
    public static Sprite Circle => circle != null ? circle : circle = MakeRounded(64, 32, false);
    public static Sprite Heart => heart != null ? heart : heart = MakeShape("UiHeart", 64, (x, y) =>
    {
        // Krzywa serca: (x² + y² - 1)³ - x²·y³ <= 0
        float a = x * x + y * y - 1f;
        return a * a * a - x * x * y * y * y;
    }, 1.35f, 0.15f);
    public static Sprite Petal => petal != null ? petal : petal = MakeShape("UiPetal", 64, (x, y) =>
    {
        // Płatek: elipsa zwężona u dołu.
        float w = 0.55f * (1f - 0.35f * y);
        return (x * x) / (w * w) + y * y - 1f;
    }, 1.05f, 0f);

    // Gwiazdka (iskierki przy "Perfect", rzadkich znaleziskach i nagrodach).
    public static Sprite Star => star != null ? star : star = MakeShape("UiStar", 64, (x, y) =>
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float ang = Mathf.Atan2(y, x) + Mathf.PI / 2f;
        float k = Mathf.Cos(5f * ang * 0.5f);
        float edge = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(k), 6f);
        return r - edge;
    }, 1.05f, 0f);

    // Miękka poświata (koło z rozmytym brzegiem) - pod nagrodami i rzadkimi kwiatami.
    public static Sprite Glow
    {
        get
        {
            if (glow != null) return glow;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "UiGlow", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a * a));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            glow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            glow.name = "UiGlow";
            return glow;
        }
    }

    // Font nagłówków: Lilita One (ten, którego używa scena).
    public static TMP_FontAsset HeadFont
    {
        get
        {
            if (headFont != null) return headFont;
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != null && t.font.name.Contains("Lilita")) { headFont = t.font; break; }
            return headFont;
        }
    }

    // Font zwykłego tekstu: Nunito Bold, tworzony w locie z pliku Resources/Fonts/NunitoBold.
    // Gdy pliku nie ma, zostaje Lilita One - gra dalej działa.
    public static TMP_FontAsset BodyFont
    {
        get
        {
            if (bodyFont != null) return bodyFont;
            try
            {
                var font = Resources.Load<Font>("Fonts/NunitoBold");
                if (font != null) bodyFont = TMP_FontAsset.CreateFontAsset(font);
            }
            catch (System.Exception e) { Debug.LogWarning("Body font unavailable: " + e.Message); }
            if (bodyFont == null) bodyFont = HeadFont;
            return bodyFont;
        }
    }

    public static bool HasBodyFont => BodyFont != null && BodyFont != HeadFont;

    // Materiał Lilita One bez obwódki i cienia - do ciemnego tekstu na jasnym tle.
    public static Material CleanHeadMaterial
    {
        get
        {
            if (cleanHeadMaterial != null || HeadFont == null) return cleanHeadMaterial;
            cleanHeadMaterial = new Material(HeadFont.material) { name = "LilitaOne Clean (runtime)" };
            cleanHeadMaterial.DisableKeyword("OUTLINE_ON");
            cleanHeadMaterial.DisableKeyword("UNDERLAY_ON");
            if (cleanHeadMaterial.HasProperty("_OutlineWidth")) cleanHeadMaterial.SetFloat("_OutlineWidth", 0f);
            if (cleanHeadMaterial.HasProperty("_UnderlayDilate")) cleanHeadMaterial.SetFloat("_UnderlayDilate", 0f);
            return cleanHeadMaterial;
        }
    }

    // Jasny tekst: wyraźna, gruba ciemna obwódka + delikatny cień pod spodem - czytelne na każdym tle.
    static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, Material> outlined =
        new System.Collections.Generic.Dictionary<TMP_FontAsset, Material>();

    public static Material OutlinedMaterial(TMP_FontAsset font)
    {
        if (font == null || font.material == null) return null;
        if (outlined.TryGetValue(font, out var m) && m != null) return m;
        m = new Material(font.material) { name = font.name + " Outlined (runtime)" };
        m.EnableKeyword("OUTLINE_ON");
        m.EnableKeyword("UNDERLAY_ON");
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.24f);
        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.10f, 0.08f, 0.06f, 0.92f));
        if (m.HasProperty("_FaceDilate")) m.SetFloat("_FaceDilate", 0.12f);
        if (m.HasProperty("_UnderlayColor")) m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
        if (m.HasProperty("_UnderlayOffsetX")) m.SetFloat("_UnderlayOffsetX", 0f);
        if (m.HasProperty("_UnderlayOffsetY")) m.SetFloat("_UnderlayOffsetY", -0.6f);
        if (m.HasProperty("_UnderlayDilate")) m.SetFloat("_UnderlayDilate", 0.25f);
        if (m.HasProperty("_UnderlaySoftness")) m.SetFloat("_UnderlaySoftness", 0.3f);
        outlined[font] = m;
        return m;
    }

    // Nakłada obwódkę na jasny tekst (np. biały na zielonym przycisku).
    public static void Outline(TMP_Text t)
    {
        if (t == null || Theme.IsDark(t.color)) return;
        var m = OutlinedMaterial(t.font);
        if (m != null) t.fontSharedMaterial = m;
    }

    // Biały zaokrąglony prostokąt 9-slice: kolor nadaje Image.color.
    static Sprite MakeRounded(int size, int radius, bool sliced = true)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = sliced ? "UiRounded" : "UiCircle",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var px = new Color32[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // Odległość od najbliższego "rogu" - wygładzone krawędzie (antyaliasing).
            float cx = Mathf.Clamp(x + 0.5f, r, size - r);
            float cy = Mathf.Clamp(y + 0.5f, r, size - r);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float a = Mathf.Clamp01(r - d + 0.5f);
            px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                   SpriteMeshType.FullRect, border);
        sprite.name = tex.name;
        return sprite;
    }

    // Kształt z funkcji: wartość <= 0 oznacza "w środku". Krawędź wygładzona.
    static Sprite MakeShape(string name, int size, System.Func<float, float, float> f, float scale, float yShift)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        const int ss = 3;   // próbkowanie 3x3 na piksel = gładkie brzegi
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int inside = 0;
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
            {
                float u = ((x + (sx + 0.5f) / ss) / size * 2f - 1f) * scale;
                float v = ((y + (sy + 0.5f) / ss) / size * 2f - 1f) * scale + yShift;
                if (f(u, v) <= 0) inside++;
            }
            px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (ss * ss)));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
    }

    // ---------------- WARSTWA NA OKIENKA ----------------

    // Pusta warstwa na wierzchu głównego Canvasu - tu trafiają okienka tworzone z kodu.
    public static RectTransform Root
    {
        get
        {
            if (root != null) return root;
            Canvas main = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && (main == null || c.sortingOrder > main.sortingOrder)) main = c;
            if (main == null) return null;
            root = Rect("RuntimeUI", main.transform);
            Stretch(root);
            root.SetAsLastSibling();
            return root;
        }
    }

    // ---------------- KLOCKI ----------------

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static Image Panel(Transform parent, Color color, string name = "Panel", bool rounded = true)
    {
        var rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (rounded) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
        return img;
    }

    public static TMP_Text Label(Transform parent, string text, float size, Color color, bool head = false,
                                 TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var rt = Rect("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        var font = head ? HeadFont : BodyFont;
        if (font != null) t.font = font;
        if (head && Theme.IsDark(color) && CleanHeadMaterial != null) t.fontSharedMaterial = CleanHeadMaterial;
        t.text = text;
        if (LargeText && !head) size *= 1.15f;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.richText = true;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        Outline(t);
        return t;
    }

    // Pole do wpisywania tekstu (np. kod od znajomego).
    public static TMP_InputField InputField(Transform parent, string placeholder, int limit)
    {
        var bg = Panel(parent, Color.white, "Input");
        Size(bg, 120);
        var area = Rect("Text Area", bg.transform);
        Stretch(area, 20);
        area.gameObject.AddComponent<RectMask2D>();
        var ph = Label(area, placeholder, 52, Theme.Gray);
        Stretch(ph.rectTransform);
        var text = Label(area, "", 52, Theme.Text);
        Stretch(text.rectTransform);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        var field = bg.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = ph;
        field.characterLimit = limit;
        field.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        field.lineType = TMP_InputField.LineType.SingleLine;
        if (text.font != null) field.fontAsset = text.font;
        field.pointSize = 52;
        return field;
    }

    // ---------------- DUŻY TEKST (dla dzieci i seniorów) ----------------

    public static bool LargeText
    {
        get => PlayerPrefs.GetInt("settings_large_text", 0) == 1;
        set { PlayerPrefs.SetInt("settings_large_text", value ? 1 : 0); PlayerPrefs.Save(); ApplyTextSize(); }
    }

    struct TextSize { public float size, min, max; public bool auto; }
    static readonly Dictionary<TMP_Text, TextSize> baseSizes = new Dictionary<TMP_Text, TextSize>();

    // Powiększa zwykły tekst o 20%. Tekst sam się zmniejsza, jeśli by się nie zmieścił (auto-size),
    // więc układ ekranu się nie rozjeżdża.
    public static void ApplyTextSize()
    {
        bool large = LargeText;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null || t.GetComponentInParent<Button>(true) != null) continue;
            if (!baseSizes.TryGetValue(t, out var b))
            {
                if (!large) continue;
                b = new TextSize { size = t.fontSize, min = t.fontSizeMin, max = t.fontSizeMax, auto = t.enableAutoSizing };
                baseSizes[t] = b;
            }
            if (large)
            {
                float top = (b.auto ? b.max : b.size) * 1.2f;
                t.enableAutoSizing = true;
                t.fontSizeMax = top;
                t.fontSizeMin = b.auto ? b.min : Mathf.Min(b.size, 24f);
                t.fontSize = top;
            }
            else
            {
                t.enableAutoSizing = b.auto;
                t.fontSizeMin = b.min;
                t.fontSizeMax = b.max;
                t.fontSize = b.size;
            }
        }
    }

    public static LayoutElement Size(Component c, float height = -1, float width = -1, float flexW = -1, float flexH = -1)
    {
        var le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (flexW >= 0) le.flexibleWidth = flexW;
        if (flexH >= 0) le.flexibleHeight = flexH;
        return le;
    }

    // "Cukierkowy" przycisk: zaokrąglony, z ciemniejszym spodem (cień) i tekstem Lilita One.
    public static Button Btn(Transform parent, string text, Color color, UnityAction onClick,
                                float height = 120f, float fontSize = 44f, string name = "Button")
    {
        var img = Panel(parent, color, name);
        var shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Theme.Darker(color, 0.7f);
        shadow.effectDistance = new Vector2(0, -8);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        if (onClick != null) b.onClick.AddListener(onClick);
        bool lightButton = !Theme.IsDark(color) && color.r + color.g + color.b > 2.4f;
        var label = Label(img.transform, text, fontSize, lightButton ? Theme.Text : Color.white, true);
        Stretch(label.rectTransform, 12f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 24;
        label.fontSizeMax = fontSize;
        Size(img, height);
        return b;
    }

    public static VerticalLayoutGroup VStack(Transform parent, float spacing = 20f, int pad = 0, string name = "Stack")
    {
        var rt = Rect(name, parent);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(pad, pad, pad, pad);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        v.childAlignment = TextAnchor.UpperCenter;
        return v;
    }

    public static HorizontalLayoutGroup HStack(Transform parent, float spacing = 20f, string name = "Row")
    {
        var rt = Rect(name, parent);
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleCenter;
        return h;
    }

    // Przewijana lista. Zwraca obiekt, do którego wkłada się wiersze.
    public static RectTransform ScrollList(Transform parent, float height, float spacing = 16f)
    {
        var view = Rect("Scroll", parent);
        Size(view, height);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        var bg = view.gameObject.AddComponent<Image>();
        bg.color = new Color(1, 1, 1, 0);   // łapie dotyk do przewijania

        var content = VStack(view, spacing, 0, "Content");
        var crt = (RectTransform)content.transform;
        crt.anchorMin = new Vector2(0, 1);
        crt.anchorMax = new Vector2(1, 1);
        crt.pivot = new Vector2(0.5f, 1);
        crt.offsetMin = crt.offsetMax = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = crt;
        scroll.viewport = view;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        return crt;
    }

    // Krótkie "wskoczenie" okienka.
    public static IEnumerator PopIn(Transform t, float time = 0.18f)
    {
        for (float a = 0; a < 1f; a += Time.unscaledDeltaTime / time)
        {
            float e = 1f + 2.2f * Mathf.Pow(a - 1f, 3f) + 1.2f * Mathf.Pow(a - 1f, 2f);
            t.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, e);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // ---------------- STYL ELEMENTÓW ZE SCENY ----------------

    static readonly HashSet<Object> styled = new HashSet<Object>();

    // Zamienia domyślne kwadratowe tło Unity na zaokrąglone, a tekst dopasowuje do jasnego tła.
    public static void StyleScene()
    {
        foreach (var img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!styled.Add(img)) continue;
            if (img.sprite != null && img.sprite.name == "UISprite")
            {
                img.sprite = Rounded;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
        }

        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!styled.Add(t)) continue;
            StyleText(t);
        }
    }

    static void StyleText(TMP_Text t)
    {
        bool onButton = t.GetComponentInParent<Button>(true) != null;
        bool dark = Theme.IsDark(t.color);

        // Zwykły tekst (opisy, statusy, komunikaty) - czytelny font bez obwódki.
        if (!onButton && t.fontSize <= 40f && HasBodyFont && t.GetComponentInParent<MiniGame>(true) == null
            && t.name != "PetalsText" && t.name != "StreakText" && t.name != "Count")
        {
            t.font = BodyFont;
            t.fontSharedMaterial = BodyFont.material;
            Outline(t);
            return;
        }
        Outline(t);

        // Ciemny tekst w Lilita One - bez czarnej obwódki, która na jasnym tle wygląda brudno.
        if (dark && t.font == HeadFont && CleanHeadMaterial != null)
            t.fontSharedMaterial = CleanHeadMaterial;
    }
}
