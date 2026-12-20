using UnityEngine;

namespace Heartwood.Cheats
{
    // Keeps a full-screen rect clear of notches and rounded corners.
    internal class SafeAreaFitter : MonoBehaviour
    {
        private Rect _applied;

        private void OnEnable() => Apply();

        private void Update() => Apply();

        private void Apply()
        {
            var area = UnityEngine.Screen.safeArea;
            if (area == _applied || UnityEngine.Screen.width <= 0 || UnityEngine.Screen.height <= 0) return;
            _applied = area;

            var size = new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = area.min / size;
            rect.anchorMax = area.max / size;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
