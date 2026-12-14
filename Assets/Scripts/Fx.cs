using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Soczyste" efekty po każdej akcji gracza: wybuchy płatków, kropelki, iskierki, konfetti i liczby "+12".
// Wszystko z obrazków UI (bez systemu cząsteczek), więc działa na każdym telefonie.
// Wzór: Hay Day, Royal Match - każda akcja ma widoczną, słyszalną i "czuwalną" (wibracja) odpowiedź.
public class Fx : MonoBehaviour
{
    static Fx host;

    static Fx Host
    {
        get
        {
            if (host != null) return host;
            var root = UiKit.Root;
            if (root == null) return null;
            host = root.gameObject.AddComponent<Fx>();
            return host;
        }
    }

    // Pozycja środka elementu w układzie warstwy efektów.
    public static Vector2 PosOf(RectTransform rt)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return UiKit.Root.InverseTransformPoint((c[0] + c[2]) / 2f);
    }

    // ---------------- GOTOWE EFEKTY ----------------

    public static void Plant(RectTransform at) => Burst(at, UiKit.Circle, Theme.Hex(0x8A5A34), 10, 22, 260, 900);
    public static void Water(RectTransform at) => Burst(at, UiKit.Petal, Theme.Hex(0x5AB4FF), 12, 26, 320, 1100, true);

    public static void Perfect(RectTransform at)
    {
        Burst(at, UiKit.Star, Theme.Yellow, 14, 40, 420, 500);
        Ring(at, Theme.Yellow);
    }

    public static void Harvest(RectTransform at, Color flowerColor, int count)
    {
        Burst(at, UiKit.Petal, flowerColor, 16, 34, 480, 1200);
        Burst(at, UiKit.Star, Theme.Yellow, 6, 30, 360, 600);
        Ring(at, Color.white);
        FloatText(at, "+" + count, Theme.Green);
    }

    public static void Coins(RectTransform at, int amount)
    {
        Burst(at, UiKit.Petal, Theme.Pink, 10, 30, 300, 900);
        FloatText(at, "+" + amount, Theme.Accent);
    }

    // ---------------- KLOCKI ----------------

    // Wybuch drobinek z punktu: lecą na boki i do góry, potem spadają i znikają.
    public static void Burst(RectTransform at, Sprite sprite, Color color, int count, float size, float speed, float gravity, bool drops = false)
    {
        var h = Host;
        if (h == null || at == null || !at.gameObject.activeInHierarchy) return;
        Vector2 p = PosOf(at);
        for (int i = 0; i < count; i++) h.StartCoroutine(h.Particle(sprite, color, p, size, speed, gravity, drops));
    }

    IEnumerator Particle(Sprite sprite, Color color, Vector2 start, float size, float speed, float gravity, bool drops)
    {
        var img = UiKit.Panel(UiKit.Root, color, "Fx", false);
        img.sprite = sprite;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        float s = size * Random.Range(0.6f, 1.2f);
        rt.sizeDelta = new Vector2(s, s);

        float ang = drops ? Random.Range(60f, 120f) : Random.Range(20f, 160f);
        Vector2 v = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * speed * Random.Range(0.6f, 1.3f);
        float spin = Random.Range(-360f, 360f);
        float life = Random.Range(0.55f, 0.85f);
        Vector2 pos = start;
        Color c = color;
        for (float t = 0; t < life; t += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime;
            v.y -= gravity * dt;
            pos += v * dt;
            rt.anchoredPosition = pos;
            if (drops) rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90f);
            else rt.Rotate(0, 0, spin * dt);
            float k = t / life;
            c.a = color.a * (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
            img.color = c;
            rt.localScale = Vector3.one * (k < 0.15f ? k / 0.15f : 1f);
            yield return null;
        }
        Destroy(img.gameObject);
    }

    // Rozchodzący się pierścień / błysk.
    public static void Ring(RectTransform at, Color color)
    {
        var h = Host;
        if (h == null || at == null || !at.gameObject.activeInHierarchy) return;
        h.StartCoroutine(h.RingRoutine(PosOf(at), color));
    }

    IEnumerator RingRoutine(Vector2 p, Color color)
    {
        var img = UiKit.Panel(UiKit.Root, color, "FxGlow", false);
        img.sprite = UiKit.Glow;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = p;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
        {
            float s = Mathf.Lerp(80f, 420f, 1f - (1f - t) * (1f - t));
            rt.sizeDelta = new Vector2(s, s);
            img.color = new Color(color.r, color.g, color.b, 0.8f * (1f - t));
            yield return null;
        }
        Destroy(img.gameObject);
    }

    // Wyskakująca liczba ("+12"), która unosi się i znika.
    public static void FloatText(RectTransform at, string text, Color color)
    {
        var h = Host;
        if (h == null || at == null || !at.gameObject.activeInHierarchy) return;
        h.StartCoroutine(h.FloatRoutine(PosOf(at), text, color));
    }

    IEnumerator FloatRoutine(Vector2 p, string text, Color color)
    {
        var label = UiKit.Label(UiKit.Root, text, 72, color, true);
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(400, 120);
        // Lilita z ciemną obwódką (materiał sceny) - liczba czytelna na każdym tle.
        if (UiKit.HeadFont != null) label.fontSharedMaterial = UiKit.HeadFont.material;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.0f)
        {
            rt.anchoredPosition = p + new Vector2(0, 40 + 160 * (1f - (1f - t) * (1f - t)));
            float s = t < 0.15f ? Mathf.Lerp(0.3f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Min(1, (t - 0.15f) / 0.2f));
            rt.localScale = Vector3.one * s;
            var c = color;
            c.a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
            label.color = c;
            yield return null;
        }
        Destroy(label.gameObject);
    }

    // Konfetti na cały ekran (nowa grządka, cel z dziennika, rzadkie znalezisko, skrzynka).
    public static void Confetti(int count = 60)
    {
        var h = Host;
        if (h == null) return;
        Color[] colors = { Theme.Red, Theme.Yellow, Theme.Green, Theme.Blue, Theme.Purple, Theme.Pink };
        float w = UiKit.Root.rect.width, top = UiKit.Root.rect.height / 2f;
        for (int i = 0; i < count; i++)
            h.StartCoroutine(h.ConfettiPiece(new Vector2(Random.Range(-w / 2, w / 2), top + Random.Range(0, 300)),
                                             colors[Random.Range(0, colors.Length)], Random.Range(0f, 0.6f)));
        GameFeel.Haptic(30);
    }

    IEnumerator ConfettiPiece(Vector2 start, Color color, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        var img = UiKit.Panel(UiKit.Root, color, "Confetti", Random.value < 0.5f);
        img.raycastTarget = false;
        if (Random.value < 0.3f) img.sprite = UiKit.Petal;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Random.Range(18, 30), Random.Range(28, 44));
        Vector2 pos = start;
        float fall = Random.Range(500f, 800f), sway = Random.Range(1.5f, 3f), phase = Random.Range(0, 6f);
        float bottom = -UiKit.Root.rect.height / 2f - 60;
        float t = 0;
        while (pos.y > bottom && t < 4f)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            pos.y -= fall * dt;
            pos.x += Mathf.Sin(t * sway + phase) * 120f * dt;
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(Mathf.Sin(t * 5f + phase) * 70f, 0, t * 200f + phase * 50f);
            yield return null;
        }
        Destroy(img.gameObject);
    }
}
