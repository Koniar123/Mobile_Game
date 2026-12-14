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
public enum Sfx { Tap, Water, Perfect, Harvest, Coin, Seed, Error, LevelUp, Match, Chest, Whoosh, Pop }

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
        source.pitch = sfx == Sfx.Tap || sfx == Sfx.Match || sfx == Sfx.Pop ? Random.Range(0.95f, 1.06f) : 1f;
        float vol = sfx == Sfx.Tap ? 0.3f : sfx == Sfx.Whoosh ? 0.25f : sfx == Sfx.Pop ? 0.4f : 0.6f;
        source.PlayOneShot(clips[(int)sfx], vol);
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
    // Miękkie, "drewniano-dzwonkowe" brzmienie: marimba i dzwonki z FM, filtrowany szum wody,
    // na końcu lekki pogłos, żeby dźwięki nie były suche i piskliwe.

    static System.Random rng = new System.Random(7);

    void BuildClips()
    {
        rng = new System.Random(7);
        clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];

        // Kliknięcie: krótkie drewniane "tok".
        clips[(int)Sfx.Tap] = Make("tap", 0.07f, 0.05f, (t, d) =>
            Sine(t, 700f - 2200f * t) * Env(t, d, 0.001f, 3f) * 0.7f + Noise() * Env(t, 0.008f, 0.0005f, 2f) * 0.15f);

        // Podlewanie: szum wody (filtrowany) + kilka bąbelków.
        float[] bubbleAt = { 0.05f, 0.12f, 0.2f, 0.27f, 0.33f };
        float[] bubbleF = { 900f, 1250f, 760f, 1400f, 1050f };
        var lp = new Lowpass();
        clips[(int)Sfx.Water] = Make("water", 0.5f, 0.2f, (t, d) =>
        {
            float noise = lp.Next(Noise(), 0.08f + 0.1f * Mathf.Sin(t * 30f) * Mathf.Sin(t * 30f)) * 2.2f;
            float sum = noise * Env(t, d, 0.04f, 1.5f) * 0.55f;
            for (int i = 0; i < bubbleAt.Length; i++)
            {
                float lt = t - bubbleAt[i];
                if (lt < 0 || lt > 0.06f) continue;
                sum += Sine(lt, bubbleF[i] * (1f + 4f * lt)) * Env(lt, 0.06f, 0.002f, 2f) * 0.35f;
            }
            return sum;
        });

        // Idealne podlanie: dzwonkowe arpeggio G-H-D-G.
        clips[(int)Sfx.Perfect] = Arp("perfect", new[] { 784f, 988f, 1175f, 1568f }, 0.06f, 0.45f, Bell, 0.3f);
        // Zbiór: marimba w górę + iskierka na końcu.
        clips[(int)Sfx.Harvest] = Arp("harvest", new[] { 523f, 659f, 784f, 1047f, 2093f }, 0.075f, 0.5f, Marimba, 0.25f);
        // Monety: dwa jasne dzwonki.
        clips[(int)Sfx.Coin] = Arp("coin", new[] { 1319f, 1976f }, 0.07f, 0.4f, Bell, 0.2f);
        // Sadzenie: miękkie "pyk" w ziemię.
        clips[(int)Sfx.Seed] = Make("seed", 0.22f, 0.08f, (t, d) =>
            Sine(t, 320f - 700f * t) * Env(t, d, 0.003f, 2.5f) * 0.8f + Sine(t, 1320f) * Env(t, 0.08f, 0.002f, 3f) * 0.15f);
        // Błąd: dwa ciche, niskie tony w dół (bez brzęczenia).
        clips[(int)Sfx.Error] = Arp("error", new[] { 330f, 262f }, 0.1f, 0.25f, Marimba, 0.12f);
        // Nowy poziom: fanfara + akord na końcu.
        clips[(int)Sfx.LevelUp] = Make("levelup", 1.2f, 0.35f, (t, d) =>
        {
            float[] notes = { 523f, 659f, 784f, 1047f };
            float sum = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float lt = t - i * 0.09f;
                if (lt >= 0) sum += Marimba(lt, notes[i]) * Env(lt, 0.5f, 0.003f, 2f) * 0.35f;
            }
            float ct = t - 0.4f;
            if (ct >= 0)
            {
                float chord = Bell(ct, 1047f) + Bell(ct, 1319f) * 0.8f + Bell(ct, 1568f) * 0.7f + Sine(ct, 523f) * 0.5f;
                sum += chord * Env(ct, 0.8f, 0.004f, 1.6f) * 0.22f * (1f + 0.04f * Sine(ct, 5f));
            }
            return sum;
        });
        // Dopasowanie w minigrze: krótki "blip" w górę.
        clips[(int)Sfx.Match] = Make("match", 0.14f, 0.08f, (t, d) =>
            Sine(t, 660f + 1100f * t / d) * Env(t, d, 0.003f, 2f) * 0.55f);
        // Skrzynka: grzechotanie drewna i monet.
        clips[(int)Sfx.Chest] = Make("chest", 0.6f, 0.15f, (t, d) =>
        {
            float rattle = Mathf.Repeat(t, 0.07f) < 0.012f ? Noise() * 0.5f + Sine(t, 220f) * 0.4f : 0f;
            float jingle = Mathf.Repeat(t + 0.035f, 0.07f) < 0.03f ? Bell(Mathf.Repeat(t + 0.035f, 0.07f), 2637f) * 0.15f : 0f;
            return (rattle + jingle) * Env(t, d, 0.05f, 1f);
        });
        // Przełączenie zakładki: cichy "fiu".
        var lp2 = new Lowpass();
        clips[(int)Sfx.Whoosh] = Make("whoosh", 0.18f, 0.03f, (t, d) =>
            lp2.Next(Noise(), 0.05f + 0.35f * Mathf.Sin(Mathf.PI * t / d)) * Mathf.Sin(Mathf.PI * t / d) * 0.7f);
        // Pojawienie się karty / nagrody: bańkowe "plop".
        clips[(int)Sfx.Pop] = Make("pop", 0.12f, 0.06f, (t, d) =>
            Sine(t, 500f + 2400f * t) * Env(t, d, 0.002f, 2.5f) * 0.6f);
    }

    // Prosty filtr dolnoprzepustowy (wygładza szum w "wodę" albo "powiew").
    class Lowpass
    {
        float y;
        public float Next(float x, float a) { y += Mathf.Clamp01(a) * (x - y); return y; }
    }

    static float Sine(float t, float freq) => Mathf.Sin(2f * Mathf.PI * freq * t);
    static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

    // Marimba: ton podstawowy + szybko gasnący alikwot (4x) - drewniane, ciepłe uderzenie.
    static float Marimba(float t, float f) =>
        Sine(t, f) + 0.35f * Sine(t, f * 4f) * Mathf.Exp(-t * 40f) + 0.1f * Sine(t, f * 10f) * Mathf.Exp(-t * 90f);

    // Dzwonek (FM): metaliczny, ale miękki.
    static float Bell(float t, float f) =>
        Mathf.Sin(2f * Mathf.PI * f * t + 1.6f * Mathf.Exp(-t * 6f) * Mathf.Sin(2f * Mathf.PI * f * 3.5f * t)) * 0.8f
        + 0.2f * Sine(t, f * 2f) * Mathf.Exp(-t * 8f);

    // Szybki atak, potem wybrzmiewanie (curve > 1 = szybsze gaśnięcie).
    static float Env(float t, float duration, float attack, float curve = 2f)
    {
        if (t < 0) return 0f;
        if (t < attack) return t / attack;
        float x = (t - attack) / Mathf.Max(0.0001f, duration - attack);
        return Mathf.Pow(1f - Mathf.Clamp01(x), curve);
    }

    // Kilka nut jedna po drugiej danym instrumentem.
    static AudioClip Arp(string name, float[] freqs, float step, float noteLen, System.Func<float, float, float> inst, float reverb)
    {
        float duration = (freqs.Length - 1) * step + noteLen;
        return Make(name, duration, reverb, (t, d) =>
        {
            float sum = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float lt = t - k * step;
                if (lt < 0) break;
                if (lt > noteLen) continue;
                sum += inst(lt, freqs[k]) * Env(lt, noteLen, 0.003f, 2.2f);
            }
            return sum * 0.4f;
        });
    }

    // Generuje próbki, dodaje pogłos (kilka sprzężonych opóźnień) i normalizuje głośność.
    static AudioClip Make(string name, float duration, float reverb, System.Func<float, float, float> wave)
    {
        float tail = reverb > 0 ? 0.25f + reverb : 0f;
        int n = Mathf.CeilToInt((duration + tail) * Rate);
        int dry = Mathf.CeilToInt(duration * Rate);
        var data = new float[n];
        for (int i = 0; i < dry; i++) data[i] = wave((float)i / Rate, duration);

        if (reverb > 0)
        {
            var wet = new float[n];
            int[] delays = { 1116, 1356, 1557, 1617 };
            foreach (int dl in delays)
            {
                var buf = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float fb = i >= dl ? buf[i - dl] * 0.72f : 0f;
                    buf[i] = data[i] + fb;
                    wet[i] += buf[i] * 0.25f;
                }
            }
            for (int i = 0; i < n; i++) data[i] += wet[i] * reverb;
        }

        // Łagodne wyciszenie końcówki i normalizacja (bez przesterów).
        float peak = 0.0001f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = 0.9f / peak;
        int fade = Mathf.Min(n, Rate / 50);
        for (int i = 0; i < n; i++)
        {
            float f = i >= n - fade ? (n - i) / (float)fade : 1f;
            data[i] = Mathf.Clamp(data[i] * gain * f, -1f, 1f);
        }

        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
