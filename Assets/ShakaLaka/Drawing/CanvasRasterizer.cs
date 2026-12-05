using System.Collections.Generic;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// Paints strokes into a Color32 buffer on the CPU. This is intentionally free of Unity objects
    /// beyond math types so it can be unit tested without a scene, a GPU or a texture upload.
    /// Coordinates are canvas pixels with the origin at the bottom-left, matching Texture2D.
    /// </summary>
    public static class CanvasRasterizer
    {
        internal struct Dirty
        {
            public bool HasValue;
            public int MinX;
            public int MinY;
            public int MaxX;
            public int MaxY;

            public void Include(int x, int y)
            {
                if (!HasValue)
                {
                    HasValue = true;
                    MinX = MaxX = x;
                    MinY = MaxY = y;
                    return;
                }

                if (x < MinX) MinX = x;
                if (x > MaxX) MaxX = x;
                if (y < MinY) MinY = y;
                if (y > MaxY) MaxY = y;
            }

            public Rect ToRect()
            {
                if (!HasValue)
                {
                    return Rect.zero;
                }

                return Rect.MinMaxRect(MinX, MinY, MaxX + 1, MaxY + 1);
            }
        }

        public static void Clear(Color32[] buffer)
        {
            if (buffer == null)
            {
                return;
            }

            var transparent = new Color32(0, 0, 0, 0);
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] = transparent;
            }
        }

        /// <summary>Clears the buffer and repaints every stroke in order. Used after an undo or a resize.</summary>
        public static Rect Rebuild(Color32[] buffer, int width, int height, IReadOnlyList<Stroke> strokes)
        {
            Clear(buffer);
            var dirty = new Dirty();
            if (strokes == null)
            {
                return Rect.zero;
            }

            for (int i = 0; i < strokes.Count; i++)
            {
                DrawStroke(buffer, width, height, strokes[i], ref dirty);
            }

            return dirty.ToRect();
        }

        public static Rect DrawStroke(Color32[] buffer, int width, int height, Stroke stroke)
        {
            var dirty = new Dirty();
            DrawStroke(buffer, width, height, stroke, ref dirty);
            return dirty.ToRect();
        }

        public static Rect DrawSegment(Color32[] buffer, int width, int height, Vector2 from, Vector2 to, BrushSettings brush)
        {
            var dirty = new Dirty();
            DrawSegment(buffer, width, height, from, to, brush, ref dirty);
            return dirty.ToRect();
        }

        /// <summary>How many pixels carry any ink. Useful for tests and for "has the child drawn?" checks.</summary>
        public static int CountVisiblePixels(Color32[] buffer)
        {
            if (buffer == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < buffer.Length; i++)
            {
                if (buffer[i].a > 0)
                {
                    count++;
                }
            }

            return count;
        }

        internal static void DrawStroke(Color32[] buffer, int width, int height, Stroke stroke, ref Dirty dirty)
        {
            if (buffer == null || stroke == null || stroke.IsEmpty)
            {
                return;
            }

            IReadOnlyList<StrokePoint> points = stroke.Points;
            if (points.Count == 1)
            {
                Stamp(buffer, width, height, points[0].Position, stroke.Brush, ref dirty);
                return;
            }

            for (int i = 1; i < points.Count; i++)
            {
                DrawSegment(buffer, width, height, points[i - 1].Position, points[i].Position, stroke.Brush, ref dirty);
            }
        }

        internal static void DrawSegment(
            Color32[] buffer,
            int width,
            int height,
            Vector2 from,
            Vector2 to,
            BrushSettings brush,
            ref Dirty dirty)
        {
            float radius = Mathf.Max(0.5f, brush.Diameter * 0.5f);
            float length = Vector2.Distance(from, to);
            float spacing = Mathf.Max(0.75f, radius * 0.25f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / spacing));

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Stamp(buffer, width, height, Vector2.LerpUnclamped(from, to, t), brush, ref dirty);
            }
        }

        internal static void Stamp(
            Color32[] buffer,
            int width,
            int height,
            Vector2 center,
            BrushSettings brush,
            ref Dirty dirty)
        {
            if (buffer == null || width <= 0 || height <= 0)
            {
                return;
            }

            float opacity = Mathf.Clamp01(brush.Opacity) * (brush.Color.a / 255f);
            if (opacity <= 0f)
            {
                return;
            }

            float radius = Mathf.Max(0.5f, brush.Diameter * 0.5f);
            float softness = Mathf.Clamp01(brush.Softness);
            float inner = radius * (1f - softness);
            float band = Mathf.Max(0.0001f, radius - inner);
            float grain = Mathf.Clamp01(brush.Grain);

            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - 1f));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + radius + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - 1f));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + radius + 1f));
            if (minX > maxX || minY > maxY)
            {
                return;
            }

            for (int y = minY; y <= maxY; y++)
            {
                float dy = (y + 0.5f) - center.y;
                int rowOffset = y * width;

                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x + 0.5f) - center.x;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    float coverage;
                    if (distance <= inner)
                    {
                        coverage = 1f;
                    }
                    else if (distance >= radius)
                    {
                        continue;
                    }
                    else
                    {
                        coverage = (radius - distance) / band;
                    }

                    if (grain > 0f)
                    {
                        float speckle = 0.35f + 0.65f * Noise01(x, y);
                        coverage *= Mathf.Lerp(1f, speckle, grain);
                    }

                    if (coverage <= 0.003f)
                    {
                        continue;
                    }

                    Blend(buffer, rowOffset + x, brush.Color, coverage * opacity);
                    dirty.Include(x, y);
                }
            }
        }

        /// <summary>Standard source-over compositing on straight alpha.</summary>
        private static void Blend(Color32[] buffer, int index, Color32 source, float coverage)
        {
            float sourceAlpha = Mathf.Clamp01(coverage);
            if (sourceAlpha <= 0f)
            {
                return;
            }

            Color32 destination = buffer[index];
            float destinationAlpha = destination.a / 255f;
            float outAlpha = sourceAlpha + destinationAlpha * (1f - sourceAlpha);
            if (outAlpha <= 0f)
            {
                buffer[index] = new Color32(0, 0, 0, 0);
                return;
            }

            float inverse = destinationAlpha * (1f - sourceAlpha);
            float r = ((source.r / 255f) * sourceAlpha + (destination.r / 255f) * inverse) / outAlpha;
            float g = ((source.g / 255f) * sourceAlpha + (destination.g / 255f) * inverse) / outAlpha;
            float b = ((source.b / 255f) * sourceAlpha + (destination.b / 255f) * inverse) / outAlpha;

            buffer[index] = new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(outAlpha));
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
        }

        /// <summary>Deterministic per-pixel value in [0,1], so crayon texture is identical every replay.</summary>
        private static float Noise01(int x, int y)
        {
            unchecked
            {
                uint hash = (uint)(x * 374761393 + y * 668265263);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash ^= hash >> 16;
                return (hash & 0xFFFFu) / 65535f;
            }
        }
    }
}
