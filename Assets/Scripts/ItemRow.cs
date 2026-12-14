using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Jeden wiersz listy (magazyn, rynek, atlas): ikonka, nazwa, opis, liczba i do dwóch przycisków.
// Siedzi na prefabie "ItemRow".
public class ItemRow : MonoBehaviour
{
    [SerializeField] Image icon;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text subtitleText;
    [SerializeField] TMP_Text countText;
    [SerializeField] Button buttonA;
    [SerializeField] TMP_Text buttonAText;
    [SerializeField] Button buttonB;
    [SerializeField] TMP_Text buttonBText;

    public RectTransform ButtonBRect => buttonB != null ? (RectTransform)buttonB.transform : null;

    void Awake()
    {
        // Dłuższe opisy (np. zamówienia) zmniejszają się, zamiast wychodzić poza wiersz.
        if (subtitleText != null)
        {
            float size = subtitleText.fontSize;
            subtitleText.enableAutoSizing = true;
            subtitleText.fontSizeMax = size;
            subtitleText.fontSizeMin = Mathf.Min(22, size);
        }
    }

    public void SetButtonColors(Color a, Color b)
    {
        if (buttonA != null && buttonA.targetGraphic != null) buttonA.targetGraphic.color = a;
        if (buttonB != null && buttonB.targetGraphic != null) buttonB.targetGraphic.color = b;
    }

    public void Set(FlowerData flower, string title, string subtitle, string count, bool known = true)
    {
        titleText.text = title;
        subtitleText.text = subtitle;
        countText.text = count;
        countText.gameObject.SetActive(!string.IsNullOrEmpty(count));

        if (flower != null && flower.icon != null)
        {
            icon.sprite = flower.icon;
            icon.color = known ? Color.white : new Color(0.1f, 0.12f, 0.2f, 0.85f);
        }
        else
        {
            icon.color = flower != null && known ? flower.color : new Color(0.3f, 0.35f, 0.45f);
        }

        SetButton(buttonA, buttonAText, null, null);
        SetButton(buttonB, buttonBText, null, null);
    }

    public void SetIcon(Sprite sprite)
    {
        icon.sprite = sprite;
        icon.color = Color.white;
    }

    public void SetButtons(string a, UnityAction onA, string b = null, UnityAction onB = null)
    {
        SetButton(buttonA, buttonAText, a, onA);
        SetButton(buttonB, buttonBText, b, onB);
    }

    static void SetButton(Button button, TMP_Text label, string text, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        bool show = action != null;
        button.gameObject.SetActive(show);
        if (!show) return;
        label.text = text;
        button.onClick.AddListener(action);
    }
}
