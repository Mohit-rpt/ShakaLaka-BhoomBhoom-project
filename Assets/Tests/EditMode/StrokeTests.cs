using NUnit.Framework;
using ShakaLaka.Drawing;
using UnityEngine;

namespace ShakaLaka.Tests
{
    public class StrokeTests
    {
        private static BrushSettings Marker()
        {
            return new BrushSettings(BrushKind.Marker, new Color32(255, 0, 0, 255), 20f, 1f, 0f, 0f);
        }

        [Test]
        public void FirstPointIsAlwaysAccepted()
        {
            var stroke = new Stroke(Marker());

            Assert.IsTrue(stroke.TryAppend(new Vector2(10f, 10f)));
            Assert.AreEqual(1, stroke.PointCount);
            Assert.IsFalse(stroke.IsEmpty);
        }

        [Test]
        public void PointsCloserThanTheThresholdAreIgnored()
        {
            var stroke = new Stroke(Marker(), 2f);
            stroke.TryAppend(new Vector2(10f, 10f));

            Assert.IsFalse(stroke.TryAppend(new Vector2(11f, 10f)));
            Assert.AreEqual(1, stroke.PointCount);

            Assert.IsTrue(stroke.TryAppend(new Vector2(13f, 10f)));
            Assert.AreEqual(2, stroke.PointCount);
        }

        [Test]
        public void LengthAccumulatesSegmentDistances()
        {
            var stroke = new Stroke(Marker(), 0f);
            stroke.TryAppend(new Vector2(0f, 0f));
            stroke.TryAppend(new Vector2(100f, 0f));
            stroke.TryAppend(new Vector2(100f, 100f));

            Assert.AreEqual(200f, stroke.Length, 0.001f);
        }

        [Test]
        public void EmptyStrokeHasZeroLengthAndZeroBounds()
        {
            var stroke = new Stroke(Marker());

            Assert.AreEqual(0f, stroke.Length);
            Assert.AreEqual(Rect.zero, stroke.Bounds);
        }

        [Test]
        public void BoundsIncludeTheBrushRadius()
        {
            var stroke = new Stroke(new BrushSettings(BrushKind.Pencil, new Color32(0, 0, 0, 255), 20f, 1f, 0f, 0f), 0f);
            stroke.TryAppend(new Vector2(100f, 100f));

            Rect bounds = stroke.Bounds;

            // radius 10 + 1px padding
            Assert.AreEqual(89f, bounds.xMin, 0.001f);
            Assert.AreEqual(89f, bounds.yMin, 0.001f);
            Assert.AreEqual(111f, bounds.xMax, 0.001f);
            Assert.AreEqual(111f, bounds.yMax, 0.001f);
        }

        [Test]
        public void CloneCopiesPointsButNotSharedState()
        {
            var stroke = new Stroke(Marker(), 0f);
            stroke.TryAppend(new Vector2(1f, 1f));
            stroke.TryAppend(new Vector2(30f, 40f));

            Stroke copy = stroke.Clone();
            copy.TryAppend(new Vector2(60f, 40f));

            Assert.AreEqual(2, stroke.PointCount);
            Assert.AreEqual(3, copy.PointCount);
            Assert.AreEqual(stroke.Brush.Color, copy.Brush.Color);
        }

        [Test]
        public void BrushIsClampedToSaneValues()
        {
            var brush = new BrushSettings(BrushKind.Marker, new Color32(1, 2, 3, 255), 0f, 4f, -2f, 9f);

            Assert.GreaterOrEqual(brush.Diameter, 1f);
            Assert.AreEqual(1f, brush.Opacity);
            Assert.AreEqual(0f, brush.Softness);
            Assert.AreEqual(1f, brush.Grain);
        }
    }
}
