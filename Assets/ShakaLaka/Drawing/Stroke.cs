using System.Collections.Generic;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    /// <summary>One sampled position of a finger while drawing, in canvas pixels (origin bottom-left).</summary>
    public readonly struct StrokePoint
    {
        public readonly Vector2 Position;
        /// <summary>Seconds since the stroke started. Reserved for smoothing; not used by the rasteriser yet.</summary>
        public readonly float Time;

        public StrokePoint(Vector2 position, float time)
        {
            Position = position;
            Time = time;
        }

        public float DistanceTo(StrokePoint other)
        {
            return Vector2.Distance(Position, other.Position);
        }
    }

    /// <summary>
    /// A single continuous mark. Points are filtered so tiny finger jitter does not bloat the list,
    /// which keeps both memory use and PNG replay cheap.
    /// </summary>
    public sealed class Stroke
    {
        public const float DefaultMinimumPointDistance = 1.5f;

        private readonly List<StrokePoint> _points = new List<StrokePoint>();

        public Stroke(BrushSettings brush, float minimumPointDistance = DefaultMinimumPointDistance)
        {
            Brush = brush;
            MinimumPointDistance = Mathf.Max(0f, minimumPointDistance);
        }

        public BrushSettings Brush { get; private set; }

        public float MinimumPointDistance { get; private set; }

        public IReadOnlyList<StrokePoint> Points
        {
            get { return _points; }
        }

        public int PointCount
        {
            get { return _points.Count; }
        }

        public bool IsEmpty
        {
            get { return _points.Count == 0; }
        }

        /// <summary>Total drawn length in canvas pixels.</summary>
        public float Length
        {
            get
            {
                float total = 0f;
                for (int i = 1; i < _points.Count; i++)
                {
                    total += Vector2.Distance(_points[i - 1].Position, _points[i].Position);
                }

                return total;
            }
        }

        public Vector2 LastPosition
        {
            get { return _points.Count == 0 ? Vector2.zero : _points[_points.Count - 1].Position; }
        }

        /// <summary>Area covered by the mark, including the brush radius.</summary>
        public Rect Bounds
        {
            get
            {
                if (_points.Count == 0)
                {
                    return Rect.zero;
                }

                float minX = _points[0].Position.x;
                float maxX = minX;
                float minY = _points[0].Position.y;
                float maxY = minY;

                for (int i = 1; i < _points.Count; i++)
                {
                    Vector2 p = _points[i].Position;
                    if (p.x < minX) minX = p.x;
                    if (p.x > maxX) maxX = p.x;
                    if (p.y < minY) minY = p.y;
                    if (p.y > maxY) maxY = p.y;
                }

                float radius = Brush.Diameter * 0.5f + 1f;
                return Rect.MinMaxRect(minX - radius, minY - radius, maxX + radius, maxY + radius);
            }
        }

        /// <summary>
        /// Appends a point unless it is closer than <see cref="MinimumPointDistance"/> to the previous one.
        /// The first point of a stroke is always accepted.
        /// </summary>
        public bool TryAppend(Vector2 position, float time = 0f)
        {
            if (_points.Count > 0)
            {
                float minDistance = MinimumPointDistance;
                if (Vector2.Distance(_points[_points.Count - 1].Position, position) < minDistance)
                {
                    return false;
                }
            }

            _points.Add(new StrokePoint(position, time));
            return true;
        }

        /// <summary>Appends a point even if it is closer than the threshold (used for the very first point).</summary>
        public void ForceAppend(Vector2 position, float time = 0f)
        {
            _points.Add(new StrokePoint(position, time));
        }

        public void SetBrush(BrushSettings brush)
        {
            Brush = brush;
        }

        public Stroke Clone()
        {
            var copy = new Stroke(Brush, MinimumPointDistance);
            for (int i = 0; i < _points.Count; i++)
            {
                copy._points.Add(_points[i]);
            }

            return copy;
        }
    }
}
