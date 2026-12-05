using UnityEngine;

namespace ShakaLaka.Quality
{
    /// <summary>
    /// A small box-average resampler for saved drawings. Unity can decode a PNG but cannot decode
    /// it smaller, so the app decodes once, shrinks the pixels here and throws the big copy away.
    /// Averaging (rather than picking every nth pixel) is what keeps a thin crayon line visible
    /// when a 1024-pixel drawing becomes a 512-pixel thumbnail. Pure array maths, so it is tested
    /// in EditMode with no texture and no GPU.
    /// </summary>
    public static class TextureResampler
    {
        /// <summary>
        /// Shrinks <paramref name="source"/> to the target size. Returns the source itself when
        /// there is nothing to do (same size, an invalid target, or an enlargement request), so a
        /// caller can pass the result straight to a texture.
        /// </summary>
        public static Color32[] Downscale(Color32[] source, int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
        {
            if (source == null || sourceWidth <= 0 || sourceHeight <= 0)
            {
                return source;
            }

            if (targetWidth <= 0 || targetHeight <= 0)
            {
                return source;
            }

            if (targetWidth >= sourceWidth && targetHeight >= sourceHeight)
            {
                return source;
            }

            int expected = sourceWidth * sourceHeight;
            if (source.Length < expected)
            {
                return source;
            }

            var result = new Color32[targetWidth * targetHeight];
            for (int y = 0; y < targetHeight; y++)
            {
                int y0 = y * sourceHeight / targetHeight;
                int y1 = (y + 1) * sourceHeight / targetHeight;
                if (y1 <= y0)
                {
                    y1 = y0 + 1;
                }

                for (int x = 0; x < targetWidth; x++)
                {
                    int x0 = x * sourceWidth / targetWidth;
                    int x1 = (x + 1) * sourceWidth / targetWidth;
                    if (x1 <= x0)
                    {
                        x1 = x0 + 1;
                    }

                    int r = 0;
                    int g = 0;
                    int b = 0;
                    int a = 0;
                    int count = 0;

                    for (int sy = y0; sy < y1; sy++)
                    {
                        int row = sy * sourceWidth;
                        for (int sx = x0; sx < x1; sx++)
                        {
                            Color32 pixel = source[row + sx];
                            r += pixel.r;
                            g += pixel.g;
                            b += pixel.b;
                            a += pixel.a;
                            count++;
                        }
                    }

                    if (count == 0)
                    {
                        continue;
                    }

                    result[y * targetWidth + x] = new Color32(
                        (byte)(r / count),
                        (byte)(g / count),
                        (byte)(b / count),
                        (byte)(a / count));
                }
            }

            return result;
        }
    }
}
