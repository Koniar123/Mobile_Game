using System;
using System.Collections.Generic;
using System.Linq;
using FarmGame.Core;
using FarmGame.Market;
using FarmGame.Services;
using UnityEngine;

namespace FarmGame
{
    /// <summary>
    /// Punkt startowy gry. Tworzy się sam po wczytaniu dowolnej sceny (nie trzeba nic ustawiać),
    /// spina serwisy, co sekundę aktualizuje timery, zapisuje grę i planuje powiadomienia.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public FarmService Farm { get; private set; }
        public IMarketService Market { get; private set; }
        public INotificationService Notifications { get; private set; }
        public IMonetizationService Monetization { get; private set; }

        /// <summary>Komunikat do pokazania w grze (toast).</summary>
        public event Action<string> Toast;
        /// <summary>Wywoływane co sekundę - do odświeżania timerów w UI.</summary>
        public event Action SecondTick;

        const float AutoSaveSeconds = 20f;
        float tickTimer, saveTimer;
        PlotState[] lastStates = Array.Empty<PlotState>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("FarmGame");
            DontDestroyOnLoad(go);
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            var data = SaveSystem.Load();
            GameClock.DebugOffsetTicks = data.debugOffsetTicks;

            Farm = new FarmService(data, LoadPlants());
            Market = new LocalMarketService(Farm);
            Notifications = NotificationServiceFactory.Create();
            Monetization = new StubMonetizationService();

            Market.Notification += ShowToast;
            StartCoroutine(Notifications.Initialize());
            Notifications.CancelAll();

            RefreshWorld(false);
            gameObject.AddComponent<UI.MainUI>().Init(this);
        }

        static List<PlantDefinition> LoadPlants()
        {
            var catalog = Resources.Load<PlantCatalog>("PlantCatalog");
            if (catalog != null && catalog.plants != null && catalog.plants.Count > 0)
                return catalog.plants;
            return DefaultPlants.Create();
        }

        void Update()
        {
            tickTimer += Time.unscaledDeltaTime;
            saveTimer += Time.unscaledDeltaTime;
            if (tickTimer >= 1f)
            {
                tickTimer = 0f;
                RefreshWorld(true);
                SecondTick?.Invoke();
            }
            if (saveTimer >= AutoSaveSeconds)
            {
                saveTimer = 0f;
                Save();
            }
        }

        void RefreshWorld(bool announce)
        {
            long now = GameClock.NowTicks;
            Farm.TickAll(now);
            Market.Tick(now);

            var plots = Farm.Data.plots;
            if (lastStates.Length != plots.Count)
            {
                lastStates = plots.Select((_, i) => Farm.GetState(i, now)).ToArray();
                return;
            }
            bool changed = false;
            for (int i = 0; i < plots.Count; i++)
            {
                var s = Farm.GetState(i, now);
                if (s == lastStates[i]) continue;
                changed = true;
                var name = Farm.Get(plots[i].plantId)?.displayName;
                if (announce)
                {
                    if (s == PlotState.Ready) ShowToast($"{name} urosła! Czas na zbiór.");
                    else if (s == PlotState.NeedsWater) ShowToast($"{name} potrzebuje wody!");
                    else if (s == PlotState.Withered) ShowToast($"{name} uschła...");
                }
                lastStates[i] = s;
            }
            if (changed) Farm.NotifyChanged();
        }

        public void ShowToast(string message)
        {
            if (!string.IsNullOrEmpty(message)) Toast?.Invoke(message);
        }

        /// <summary>Pomocnik dla UI: wykonuje akcję i pokazuje jej wynik.</summary>
        public void Run(ActionResult result) => ShowToast(result.Message);

        public void Save()
        {
            Farm.Data.debugOffsetTicks = GameClock.DebugOffsetTicks;
            SaveSystem.Save(Farm.Data);
        }

        // ---------- Powiadomienia ----------
        public List<FarmNotification> BuildNotifications()
        {
            long now = GameClock.NowTicks;
            var list = new List<FarmNotification>();
            var plots = Farm.Data.plots;
            for (int i = 0; i < plots.Count; i++)
            {
                var p = plots[i];
                var def = Farm.Get(p.plantId);
                var state = PlotLogic.GetState(p, def, now);
                if (state != PlotState.Growing && state != PlotState.NeedsWater) continue;

                var ready = PlotLogic.ReadyAtUtc(p, def, now);
                if (ready.HasValue)
                {
                    list.Add(new FarmNotification
                    {
                        id = 1000 + i, fireAtUtc = ready.Value,
                        title = $"{def.displayName} jest gotowa!",
                        body = "Twoja roślina urosła. Wejdź i zbierz plony.",
                    });
                    continue;
                }

                var dryAt = new DateTime(p.waterUntilTicks, DateTimeKind.Utc);
                if (state == PlotState.Growing)
                    list.Add(new FarmNotification
                    {
                        id = 2000 + i, fireAtUtc = dryAt,
                        title = $"{def.displayName} potrzebuje wody",
                        body = "Ziemia wyschła - podlej roślinę, żeby dalej rosła.",
                    });

                var witherWarn = dryAt.AddMinutes(def.witherAfterDryMinutes * 0.75);
                if (witherWarn.Ticks > now)
                    list.Add(new FarmNotification
                    {
                        id = 3000 + i, fireAtUtc = witherWarn,
                        title = $"{def.displayName} zaraz uschnie!",
                        body = "Ostatnia szansa, żeby ją podlać.",
                    });
            }

            list.Add(new FarmNotification
            {
                id = 9000, fireAtUtc = new DateTime(now, DateTimeKind.Utc).AddHours(24),
                title = "Twoja farma tęskni",
                body = "Ceny na rynku się zmieniły - zajrzyj, co warto sprzedać.",
            });

            // Czas w powiadomieniach musi być prawdziwy, a GameClock może mieć przesunięcie debugowe.
            var offset = TimeSpan.FromTicks(GameClock.DebugOffsetTicks);
            for (int i = 0; i < list.Count; i++)
            {
                var n = list[i];
                n.fireAtUtc -= offset;
                list[i] = n;
            }
            return list;
        }

        void OnApplicationPause(bool paused)
        {
            if (Farm == null) return;
            if (paused)
            {
                Save();
                Notifications.ScheduleAll(BuildNotifications());
            }
            else
            {
                Notifications.CancelAll();
                RefreshWorld(true);
                Farm.NotifyChanged();
            }
        }

        void OnApplicationQuit()
        {
            if (Farm == null) return;
            Save();
            Notifications.ScheduleAll(BuildNotifications());
        }

        // ---------- Narzędzia testowe (bez telefonu) ----------
        public void DebugSkipTime(double minutes)
        {
            GameClock.DebugOffsetTicks += GameClock.Minutes(minutes);
            RefreshWorld(true);
            Farm.NotifyChanged();
            ShowToast($"Przewinięto czas o {GameClock.FormatDuration(minutes * 60)}");
        }

        public void DebugResetSave()
        {
            SaveSystem.Delete();
            GameClock.DebugOffsetTicks = 0;
            var ui = GetComponent<UI.MainUI>();
            if (ui != null) Destroy(ui.Root);
            Destroy(gameObject);
            Instance = null;
            Boot();
        }
    }
}
