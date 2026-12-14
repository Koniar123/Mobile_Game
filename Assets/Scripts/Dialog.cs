using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Okienko tworzone z kodu: tytuł, tekst, opcjonalna własna zawartość i przyciski.
// Przykład: Dialog.Show("Revive?", "Costs 10 petals", Dialog.Btn("Revive", Theme.Green, Revive), Dialog.Btn("Cancel"));
// Systemowe "wstecz" zamyka je jak każde inne okienko (przycisk "CloseButton").
public class Dialog : MonoBehaviour
{
    public struct Choice
    {
        public string label;
        public Color color;
        public Action action;
        public bool keepOpen;
    }

    public static Choice Btn(string label, Color color, Action action = null, bool keepOpen = false) =>
        new Choice { label = label, color = color, action = action, keepOpen = keepOpen };

    public static Choice Btn(string label) => Btn(label, Theme.Gray);

    public RectTransform Window { get; private set; }
    public RectTransform Content { get; private set; }   // miejsce na własne elementy
    public TMP_Text Title { get; private set; }
    public TMP_Text Body { get; private set; }
    public event Action OnClosed;

    public static int OpenCount { get; private set; }

    public static Dialog Show(string title, string body, params Choice[] choices) =>
        Create(title, body, true, choices);

    // closable = false: bez X i bez zamykania kliknięciem w tło (np. ważna nagroda).
    public static Dialog Create(string title, string body, bool closable, params Choice[] choices)
    {
        var root = UiKit.Root;
        if (root == null) { Debug.LogWarning("Dialog: no canvas"); return null; }

        var holder = UiKit.Rect("Dialog", root);
        UiKit.Stretch(holder);
        holder.SetAsLastSibling();
        var dialog = holder.gameObject.AddComponent<Dialog>();
        OpenCount++;

        // Przyciemnione tło (osobny obiekt, żeby kliknięcie w okno nie zamykało okna)
        var backdrop = UiKit.Panel(holder, Theme.Dim, "Backdrop", false);
        UiKit.Stretch(backdrop.rectTransform);

        // Okno
        var window = UiKit.Panel(holder, Theme.Card, "Window");
        var wrt = window.rectTransform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.sizeDelta = new Vector2(920, 0);
        var shadow = window.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.25f);
        shadow.effectDistance = new Vector2(0, -10);
        var layout = window.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 40, 48);
        layout.spacing = 28;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        window.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        dialog.Window = wrt;

        // Tytuł
        dialog.Title = UiKit.Label(window.transform, title, 58, Theme.Accent, true);
        UiKit.Size(dialog.Title, -1).minHeight = 70;

        // Tekst
        dialog.Body = UiKit.Label(window.transform, body ?? "", 38, Theme.Text);
        dialog.Body.gameObject.SetActive(!string.IsNullOrEmpty(body));
        dialog.Body.lineSpacing = 6;

        // Miejsce na dodatkowe elementy
        var content = UiKit.VStack(window.transform, 18, 0, "Content");
        dialog.Content = (RectTransform)content.transform;

        // Przyciski: 1-2 w rzędzie, więcej - jeden pod drugim.
        if (choices != null && choices.Length > 0)
        {
            Transform row = choices.Length <= 2
                ? UiKit.HStack(window.transform, 24, "Buttons").transform
                : UiKit.VStack(window.transform, 18, 0, "Buttons").transform;
            foreach (var c in choices)
            {
                var choice = c;
                UiKit.Btn(row, choice.label, choice.color, () =>
                {
                    if (!choice.keepOpen) dialog.Close();
                    choice.action?.Invoke();
                }, 120, 42);
            }
        }

        // X w rogu (nazwa "CloseButton" = działa z systemowym "wstecz")
        if (closable)
        {
            var close = UiKit.Btn(wrt, "X", Theme.Red, dialog.Close, 96, 48, "CloseButton");
            var crt = (RectTransform)close.transform;
            close.GetComponent<LayoutElement>().ignoreLayout = true;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(96, 96);
            crt.anchoredPosition = new Vector2(-24, -24);
            var bg = backdrop.gameObject.AddComponent<Button>();
            bg.transition = Selectable.Transition.None;
            bg.onClick.AddListener(dialog.Close);
        }

        dialog.StartCoroutine(UiKit.PopIn(wrt));
        GameFeel.Play(Sfx.Tap);
        return dialog;
    }

    // Wiersz z tekstem po lewej i przyciskiem po prawej (np. ustawienia, zamówienia).
    public RectTransform AddRow(string text, string buttonLabel, Color buttonColor, UnityAction onClick, out Button button, out TMP_Text label)
    {
        var row = UiKit.Panel(Content, Theme.Row, "Row");
        UiKit.Size(row, 150);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(28, 20, 16, 16);
        h.spacing = 20;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleLeft;

        label = UiKit.Label(row.transform, text, 34, Theme.Text, false, TextAlignmentOptions.MidlineLeft);
        label.enableAutoSizing = true;
        label.fontSizeMin = 24;
        label.fontSizeMax = 34;
        UiKit.Size(label, -1, -1, 1);

        button = null;
        if (buttonLabel != null)
        {
            button = UiKit.Btn(row.transform, buttonLabel, buttonColor, onClick, 110, 36);
            UiKit.Size(button, 110, 260, 0);
        }
        return (RectTransform)row.transform;
    }

    public void AddText(string text, float size = 34, Color? color = null)
    {
        UiKit.Label(Content, text, size, color ?? Theme.TextMuted);
    }

    bool closed;

    void OnDestroy()
    {
        if (closed) return;
        closed = true;
        OpenCount = Mathf.Max(0, OpenCount - 1);
    }

    public void Close()
    {
        if (closed || this == null) return;
        closed = true;
        OpenCount = Mathf.Max(0, OpenCount - 1);
        OnClosed?.Invoke();
        Destroy(gameObject);
    }
}
