using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FarmGame.UI
{
    /// <summary>
    /// Kolory i rozmiary w jednym miejscu. Chcesz zmienić wygląd? Zacznij tutaj,
    /// a docelowo podmień widoki na prefaby z grafikami (logika gry jest w FarmGame.Core).
    /// </summary>
    public static class Theme
    {
        public static Color Background = new Color(0.16f, 0.22f, 0.14f);
        public static Color Bar = new Color(0.1f, 0.14f, 0.09f);
        public static Color Card = new Color(0.27f, 0.36f, 0.22f);
        public static Color CardDark = new Color(0.2f, 0.27f, 0.17f);
        public static Color Soil = new Color(0.36f, 0.25f, 0.16f);
        public static Color Button = new Color(0.95f, 0.75f, 0.3f);
        public static Color ButtonAlt = new Color(0.45f, 0.65f, 0.9f);
        public static Color ButtonDanger = new Color(0.85f, 0.4f, 0.35f);
        public static Color ButtonGem = new Color(0.6f, 0.45f, 0.95f);
        public static Color Tab = new Color(0.22f, 0.3f, 0.19f);
        public static Color TabActive = new Color(0.45f, 0.6f, 0.3f);
        public static Color Text = new Color(0.97f, 0.96f, 0.9f);
        public static Color TextDark = new Color(0.15f, 0.12f, 0.08f);
        public static Color TextMuted = new Color(0.75f, 0.8f, 0.7f);
        public static Color Water = new Color(0.3f, 0.6f, 1f);
        public static Color Growth = new Color(0.55f, 0.9f, 0.35f);
        public static Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        public static Color Good = new Color(0.5f, 0.95f, 0.5f);
        public static Color Bad = new Color(1f, 0.5f, 0.45f);

        public const int FontSmall = 30;
        public const int FontNormal = 36;
        public const int FontBig = 46;
    }

    public class BarView
    {
        readonly RectTransform fill;
        public BarView(RectTransform fill) { this.fill = fill; }
        public void Set(float value) => fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
    }

    /// <summary>Pomocniki do budowania UGUI z kodu (bez prefabów).</summary>
    public static class UIKit
    {
        static Font font;
        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Rect(string name, Component parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(Component parent, Color color, string name = "Panel")
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Component parent, string text, int size = Theme.FontNormal,
            TextAnchor align = TextAnchor.MiddleLeft, Color? color = null, FontStyle style = FontStyle.Normal)
        {
            var t = Rect("Label", parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.fontStyle = style;
            t.color = color ?? Theme.Text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Component parent, string label, UnityAction onClick, Color? bg = null,
            int fontSize = Theme.FontNormal, Color? textColor = null)
        {
            var img = Panel(parent, bg ?? Theme.Button, "Button");
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            var txt = Label(img.transform, label, fontSize, TextAnchor.MiddleCenter, textColor ?? Theme.TextDark, FontStyle.Bold);
            Stretch(txt.rectTransform, 8, 4, 8, 4);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 18;
            txt.resizeTextMaxSize = fontSize;
            return btn;
        }

        public static Text ButtonText(Button b) => b.GetComponentInChildren<Text>();

        public static BarView Bar(Component parent, Color fillColor, float height = 22)
        {
            var bg = Panel(parent, new Color(0, 0, 0, 0.35f), "Bar");
            Size(bg, h: height);
            var fill = Panel(bg.transform, fillColor, "Fill").rectTransform;
            Stretch(fill);
            var view = new BarView(fill);
            view.Set(0);
            return view;
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            // Uwaga: bez "??" - w edytorze GetComponent zwraca "fałszywy null" Unity.
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = w;
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static VerticalLayoutGroup VLayout(Component c, float spacing = 16, int padding = 0,
            TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(Component c, float spacing = 16, int padding = 0,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>Wiersz o stałej wysokości w pionowej liście.</summary>
        public static RectTransform Row(Component parent, float height, Color? bg = null, float spacing = 16, int padding = 12)
        {
            RectTransform rt;
            if (bg.HasValue) rt = Panel(parent, bg.Value, "Row").rectTransform;
            else rt = Rect("Row", parent);
            HLayout(rt, spacing, padding);
            Size(rt, h: height);
            return rt;
        }

        /// <summary>Przewijana lista. Zwraca obiekt "content", do którego dodajesz elementy.</summary>
        public static RectTransform ScrollList(Component parent, out ScrollRect scroll, float spacing = 16, int padding = 20)
        {
            var root = Rect("Scroll", parent);
            Stretch(root);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;

            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0); // potrzebne do przeciągania palcem

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;

            VLayout(content, spacing, padding);
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static Text Header(Component parent, string text)
        {
            var t = Label(parent, text, Theme.FontBig, TextAnchor.MiddleLeft, Theme.Text, FontStyle.Bold);
            Size(t, h: 70);
            return t;
        }

        public static Image ColorSwatch(Component parent, Color color, float size, Sprite icon = null)
        {
            var img = Panel(parent, icon != null ? Color.white : color, "Swatch");
            img.sprite = icon;
            img.preserveAspect = true;
            Size(img, w: size, h: size, flexW: 0);
            return img;
        }

        public static string Coins(int v) => $"{v} monet";
    }

    /// <summary>Dopasowuje UI do "bezpiecznego obszaru" ekranu (notch, zaokrąglone rogi).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        RectTransform rt;

        void Awake() { rt = (RectTransform)transform; Apply(); }
        void Update() { if (Screen.safeArea != last) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(last.xMin / Screen.width, last.yMin / Screen.height);
            rt.anchorMax = new Vector2(last.xMax / Screen.width, last.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
