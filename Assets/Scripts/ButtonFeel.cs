using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sprężyste wciśnięcie przycisku + dźwięk kliknięcia. Dodawane automatycznie przez GameFeel.
public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Button button;
    bool animateScale;
    Vector3 baseScale = Vector3.one;
    Coroutine anim;

    void Awake()
    {
        button = GetComponent<Button>();
        // Komórki minigierki animują się same - tylko dźwięk, bez skalowania.
        animateScale = GetComponentInParent<MiniGame>(true) == null;
        baseScale = transform.localScale;
        if (button != null) button.onClick.AddListener(() => GameFeel.Play(Sfx.Tap));
    }

    void OnDisable()
    {
        if (anim != null) StopCoroutine(anim);
        anim = null;
        if (animateScale) transform.localScale = baseScale;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!animateScale || button == null || !button.IsInteractable()) return;
        Animate(0.93f, 0.06f);
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();

    void Release()
    {
        if (!animateScale || !isActiveAndEnabled) return;
        if (transform.localScale == baseScale) return;
        Animate(1f, 0.18f, true);
    }

    void Animate(float target, float time, bool overshoot = false)
    {
        if (!isActiveAndEnabled) return;
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(ScaleTo(target, time, overshoot));
    }

    IEnumerator ScaleTo(float target, float time, bool overshoot)
    {
        Vector3 from = transform.localScale;
        Vector3 to = baseScale * target;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / time)
        {
            // Lekkie "odbicie" przy puszczaniu przycisku.
            float e = overshoot ? 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f) : t;
            transform.localScale = Vector3.LerpUnclamped(from, to, e);
            yield return null;
        }
        transform.localScale = to;
        anim = null;
    }
}
