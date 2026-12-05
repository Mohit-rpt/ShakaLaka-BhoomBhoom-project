using NUnit.Framework;
using ShakaLaka.Drawing;
using UnityEngine;

namespace ShakaLaka.Tests
{
    public class DrawingExporterTests
    {
        [Test]
        public void EncodePngProducesAValidPngSignature()
        {
            var pixels = new Color32[8 * 8];
            byte[] png = DrawingExporter.EncodePng(pixels, 8, 8);

            Assert.IsNotNull(png);
            Assert.Greater(png.Length, 8);
            Assert.AreEqual(137, (int)png[0]);
            Assert.AreEqual(80, (int)png[1]);
            Assert.AreEqual(78, (int)png[2]);
            Assert.AreEqual(71, (int)png[3]);
        }

        [Test]
        public void TransparentBackgroundSurvivesTheRoundTrip()
        {
            const int width = 16;
            const int height = 16;
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(0, 0, 0, 0);
            }

            int index = 3 * width + 5;
            pixels[index] = new Color32(255, 0, 0, 255);

            byte[] png = DrawingExporter.EncodePng(pixels, width, height);

            var decoded = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(decoded.LoadImage(png));

                Color32 painted = decoded.GetPixel(5, 3);
                Assert.Greater((int)painted.a, 240);
                Assert.Greater((int)painted.r, 240);

                Color32 empty = decoded.GetPixel(0, 0);
                Assert.AreEqual(0, (int)empty.a);
            }
            finally
            {
                Object.DestroyImmediate(decoded);
            }
        }

        [Test]
        public void EncodeRejectsABufferThatIsTooSmall()
        {
            var pixels = new Color32[4];

            Assert.Throws<System.ArgumentException>(delegate { DrawingExporter.EncodePng(pixels, 8, 8); });
        }

        [Test]
        public void EncodeRejectsNullOrEmptyDimensions()
        {
            var pixels = new Color32[0];

            Assert.Throws<System.ArgumentException>(delegate { DrawingExporter.EncodePng(pixels, 0, 8); });
            Assert.Throws<System.ArgumentNullException>(delegate { DrawingExporter.EncodePng(null, 8, 8); });
        }

        [Test]
        public void CompositeOnWhiteMakesEverythingOpaque()
        {
            var pixels = new Color32[4];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(0, 0, 0, 0);
            }

            Color32[] flattened = DrawingExporter.CompositeOn(pixels, new Color32(255, 255, 255, 255));

            for (int i = 0; i < flattened.Length; i++)
            {
                Assert.AreEqual(255, (int)flattened[i].a);
                Assert.AreEqual(255, (int)flattened[i].r);
            }
        }

        [Test]
        public void CountVisiblePixelsIgnoresTransparentPixels()
        {
            var pixels = new Color32[5];
            pixels[1] = new Color32(0, 0, 0, 255);
            pixels[4] = new Color32(255, 255, 255, 1);

            Assert.AreEqual(2, DrawingExporter.CountVisiblePixels(pixels));
        }
    }
}
