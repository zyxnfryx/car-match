using UnityEngine;

namespace CarMatch
{
    // Keeps a full-screen RectTransform inside Screen.safeArea (notch, Dynamic Island, home bar).
    // On a tall phone whose runtime reports no top inset (WebGL, editor), PortraitFit still
    // reserves the 59px iPhone band so the HUD is not drawn under a real-device notch.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        Rect _applied;
        Vector2Int _size;
        float _topPx = -1f;

        float _minimumBottomPx;

        public void ReserveBottom(float pixels)
        {
            _minimumBottomPx = pixels;
            Apply();
        }

        void OnEnable() { Apply(); }
        void Update() { Apply(); }

        void Apply()
        {
            var safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.yMin = Mathf.Max(safe.yMin, _minimumBottomPx);
            float topPx = Screen.height - safe.yMax;
            if (topPx < 0f) topPx = 0f;
            if (topPx < 1f && PortraitFit.PhoneLayout(Screen.width, Screen.height))
                topPx = PortraitFit.PhoneTopInsetPx;
            if (safe == _applied && _size.x == Screen.width && _size.y == Screen.height && Mathf.Approximately(topPx, _topPx))
                return;
            _applied = safe;
            _size = new Vector2Int(Screen.width, Screen.height);
            _topPx = topPx;
            var rt = (RectTransform)transform;
            float yMax = 1f - topPx / Screen.height;
            float yMin = safe.yMin / Screen.height;
            if (yMax < yMin + 0.05f) yMax = yMin + 0.05f;
            rt.anchorMin = new Vector2(safe.xMin / Screen.width, yMin);
            rt.anchorMax = new Vector2(safe.xMax / Screen.width, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
