using System;

namespace ShakaLaka.Quality
{
    /// <summary>The size a decoded picture should be, and whether it has to be resized at all.</summary>
    public readonly struct ThumbnailSize
    {
        public readonly int Width;
        public readonly int Height;
        public readonly bool NeedsResize;

        public ThumbnailSize(int width, int height, bool needsResize)
        {
            Width = width;
            Height = height;
            NeedsResize = needsResize;
        }

        public bool IsEmpty
        {
            get { return Width <= 0 || Height <= 0; }
        }

        public override string ToString()
        {
            return Width + "x" + Height + (NeedsResize ? " (resized)" : " (as drawn)");
        }
    }

    /// <summary>
    /// Works out how big a saved drawing may be decoded for the creations list. A full drawing is
    /// kept on disk at its drawn size, but a row only needs a small picture: twenty full-size
    /// textures is how a cheap phone runs out of memory. The plan preserves the aspect ratio and
    /// never enlarges a picture.
    /// </summary>
    public static class ThumbnailPlan
    {
        public const int DefaultMaxSize = 768;

        public static ThumbnailSize Fit(int width, int height, int maxSize)
        {
            if (width <= 0 || height <= 0)
            {
                return new ThumbnailSize(0, 0, false);
            }

            int limit = maxSize > 0 ? maxSize : DefaultMaxSize;
            int longest = Math.Max(width, height);
            if (longest <= limit)
            {
                return new ThumbnailSize(width, height, false);
            }

            float ratio = (float)limit / longest;
            int scaledWidth = Math.Max(1, (int)Math.Round(width * ratio));
            int scaledHeight = Math.Max(1, (int)Math.Round(height * ratio));
            return new ThumbnailSize(scaledWidth, scaledHeight, true);
        }
    }
}
