using System.Globalization;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Animations;

/// <summary>
/// Renders frames of an <see cref="AnimatedScene"/>. One surface, palette (paints, fonts, path
/// builder, scratch path), and drawing context are created up front and reused for every frame,
/// so long frame sequences do not churn native or managed objects.
/// </summary>
/// <remarks>
/// The surface is <c>Width × Height</c> logical pixels times <see cref="Scale"/> for high-DPI
/// output. The canvas is scaled first, so stroke widths, markers and fonts stay in logical pixels
/// (the adapter measures pixels in the units of the canvas the world scope is pushed onto).
/// </remarks>
internal sealed class FrameRenderer : IDisposable
{
    public const int Width = SampleRenderer.Width;
    public const int Height = SampleRenderer.Height;

    private readonly Palette _palette = new();
    private readonly SampleContext _context;
    private readonly SKSurface _surface;

    public FrameRenderer(float scale)
    {
        if (!(scale > 0f) || scale > 8f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "Scale must be in (0, 8].");
        }

        Scale = scale;
        var info = new SKImageInfo((int)MathF.Round(Width * scale), (int)MathF.Round(Height * scale), SKColorType.Rgba8888, SKAlphaType.Premul);
        _surface = SKSurface.Create(info) ?? throw new InvalidOperationException("Could not create a SkiaSharp surface.");
        _context = new SampleContext(_surface.Canvas, SampleRenderer.FitViewport(new Core.Rectangle2D(-1f, -1f, 2f, 2f)), _palette);
    }

    /// <summary>The high-DPI multiplier.</summary>
    public float Scale { get; }

    /// <summary>Renders the scene at <paramref name="t"/> into the internal surface.</summary>
    public void RenderFrame(AnimatedScene scene, float t)
    {
        SKCanvas canvas = _surface.Canvas;
        canvas.ResetMatrix();
        canvas.Clear(Palette.Background);
        int restore = canvas.Save();
        canvas.Scale(Scale);
        Draw(canvas, scene, t);
        canvas.RestoreToCount(restore);
    }

    /// <summary>
    /// Draws the scene at <paramref name="t"/> onto any canvas whose current units are logical
    /// pixels of a <c>Width × Height</c> frame (a raster surface, a keyframe cell, or an SVG canvas).
    /// </summary>
    public void Draw(SKCanvas canvas, AnimatedScene scene, float t)
    {
        SkiaViewport viewport = SampleRenderer.FitViewport(scene.CameraBounds(t));
        _context.Retarget(canvas, viewport);

        using (SkiaWorldScope.Push(canvas, viewport))
        {
            SampleRenderer.DrawGridAndAxes(_context);
            scene.Draw(_context, t);
        }

        SampleRenderer.DrawHeader(canvas, _palette, scene.Title, scene.Caption);
        _palette.Text.Color = Palette.Muted;
        canvas.DrawText(
            string.Format(CultureInfo.InvariantCulture, "t = {0:0.00} s", t),
            Width - 20f, 30f, SKTextAlign.Right, _palette.LabelFont, _palette.Text);
    }

    /// <summary>A snapshot of the last rendered frame (caller disposes).</summary>
    public SKImage Snapshot() => _surface.Snapshot();

    /// <summary>Writes the last rendered frame as a PNG.</summary>
    public void SavePng(string path) => PngWriter.Save(_surface, path);

    public void Dispose()
    {
        _surface.Dispose();
        _palette.Dispose();
    }
}
