using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// "Soczystość" gry: krótkie dźwięki, lekkie wibracje i sprężyste przyciski.
// Obsługuje też systemowy przycisk / gest "wstecz" na Androidzie: zamyka otwarte okienko,
// a gdy żadne nie jest otwarte - chowa grę (jak każda aplikacja na Androidzie).
// Nie wymaga żadnych plików audio ani zmian na scenie - dźwięki są generowane w kodzie,
// a każdy przycisk w grze dostaje animację wciśnięcia automatycznie.
// Ustawienia (dźwięk / wibracje) zapisują się w PlayerPrefs.
public enum Sfx { Tap, Water, Perfect, Harvest, Coin, Seed, Error, LevelUp, Match }

public class GameFeel : MonoBehaviour
{
    const string SoundKey = "settings_sound";
    const string HapticsKey = "settings_haptics";
    const int Rate = 44100;

    static GameFeel instance;
    AudioSource source;
    AudioClip[] clips;
    float lastPlay;
    Sfx lastSfx;

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool HapticsOn
    {
        get => PlayerPrefs.GetInt(HapticsKey, 1) == 1;
        set { PlayerPrefs.SetInt(HapticsKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        // Android domyślnie rysuje 30 klatek - animacje wyglądają wtedy na "szarpane".
        Application.targetFrameRate = 60;
        var go = new GameObject("GameFeel");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameFeel>();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        BuildClips();
        SceneManager.sceneLoaded += (s, m) => AttachToButtons();
    }

    void Start()
    {
        AttachToButtons();
        StartCoroutine(ScanForNewButtons());
    }

    // Przyciski tworzone w trakcie gry (wiersze listy, grządki) też dostają animację.
    IEnumerator ScanForNewButtons()
    {
        var wait = new WaitForSecondsRealtime(0.75f);
        while (true)
        {
            yield return wait;
            AttachToButtons();
        }
    }

    static void AttachToButtons()
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.GetComponent<ButtonFeel>() == null) b.gameObject.AddComponent<ButtonFeel>();
    }

    void Update()
    {
        var keyboard = Keyboard.current;   // "wstecz" na Androidzie przychodzi jako Escape
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) OnBack();
    }

    // Zamyka najwyżej położone otwarte okienko (każde ma przycisk "CloseButton").
    static void OnBack()
    {
        Button top = null;
        string topKey = null;
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (b.name != "CloseButton" || !b.IsInteractable()) continue;
            string key = HierarchyKey(b.transform);
            if (top == null || string.CompareOrdinal(key, topKey) > 0) { top = b; topKey = key; }
        }

        if (top != null) { top.onClick.Invoke(); return; }

#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            activity.Call<bool>("moveTaskToBack", true);
#endif
    }

    // Klucz kolejności w hierarchii: obiekt niżej na liście jest rysowany na wierzchu.
    static string HierarchyKey(Transform t)
    {
        var sb = new System.Text.StringBuilder();
        var stack = new System.Collections.Generic.List<int>();
        for (var x = t; x != null; x = x.parent) stack.Add(x.GetSiblingIndex());
        for (int i = stack.Count - 1; i >= 0; i--) sb.Append(stack[i].ToString("D4")).Append('.');
        return sb.ToString();
    }

    // ---------------- API ----------------

    public static void Play(Sfx sfx, bool haptic = false)
    {
        if (instance == null) return;
        instance.PlayInternal(sfx);
        if (haptic) Haptic(sfx == Sfx.Error ? 40 : sfx == Sfx.Harvest || sfx == Sfx.LevelUp ? 30 : 15);
    }

    void PlayInternal(Sfx sfx)
    {
        if (!SoundOn || clips == null) return;
        // Ten sam dźwięk kilka razy w jednej chwili brzmi źle - przepuszczamy tylko pierwszy.
        if (sfx == lastSfx && Time.unscaledTime - lastPlay < 0.05f) return;
        lastSfx = sfx;
        lastPlay = Time.unscaledTime;
        source.pitch = sfx == Sfx.Tap || sfx == Sfx.Match ? Random.Range(0.95f, 1.06f) : 1f;
        source.PlayOneShot(clips[(int)sfx], sfx == Sfx.Tap ? 0.35f : 0.6f);
    }

    // Krótka wibracja (ms). Na Androidzie 8+ z regulowaną siłą, żeby była delikatna.
    public static void Haptic(int milliseconds = 15)
    {
        if (!HapticsOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, 80))
                    vibrator.Call("vibrate", effect);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("Haptics unavailable: " + e.Message); }
#endif
    }

    // ---------------- DŹWIĘKI GENEROWANE W KODZIE ----------------

    void BuildClips()
    {
        clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
        clips[(int)Sfx.Tap] = Tone("tap", 0.045f, (t, d) => Sine(t, 880f) * Env(t, d, 0.002f));
        clips[(int)Sfx.Water] = Tone("water", 0.35f, (t, d) =>
            (Noise() * 0.5f + Sine(t, 300f + 500f * t / d) * 0.5f) * Env(t, d, 0.02f) * 0.7f);
        clips[(int)Sfx.Perfect] = Notes("perfect", new[] { 784f, 988f, 1319f }, 0.07f);
        clips[(int)Sfx.Harvest] = Notes("harvest", new[] { 523f, 659f, 784f, 1047f }, 0.08f);
        clips[(int)Sfx.Coin] = Tone("coin", 0.25f, (t, d) =>
            (Sine(t, t < 0.06f ? 988f : 1319f) + 0.3f * Sine(t, 2637f)) * Env(t, d, 0.003f) * 0.7f);
        clips[(int)Sfx.Seed] = Notes("seed", new[] { 659f, 880f }, 0.09f);
        clips[(int)Sfx.Error] = Tone("error", 0.18f, (t, d) =>
            (Sine(t, 180f) + 0.4f * Sine(t, 190f)) * Env(t, d, 0.005f) * 0.6f);
        clips[(int)Sfx.LevelUp] = Notes("levelup", new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.07f);
        clips[(int)Sfx.Match] = Tone("match", 0.12f, (t, d) => Sine(t, 660f + 900f * t / d) * Env(t, d, 0.004f) * 0.6f);
    }

    static float Sine(float t, float freq) => Mathf.Sin(2f * Mathf.PI * freq * t);
    static float Noise() => Random.value * 2f - 1f;

    // Szybki atak, potem wybrzmiewanie - brzmi jak delikatne "pyk", a nie jak pisk.
    static float Env(float t, float duration, float attack)
    {
        if (t < attack) return t / attack;
        float x = (t - attack) / Mathf.Max(0.0001f, duration - attack);
        return Mathf.Pow(1f - Mathf.Clamp01(x), 2f);
    }

    static AudioClip Tone(string name, float duration, System.Func<float, float, float> wave)
    {
        int n = Mathf.CeilToInt(duration * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave((float)i / Rate, duration), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Kilka nut jedna po drugiej (melodyjka nagrody).
    static AudioClip Notes(string name, float[] freqs, float noteLength)
    {
        float tail = 0.18f;
        float duration = freqs.Length * noteLength + tail;
        return Tone(name, duration, (t, d) =>
        {
            float sum = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float start = k * noteLength;
                if (t < start) break;
                float local = t - start;
                float len = noteLength + tail;
                if (local > len) continue;
                sum += (Sine(local, freqs[k]) + 0.25f * Sine(local, freqs[k] * 2f)) * Env(local, len, 0.004f);
            }
            return sum * 0.45f;
        });
    }
}
