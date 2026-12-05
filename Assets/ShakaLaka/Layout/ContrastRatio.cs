using System;
using UnityEngine;

namespace ShakaLaka.Layout
{
    /// <summary>
    /// WCAG 2.1 contrast maths, used to check the palette actually chosen for the screens rather
    /// than trusting a colour to look fine. Text needs 4.5:1 and large text 3:1; the app's small
    /// helper lines are at 26-34 px, so they are covered by the 4.5:1 rule unless a caller says
    /// otherwise.
    /// </summary>
    public static class ContrastRatio
    {
        public const float MinimumBodyText = 4.5f;
        public const float MinimumLargeText = 3f;

        /// <summary>Relative luminance of an sRGB colour, as WCAG defines it.</summary>
        public static float RelativeLuminance(Color color)
        {
            float r = Channel(color.r);
            float g = Channel(color.g);
            float b = Channel(color.b);
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        /// <summary>Contrast between two opaque colours, from 1:1 to 21:1.</summary>
        public static float Between(Color first, Color second)
        {
            float a = RelativeLuminance(first);
            float b = RelativeLuminance(second);
            float lighter = Math.Max(a, b);
            float darker = Math.Min(a, b);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        public static bool MeetsBodyText(float ratio)
        {
            return ratio >= MinimumBodyText;
        }

        public static bool MeetsLargeText(float ratio)
        {
            return ratio >= MinimumLargeText;
        }

        private static float Channel(float value)
        {
            value = Mathf.Clamp01(value);
            return value <= 0.03928f ? value / 12.92f : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);
        }
    }
}
