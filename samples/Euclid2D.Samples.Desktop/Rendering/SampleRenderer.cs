using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop;

/// <summary>
/// Renders an <see cref="ISample"/> to a PNG: background, grid and axes, the scene, then the
/// title and caption in pixel space.
/// </summary>
internal static class SampleRenderer
{
    public const int Width = 1100;
    public const int Height = 760;

    // Extra room at the top of the canvas for the title and caption, in pixels.
    private const float HeaderPixels = 64f;
    private const float PaddingPixels = 40f;

    /// <summary>Renders <paramref name="sample"/> into <paramref name="outputDir"/> and returns the PNG path.</summary>
    public static string Render(ISample sample, string outputDir)
    {
        var info = new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info)
            ?? throw new InvalidOperationException("Could not create a SkiaSharp surface.");
        SKCanvas canvas = surface.Canvas;
        canvas.Clear(Palette.Background);

        SkiaViewport viewport = FitViewport(new Rectangle2D(sample.WorldMin, sample.WorldMax));

        using (var palette = new Palette())
        {
            var ctx = new SampleContext(canvas, viewport, palette);
            using (SkiaWorldScope.Push(canvas, viewport))
            {
                DrawGridAndAxes(ctx);
                sample.Draw(ctx);
            }

            DrawHeader(canvas, palette, sample.Title, sample.Caption);
        }

        string path = Path.Combine(outputDir, sample.Name + ".png");
        PngWriter.Save(surface, path);
        return path;
    }

    /// <summary>
    /// Fits world <paramref name="bounds"/> into the canvas below the header strip. The viewport
    /// covers the whole canvas, so its center is shifted up by half the header (in world units).
    /// </summary>
    public static SkiaViewport FitViewport(in Rectangle2D bounds)
    {
        SkiaViewport fitted = SkiaViewport.FromWorldBounds(Width, Height - HeaderPixels, bounds, PaddingPixels);
        float headerWorld = 0.5f * HeaderPixels / fitted.PixelsPerUnit;
        return new SkiaViewport(Width, Height, fitted.PixelsPerUnit, fitted.Center + new Vector2D(0f, headerWorld));
    }

    /// <summary>Draws the title and caption over a solid strip at the top, in canvas pixels.</summary>
    public static void DrawHeader(SKCanvas canvas, Palette palette, string title, string caption)
    {
        palette.Fill.Color = Palette.Surface;
        canvas.DrawRect(0f, 0f, Width, HeaderPixels, palette.Fill);
        palette.Stroke.Color = Palette.Grid;
        palette.Stroke.StrokeWidth = 1f;
        canvas.DrawLine(0f, HeaderPixels - 0.5f, Width, HeaderPixels - 0.5f, palette.Stroke);
        palette.Text.Color = Palette.Ink;
        canvas.DrawText(title, 20f, 30f, SKTextAlign.Left, palette.TitleFont, palette.Text);
        palette.Text.Color = Palette.Muted;
        canvas.DrawText(caption, 20f, 53f, SKTextAlign.Left, palette.CaptionFont, palette.Text);
    }

    /// <summary>One grid line per world unit across the visible area, the axes on top, and unit numbers.</summary>
    public static void DrawGridAndAxes(SampleContext ctx)
    {
        SkiaViewport vp = ctx.Viewport;
        Point2D min = vp.VisibleMin;
        Point2D max = vp.VisibleMax;

        int x0 = (int)MathF.Ceiling(min.X);
        int x1 = (int)MathF.Floor(max.X);
        int y0 = (int)MathF.Ceiling(min.Y);
        int y1 = (int)MathF.Floor(max.Y);

        for (int x = x0; x <= x1; x++)
        {
            ctx.Line(new Line2D(new Point2D(x, 0f), Vector2D.UnitY), Palette.Grid, 1f);
        }

        for (int y = y0; y <= y1; y++)
        {
            ctx.Line(new Line2D(new Point2D(0f, y), Vector2D.UnitX), Palette.Grid, 1f);
        }

        ctx.Line(new Line2D(Point2D.Origin, Vector2D.UnitX), Palette.Axis, 1.5f);
        ctx.Line(new Line2D(Point2D.Origin, Vector2D.UnitY), Palette.Axis, 1.5f);

        for (int x = x0; x <= x1; x++)
        {
            if (x != 0)
            {
                ctx.Label(x.ToString(Format.Culture), new Point2D(x, 0f), Palette.Axis, 0f, -15f, SKTextAlign.Center, small: true);
            }
        }

        for (int y = y0; y <= y1; y++)
        {
            if (y != 0)
            {
                ctx.Label(y.ToString(Format.Culture), new Point2D(0f, y), Palette.Axis, -6f, -4f, SKTextAlign.Right, small: true);
            }
        }

        ctx.Label("0", Point2D.Origin, Palette.Axis, -6f, -15f, SKTextAlign.Right, small: true);
    }
}
