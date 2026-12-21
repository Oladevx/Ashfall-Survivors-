using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Anchors UI content inside notches, rounded corners and system-bar safe areas.</summary>
    [DisallowMultipleComponent]
    public sealed class SafeAreaLayout : MonoBehaviour
    {
        RectTransform rectTransform;
        Rect lastSafeArea;
        int lastScreenWidth;
        int lastScreenHeight;

        void Awake()
        {
            rectTransform = transform as RectTransform;
            ApplySafeArea();
        }

        void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenWidth != Screen.width || lastScreenHeight != Screen.height)
                ApplySafeArea();
        }

        void ApplySafeArea()
        {
            if (rectTransform == null) rectTransform = transform as RectTransform;
            if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            Vector2 min = area.position;
            Vector2 max = area.position + area.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rectTransform.anchorMin = min;
            rectTransform.anchorMax = max;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastSafeArea = area;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
        }
    }
}
