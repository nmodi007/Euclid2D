using System;
using SkiaSharp;

namespace Euclid2D.Core.Tests
{
    /// <summary>Small raster helpers for SkiaSharp render checks.</summary>
    internal static class SkiaTestHelpers
    {
        public static SKBitmap NewBitmap(int width, int height) =>
            new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));

        /// <summary>Renders onto a transparent bitmap and returns it.</summary>
        public static SKBitmap Render(int width, int height, Action<SKCanvas> draw)
        {
            SKBitmap bitmap = NewBitmap(width, height);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);
                draw(canvas);
            }

            return bitmap;
        }

        public static bool IsInked(SKBitmap bitmap, int x, int y) => bitmap.GetPixel(x, y).Alpha > 0;

        public static int CountInkedInColumn(SKBitmap bitmap, int x)
        {
            int count = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                if (IsInked(bitmap, x, y))
                {
                    count++;
                }
            }

            return count;
        }

        public static int CountInkedInRow(SKBitmap bitmap, int y)
        {
            int count = 0;
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (IsInked(bitmap, x, y))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Counts inked pixels in rows [yStart, yEnd).</summary>
        public static int CountInkedInRows(SKBitmap bitmap, int yStart, int yEnd)
        {
            int count = 0;
            for (int y = Math.Max(0, yStart); y < Math.Min(bitmap.Height, yEnd); y++)
            {
                count += CountInkedInRow(bitmap, y);
            }

            return count;
        }

        public static SKPaint StrokePaint(float width) => new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = false,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = width,
        };

        public static SKPaint FillPaint() => new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = false,
            Style = SKPaintStyle.Fill,
        };
    }
}
