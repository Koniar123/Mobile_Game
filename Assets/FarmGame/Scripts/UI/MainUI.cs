using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using FarmGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmGame.UI
{
    /// <summary>Bazowa klasa ekranu (zakładki). Logikę bierze z GameManager, sam tylko rysuje.</summary>
    public abstract class UIScreen
    {
        public RectTransform Root { get; private set; }
        protected GameManager Game { get; private set; }
        protected MainUI Ui { get; private set; }

        public void Setup(MainUI ui, GameManager game, RectTransform root)
        {
            Ui = ui; Game = game; Root = root;
            Build();
        }

        protected abstract void Build();
        public virtual void Refresh() { }
        public virtual void OnSecond() { }
    }

    /// <summary>
    /// Główny, tymczasowy interfejs zbudowany z kodu: górny pasek, 4 zakładki, toasty i okna dialogowe.
    /// </summary>
    public class MainUI : MonoBehaviour
    {
        public GameObject Root { get; private set; }

        GameManager game;
        Text coinsText, gemsText, levelText;
        BarView xpBar;
        RectTransform content, modalLayer, toastLayer;
        GameObject currentModal;
        readonly List<UIScreen> screens = new List<UIScreen>();
        readonly List<Button> tabs = new List<Button>();
        int active = -1;
        bool dirty;
        Action onChanged;

        static readonly string[] TabNames = { "Farma", "Magazyn", "Rynek", "Sklep" };

        public void Init(GameManager g)
        {
            game = g;
            EnsureEventSystem();
            BuildCanvas();

            AddScreen(new FarmScreen());
            AddScreen(new InventoryScreen());
            AddScreen(new MarketScreen());
            AddScreen(new ShopScreen());
            ShowScreen(0);

            onChanged = () => dirty = true;
            game.Farm.Changed += onChanged;
            game.SecondTick += OnSecond;
            game.Toast += ShowToast;
            RefreshTopBar();
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.Farm.Changed -= onChanged;
            game.SecondTick -= OnSecond;
            game.Toast -= ShowToast;
        }

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            RefreshTopBar();
            if (active >= 0) screens[active].Refresh();
        }

        void OnSecond()
        {
            RefreshTopBar();
            if (active >= 0) screens[active].OnSecond();
        }

        // ---------- Budowa ----------
        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            DontDestroyOnLoad(es);
#if ENABLE_INPUT_SYSTEM
            var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildCanvas()
        {
            Root = new GameObject("FarmUI", typeof(RectTransform));
            Root.transform.SetParent(transform, false);
            var canvas = Root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = Root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;
            Root.AddComponent<GraphicRaycaster>();

            UIKit.Stretch(UIKit.Panel(Root.transform, Theme.Background, "Background").rectTransform);

            var safe = UIKit.Rect("SafeArea", Root.transform);
            safe.gameObject.AddComponent<SafeArea>();

            const float topH = 150, navH = 170;

            // Górny pasek
            var top = UIKit.Panel(safe, Theme.Bar, "TopBar").rectTransform;
            top.anchorMin = new Vector2(0, 1); top.anchorMax = Vector2.one; top.pivot = new Vector2(0.5f, 1);
            top.offsetMin = new Vector2(0, -topH); top.offsetMax = Vector2.zero;
            UIKit.HLayout(top, 20, 20);

            coinsText = UIKit.Label(top, "", Theme.FontBig, TextAnchor.MiddleLeft, Theme.Button, FontStyle.Bold);
            UIKit.Size(coinsText, w: 280, flexW: 0);
            gemsText = UIKit.Label(top, "", Theme.FontBig, TextAnchor.MiddleLeft, Theme.ButtonGem, FontStyle.Bold);
            UIKit.Size(gemsText, w: 200, flexW: 0);

            var lvl = UIKit.Rect("Level", top);
            UIKit.VLayout(lvl, 8, 0, TextAnchor.MiddleCenter);
            UIKit.Size(lvl, flexW: 1);
            levelText = UIKit.Label(lvl, "", Theme.FontSmall, TextAnchor.MiddleCenter);
            UIKit.Size(levelText, h: 40);
            xpBar = UIKit.Bar(lvl, Theme.Growth, 18);

            if (Application.isEditor || Debug.isDebugBuild)
            {
                var dbg = UIKit.Button(top, "TEST", OpenDebugPanel, Theme.ButtonDanger, Theme.FontSmall);
                UIKit.Size(dbg, w: 130, flexW: 0);
            }

            // Dolna nawigacja
            var nav = UIKit.Panel(safe, Theme.Bar, "Nav").rectTransform;
            nav.anchorMin = Vector2.zero; nav.anchorMax = new Vector2(1, 0); nav.pivot = new Vector2(0.5f, 0);
            nav.offsetMin = Vector2.zero; nav.offsetMax = new Vector2(0, navH);
            var navLayout = UIKit.HLayout(nav, 12, 16);
            navLayout.childForceExpandWidth = true;
            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                var b = UIKit.Button(nav, TabNames[i], () => ShowScreen(idx), Theme.Tab, Theme.FontNormal, Theme.Text);
                tabs.Add(b);
            }

            // Treść
            content = UIKit.Rect("Content", safe);
            UIKit.Stretch(content, 0, navH, 0, topH);

            // Warstwy nad treścią
            toastLayer = UIKit.Rect("Toasts", safe);
            toastLayer.anchorMin = new Vector2(0, 1); toastLayer.anchorMax = Vector2.one; toastLayer.pivot = new Vector2(0.5f, 1);
            toastLayer.offsetMin = new Vector2(40, -topH - 600); toastLayer.offsetMax = new Vector2(-40, -topH - 20);
            var tl = UIKit.VLayout(toastLayer, 12, 0, TextAnchor.UpperCenter);
            tl.childForceExpandHeight = false;

            modalLayer = UIKit.Rect("Modals", Root.transform);
            UIKit.Stretch(modalLayer);
        }

        void AddScreen(UIScreen screen)
        {
            var root = UIKit.Rect(screen.GetType().Name, content);
            UIKit.Stretch(root);
            screen.Setup(this, game, root);
            root.gameObject.SetActive(false);
            screens.Add(screen);
        }

        public void ShowScreen(int index)
        {
            CloseModal();
            for (int i = 0; i < screens.Count; i++)
            {
                screens[i].Root.gameObject.SetActive(i == index);
                tabs[i].image.color = i == index ? Theme.TabActive : Theme.Tab;
            }
            active = index;
            screens[index].Refresh();
        }

        public void ShowShop() => ShowScreen(3);

        void RefreshTopBar()
        {
            var d = game.Farm.Data;
            coinsText.text = $"{d.coins} monet";
            gemsText.text = $"{d.gems} diam.";
            int lvl = game.Farm.Level;
            int cur = game.Farm.XpForLevel(lvl), next = game.Farm.XpForLevel(lvl + 1);
            levelText.text = $"Poziom {lvl}  ({d.xp}/{next} XP)";
            xpBar.Set((d.xp - cur) / (float)Mathf.Max(1, next - cur));
        }

        // ---------- Toasty ----------
        public void ShowToast(string message)
        {
            if (toastLayer.childCount >= 3) Destroy(toastLayer.GetChild(0).gameObject);
            var p = UIKit.Panel(toastLayer, new Color(0.08f, 0.1f, 0.07f, 0.92f), "Toast");
            UIKit.HLayout(p, 0, 20);
            var t = UIKit.Label(p, message, Theme.FontNormal, TextAnchor.MiddleCenter);
            UIKit.Size(t, flexW: 1);
            UIKit.Size(p, h: 110);
            StartCoroutine(RemoveLater(p.gameObject, 3f));
        }

        static IEnumerator RemoveLater(GameObject go, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (go != null) Destroy(go);
        }

        // ---------- Okna dialogowe ----------
        /// <summary>Otwiera okno z tytułem i przewijaną listą - zwraca listę do wypełnienia.</summary>
        public RectTransform OpenModal(string title)
        {
            CloseModal();
            var overlay = UIKit.Panel(modalLayer, Theme.Overlay, "Modal");
            UIKit.Stretch(overlay.rectTransform);
            currentModal = overlay.gameObject;

            var panel = UIKit.Panel(overlay.transform, Theme.CardDark, "Window").rectTransform;
            panel.anchorMin = new Vector2(0.04f, 0.12f);
            panel.anchorMax = new Vector2(0.96f, 0.88f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;

            var header = UIKit.Panel(panel, Theme.Bar, "Header").rectTransform;
            header.anchorMin = new Vector2(0, 1); header.anchorMax = Vector2.one; header.pivot = new Vector2(0.5f, 1);
            header.offsetMin = new Vector2(0, -120); header.offsetMax = Vector2.zero;
            UIKit.HLayout(header, 16, 16);
            var t = UIKit.Label(header, title, Theme.FontBig, TextAnchor.MiddleLeft, Theme.Text, FontStyle.Bold);
            UIKit.Size(t, flexW: 1);
            var close = UIKit.Button(header, "Zamknij", CloseModal, Theme.ButtonDanger, Theme.FontSmall);
            UIKit.Size(close, w: 200, flexW: 0);

            var body = UIKit.Rect("Body", panel);
            UIKit.Stretch(body, 0, 0, 0, 120);
            return UIKit.ScrollList(body, out _);
        }

        public void CloseModal()
        {
            if (currentModal != null) Destroy(currentModal);
            currentModal = null;
        }

        public void OpenTextModal(string title, string text)
        {
            var list = OpenModal(title);
            var l = UIKit.Label(list, text, Theme.FontSmall, TextAnchor.UpperLeft);
            UIKit.Size(l, h: Mathf.Max(200, text.Split('\n').Length * 42));
        }

        // ---------- Panel testowy (gra bez telefonu) ----------
        void OpenDebugPanel()
        {
            var list = OpenModal("Narzędzia testowe");
            UIKit.Label(list, "Przewijanie czasu działa jak prawdziwe czekanie - rośliny rosną, wysychają, rynek się zmienia.",
                Theme.FontSmall, TextAnchor.MiddleLeft, Theme.TextMuted);

            void Btn(string label, Action a, Color? c = null)
            {
                var b = UIKit.Button(list, label, () => { a(); }, c ?? Theme.ButtonAlt);
                UIKit.Size(b, h: 110);
            }

            Btn("+10 minut", () => game.DebugSkipTime(10));
            Btn("+1 godzina", () => game.DebugSkipTime(60));
            Btn("+6 godzin", () => game.DebugSkipTime(360));
            Btn("+24 godziny", () => game.DebugSkipTime(1440));
            Btn("+500 monet i +20 diamentów", () =>
            {
                game.Farm.Data.coins += 500;
                game.Farm.Data.gems += 20;
                game.Farm.NotifyChanged();
            }, Theme.Button);
            Btn("Pokaż powiadomienia, które poszłyby na telefon", ShowPlannedNotifications, Theme.Button);
            Btn("Zapisz grę teraz", () => { game.Save(); game.ShowToast("Zapisano: " + SaveSystem.SavePath); }, Theme.Button);
            Btn("RESET ZAPISU (nowa gra)", () => game.DebugResetSave(), Theme.ButtonDanger);
        }

        void ShowPlannedNotifications()
        {
            var list = game.BuildNotifications();
            var sb = new StringBuilder();
            sb.AppendLine("Gdy zamkniesz grę na telefonie, przyjdą te powiadomienia:\n");
            foreach (var n in list)
                sb.AppendLine($"{n.fireAtUtc.ToLocalTime():dd.MM HH:mm}  -  {n.title}\n      {n.body}\n");
            OpenTextModal("Zaplanowane powiadomienia", sb.ToString());
        }
    }
}
