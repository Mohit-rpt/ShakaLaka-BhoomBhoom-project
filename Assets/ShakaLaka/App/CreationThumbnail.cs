using ShakaLaka.Quality;
using UnityEngine;

namespace ShakaLaka.App
{
    /// <summary>
    /// Decodes a saved drawing into a thumbnail of bounded size. A drawing is stored at its full
    /// canvas size, but a list row is only a few hundred pixels wide; decoding twelve full-size
    /// textures is enough to exhaust a 3 GB phone. The full-size texture exists only for the
    /// moment it takes to read its pixels.
    /// </summary>
    public static class CreationThumbnail
    {
        public static bool TryCreate(byte[] png, int maxSize, out Texture2D texture, out Sprite sprite)
        {
            texture = null;
            sprite = null;

            if (png == null || png.Length == 0)
            {
                return false;
            }

            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.name = "ShakaLakaThumbnailSource";
            if (!source.LoadImage(png))
            {
                AppUi.DestroyObject(source);
                return false;
            }

            ThumbnailSize plan = ThumbnailPlan.Fit(source.width, source.height, maxSize);
            if (plan.IsEmpty)
            {
                AppUi.DestroyObject(source);
                return false;
            }

            if (!plan.NeedsResize)
            {
                texture = source;
            }
            else
            {
                Color32[] pixels = source.GetPixels32();
                Color32[] shrunk = TextureResampler.Downscale(
                    pixels,
                    source.width,
                    source.height,
                    plan.Width,
                    plan.Height);

                texture = new Texture2D(plan.Width, plan.Height, TextureFormat.RGBA32, false);
                texture.name = "ShakaLakaThumbnail";
                texture.SetPixels32(shrunk);
                texture.Apply(false, false);
                AppUi.DestroyObject(source);
            }

            sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));
            return true;
        }
    }
}
