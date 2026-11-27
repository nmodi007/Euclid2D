using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop;

/// <summary>
/// The sample's dark theme: every color, plus the paints, fonts and arrowhead shared by every
/// sample. This is the one place colors are defined; scenes and helpers refer to these fields
/// instead of <see cref="SKColor"/> literals. Styling lives here, in the application, never in
/// Euclid2D.Core or the SkiaSharp adapter.
/// </summary>
/// <remarks>
/// The paints are reused: <see cref="SampleContext"/> sets their color and width before each
/// draw call. Create one palette per rendered image (or per frame renderer) and dispose it afterwards.
/// </remarks>
internal sealed class Palette : IDisposable
{
    // Structure: background, surfaces, grid and axes.

    /// <summary>Canvas background behind the scene.</summary>
    public static readonly SKColor Background = new(0x0F, 0x11, 0x17);

    /// <summary>Raised surfaces: the title strip and the keyframe-sheet backdrop.</summary>
    public static readonly SKColor Surface = new(0x17, 0x1A, 0x22);

    /// <summary>Unit grid lines and the header separator.</summary>
    public static readonly SKColor Grid = new(0x25, 0x2A, 0x35);

    /// <summary>Axes, grid numbers and surface normals.</summary>
    public static readonly SKColor Axis = new(0x6B, 0x73, 0x85);

    /// <summary>Border around each keyframe cell in a sheet.</summary>
    public static readonly SKColor SheetBorder = new(0x2E, 0x34, 0x40);

    // Text.

    /// <summary>Primary text and neutral strokes.</summary>
    public static readonly SKColor Ink = new(0xE6, 0xE8, 0xEE);

    /// <summary>Secondary text, captions and de-emphasized geometry.</summary>
    public static readonly SKColor Muted = new(0x8E, 0x96, 0xA6);

    // Accents: light, saturated tints that stay legible on the dark background.

    /// <summary>Accent blue.</summary>
    public static readonly SKColor Blue = new(0x60, 0xA5, 0xFA);

    /// <summary>Accent red.</summary>
    public static readonly SKColor Red = new(0xF8, 0x71, 0x71);

    /// <summary>Accent green.</summary>
    public static readonly SKColor Green = new(0x4A, 0xDE, 0x80);

    /// <summary>Accent purple.</summary>
    public static readonly SKColor Purple = new(0xC0, 0x84, 0xFC);

    /// <summary>Accent orange.</summary>
    public static readonly SKColor Orange = new(0xFB, 0x92, 0x3C);

    /// <summary>Accent teal.</summary>
    public static readonly SKColor Teal = new(0x2D, 0xD4, 0xBF);

    /// <summary>Maximum alpha for the translucent interior fill of shapes and polygons.</summary>
    public const byte FillAlpha = 56;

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
