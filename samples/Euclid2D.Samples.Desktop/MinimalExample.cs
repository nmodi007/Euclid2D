using System;
using System.IO;
using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>
    /// The smallest complete program: Core math, a viewport, a world scope, a few draw calls, and a
    /// PNG. Start here. It uses the adapter directly, with no sample harness.
    /// </summary>
    internal static class MinimalExample
    {
        /// <summary>The output file name, without extension.</summary>
        public const string Name = "01-minimal";

        /// <summary>Renders the example and returns the path of the PNG.</summary>
        public static string Render(string outputDir)
        {
            const int width = 640;
            const int height = 440;

            // 1. Core: pure math. No SkiaSharp types, y-up, unitless coordinates.
            var a = new Point2D(-3f, -1f);
            var b = new Point2D(2f, 2f);
            Vector2D ab = b - a;                       // Point − Point = Vector
            Point2D mid = Point2D.Midpoint(a, b);

            // 2. A canvas to draw on. Any SKCanvas works: a bitmap, a window, a PDF page.
            var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using SKSurface surface = SKSurface.Create(info)
                ?? throw new InvalidOperationException("Could not create a SkiaSharp surface.");
            SKCanvas canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            // 3. A viewport: which part of the world to show. Here, x from −4 to 4 and y from −2 to 3,
            //    fitted into the canvas with a 30-pixel margin.
            SkiaViewport viewport = SkiaViewport.FromWorldBounds(
                width, height, new Point2D(-4f, -2f), new Point2D(4f, 3f), paddingPixels: 30f);

            // 4. Paints, a font and an arrowhead belong to the application. Sizes are in pixels.
            using var axisPaint = new SKPaint { Color = SKColors.Gray, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f };
            using var vectorPaint = new SKPaint { Color = SKColors.RoyalBlue, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3f };
            using var headPaint = new SKPaint { Color = SKColors.RoyalBlue, IsAntialias = true, Style = SKPaintStyle.Fill };
            using var pointPaint = new SKPaint { Color = SKColors.Crimson, IsAntialias = true, Style = SKPaintStyle.Fill };
            using var textPaint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            using var font = new SKFont(SKTypeface.Default, 18f);
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            // 5. Inside the scope the canvas accepts world coordinates directly (y-up).
            using (SkiaWorldScope.Push(canvas, viewport))
            {
                SkiaDraw.DrawLine(canvas, viewport, new Line2D(Point2D.Origin, Vector2D.UnitX), axisPaint);
                SkiaDraw.DrawLine(canvas, viewport, new Line2D(Point2D.Origin, Vector2D.UnitY), axisPaint);

                SkiaDraw.DrawVector(canvas, viewport, a, ab, vectorPaint, headPaint, arrowHead);
                SkiaDraw.DrawPoint(canvas, viewport, a, 6f, pointPaint);
                SkiaDraw.DrawPoint(canvas, viewport, b, 6f, pointPaint);
                SkiaDraw.DrawPoint(canvas, viewport, mid, 4f, pointPaint);

                // Text would be upside-down inside the scope; DrawTextUpright re-flips it.
                // Offsets are in pixels, +y upward.
                SkiaDraw.DrawTextUpright(canvas, viewport, "A", a, font, textPaint, SKTextAlign.Right, -10f, -18f);
                SkiaDraw.DrawTextUpright(canvas, viewport, "B", b, font, textPaint, SKTextAlign.Left, 10f, 6f);
                SkiaDraw.DrawTextUpright(canvas, viewport, "midpoint", mid, font, textPaint, SKTextAlign.Left, 10f, -18f);
                SkiaDraw.DrawTextUpright(
                    canvas, viewport, "|B - A| = " + ab.Magnitude.ToString("0.00", Format.Culture),
                    mid, font, textPaint, SKTextAlign.Right, -14f, 10f);
            }

            // 6. Outside the scope the canvas is back in pixels.
            canvas.DrawText("Minimal example: Core + SkiaSharp adapter", 16f, 28f, SKTextAlign.Left, font, textPaint);

            string path = Path.Combine(outputDir, Name + ".png");
            PngWriter.Save(surface, path);
            return path;
        }
    }
}
