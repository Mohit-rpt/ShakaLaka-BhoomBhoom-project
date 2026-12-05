using System.Collections.Generic;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    public enum BrushKind
    {
        Pencil = 0,
        Marker = 1,
        Crayon = 2
    }

    /// <summary>
    /// Immutable description of how a stroke is painted.
    /// Diameter is expressed in canvas pixels so a stroke looks identical at any display size.
    /// </summary>
    public readonly struct BrushSettings
    {
        public readonly BrushKind Kind;
        public readonly Color32 Color;
        public readonly float Diameter;
        public readonly float Opacity;
        /// <summary>0 = crisp edge, 1 = completely feathered.</summary>
        public readonly float Softness;
        /// <summary>0 = smooth paint, 1 = strong crayon-like grain.</summary>
        public readonly float Grain;

        public BrushSettings(BrushKind kind, Color32 color, float diameter, float opacity, float softness, float grain)
        {
            Kind = kind;
            Color = color;
            Diameter = Mathf.Max(1f, diameter);
            Opacity = Mathf.Clamp01(opacity);
            Softness = Mathf.Clamp01(softness);
            Grain = Mathf.Clamp01(grain);
        }

        public BrushSettings WithColor(Color32 color)
        {
            return new BrushSettings(Kind, color, Diameter, Opacity, Softness, Grain);
        }

        public BrushSettings WithDiameter(float diameter)
        {
            return new BrushSettings(Kind, Color, diameter, Opacity, Softness, Grain);
        }

        public BrushSettings WithKind(BrushKind kind)
        {
            return BrushLibrary.ForKind(kind, Color);
        }
    }

    public static class BrushLibrary
    {
        private static readonly Color32[] PaletteColors =
        {
            new Color32(35, 35, 42, 255),    // charcoal
            new Color32(229, 57, 53, 255),   // red
            new Color32(251, 140, 0, 255),   // orange
            new Color32(253, 216, 53, 255),  // yellow
            new Color32(67, 160, 71, 255),   // green
            new Color32(0, 172, 193, 255),   // teal
            new Color32(30, 136, 229, 255),  // blue
            new Color32(142, 68, 173, 255)   // purple
        };

        public static IReadOnlyList<Color32> Palette
        {
            get { return PaletteColors; }
        }

        public static Color32 DefaultColor
        {
            get { return PaletteColors[0]; }
        }

        public static BrushSettings Pencil(Color32 color, float diameter = 5f)
        {
            return new BrushSettings(BrushKind.Pencil, color, diameter, 1f, 0.15f, 0f);
        }

        public static BrushSettings Marker(Color32 color, float diameter = 16f)
        {
            return new BrushSettings(BrushKind.Marker, color, diameter, 0.95f, 0.55f, 0f);
        }

        public static BrushSettings Crayon(Color32 color, float diameter = 24f)
        {
            return new BrushSettings(BrushKind.Crayon, color, diameter, 0.85f, 0.3f, 0.8f);
        }

        /// <summary>Preset for a kind, keeping the caller's colour.</summary>
        public static BrushSettings ForKind(BrushKind kind, Color32 color)
        {
            switch (kind)
            {
                case BrushKind.Pencil:
                    return Pencil(color);
                case BrushKind.Crayon:
                    return Crayon(color);
                default:
                    return Marker(color);
            }
        }

        public static string DisplayName(BrushKind kind)
        {
            switch (kind)
            {
                case BrushKind.Pencil:
                    return "Pencil";
                case BrushKind.Crayon:
                    return "Crayon";
                default:
                    return "Marker";
            }
        }
    }
}
