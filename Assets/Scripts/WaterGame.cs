using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Szybka minigierka przy podlewaniu: kropla jeździ po pasku, klikasz "Pour!" gdy jest w zielonym polu.
// Idealnie = roślina odzyskuje serce i daje więcej kwiatów przy zbiorze. Pudło nie karze - i tak podlewasz.
public class WaterGame : MonoBehaviour
{
    [SerializeField] RectTransform zone;        // zielone pole (dziecko paska)
    [SerializeField] RectTransform marker;      // kropla (dziecko paska)
    [SerializeField] Button pourButton;
    [SerializeField] Button closeButton;
    [SerializeField] TMP_Text infoText;
    [SerializeField] TMP_Text titleText;
    [SerializeField] Image plantImage;

    [SerializeField] float baseZone = 0.16f;    // szerokość zielonego pola (część paska)
    [SerializeField] float speed = 1.1f;        // ile pasków na sekundę

    int plot;
    float pos, dir, center, width;
    bool done;

    void Awake()
    {
        pourButton.onClick.AddListener(Pour);
        closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    public void Open(int plotIndex)
    {
        var farm = FarmManager.Instance;
        var p = farm.Data.plots[plotIndex];
        var f = farm.Flower(p);
        plot = plotIndex;
        gameObject.SetActive(true);
        done = false;
        pourButton.interactable = true;

        width = baseZone + Upgrades.PerfectZoneBonus;
        center = Random.Range(0.2f + width / 2, 0.8f - width / 2 + 0.0001f);
        zone.anchorMin = new Vector2(center - width / 2, 0);
        zone.anchorMax = new Vector2(center + width / 2, 1);
        zone.offsetMin = zone.offsetMax = Vector2.zero;
        pos = 0;
        dir = 1;

        if (titleText != null) titleText.text = L.F("Water the {0}", L.Name(f));
        if (plantImage != null)
        {
            int stage = farm.GetStage(p);
            bool art = f.growthStages != null && stage < f.growthStages.Length && f.growthStages[stage] != null;
            plantImage.enabled = art || f.icon != null;
            plantImage.sprite = art ? f.growthStages[stage] : f.icon;
        }
        infoText.text = L.T("Tap <b>Pour!</b> when the drop is in the green zone.\nPerfect = +1 health and bonus flowers at harvest.");
        PlaceMarker();
    }

    void Update()
    {
        if (done) return;
        pos += dir * speed * Time.unscaledDeltaTime;
        if (pos >= 1) { pos = 1; dir = -1; }
        if (pos <= 0) { pos = 0; dir = 1; }
        PlaceMarker();
    }

    void PlaceMarker()
    {
        marker.anchorMin = new Vector2(pos, 0);
        marker.anchorMax = new Vector2(pos, 1);
        marker.anchoredPosition = Vector2.zero;
    }

    void Pour()
    {
        if (done) return;
        done = true;
        pourButton.interactable = false;

        float dist = Mathf.Abs(pos - center);
        int quality = dist <= width / 2 ? 2 : dist <= width ? 1 : 0;
        var p = FarmManager.Instance.Data.plots[plot];

        FarmManager.Instance.Water(plot, quality);
        GameFeel.Play(Sfx.Water);
        if (quality == 2) GameFeel.Play(Sfx.Perfect, true);
        else GameFeel.Haptic(12);

        infoText.text = quality == 2
            ? $"<color={Theme.GreenHex}><b>{L.T("PERFECT!")}</b></color> " + L.F("+1 health, bonus flowers at harvest ({0} so far)", p.perfectWaters / 2)
            : quality == 1 ? $"<color={Theme.AccentHex}><b>{L.T("Good!")}</b></color> " + L.T("Plant watered.")
            : $"<color={Theme.BlueHex}><b>{L.T("Splash!")}</b></color> " + L.T("A bit messy, but the plant is watered.");
        StartCoroutine(Pulse(quality == 2 ? zone : marker));
        StartCoroutine(CloseSoon());
    }

    IEnumerator Pulse(RectTransform t)
    {
        for (float a = 0; a < 1; a += Time.unscaledDeltaTime / 0.3f)
        {
            t.localScale = new Vector3(1, 1 + 0.4f * Mathf.Sin(a * Mathf.PI), 1);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    IEnumerator CloseSoon()
    {
        yield return new WaitForSecondsRealtime(1.3f);
        gameObject.SetActive(false);
    }
}
