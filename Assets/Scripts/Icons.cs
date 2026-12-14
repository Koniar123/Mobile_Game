using System.Collections.Generic;
using UnityEngine;

// Ikony z Resources/Icons (zakładki, puchar, skrzynka). Gdy pliku brak, zwraca null,
// a kod rysuje zastępczy kształt - gra działa także bez grafik.
public static class Icons
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string name)
    {
        if (cache.TryGetValue(name, out var s)) return s;
        s = Resources.Load<Sprite>("Icons/" + name);
        if (s == null)
        {
            // Gdy import ustawił teksturę zamiast sprite'a - robimy sprite w locie.
            var tex = Resources.Load<Texture2D>("Icons/" + name);
            if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        cache[name] = s;
        return s;
    }
}
