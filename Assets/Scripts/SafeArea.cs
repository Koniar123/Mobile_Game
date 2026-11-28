using UnityEngine;

// Dopasowuje obiekt do "bezpiecznego" obszaru ekranu, żeby wycięcie aparatu
// i pasek systemowy na telefonie nie zasłaniały interfejsu.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    Rect lastArea;
    Vector2Int lastScreen;

    void Update()
    {
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (Screen.safeArea == lastArea && screen == lastScreen) return;
        lastArea = Screen.safeArea;
        lastScreen = screen;

        var rt = (RectTransform)transform;
        var min = lastArea.position;
        var max = lastArea.position + lastArea.size;
        min.x /= Screen.width; min.y /= Screen.height;
        max.x /= Screen.width; max.y /= Screen.height;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
