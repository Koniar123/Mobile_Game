using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Dolny pasek zakładek. Kliknięcie zakładki pokazuje jej stronę i chowa pozostałe.
// Aktywna zakładka robi się żółta i wyższa, jej ikonka podskakuje, a strona wjeżdża płynnie.
public class TabBar : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public GameObject page;
    }

    [SerializeField] List<Tab> tabs = new List<Tab>();
    [SerializeField] int startTab = 2;
    [SerializeField] Color activeColor = new Color32(0xFF, 0xC9, 0x3C, 255);
    [SerializeField] Color idleColor = new Color32(0x5E, 0x9C, 0x4A, 255);
    [SerializeField] float activeHeight = 210;
    [SerializeField] float idleHeight = 150;

    readonly List<Image> icons = new List<Image>();
    readonly List<TMP_Text> labels = new List<TMP_Text>();

    void Start()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            tabs[i].button.onClick.AddListener(() => Select(index));
            AddIcon(tabs[i].button);
        }
        Select(startTab, false);
    }

    static string IconFor(string tabName)
    {
        if (tabName.Contains("Magazyn")) return "tab_storage";
        if (tabName.Contains("Wyprawa")) return "tab_explore";
        if (tabName.Contains("Farma")) return "tab_farm";
        if (tabName.Contains("Sklep")) return "tab_shop";
        if (tabName.Contains("Rynek")) return "tab_market";
        return null;
    }

    // Ikonka nad napisem zakładki (napis zjeżdża na dół przycisku).
    void AddIcon(Button button)
    {
        Image icon = null;
        var label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        string name = button != null ? IconFor(button.name) : null;
        var sprite = name != null ? Icons.Get(name) : null;
        if (sprite != null)
        {
            icon = UiKit.Panel(button.transform, Color.white, "Icon", false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var rt = icon.rectTransform;
            rt.anchorMin = new Vector2(0.1f, 0.34f);
            rt.anchorMax = new Vector2(0.9f, 0.97f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (label != null)
            {
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0, 0);
                lrt.anchorMax = new Vector2(1, 0.36f);
                lrt.offsetMin = new Vector2(4, 2);
                lrt.offsetMax = new Vector2(-4, 0);
                label.enableAutoSizing = true;
                label.fontSizeMax = Mathf.Min(label.fontSize, 30);
                label.fontSizeMin = 16;
                label.alignment = TextAlignmentOptions.Center;
                label.transform.SetAsLastSibling();
            }
        }
        icons.Add(icon);
        labels.Add(label);
    }

    int current = -1;

    // Kolory zakładek zmienia wybrany wygląd ogrodu (Skins).
    public void SetColors(Color active, Color idle)
    {
        activeColor = active;
        idleColor = idle;
        if (current >= 0) Select(current, false);
    }

    public void Select(int index) => Select(index, true);

    public void SelectByName(string buttonName)
    {
        int i = tabs.FindIndex(t => t.button != null && t.button.name == buttonName);
        if (i >= 0) Select(i);
    }

    void Select(int index, bool animate)
    {
        bool changed = index != current;
        current = index;
        if (animate && changed) GameFeel.Play(Sfx.Whoosh);
        for (int i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            bool active = i == index;
            if (tab.page != null)
            {
                bool wasActive = tab.page.activeSelf;
                tab.page.SetActive(active);
                if (active && animate && changed && !wasActive) StartCoroutine(SlideIn(tab.page.transform as RectTransform));
            }
            if (tab.button == null) continue;

            Color bg = active ? activeColor : idleColor;
            if (tab.button.targetGraphic != null) tab.button.targetGraphic.color = bg;
            if (i < labels.Count && labels[i] != null)
            {
                bool light = Theme.IsDark(bg);
                labels[i].color = light ? Color.white : Theme.Text;   // zawsze czytelny napis
                if (light) UiKit.Outline(labels[i]);
                else labels[i].fontSharedMaterial = labels[i].font == UiKit.HeadFont && UiKit.CleanHeadMaterial != null
                    ? UiKit.CleanHeadMaterial : labels[i].font.material;
            }

            var rt = (RectTransform)tab.button.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, active ? activeHeight : idleHeight);

            var layout = tab.button.GetComponent<LayoutElement>();
            if (layout != null) layout.flexibleWidth = active ? 1.4f : 1f;

            if (i < icons.Count && icons[i] != null)
            {
                icons[i].color = active ? Color.white : new Color(1, 1, 1, 0.92f);
                if (active && animate && changed) StartCoroutine(Bounce(icons[i].transform));
            }
        }
    }

    // Ikonka aktywnej zakładki podskakuje.
    static IEnumerator Bounce(Transform t)
    {
        for (float e = 0; e < 0.35f; e += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float k = e / 0.35f;
            float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.22f * (1f - k * 0.5f);
            t.localScale = new Vector3(2f - s, s, 1f) * 1f;
            t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 3f) * 8f * (1f - k));
            yield return null;
        }
        if (t != null) { t.localScale = Vector3.one; t.localRotation = Quaternion.identity; }
    }

    // Strona wjeżdża lekko z dołu i pojawia się z przezroczystości.
    readonly Dictionary<RectTransform, Vector2> basePositions = new Dictionary<RectTransform, Vector2>();

    Vector2 BasePosition(RectTransform page)
    {
        Vector2 pos;
        if (!basePositions.TryGetValue(page, out pos)) basePositions[page] = pos = page.anchoredPosition;
        return pos;
    }

    IEnumerator SlideIn(RectTransform page)
    {
        if (page == null) yield break;
        var group = page.GetComponent<CanvasGroup>();
        if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
        // Pozycja spoczynkowa zapamiętana raz - szybkie przełączanie nie przesuwa strony.
        Vector2 basePos = BasePosition(page);
        for (float e = 0; e < 0.2f; e += Time.unscaledDeltaTime)
        {
            if (page == null) yield break;
            float k = 1f - Mathf.Pow(1f - e / 0.2f, 3f);
            group.alpha = k;
            page.anchoredPosition = basePos + new Vector2(0, -40f * (1f - k));
            yield return null;
        }
        if (page == null) yield break;
        group.alpha = 1f;
        page.anchoredPosition = basePos;
    }
}
