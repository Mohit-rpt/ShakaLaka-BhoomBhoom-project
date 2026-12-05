using UnityEngine;

namespace ShakaLaka.Layout
{
    /// <summary>
    /// Keeps a full-screen container inside the phone's safe area. Added to the container under
    /// each canvas, so every screen built inside it avoids notches and the navigation bar without
    /// knowing about them. It re-applies only when the screen or the safe area changes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private int _lastWidth;
        private int _lastHeight;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth ||
                Screen.height != _lastHeight ||
                Screen.safeArea != _lastSafeArea)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rect == null)
            {
                _rect = GetComponent<RectTransform>();
            }

            if (_rect == null)
            {
                return;
            }

            SafeAreaInsets insets = SafeAreaMath.Compute(Screen.safeArea, Screen.width, Screen.height);
            _rect.anchorMin = insets.AnchorMin;
            _rect.anchorMax = insets.AnchorMax;
            _rect.offsetMin = insets.OffsetMin;
            _rect.offsetMax = insets.OffsetMax;

            _lastSafeArea = Screen.safeArea;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
        }
    }
}
