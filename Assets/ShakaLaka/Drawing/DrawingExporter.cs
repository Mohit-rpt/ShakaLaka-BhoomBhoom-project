using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// Turns the painted pixel buffer into PNG bytes, with the transparent background preserved.
    /// Writes go to Application.persistentDataPath through <see cref="ShakaLakaPaths"/>.
    /// </summary>
    public static class DrawingExporter
    {
        /// <summary>Encodes RGBA32 pixels as a PNG. Alpha is preserved exactly.</summary>
        public static byte[] EncodePng(Color32[] pixels, int width, int height)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException(nameof(pixels));
            }

            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Canvas size must be positive.");
            }

            if (pixels.Length < width * height)
            {
                throw new ArgumentException("Pixel buffer is smaller than width * height.", nameof(pixels));
            }

            Texture2D texture = null;
            try
            {
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                byte[] png = texture.EncodeToPNG();
                if (png == null || png.Length == 0)
                {
                    throw new InvalidOperationException("Unity produced an empty PNG.");
                }

                return png;
            }
            finally
            {
                DestroyTexture(texture);
            }
        }

        public static string SavePng(string directory, string fileName, Color32[] pixels, int width, int height)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("directory must not be empty", nameof(directory));
            }

            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("fileName must not be empty", nameof(fileName));
            }

            ShakaLaka.Core.ShakaLakaPaths.EnsureDirectory(directory);
            string path = Path.Combine(directory, fileName);
            byte[] png = EncodePng(pixels, width, height);
            File.WriteAllBytes(path, png);
            return path;
        }

        /// <summary>Saves under persistentDataPath/creations/drawings.</summary>
        public static string SaveToPersistentStorage(string fileName, Color32[] pixels, int width, int height)
        {
            string directory = Path.Combine(
                ShakaLaka.Core.ShakaLakaPaths.CreationsRoot,
                "drawings");
            return SavePng(directory, fileName, pixels, width, height);
        }

        /// <summary>
        /// Composites the drawing onto an opaque background. Kept separate from the export so the
        /// saved PNG stays transparent while the screen can show a white page.
        /// </summary>
        public static Color32[] CompositeOn(Color32[] pixels, Color32 background)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException(nameof(pixels));
            }

            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 source = pixels[i];
                float alpha = source.a / 255f;
                float outAlpha = alpha + (background.a / 255f) * (1f - alpha);
                if (outAlpha <= 0f)
                {
                    result[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float inverse = (1f - alpha) * (background.a / 255f);
                float r = ((source.r / 255f) * alpha + (background.r / 255f) * inverse) / outAlpha;
                float g = ((source.g / 255f) * alpha + (background.g / 255f) * inverse) / outAlpha;
                float b = ((source.b / 255f) * alpha + (background.b / 255f) * inverse) / outAlpha;
                result[i] = new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(outAlpha));
            }

            return result;
        }

        public static int CountVisiblePixels(IReadOnlyList<Color32> pixels)
        {
            if (pixels == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < pixels.Count; i++)
            {
                if (pixels[i].a > 0)
                {
                    count++;
                }
            }

            return count;
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
        }

        private static void DestroyTexture(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
