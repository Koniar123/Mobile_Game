using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Ikonki "lecące" przez ekran: kwiaty ze zbioru do magazynu, płatki ze sprzedaży do licznika.
// Mała rzecz, a gra od razu wydaje się dużo bardziej "żywa" (jak w Hay Day).
public class FlyFx : MonoBehaviour
{
    static FlyFx host;

    static FlyFx Host
    {
        get
        {
            if (host != null) return host;
            var root = UiKit.Root;
            if (root == null) return null;
            host = root.gameObject.AddComponent<FlyFx>();
            return host;
        }
    }

    // Wypuszcza `count` ikonek z punktu `from` do celu `to`. Cel na koniec lekko podskakuje.
    public static void Fly(Sprite sprite, Color color, RectTransform from, RectTransform to, int count, float size = 90f)
    {
        var h = Host;
        if (h == null || from == null || to == null || !to.gameObject.activeInHierarchy) return;
        count = Mathf.Clamp(count, 1, 8);
        for (int i = 0; i < count; i++)
            h.StartCoroutine(h.FlyOne(sprite, color, Center(from), to, size, i * 0.07f));
        h.StartCoroutine(h.Punch(to, 0.55f + count * 0.07f));
    }

    static Vector2 Center(RectTransform rt)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return UiKit.Root.InverseTransformPoint((c[0] + c[2]) / 2f);
    }

    IEnumerator FlyOne(Sprite sprite, Color color, Vector2 start, RectTransform target, float size, float delay)
    {
        if (delay > 0) yield return new WaitForSecondsRealtime(delay);
        var img = UiKit.Panel(UiKit.Root, color, "Fly", false);
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);

        // Lot po łuku z lekkim rozrzutem.
        Vector2 spread = Random.insideUnitCircle * 90f;
        Vector2 mid0 = start + spread + new Vector2(0, 160);
        float time = 0.55f;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / time)
        {
            if (target == null) break;
            Vector2 end = Center(target);
            Vector2 mid = Vector2.Lerp(mid0, end, 0.3f);
            float e = t * t * (3f - 2f * t);
            Vector2 a = Vector2.Lerp(start, mid, e), b = Vector2.Lerp(mid, end, e);
            rt.anchoredPosition = Vector2.Lerp(a, b, e);
            float s = t < 0.15f ? Mathf.Lerp(0.4f, 1.1f, t / 0.15f) : Mathf.Lerp(1.1f, 0.6f, (t - 0.15f) / 0.85f);
            rt.localScale = Vector3.one * s;
            yield return null;
        }
        Destroy(img.gameObject);
    }

    IEnumerator Punch(RectTransform t, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (t == null) yield break;
        Vector3 baseScale = Vector3.one;
        for (float a = 0; a < 1f; a += Time.unscaledDeltaTime / 0.25f)
        {
            if (t == null) yield break;
            t.localScale = baseScale * (1f + 0.15f * Mathf.Sin(a * Mathf.PI));
            yield return null;
        }
        if (t != null) t.localScale = baseScale;
    }
}
