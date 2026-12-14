using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Rysuje grafiki kwiatów (ikonka + 5 etapów wzrostu) i podpina je pod FlowerData.
// Menu: Farma > Generate flower art. Pliki trafiają do Assets/Farm/Art.
public static class FlowerArtGenerator
{
    static int Size = 256;
    const string OutDir = "Assets/Farm/Art";

    enum Shape { Radial, Bells, Spike }

    class Style
    {
        public Color petal, center, accent;
        public Shape shape = Shape.Radial;
        public int petals = 8;
        public float petalLength = 50, petalWidth = 14, centerRadius = 16;
        public bool doubleRing, jagged;
        public string description;
    }

    static readonly Color Outline = new Color32(0x2A, 0x24, 0x30, 255);
    static readonly Color Stem = new Color32(0x4C, 0xA8, 0x3A, 255);
    static readonly Color Leaf = new Color32(0x5B, 0xC2, 0x36, 255);
    static readonly Color Soil = new Color32(0x8A, 0x5A, 0x34, 255);
    static readonly Color SoilDark = new Color32(0x6B, 0x43, 0x25, 255);
    static readonly Color Seed = new Color32(0xC8, 0x9B, 0x5E, 255);

    static Style StyleFor(string id)
    {
        switch (id)
        {
            case "Daisy": return new Style { petal = C(0xFFFFFF), center = C(0xFFC93C), petals = 16, petalLength = 54, petalWidth = 9, centerRadius = 17,
                description = "A small, cheerful flower that grows on every lawn. Easy to grow - perfect for beginners." };
            case "Chamomile": return new Style { petal = C(0xFFFFFF), center = C(0xFFD23F), petals = 20, petalLength = 42, petalWidth = 8, centerRadius = 24,
                description = "A meadow herb with a sweet smell. People make calming tea from its flowers." };
            case "Dandelion": return new Style { petal = C(0xFFD12E), center = C(0xFFB52E), petals = 18, petalLength = 52, petalWidth = 8, centerRadius = 14, doubleRing = true,
                description = "A bright yellow flower that later turns into a fluffy ball of seeds." };
            case "Corn Poppy": return new Style { petal = C(0xE5383B), center = C(0x2B2235), accent = C(0x5A1E2A), petals = 4, petalLength = 50, petalWidth = 36, centerRadius = 15,
                description = "A bright red flower of Polish wheat fields. Its petals are thin like paper." };
            case "Cornflower": return new Style { petal = C(0x3A6FF0), center = C(0x4B2A7A), petals = 10, petalLength = 50, petalWidth = 13, centerRadius = 15, jagged = true,
                description = "A deep blue flower of wheat fields with ragged, star-like petals." };
            case "Forget-me-not": return new Style { petal = C(0x7FB8FF), center = C(0xFFD23F), accent = C(0xFFFFFF), petals = 5, petalLength = 44, petalWidth = 24, centerRadius = 12,
                description = "A tiny sky-blue flower growing near water. A symbol of remembrance." };
            case "Heather": return new Style { petal = C(0xC86BD6), center = C(0x9B3FAE), shape = Shape.Spike,
                description = "A low shrub covering mountain slopes and heaths with purple-pink flowers in late summer." };
            case "Lily of the Valley": return new Style { petal = C(0xFFFFFF), center = C(0xE8F5D0), shape = Shape.Bells,
                description = "A very rare forest flower with tiny white bells and a beautiful scent. Protected in Poland!" };
            case "Marsh Marigold": return new Style { petal = C(0xFFC21A), center = C(0xB5C930), petals = 5, petalLength = 46, petalWidth = 30, centerRadius = 16,
                description = "A shiny golden flower from wet meadows and riverbanks. One of the first to bloom in spring." };
            case "Wood Anemone": return new Style { petal = C(0xFFF4FA), center = C(0xFFD23F), accent = C(0xF2B5D4), petals = 6, petalLength = 46, petalWidth = 20, centerRadius = 14,
                description = "A white forest flower that carpets the ground in early spring, before the trees get leaves." };
            case "Christmas Rose": return new Style { petal = C(0xFFF7F2), center = C(0xD8E86A), accent = C(0xE9B8C8), petals = 5, petalLength = 48, petalWidth = 30, centerRadius = 15,
                description = "A winter flower that blooms even under snow. A real December miracle." };
            case "Crocus": return new Style { petal = C(0xA77BE8), center = C(0xFF9E1F), accent = C(0xE6D6FF), petals = 6, petalLength = 50, petalWidth = 18, centerRadius = 10,
                description = "The first colour of spring - it pushes through the melting snow." };
            case "Sunflower": return new Style { petal = C(0xFFC21A), center = C(0x6B4423), petals = 22, petalLength = 40, petalWidth = 11, centerRadius = 30, doubleRing = true,
                description = "As tall as a child and always turned towards the sun." };
            case "Aster": return new Style { petal = C(0xB57BFF), center = C(0xFFD23F), petals = 24, petalLength = 48, petalWidth = 6, centerRadius = 14,
                description = "Little stars of autumn in purple and pink. It blooms when other flowers already sleep." };
            default: return new Style { petal = C(0xFF8FB1), center = C(0xFFD23F), petals = 7, petalLength = 46, petalWidth = 18 };
        }
    }

    static Color C(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    [MenuItem("Farma/Generate flower art")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(OutDir);
        var flowers = new List<FlowerData>();
        foreach (var guid in AssetDatabase.FindAssets("t:FlowerData"))
            flowers.Add(AssetDatabase.LoadAssetAtPath<FlowerData>(AssetDatabase.GUIDToAssetPath(guid)));

        var paths = new List<string>();
        foreach (var f in flowers)
        {
            var st = StyleFor(f.id);
            string baseName = f.id.Replace(" ", "");
            paths.Add(Save(DrawIcon(st), $"{OutDir}/{baseName}_icon.png"));
            for (int stage = 0; stage < 5; stage++)
                paths.Add(Save(DrawStage(st, stage), $"{OutDir}/{baseName}_stage{stage}.png"));
        }

        paths.Add(Save(DrawEmptySoil(), $"{OutDir}/EmptySoil.png"));
        paths.Add(Save(DrawWeed(), $"{OutDir}/Weed.png"));
        foreach (var up in new[] { "Up_GreenThumb", "Up_Boots", "Up_Stall", "Up_Can", "WaterDrop" })
            paths.Add(Save(DrawUpgrade(up), $"{OutDir}/{up}.png"));

        // Ikona aplikacji w większej rozdzielczości.
        Size = 512;
        string iconPath = Save(DrawAppIcon(), $"{OutDir}/AppIcon.png");
        Size = 256;

        AssetDatabase.Refresh();
        foreach (var p in paths)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        foreach (var f in flowers)
        {
            var st = StyleFor(f.id);
            string baseName = f.id.Replace(" ", "");
            f.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{OutDir}/{baseName}_icon.png");
            f.growthStages = new Sprite[5];
            for (int s = 0; s < 5; s++)
                f.growthStages[s] = AssetDatabase.LoadAssetAtPath<Sprite>($"{OutDir}/{baseName}_stage{s}.png");
            f.color = st.petal;
            if (string.IsNullOrEmpty(f.description) && st.description != null) f.description = st.description;
            EditorUtility.SetDirty(f);
        }
        var iconImp = (TextureImporter)AssetImporter.GetAtPath(iconPath);
        iconImp.textureType = TextureImporterType.Default;
        iconImp.mipmapEnabled = false;
        iconImp.alphaIsTransparency = true;
        iconImp.SaveAndReimport();
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

        AssetDatabase.SaveAssets();
        Debug.Log($"Flower art generated for {flowers.Count} flowers.");
    }

    static string Save(Color[] pixels, string path)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        return path;
    }

    // ---------------- RYSOWANIE ----------------

    class Canvas
    {
        public readonly Color[] px = new Color[Size * Size];

        // Rysuje kształt opisany "odległością ze znakiem" (ujemna = w środku), z obrysem i wygładzaniem.
        public void Draw(Func<Vector2, float> sdf, Color fill, float outline = 5f, Rect? bounds = null)
        {
            var b = bounds ?? new Rect(0, 0, Size, Size);
            int x0 = Mathf.Max(0, (int)b.xMin - 8), x1 = Mathf.Min(Size, (int)b.xMax + 8);
            int y0 = Mathf.Max(0, (int)b.yMin - 8), y1 = Mathf.Min(Size, (int)b.yMax + 8);
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                float aOut = Mathf.Clamp01(0.5f - (d - outline));
                if (aOut <= 0) continue;
                float aIn = Mathf.Clamp01(0.5f - d);
                int i = y * Size + x;
                var c = Blend(px[i], Outline, aOut);
                px[i] = Blend(c, fill, aIn);
            }
        }

        static Color Blend(Color dst, Color src, float a)
        {
            float outA = a + dst.a * (1 - a);
            if (outA <= 0) return new Color(0, 0, 0, 0);
            var rgb = (new Vector3(src.r, src.g, src.b) * a + new Vector3(dst.r, dst.g, dst.b) * dst.a * (1 - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }
    }

    static Func<Vector2, float> Circle(Vector2 c, float r) => p => (p - c).magnitude - r;

    // Elipsa obrócona o kąt (w radianach); przybliżona odległość, w zupełności wystarcza do rysunków.
    static Func<Vector2, float> Ellipse(Vector2 c, float rx, float ry, float angle)
    {
        float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
        return p =>
        {
            var d = p - c;
            var l = new Vector2(d.x * cs + d.y * sn, -d.x * sn + d.y * cs);
            float k = new Vector2(l.x / rx, l.y / ry).magnitude;
            return (k - 1f) * Mathf.Min(rx, ry);
        };
    }

    static Func<Vector2, float> Segment(Vector2 a, Vector2 b, float r) => p =>
    {
        var pa = p - a; var ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    };

    static Rect Box(Vector2 c, float r) => new Rect(c.x - r, c.y - r, r * 2, r * 2);

    static void FlowerHead(Canvas cv, Style st, Vector2 c, float scale)
    {
        float len = st.petalLength * scale, wid = st.petalWidth * scale;
        var box = Box(c, len + wid + 10);

        void Ring(int count, float length, float width, float offset, Color col)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + offset) / count * Mathf.PI * 2f + Mathf.PI / 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var pc = c + dir * (length * 0.55f);
                cv.Draw(Ellipse(pc, length * 0.55f, width, a), col, 4f * scale + 1f, box);
                if (st.jagged)
                {
                    var tip = c + dir * (length * 1.02f);
                    var side = new Vector2(-dir.y, dir.x) * width * 0.7f;
                    cv.Draw(Circle(tip + side, width * 0.45f), col, 3f * scale + 1f, box);
                    cv.Draw(Circle(tip - side, width * 0.45f), col, 3f * scale + 1f, box);
                }
            }
        }

        if (st.doubleRing) Ring(st.petals, len * 1.0f, wid, 0.5f, st.center);
        Ring(st.petals, st.doubleRing ? len * 0.8f : len, wid, 0f, st.petal);

        float cr = st.centerRadius * scale;
        if (st.accent.a > 0) cv.Draw(Circle(c, cr * 1.6f), st.accent, 0f, box);
        cv.Draw(Circle(c, cr), st.center, 4f * scale + 1f, box);
        cv.Draw(Circle(c + new Vector2(-cr * 0.3f, cr * 0.35f), cr * 0.3f), Color.Lerp(st.center, Color.white, 0.5f), 0f, box);
    }

    static void Bells(Canvas cv, Style st, Vector2 top, float scale, bool open)
    {
        // Łukowata łodyżka z wiszącymi dzwoneczkami.
        var pts = new[] { top, top + new Vector2(30, 6) * scale, top + new Vector2(60, -4) * scale, top + new Vector2(82, -24) * scale };
        for (int i = 0; i < pts.Length - 1; i++) cv.Draw(Segment(pts[i], pts[i + 1], 3.5f * scale), Stem, 3f);
        for (int i = 1; i < pts.Length; i++)
        {
            var b = pts[i] + new Vector2(0, -18 * scale);
            cv.Draw(Segment(pts[i], b, 2f * scale), Stem, 2f);
            float r = (open ? 15f : 10f) * scale;
            cv.Draw(Ellipse(b + new Vector2(0, -r * 0.4f), r, r * 0.9f, 0), open ? st.petal : Color.Lerp(st.petal, Leaf, 0.5f), 4f);
            if (open)
                for (int k = -1; k <= 1; k++)
                    cv.Draw(Circle(b + new Vector2(k * r * 0.6f, -r * 1.2f), r * 0.32f), st.petal, 3f);
        }
    }

    static void Spike(Canvas cv, Style st, Vector2 bottom, Vector2 top, float scale, bool open)
    {
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            var p = Vector2.Lerp(bottom, top, t);
            float side = (i % 2 == 0 ? -1 : 1) * 13f * scale;
            float r = (open ? 11f : 7f) * scale * (1.1f - t * 0.4f);
            cv.Draw(Circle(p + new Vector2(side, 0), r), open ? (i % 3 == 0 ? st.center : st.petal) : Color.Lerp(st.petal, Leaf, 0.55f), 4f);
        }
    }

    static Color[] DrawIcon(Style st)
    {
        var cv = new Canvas();
        var c = new Vector2(Size / 2f, Size / 2f);
        switch (st.shape)
        {
            case Shape.Radial:
                float scale = 100f / (st.petalLength + st.petalWidth * 0.5f);
                FlowerHead(cv, st, c, scale);
                break;
            case Shape.Bells:
                cv.Draw(Ellipse(c + new Vector2(-30, -30), 70, 26, 1.1f), Leaf, 5f);
                Bells(cv, st, c + new Vector2(-80, 40), 1.9f, true);
                break;
            case Shape.Spike:
                cv.Draw(Segment(c + new Vector2(0, -100), c + new Vector2(0, 100), 6f), Stem, 5f);
                Spike(cv, st, c + new Vector2(0, -80), c + new Vector2(0, 95), 1.7f, true);
                break;
        }
        return cv.px;
    }

    // Chwast do minigierki: kolczaste ciemnozielone liście z brązowymi końcówkami.
    static Color[] DrawWeed()
    {
        var cv = new Canvas();
        var c = new Vector2(Size / 2f, 60);
        var dark = (Color)new Color32(0x3E, 0x6B, 0x2A, 255);
        var tip = (Color)new Color32(0x8A, 0x5A, 0x34, 255);
        float[] angles = { -1.1f, -0.65f, -0.25f, 0.2f, 0.6f, 1.05f };
        foreach (var a in angles)
        {
            var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            float len = 150 - Mathf.Abs(a) * 45;
            cv.Draw(Ellipse(c + dir * len * 0.5f, len * 0.5f, 16, Mathf.PI / 2f - a), dark, 5f);
            cv.Draw(Circle(c + dir * (len - 6), 11), tip, 4f);
        }
        cv.Draw(Ellipse(c, 46, 18, 0), new Color32(0x6B, 0x43, 0x25, 255), 5f);
        // Złe oczka - żeby od razu było widać, że tego nie klikamy.
        cv.Draw(Circle(c + new Vector2(-16, 86), 12), Color.white, 4f);
        cv.Draw(Circle(c + new Vector2(16, 86), 12), Color.white, 4f);
        cv.Draw(Circle(c + new Vector2(-14, 83), 5), Outline, 0f);
        cv.Draw(Circle(c + new Vector2(14, 83), 5), Outline, 0f);
        cv.Draw(Segment(c + new Vector2(-30, 104), c + new Vector2(-6, 96), 3), Outline, 0f);
        cv.Draw(Segment(c + new Vector2(30, 104), c + new Vector2(6, 96), 3), Outline, 0f);
        return cv.px;
    }

    // Ikonki ulepszeń ogrodu.
    static Color[] DrawUpgrade(string kind)
    {
        var cv = new Canvas();
        float m = Size / 2f;
        switch (kind)
        {
            case "Up_GreenThumb":   // dwa listki i nasionko
                cv.Draw(Segment(new Vector2(m, 40), new Vector2(m, 150), 7), Stem, 4f);
                cv.Draw(Ellipse(new Vector2(m - 48, 150), 55, 26, 0.6f), Leaf, 5f);
                cv.Draw(Ellipse(new Vector2(m + 48, 175), 55, 26, -0.6f), Leaf, 5f);
                cv.Draw(Ellipse(new Vector2(m, 55), 34, 24, 0), Seed, 5f);
                break;
            case "Up_Boots":        // but turystyczny
                var boot = (Color)new Color32(0x9A, 0x5B, 0x2E, 255);
                cv.Draw(Segment(new Vector2(m - 30, 200), new Vector2(m - 30, 95), 38), boot, 5f);
                cv.Draw(Segment(new Vector2(m - 30, 80), new Vector2(m + 60, 80), 38), boot, 5f);
                cv.Draw(Segment(new Vector2(m - 70, 46), new Vector2(m + 95, 46), 12), Outline, 0f);
                cv.Draw(Segment(new Vector2(m - 60, 205), new Vector2(m + 2, 205), 10), new Color32(0xFF, 0xC9, 0x3C, 255), 4f);
                break;
            case "Up_Stall":        // złota moneta z kwiatkiem
                cv.Draw(Circle(new Vector2(m, m), 100), new Color32(0xFF, 0xC9, 0x3C, 255), 6f);
                cv.Draw(Circle(new Vector2(m, m), 78), new Color32(0xFF, 0xB0, 0x1C, 255), 4f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2 / 5;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    cv.Draw(Ellipse(new Vector2(m, m) + d * 30, 26, 15, a), Color.white, 4f);
                }
                cv.Draw(Circle(new Vector2(m, m), 16), new Color32(0xFF, 0x8C, 0x42, 255), 4f);
                break;
            case "Up_Can":          // złota konewka
                var gold = (Color)new Color32(0xFF, 0xC9, 0x3C, 255);
                cv.Draw(Segment(new Vector2(m + 25, 120), new Vector2(m + 90, 185), 13), gold, 5f);
                cv.Draw(Ellipse(new Vector2(m + 92, 187), 24, 12, -0.8f), gold, 5f);
                cv.Draw(p => Mathf.Abs(Ellipse(new Vector2(m - 85, 130), 34, 48, 0)(p)) - 9f, gold, 5f);
                cv.Draw(Ellipse(new Vector2(m - 25, 110), 78, 64, 0), gold, 6f);
                cv.Draw(Segment(new Vector2(m - 75, 182), new Vector2(m + 15, 182), 12), gold, 5f);
                break;
            default:                // WaterDrop: kropla wody
                var blue = (Color)new Color32(0x4F, 0xB3, 0xFF, 255);
                cv.Draw(p => Mathf.Min(Circle(new Vector2(m, 100), 62)(p), TriangleSdf(p, new Vector2(m - 58, 125), new Vector2(m + 58, 125), new Vector2(m, 225))), blue, 6f);
                cv.Draw(Ellipse(new Vector2(m - 22, 120), 12, 20, 0.4f), new Color(1, 1, 1, 0.8f), 0f);
                break;
        }
        return cv.px;
    }

    static float TriangleSdf(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        // Odległość ze znakiem od trójkąta (ujemna w środku).
        Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
        Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                                            new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                                            new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    // Pusta grządka: kopczyk ziemi z bruzdami i kamyczkami.
    static Color[] DrawEmptySoil()
    {
        var cv = new Canvas();
        var c = new Vector2(Size / 2f, 70);
        cv.Draw(Ellipse(c, 112, 50, 0), Soil, 5f);
        for (int i = -1; i <= 1; i++)
            cv.Draw(Ellipse(c + new Vector2(0, i * 20), 78 - Mathf.Abs(i) * 18, 5, 0), SoilDark, 0f);
        cv.Draw(Circle(c + new Vector2(-70, 12), 7), new Color32(0xA8, 0x9F, 0x94, 255), 3f);
        cv.Draw(Circle(c + new Vector2(76, -10), 5), new Color32(0xA8, 0x9F, 0x94, 255), 3f);
        cv.Draw(Circle(c + new Vector2(52, 26), 4), SoilDark, 0f);
        cv.Draw(Circle(c + new Vector2(-40, -26), 4), SoilDark, 0f);
        return cv.px;
    }

    // Ikona aplikacji: duża stokrotka na niebieskim tle.
    static Color[] DrawAppIcon()
    {
        var cv = new Canvas();
        float s = Size / 256f;
        cv.Draw(p => -1000f, new Color32(0x3D, 0x9B, 0xFF, 255), 0f);
        cv.Draw(Circle(new Vector2(Size * 0.5f, 160 * s), Size * 0.36f), new Color32(0x6F, 0xB9, 0xFF, 255), 0f);
        cv.Draw(Ellipse(new Vector2(Size * 0.5f, 52 * s), 120 * s, 44 * s, 0), Soil, 6f * s);
        cv.Draw(Segment(new Vector2(Size * 0.5f, 60 * s), new Vector2(Size * 0.5f, 160 * s), 7 * s), Stem, 5f * s);
        cv.Draw(Ellipse(new Vector2(Size * 0.5f - 30 * s, 100 * s), 30 * s, 12 * s, 0.5f), Leaf, 5f * s);
        cv.Draw(Ellipse(new Vector2(Size * 0.5f + 30 * s, 100 * s), 30 * s, 12 * s, -0.5f), Leaf, 5f * s);
        var daisy = StyleFor("Daisy");
        FlowerHead(cv, daisy, new Vector2(Size * 0.5f, 160 * s), 0.95f * s);
        return cv.px;
    }

    static Color[] DrawStage(Style st, int stage)
    {
        var cv = new Canvas();
        float groundY = 46f;
        var baseP = new Vector2(Size / 2f, groundY);

        // Kopczyk ziemi.
        cv.Draw(Ellipse(new Vector2(Size / 2f, groundY - 8), 96, 34, 0), Soil, 5f);
        cv.Draw(Circle(new Vector2(Size / 2f - 40, groundY - 4), 6), SoilDark, 0f);
        cv.Draw(Circle(new Vector2(Size / 2f + 46, groundY - 14), 5), SoilDark, 0f);

        if (stage == 0)
        {
            cv.Draw(Ellipse(baseP + new Vector2(0, 14), 18, 12, 0.4f), Seed, 5f);
            cv.Draw(Circle(baseP + new Vector2(-5, 18), 4), Color.Lerp(Seed, Color.white, 0.5f), 0f);
            return cv.px;
        }

        float[] heights = { 0, 50, 95, 120, 125 };
        float h = heights[stage];
        var top = baseP + new Vector2(0, h);

        cv.Draw(Segment(baseP, top, 5f), Stem, 4f);

        // Liście: 1 para na kiełku, więcej później.
        int pairs = stage == 1 ? 1 : 2;
        for (int i = 0; i < pairs; i++)
        {
            float y = groundY + 20 + i * 38;
            float size = stage == 1 ? 18 : 26;
            cv.Draw(Ellipse(new Vector2(Size / 2f - size * 0.9f, y + 8), size, size * 0.45f, 0.5f), Leaf, 4f);
            cv.Draw(Ellipse(new Vector2(Size / 2f + size * 0.9f, y + 8), size, size * 0.45f, -0.5f), Leaf, 4f);
        }

        if (stage == 3)
        {
            // Pąk: zamknięty kwiat w kolorze płatków, osłonięty zielonymi działkami.
            if (st.shape == Shape.Bells) Bells(cv, st, top, 1.1f, false);
            else if (st.shape == Shape.Spike) Spike(cv, st, top + new Vector2(0, -50), top + new Vector2(0, 10), 1f, false);
            else
            {
                cv.Draw(Ellipse(top + new Vector2(0, 16), 16, 24, 0), st.petal, 5f);
                cv.Draw(Ellipse(top + new Vector2(-10, 6), 7, 15, 0.5f), Leaf, 4f);
                cv.Draw(Ellipse(top + new Vector2(10, 6), 7, 15, -0.5f), Leaf, 4f);
            }
        }
        else if (stage == 4)
        {
            if (st.shape == Shape.Bells) Bells(cv, st, top, 1.25f, true);
            else if (st.shape == Shape.Spike) Spike(cv, st, top + new Vector2(0, -70), top + new Vector2(0, 14), 1.15f, true);
            else
            {
                float scale = 55f / (st.petalLength + st.petalWidth * 0.5f);
                FlowerHead(cv, st, top + new Vector2(0, 10), scale);
            }
        }
        return cv.px;
    }
}
