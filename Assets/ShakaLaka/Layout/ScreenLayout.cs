namespace ShakaLaka.Layout
{
    /// <summary>
    /// How the UI should scale on a given screen. Kept as plain maths so the awkward shapes
    /// (very tall phones, small tablets in landscape) can be tested without a device.
    /// </summary>
    public static class ScreenLayout
    {
        /// <summary>A screen at least this tall relative to its width is treated as a tall phone.</summary>
        public const float TallAspect = 2f;

        /// <summary>A screen this wide relative to its height is treated as landscape or a tablet.</summary>
        public const float WideAspect = 1.2f;

        /// <summary>
        /// The CanvasScaler blend: 0 scales by width, 1 by height, 0.5 splits the difference.
        /// Tall phones scale by width so nothing is cut off sideways; wide screens scale by
        /// height so the bottom toolbar cannot fall off. The reference layout is 1080x1920.
        /// </summary>
        public static float MatchWidthOrHeight(float width, float height)
        {
            if (width <= 0f || height <= 0f)
            {
                return 0.5f;
            }

            float aspect = height / width;

            if (aspect >= TallAspect)
            {
                return 0f;
            }

            if (aspect <= WideAspect)
            {
                return 1f;
            }

            return 0.5f;
        }
    }
}
