using NUnit.Framework;
using ShakaLaka.Drawing;
using UnityEngine;

namespace ShakaLaka.Tests
{
    public class CanvasRasterizerTests
    {
        private const int Size = 64;

        private static BrushSettings SolidMarker()
        {
            // Hard-edged, fully opaque so pixel expectations are exact.
            return new BrushSettings(BrushKind.Marker, new Color32(255, 0, 0, 255), 10f, 1f, 0f, 0f);
        }

        private static Color32 Pixel(Color32[] buffer, int x, int y)
        {
            return buffer[y * Size + x];
        }

        [Test]
        public void ClearMakesEveryPixelTransparent()
        {
            var buffer = new Color32[Size * Size];
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] = new Color32(255, 255, 255, 255);
            }

            CanvasRasterizer.Clear(buffer);

            Assert.AreEqual(0, CanvasRasterizer.CountVisiblePixels(buffer));
        }

        [Test]
        public void SinglePointStrokePaintsItsCentre()
        {
            var buffer = new Color32[Size * Size];
            CanvasRasterizer.Clear(buffer);

            var stroke = new Stroke(SolidMarker(), 0f);
            stroke.TryAppend(new Vector2(32f, 32f));

            CanvasRasterizer.DrawStroke(buffer, Size, Size, stroke);

            Color32 centre = Pixel(buffer, 32, 32);
            Assert.AreEqual(255, (int)centre.a);
            Assert.AreEqual(255, (int)centre.r);
            Assert.AreEqual(0, (int)centre.g);

            // Far corner stays untouched.
            Assert.AreEqual(0, (int)Pixel(buffer, 0, 0).a);
            Assert.AreEqual(0, (int)Pixel(buffer, Size - 1, Size - 1).a);
        }

        [Test]
        public void SegmentPaintCoversBothEnds()
        {
            var buffer = new Color32[Size * Size];
            CanvasRasterizer.Clear(buffer);

            CanvasRasterizer.DrawSegment(buffer, Size, Size, new Vector2(12f, 32f), new Vector2(52f, 32f), SolidMarker());

            Assert.AreEqual(255, (int)Pixel(buffer, 12, 32).a);
            Assert.AreEqual(255, (int)Pixel(buffer, 32, 32).a);
            Assert.AreEqual(255, (int)Pixel(buffer, 52, 32).a);

            // Well above the brush radius nothing is painted.
            Assert.AreEqual(0, (int)Pixel(buffer, 32, 60).a);
        }

        [Test]
        public void DrawingIsClippedAtTheCanvasEdge()
        {
            var buffer = new Color32[Size * Size];
            CanvasRasterizer.Clear(buffer);

            // Centre outside the canvas; the stroke must not wrap or throw.
            CanvasRasterizer.DrawSegment(buffer, Size, Size, new Vector2(-20f, 10f), new Vector2(10f, 10f), SolidMarker());

            Assert.Greater(CanvasRasterizer.CountVisiblePixels(buffer), 0);
            Assert.AreEqual(255, (int)Pixel(buffer, 1, 10).a);
        }

        [Test]
        public void RebuildRepaintsEveryStroke()
        {
            var buffer = new Color32[Size * Size];
            var strokes = new[]
            {
                new Stroke(SolidMarker(), 0f),
                new Stroke(SolidMarker(), 0f)
            };
            strokes[0].TryAppend(new Vector2(10f, 10f));
            strokes[1].TryAppend(new Vector2(50f, 50f));

            CanvasRasterizer.Rebuild(buffer, Size, Size, strokes);

            Assert.AreEqual(255, (int)Pixel(buffer, 10, 10).a);
            Assert.AreEqual(255, (int)Pixel(buffer, 50, 50).a);
        }

        [Test]
        public void RebuildFromEmptyListClearsPreviousInk()
        {
            var buffer = new Color32[Size * Size];
            var stroke = new Stroke(SolidMarker(), 0f);
            stroke.TryAppend(new Vector2(20f, 20f));
            CanvasRasterizer.DrawStroke(buffer, Size, Size, stroke);
            Assert.Greater(CanvasRasterizer.CountVisiblePixels(buffer), 0);

            CanvasRasterizer.Rebuild(buffer, Size, Size, new Stroke[0]);

            Assert.AreEqual(0, CanvasRasterizer.CountVisiblePixels(buffer));
        }

        [Test]
        public void CrayonGrainStaysDeterministicBetweenReplays()
        {
            var first = new Color32[Size * Size];
            var second = new Color32[Size * Size];
            var brush = new BrushSettings(BrushKind.Crayon, new Color32(20, 90, 200, 255), 18f, 1f, 0.3f, 0.9f);

            var stroke = new Stroke(brush, 0f);
            stroke.TryAppend(new Vector2(20f, 20f));
            stroke.TryAppend(new Vector2(44f, 44f));

            CanvasRasterizer.Rebuild(first, Size, Size, new[] { stroke });
            CanvasRasterizer.Rebuild(second, Size, Size, new[] { stroke });

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void DrawReturnsTheAreaItTouched()
        {
            var buffer = new Color32[Size * Size];
            CanvasRasterizer.Clear(buffer);

            var stroke = new Stroke(SolidMarker(), 0f);
            stroke.TryAppend(new Vector2(30f, 30f));

            Rect area = CanvasRasterizer.DrawStroke(buffer, Size, Size, stroke);

            Assert.Greater(area.width, 0f);
            Assert.Greater(area.height, 0f);
            Assert.IsTrue(area.Contains(new Vector2(30f, 30f)));
            Assert.IsFalse(area.Contains(new Vector2(0f, 0f)));
        }
    }
}
