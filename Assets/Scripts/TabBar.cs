using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Dolny pasek zakładek. Kliknięcie zakładki pokazuje jej stronę i chowa pozostałe.
// Aktywna zakładka robi się żółta i wyższa.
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
    [SerializeField] Color idleColor = new Color32(0x2B, 0x3F, 0x6B, 255);
    [SerializeField] float activeHeight = 210;
    [SerializeField] float idleHeight = 150;

    void Start()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            tabs[i].button.onClick.AddListener(() => Select(index));
        }
        Select(startTab);
    }

    int current = -1;

    // Kolory zakładek zmienia wybrany wygląd ogrodu (Skins).
    public void SetColors(Color active, Color idle)
    {
        activeColor = active;
        idleColor = idle;
        if (current >= 0) Select(current);
    }

    public void Select(int index)
    {
        current = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            bool active = i == index;
            if (tab.page != null) tab.page.SetActive(active);
            if (tab.button == null) continue;

            if (tab.button.targetGraphic != null)
                tab.button.targetGraphic.color = active ? activeColor : idleColor;

            var rt = (RectTransform)tab.button.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, active ? activeHeight : idleHeight);

            var layout = tab.button.GetComponent<LayoutElement>();
            if (layout != null) layout.flexibleWidth = active ? 1.4f : 1f;
        }
    }
}
