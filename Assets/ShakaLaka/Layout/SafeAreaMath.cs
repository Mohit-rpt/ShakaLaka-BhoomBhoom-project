using UnityEngine;

namespace ShakaLaka.Layout
{
    /// <summary>Anchor and offset values that keep a RectTransform inside the usable screen area.</summary>
    public readonly struct SafeAreaInsets
    {
        public SafeAreaInsets(Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            AnchorMin = anchorMin;
            AnchorMax = anchorMax;
            OffsetMin = offsetMin;
            OffsetMax = offsetMax;
        }

        public Vector2 AnchorMin { get; }

        public Vector2 AnchorMax { get; }

        public Vector2 OffsetMin { get; }

        public Vector2 OffsetMax { get; }

        public bool IsFullScreen
        {
            get
            {
                return AnchorMin == Vector2.zero
                    && AnchorMax == Vector2.one
                    && OffsetMin == Vector2.zero
                    && OffsetMax == Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Turns Unity's safe area (which excludes notches, rounded corners and the navigation bar)
    /// into anchors, so no button ends up under a system bar. Pure maths, so the odd cases can be
    /// tested without an oddly shaped phone.
    /// </summary>
    public static class SafeAreaMath
    {
        public static SafeAreaInsets FullScreen()
        {
            return new SafeAreaInsets(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public static SafeAreaInsets Compute(Rect safeArea, float screenWidth, float screenHeight)
        {
            if (screenWidth <= 0f || screenHeight <= 0f ||
                safeArea.width <= 0f || safeArea.height <= 0f)
            {
                return FullScreen();
            }

            float xMin = Mathf.Clamp01(safeArea.xMin / screenWidth);
            float yMin = Mathf.Clamp01(safeArea.yMin / screenHeight);
            float xMax = Mathf.Clamp01(safeArea.xMax / screenWidth);
            float yMax = Mathf.Clamp01(safeArea.yMax / screenHeight);

            if (xMax <= xMin || yMax <= yMin)
            {
                return FullScreen();
            }

            return new SafeAreaInsets(
                new Vector2(xMin, yMin),
                new Vector2(xMax, yMax),
                Vector2.zero,
                Vector2.zero);
        }
    }
}
