using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop;

/// <summary>
/// Colors, paints, fonts and the arrowhead shared by every sample. Styling lives here, in the
/// application, never in Euclid2D.Core.
/// </summary>
/// <remarks>
/// The paints are reused: <see cref="SampleContext"/> sets their color and width before each
/// draw call. Create one palette per rendered image and dispose it afterwards.
/// </remarks>
internal sealed class Palette : IDisposable
{
    public static readonly SKColor Background = new SKColor(0xFB, 0xFA, 0xF6);
    public static readonly SKColor Grid = new SKColor(0xE4, 0xE2, 0xDA);
    public static readonly SKColor Axis = new SKColor(0x8A, 0x87, 0x80);
    public static readonly SKColor Ink = new SKColor(0x22, 0x22, 0x22);
    public static readonly SKColor Muted = new SKColor(0x88, 0x88, 0x88);

    public static readonly SKColor Blue = new SKColor(0x25, 0x63, 0xEB);
    public static readonly SKColor Red = new SKColor(0xDC, 0x26, 0x26);
    public static readonly SKColor Green = new SKColor(0x16, 0xA3, 0x4A);
    public static readonly SKColor Purple = new SKColor(0x93, 0x33, 0xEA);
    public static readonly SKColor Orange = new SKColor(0xEA, 0x58, 0x0C);
    public static readonly SKColor Teal = new SKColor(0x0D, 0x94, 0x88);

    /// <summary>Stroke paint for shafts, segments, lines and arcs. Round caps so short pieces join smoothly.</summary>
    public SKPaint Stroke { get; } = new SKPaint
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Round,
    };

    /// <summary>Dashed stroke paint. The adapter strokes in a pixel frame, so the dash lengths are pixels.</summary>
    public SKPaint DashedStroke { get; } = new SKPaint
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Butt,
        PathEffect = SKPathEffect.CreateDash(new[] { 7f, 5f }, 0f),
    };

    /// <summary>Fill paint for point markers, arrowheads and shaded regions.</summary>
    public SKPaint Fill { get; } = new SKPaint
    {
        IsAntialias = true,
        Style = SKPaintStyle.Fill,
    };

    /// <summary>Paint for text.</summary>
    public SKPaint Text { get; } = new SKPaint { IsAntialias = true };

    /// <summary>Font for labels inside the scene. Size in pixels.</summary>
    public SKFont LabelFont { get; } = new SKFont(SKTypeface.Default, 16f);

    /// <summary>Font for small labels such as grid numbers.</summary>
    public SKFont SmallFont { get; } = new SKFont(SKTypeface.Default, 12f);

    /// <summary>Font for the image title.</summary>
    public SKFont TitleFont { get; } = new SKFont(SKTypeface.Default, 22f) { Embolden = true };

    /// <summary>Font for the caption under the title.</summary>
    public SKFont CaptionFont { get; } = new SKFont(SKTypeface.Default, 15f);

    /// <summary>The adapter's default arrowhead, built once and reused for every vector.</summary>
    public SKPath ArrowHead { get; } = SkiaDraw.CreateUnitArrowHeadPath();

    /// <summary>A reusable path builder for <see cref="SkiaPaths"/> (reset before each use).</summary>
    public SKPathBuilder PathBuilder { get; } = new SKPathBuilder();

    /// <summary>Scratch storage for <see cref="SkiaDraw.DrawWorldPath"/>.</summary>
    public SKPath ScratchPath { get; } = new SKPath();

    public void Dispose()
    {
        Stroke.Dispose();
        DashedStroke.Dispose();
        Fill.Dispose();
        Text.Dispose();
        LabelFont.Dispose();
        SmallFont.Dispose();
        TitleFont.Dispose();
        CaptionFont.Dispose();
        ArrowHead.Dispose();
        PathBuilder.Dispose();
        ScratchPath.Dispose();
    }
}
