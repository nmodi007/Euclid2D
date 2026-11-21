using System;
using System.IO;
using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>
    /// Renders a demo scene of Euclid2D primitives with the SkiaSharp adapter to PNG and SVG files.
    /// No window is opened.
    /// </summary>
    /// <remarks>
    /// Usage: <c>dotnet run --project samples/Euclid2D.Samples.Desktop [output-directory]</c>.
    /// Without an argument the files go to an <c>output</c> folder next to the executable.
    /// </remarks>
    internal static class Program
    {
        private const int Width = 800;
        private const int Height = 600;

        private static int Main(string[] args)
        {
            string outputDirectory = args.Length > 0
                ? args[0]
                : Path.Combine(AppContext.BaseDirectory, "output");
            Directory.CreateDirectory(outputDirectory);

            // Show world x in [-6, 6] and y in [-4.5, 4.5] with a 24 px margin.
            SkiaViewport viewport = SkiaViewport.FromWorldBounds(
                Width, Height, new Point2D(-6f, -4.5f), new Point2D(6f, 4.5f), 24f);

            // Paints, fonts, and paths are created once and reused for both renders.
            using var resources = new SceneResources();

            string pngPath = Path.Combine(outputDirectory, "euclid2d-demo.png");
            RenderPng(pngPath, viewport, resources);

            string svgPath = Path.Combine(outputDirectory, "euclid2d-demo.svg");
            RenderSvg(svgPath, viewport, resources);

            Console.WriteLine("Euclid2D desktop sample");
            Console.WriteLine($"  {viewport}");
            Console.WriteLine($"  PNG: {pngPath}");
            Console.WriteLine($"  SVG: {svgPath}");
            return 0;
        }

        private static void RenderPng(string path, in SkiaViewport viewport, SceneResources resources)
        {
            var info = new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using SKSurface surface = SKSurface.Create(info)
                ?? throw new InvalidOperationException("Could not create a raster surface.");

            DrawScene(surface.Canvas, viewport, resources);

            using SKImage image = surface.Snapshot();
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            using FileStream stream = File.Create(path);
            data.SaveTo(stream);
        }

        private static void RenderSvg(string path, in SkiaViewport viewport, SceneResources resources)
        {
            using FileStream stream = File.Create(path);

            // The SVG canvas writes the document when it is disposed, so dispose it before the stream.
            using (SKCanvas canvas = SKSvgCanvas.Create(new SKRect(0f, 0f, Width, Height), stream))
            {
                DrawScene(canvas, viewport, resources);
            }
        }

        private static void DrawScene(SKCanvas canvas, in SkiaViewport viewport, SceneResources r)
        {
            canvas.Clear(SKColors.White);

            using (SkiaWorldScope.Push(canvas, viewport))
            {
                // Grid: one world unit apart, clipped to the visible area.
                Point2D min = viewport.VisibleMin;
                Point2D max = viewport.VisibleMax;
                for (float x = MathF.Ceiling(min.X); x <= max.X; x++)
                {
                    SkiaDraw.DrawLine(canvas, viewport, new Line2D(new Point2D(x, 0f), Vector2D.UnitY), r.Grid);
                }

                for (float y = MathF.Ceiling(min.Y); y <= max.Y; y++)
                {
                    SkiaDraw.DrawLine(canvas, viewport, new Line2D(new Point2D(0f, y), Vector2D.UnitX), r.Grid);
                }

                // Axes as infinite lines.
                SkiaDraw.DrawLine(canvas, viewport, new Line2D(Point2D.Origin, Vector2D.UnitX), r.Axis);
                SkiaDraw.DrawLine(canvas, viewport, new Line2D(Point2D.Origin, Vector2D.UnitY), r.Axis);
                SkiaDraw.DrawTextUpright(canvas, viewport, "x", new Point2D(max.X, 0f), r.Font, r.Text, SKTextAlign.Right, -6f, 6f);
                SkiaDraw.DrawTextUpright(canvas, viewport, "y", new Point2D(0f, max.Y), r.Font, r.Text, SKTextAlign.Left, 6f, -16f);

                // A counter-clockwise triangle drawn as three segments, with labeled vertices.
                var a = new Point2D(-4f, -2f);
                var b = new Point2D(-1f, -2.5f);
                var c = new Point2D(-2f, 1.5f);
                SkiaDraw.DrawSegment(canvas, viewport, new LineSegment2D(a, b), r.Shape);
                SkiaDraw.DrawSegment(canvas, viewport, new LineSegment2D(b, c), r.Shape);
                SkiaDraw.DrawSegment(canvas, viewport, new LineSegment2D(c, a), r.Shape);
                DrawLabeledPoint(canvas, viewport, a, "A", r, -14f, -16f);
                DrawLabeledPoint(canvas, viewport, b, "B", r, 8f, -16f);
                DrawLabeledPoint(canvas, viewport, c, "C", r, 8f, 6f);

                // The left normal of edge AB points into the counter-clockwise triangle.
                var ab = new LineSegment2D(a, b);
                SkiaDraw.DrawVector(canvas, viewport, ab.Midpoint, ab.Normal, r.Normal, r.NormalHead, r.ArrowHead);

                // A line through two points and a ray, both extending to the canvas edge.
                var p = new Point2D(1f, -3f);
                var q = new Point2D(4f, 2f);
                SkiaDraw.DrawLine(canvas, viewport, Line2D.FromPoints(p, q), r.Line);
                DrawLabeledPoint(canvas, viewport, p, "P", r, 8f, -4f);
                DrawLabeledPoint(canvas, viewport, q, "Q", r, 8f, -4f);

                var rayOrigin = new Point2D(1f, 2.5f);
                SkiaDraw.DrawRay(canvas, viewport, Ray2D.FromPointAndAngle(rayOrigin, MathF.PI / 6f), r.Ray);
                DrawLabeledPoint(canvas, viewport, rayOrigin, "ray at 30°", r, -8f, 8f, SKTextAlign.Right);

                // A position vector and a velocity vector; the arrowheads stay the same pixel size at any zoom.
                var body = new Point2D(3f, -1f);
                SkiaDraw.DrawVector(canvas, viewport, Point2D.Origin, body - Point2D.Origin, r.Position, r.PositionHead, r.ArrowHead);
                SkiaDraw.DrawVector(canvas, viewport, body, new Vector2D(1.5f, 1.25f), r.Velocity, r.VelocityHead, r.ArrowHead, 14f, 10f);
                DrawLabeledPoint(canvas, viewport, body, "v", r, 30f, 14f);

                // The closest point on line PQ to the body, with the perpendicular drop.
                Point2D foot = Line2D.FromPoints(p, q).ClosestPoint(body);
                SkiaDraw.DrawSegment(canvas, viewport, new LineSegment2D(body, foot), r.Dashed);
                SkiaDraw.DrawPoint(canvas, viewport, foot, 3.5f, r.Marker);
            }

            // Screen-space text outside the scope: SkiaSharp's own y-down coordinates.
            canvas.DrawText("Euclid2D + SkiaSharp: y-up world, canvas-transform flip", 16f, 28f, SKTextAlign.Left, r.TitleFont, r.Text);
        }

        private static void DrawLabeledPoint(
            SKCanvas canvas,
            in SkiaViewport viewport,
            Point2D point,
            string label,
            SceneResources r,
            float offsetX,
            float offsetY,
            SKTextAlign align = SKTextAlign.Left)
        {
            SkiaDraw.DrawPoint(canvas, viewport, point, 4.5f, r.Marker);
            SkiaDraw.DrawTextUpright(canvas, viewport, label, point, r.Font, r.Text, align, offsetX, offsetY);
        }

        /// <summary>Caller-owned SkiaSharp objects, created once and reused for every frame.</summary>
        private sealed class SceneResources : IDisposable
        {
            public readonly SKPaint Grid = Stroke(new SKColor(0xE3, 0xE6, 0xEA), 1f);
            public readonly SKPaint Axis = Stroke(new SKColor(0x6B, 0x72, 0x80), 1.5f);
            public readonly SKPaint Shape = Stroke(new SKColor(0x25, 0x63, 0xEB), 2.5f);
            public readonly SKPaint Line = Stroke(new SKColor(0x05, 0x96, 0x69), 2f);
            public readonly SKPaint Ray = Stroke(new SKColor(0xD9, 0x77, 0x06), 2f);
            public readonly SKPaint Normal = Stroke(new SKColor(0x7C, 0x3A, 0xED), 2f);
            public readonly SKPaint NormalHead = Fill(new SKColor(0x7C, 0x3A, 0xED));
            public readonly SKPaint Position = Stroke(new SKColor(0x47, 0x55, 0x69), 2f);
            public readonly SKPaint PositionHead = Fill(new SKColor(0x47, 0x55, 0x69));
            public readonly SKPaint Velocity = Stroke(new SKColor(0xDC, 0x26, 0x26), 3f);
            public readonly SKPaint VelocityHead = Fill(new SKColor(0xDC, 0x26, 0x26));
            public readonly SKPaint Marker = Fill(new SKColor(0x11, 0x18, 0x27));
            public readonly SKPaint Text = Fill(new SKColor(0x11, 0x18, 0x27));
            public readonly SKPaint Dashed;
            public readonly SKPath ArrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            // SkiaSharp 4: text settings live on SKFont, and a font needs an explicit typeface.
            public readonly SKFont Font = new SKFont(SKTypeface.Default, 15f);
            public readonly SKFont TitleFont = new SKFont(SKTypeface.Default, 18f);

            public SceneResources()
            {
                Dashed = Stroke(new SKColor(0x6B, 0x72, 0x80), 1.5f);

                // Dash lengths are in the pixel frame the helpers draw in, so they are pixels too.
                Dashed.PathEffect = SKPathEffect.CreateDash(new[] { 6f, 4f }, 0f);
            }

            public void Dispose()
            {
                foreach (IDisposable d in new IDisposable[]
                {
                    Grid, Axis, Shape, Line, Ray, Normal, NormalHead, Position, PositionHead,
                    Velocity, VelocityHead, Marker, Text, Dashed, ArrowHead, Font, TitleFont,
                })
                {
                    d.Dispose();
                }
            }

            private static SKPaint Stroke(SKColor color, float width) => new SKPaint
            {
                Color = color,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = width,
                StrokeCap = SKStrokeCap.Round,
            };

            private static SKPaint Fill(SKColor color) => new SKPaint
            {
                Color = color,
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
            };
        }
    }
}
