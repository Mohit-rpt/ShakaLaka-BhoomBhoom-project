using System;

namespace ShakaLaka.Layout
{
    /// <summary>
    /// The smallest finger target the app allows. Android's guidance (and Material's) is 48 dp;
    /// a child aiming with a thumb needs at least that. The UI is laid out in canvas reference
    /// units rather than device pixels, so the minimum is converted into reference units for the
    /// button's invisible hit pad.
    /// </summary>
    public static class TouchTargets
    {
        public const float MinimumDp = 48f;

        /// <summary>The design height the canvas scaling assumes, in dp.</summary>
        public const float ReferenceHeightDp = 640f;

        /// <summary>48 dp in device pixels. A missing or silly dpi falls back to 160 dpi.</summary>
        public static float MinimumPixels(float dpi)
        {
            float safeDpi = dpi > 0f ? Math.Min(dpi, 640f) : 160f;
            return MinimumDp * safeDpi / 160f;
        }

        /// <summary>48 dp expressed in canvas reference units, e.g. 144 units on a 1920-tall canvas.</summary>
        public static float MinimumReferenceUnits(float referenceHeight)
        {
            if (referenceHeight <= 0f)
            {
                return MinimumDp;
            }

            return referenceHeight * MinimumDp / ReferenceHeightDp;
        }
    }
}
