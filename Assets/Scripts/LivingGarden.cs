using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Żywy ogród: motyle nad grządkami i "pogoda" zależna od skórki albo pory roku
// (płatki, śnieg, świetliki, liście, iskierki, bąbelki). Wszystko lekkie, przezroczyste i nieklikalne,
// żeby ekran farmy nie był martwą siatką kart. FarmUI dodaje to na stronie farmy.
public class LivingGarden : MonoBehaviour
{
    class Mote { public RectTransform rt; public Image img; public Vector2 pos, vel; public float life, phase, size; }
    class Butterfly { public RectTransform rt, left, right; public float t, speed, phase; }

    readonly List<Mote> motes = new List<Mote>();
    readonly List<Butterfly> butterflies = new List<Butterfly>();
    RectTransform area;
    Skins.Weather weather;
    float spawnTimer;

    public static LivingGarden Create(Transform page)
    {
        var rt = UiKit.Rect("LivingGarden", page);
        UiKit.Stretch(rt);
        rt.SetAsLastSibling();
        var g = rt.gameObject.AddComponent<LivingGarden>();
        g.area = rt;
        return g;
    }

    void Start()
    {
        for (int i = 0; i < 2; i++) butterflies.Add(MakeButterfly(i));
        Refresh();
        Skins.OnChanged += Refresh;
    }

    void OnDestroy() => Skins.OnChanged -= Refresh;

    // Pogoda: ze skórki, a przy zwykłej skórce - z prawdziwej pory roku.
    void Refresh()
    {
        weather = Skins.Current.weather;
        if (weather == Skins.Weather.None)
        {
            switch (FlowerData.SeasonOf(GameClock.Now))
            {
                case FlowerSeason.Winter: weather = Skins.Weather.Snow; break;
                case FlowerSeason.Spring: weather = Skins.Weather.Petals; break;
                case FlowerSeason.Autumn: weather = Skins.Weather.Leaves; break;
                default: weather = Skins.Weather.None; break;   // latem tylko motyle
            }
        }
        foreach (var m in motes) Destroy(m.rt.gameObject);
        motes.Clear();
        bool night = Skins.Current.weather == Skins.Weather.Fireflies;
        foreach (var b in butterflies) b.rt.gameObject.SetActive(!night && FlowerData.SeasonOf(GameClock.Now) != FlowerSeason.Winter);
    }

    Butterfly MakeButterfly(int i)
    {
        var rt = UiKit.Rect("Butterfly", area);
        rt.sizeDelta = new Vector2(60, 50);
        Color c = i == 0 ? Theme.Hex(0xFFA53D) : Theme.Hex(0x9FD3FF);
        var left = Wing(rt, c, -1);
        var right = Wing(rt, c, 1);
        var body = UiKit.Panel(rt, Theme.Text, "Body", false);
        body.sprite = UiKit.Circle;
        body.raycastTarget = false;
        body.rectTransform.sizeDelta = new Vector2(8, 30);
        return new Butterfly { rt = rt, left = left, right = right, t = Random.value * 100f, speed = 0.12f + 0.05f * i, phase = i * 2.1f };
    }

    static RectTransform Wing(RectTransform parent, Color c, int side)
    {
        var holder = UiKit.Rect("Wing", parent);
        holder.sizeDelta = Vector2.zero;
        var img = UiKit.Panel(holder, new Color(c.r, c.g, c.b, 0.85f), "Shape", false);
        img.sprite = UiKit.Petal;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(26, 36);
        rt.anchoredPosition = new Vector2(side * 14, 4);
        rt.localRotation = Quaternion.Euler(0, 0, side * -30f);
        return holder;
    }

    void Update()
    {
        if (area == null) return;
        var size = area.rect.size;
        if (size.x <= 0) return;
        float dt = Time.unscaledDeltaTime;

        // Motyle latają po łagodnych krzywych i machają skrzydłami.
        foreach (var b in butterflies)
        {
            if (!b.rt.gameObject.activeSelf) continue;
            b.t += dt * b.speed;
            float x = Mathf.Sin(b.t * 1.3f + b.phase) * 0.42f + Mathf.Sin(b.t * 3.1f) * 0.05f;
            float y = Mathf.Sin(b.t * 0.9f + b.phase * 1.7f) * 0.38f + Mathf.Cos(b.t * 2.3f) * 0.04f;
            var p = new Vector2(x * size.x, y * size.y);
            var dir = p - b.rt.anchoredPosition;
            b.rt.anchoredPosition = p;
            if (dir.sqrMagnitude > 0.01f) b.rt.localScale = new Vector3(dir.x < 0 ? -1 : 1, 1, 1);
            float flap = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 14f + b.phase));
            b.left.localScale = new Vector3(flap, 1, 1);
            b.right.localScale = new Vector3(flap, 1, 1);
        }

        // Pogoda
        if (weather != Skins.Weather.None)
        {
            spawnTimer -= dt;
            int max = weather == Skins.Weather.Fireflies || weather == Skins.Weather.Sparkles ? 14 : 18;
            if (spawnTimer <= 0 && motes.Count < max)
            {
                spawnTimer = weather == Skins.Weather.Snow ? 0.35f : 0.6f;
                motes.Add(Spawn(size));
            }
        }
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            m.life += dt;
            m.pos += m.vel * dt;
            float sway = Mathf.Sin(m.life * 1.7f + m.phase);
            var pos = m.pos + new Vector2(sway * 30f, 0);
            m.rt.anchoredPosition = pos;
            if (weather == Skins.Weather.Petals || weather == Skins.Weather.Leaves)
                m.rt.localRotation = Quaternion.Euler(0, 0, m.phase * 57f + m.life * 60f);
            float alpha = 1f;
            if (weather == Skins.Weather.Fireflies || weather == Skins.Weather.Sparkles)
                alpha = Mathf.Clamp01(Mathf.Sin(m.life * 1.2f)) * (0.6f + 0.4f * Mathf.Sin(m.life * 6f + m.phase));
            var c = m.img.color;
            m.img.color = new Color(c.r, c.g, c.b, alpha * 0.75f);
            bool gone = pos.y < -size.y / 2f - 40 || pos.y > size.y / 2f + 40 ||
                        ((weather == Skins.Weather.Fireflies || weather == Skins.Weather.Sparkles) && m.life > Mathf.PI / 1.2f);
            if (gone) { Destroy(m.rt.gameObject); motes.RemoveAt(i); }
        }
    }

    Mote Spawn(Vector2 size)
    {
        Sprite sprite = UiKit.Petal;
        Color color = Random.value < 0.5f ? Theme.Hex(0xFFF6E8) : Theme.Hex(0xFFE7A3);   // płatki: kremowe i żółte
        float s = Random.Range(14f, 24f);
        Vector2 pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, size.y / 2f + 20f);
        Vector2 vel = new Vector2(Random.Range(-15f, 15f), -Random.Range(50f, 90f));
        switch (weather)
        {
            case Skins.Weather.Snow: sprite = UiKit.Circle; color = Color.white; s = Random.Range(8f, 16f); vel.y = -Random.Range(35f, 70f); break;
            case Skins.Weather.Leaves: color = Random.value < 0.5f ? Theme.Hex(0xE0892B) : Theme.Hex(0xC9A227); s = Random.Range(18f, 28f); break;
            case Skins.Weather.Fireflies:
                sprite = UiKit.Glow; color = Theme.Hex(0xFFF27A); s = Random.Range(22f, 34f);
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.45f, 0.45f) * size.y);
                vel = Random.insideUnitCircle * 20f; break;
            case Skins.Weather.Sparkles:
                sprite = UiKit.Star; color = Theme.Hex(0xFFE066); s = Random.Range(14f, 24f);
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.45f, 0.45f) * size.y);
                vel = new Vector2(0, 10f); break;
            case Skins.Weather.Bubbles:
                sprite = UiKit.Circle; color = new Color(1, 1, 1, 0.6f); s = Random.Range(12f, 26f);
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, -size.y / 2f - 20f);
                vel = new Vector2(Random.Range(-8f, 8f), Random.Range(40f, 70f)); break;
        }
        var img = UiKit.Panel(area, color, "Mote", false);
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = new Vector2(s, weather == Skins.Weather.Petals || weather == Skins.Weather.Leaves ? s * 1.3f : s);
        img.rectTransform.anchoredPosition = pos;
        return new Mote { rt = img.rectTransform, img = img, pos = pos, vel = vel, phase = Random.value * 6.28f, size = s };
    }
}
