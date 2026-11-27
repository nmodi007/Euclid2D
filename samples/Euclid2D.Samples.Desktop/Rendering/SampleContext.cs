using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop;

/// <summary>
/// Thin, sample-only wrappers around <see cref="SkiaDraw"/> that pick paints from the
/// <see cref="Palette"/>, so each scene reads as geometry rather than paint setup.
/// </summary>
/// <remarks>
/// Every method expects the canvas to be inside a <see cref="SkiaWorldScope"/> for
/// <see cref="Viewport"/>. Positions are world coordinates (y-up); widths, radii and label
/// offsets are pixels, with label offsets positive to the right and upward.
/// <see cref="MinimalExample"/> shows the same adapter calls without these wrappers.
/// </remarks>
internal sealed class SampleContext
{
    private SkiaViewport _viewport;

    public SampleContext(SKCanvas canvas, in SkiaViewport viewport, Palette palette)
    {
        Canvas = canvas;
        _viewport = viewport;
        Palette = palette;
    }

    /// <summary>The canvas, in world coordinates.</summary>
    public SKCanvas Canvas { get; private set; }

    /// <summary>The viewport the world scope was pushed for.</summary>
    public SkiaViewport Viewport => _viewport;

    /// <summary>The shared paints and fonts.</summary>
    public Palette Palette { get; }

    /// <summary>
    /// Points the context at another canvas and viewport (for example, the next animation frame or
    /// a keyframe cell), so one context and its palette are reused instead of recreated.
    /// </summary>
    public void Retarget(SKCanvas canvas, in SkiaViewport viewport)
    {
        Canvas = canvas;
        _viewport = viewport;
    }

    /// <summary>
    /// Resets and returns the shared path builder; append geometry with <see cref="SkiaPaths"/>,
    /// then call <see cref="DrawBuiltPath"/>. Avoids capturing lambdas in per-frame code.
    /// </summary>
    public SKPathBuilder BeginPath()
    {
        Palette.PathBuilder.Reset();
        return Palette.PathBuilder;
    }

    /// <summary>Fills and/or strokes the geometry appended since <see cref="BeginPath"/>.</summary>
    public void DrawBuiltPath(SKColor? fill, SKColor? stroke, float width = 2f, bool dashed = false)
    {
        using SKPath path = Palette.PathBuilder.Detach();
        if (fill is SKColor f)
        {
            SkiaDraw.DrawWorldPath(Canvas, _viewport, path, Palette.ScratchPath, PrepareFill(f));
        }

        if (stroke is SKColor s)
        {
            SkiaDraw.DrawWorldPath(Canvas, _viewport, path, Palette.ScratchPath, PrepareStroke(s, width, dashed));
        }
    }

    /// <summary>Draws a filled point marker, optionally with a label beside it.</summary>
    public void Point(Point2D p, SKColor color, string? label = null, float dx = 9f, float dy = 7f, float radius = 5f)
    {
        Palette.Fill.Color = color;
        SkiaDraw.DrawPoint(Canvas, _viewport, p, radius, Palette.Fill);
        if (label != null)
        {
            Label(label, p, color, dx, dy, dx < 0f ? SKTextAlign.Right : SKTextAlign.Left);
        }
    }

    /// <summary>
    /// Draws <paramref name="v"/> as an arrow from <paramref name="origin"/>. The label is placed
    /// beside the arrow's midpoint, on its left (counter-clockwise) side, or on its right if
    /// <paramref name="labelOnRight"/> is set.
    /// </summary>
    public void Vector(
        Point2D origin, Vector2D v, SKColor color, string? label = null, float width = 3f, bool labelOnRight = false)
    {
        Palette.Stroke.Color = color;
        Palette.Stroke.StrokeWidth = width;
        Palette.Fill.Color = color;
        SkiaDraw.DrawVector(Canvas, _viewport, origin, v, Palette.Stroke, Palette.Fill, Palette.ArrowHead);

        if (label != null)
        {
            // Core math picks the label offset: a unit perpendicular to the arrow, 14 pixels long.
            // Pixel offsets are y-up like the world, so the world perpendicular works unchanged.
            Vector2D side = labelOnRight ? v.PerpendicularRight() : v.PerpendicularLeft();
            Vector2D offset = side.NormalizeSafe() * 14f;
            Point2D mid = origin + v * 0.5f;
            Label(label, mid, color, offset.X, offset.Y - 5f, SKTextAlign.Center);
        }
    }

    /// <summary>Draws a line segment.</summary>
    public void Segment(in LineSegment2D segment, SKColor color, float width = 2f, bool dashed = false)
    {
        SKPaint paint = PrepareStroke(color, width, dashed);
        SkiaDraw.DrawSegment(Canvas, _viewport, segment, paint);
    }

    /// <summary>Draws a segment between two points.</summary>
    public void Segment(Point2D a, Point2D b, SKColor color, float width = 2f, bool dashed = false) =>
        Segment(new LineSegment2D(a, b), color, width, dashed);

    /// <summary>Draws an infinite line across the visible area.</summary>
    public void Line(in Line2D line, SKColor color, float width = 2f, bool dashed = false)
    {
        SKPaint paint = PrepareStroke(color, width, dashed);
        SkiaDraw.DrawLine(Canvas, _viewport, line, paint);
    }

    /// <summary>Draws a ray from its origin to the edge of the visible area.</summary>
    public void Ray(in Ray2D ray, SKColor color, float width = 2f, bool dashed = false)
    {
        SKPaint paint = PrepareStroke(color, width, dashed);
        SkiaDraw.DrawRay(Canvas, _viewport, ray, paint);
    }

    /// <summary>
    /// Draws a circular arc around <paramref name="center"/>. Angles are radians,
    /// counter-clockwise from +x; a positive sweep runs counter-clockwise.
    /// </summary>
    /// <remarks>Draws a Core <see cref="Arc2D"/> with <see cref="SkiaDraw.DrawArc"/>.</remarks>
    public void Arc(Point2D center, float radius, float startRadians, float sweepRadians, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawArc(Canvas, _viewport, new Arc2D(center, radius, startRadians, sweepRadians), PrepareStroke(color, width, dashed: false));
    }

    /// <summary>Fills (translucent) and outlines a Core shape with the shape-drawing helpers.</summary>
    public void Shape(in Rectangle2D rectangle, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawRectangle(Canvas, _viewport, rectangle, PrepareFill(color));
        SkiaDraw.DrawRectangle(Canvas, _viewport, rectangle, PrepareStroke(color, width, dashed: false));
    }

    /// <inheritdoc cref="Shape(in Rectangle2D, SKColor, float)"/>
    public void Shape(in OrientedRectangle2D rectangle, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawOrientedRectangle(Canvas, _viewport, rectangle, PrepareFill(color));
        SkiaDraw.DrawOrientedRectangle(Canvas, _viewport, rectangle, PrepareStroke(color, width, dashed: false));
    }

    /// <inheritdoc cref="Shape(in Rectangle2D, SKColor, float)"/>
    public void Shape(Circle2D circle, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawCircle(Canvas, _viewport, circle, PrepareFill(color));
        SkiaDraw.DrawCircle(Canvas, _viewport, circle, PrepareStroke(color, width, dashed: false));
    }

    /// <inheritdoc cref="Shape(in Rectangle2D, SKColor, float)"/>
    public void Shape(in Ellipse2D ellipse, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawEllipse(Canvas, _viewport, ellipse, PrepareFill(color));
        SkiaDraw.DrawEllipse(Canvas, _viewport, ellipse, PrepareStroke(color, width, dashed: false));
    }

    /// <inheritdoc cref="Shape(in Rectangle2D, SKColor, float)"/>
    public void Shape(in Capsule2D capsule, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawCapsule(Canvas, _viewport, capsule, PrepareFill(color));
        SkiaDraw.DrawCapsule(Canvas, _viewport, capsule, PrepareStroke(color, width, dashed: false));
    }

    /// <summary>
    /// Builds a world-space path with <see cref="SkiaPaths"/> (through <paramref name="add"/>), then
    /// fills and/or strokes it with <see cref="SkiaDraw.DrawWorldPath"/>.
    /// </summary>
    public void WorldPath(Action<SKPathBuilder> add, SKColor? fill, SKColor? stroke, float width = 2f, bool dashed = false)
    {
        SKPathBuilder builder = Palette.PathBuilder;
        builder.Reset();
        add(builder);
        using SKPath path = builder.Detach();
        if (fill is SKColor f)
        {
            SkiaDraw.DrawWorldPath(Canvas, _viewport, path, Palette.ScratchPath, PrepareFill(f));
        }

        if (stroke is SKColor s)
        {
            SkiaDraw.DrawWorldPath(Canvas, _viewport, path, Palette.ScratchPath, PrepareStroke(s, width, dashed));
        }
    }

    /// <summary>Strokes a polyline (for example, <see cref="Tessellation2D"/> output).</summary>
    public void Polyline(ReadOnlySpan<Point2D> points, bool closed, SKColor color, float width = 2f)
    {
        SkiaDraw.DrawPolyline(Canvas, _viewport, points, closed, PrepareStroke(color, width, dashed: false));
    }

    /// <summary>Draws upright text anchored at a world point.</summary>
    public void Label(
        string text, Point2D anchor, SKColor color, float dx = 0f, float dy = 0f,
        SKTextAlign align = SKTextAlign.Left, bool small = false)
    {
        Palette.Text.Color = color;
        SKFont font = small ? Palette.SmallFont : Palette.LabelFont;
        SkiaDraw.DrawTextUpright(Canvas, _viewport, text, anchor, font, Palette.Text, align, dx, dy);
    }

    /// <summary>
    /// Fills a polygon given in world coordinates with a translucent color, through
    /// <see cref="SkiaPaths.AddPolygon(SKPathBuilder, ReadOnlySpan{Point2D}, bool)"/>.
    /// </summary>
    public void FillPolygon(SKColor color, params Point2D[] vertices)
    {
        if (vertices.Length < 3)
        {
            return;
        }

        SKPathBuilder builder = Palette.PathBuilder;
        builder.Reset();
        SkiaPaths.AddPolygon(builder, vertices, close: true);
        using SKPath path = builder.Detach();
        SkiaDraw.DrawWorldPath(Canvas, _viewport, path, Palette.ScratchPath, PrepareFill(color));
    }

    private SKPaint PrepareFill(SKColor color)
    {
        Palette.Fill.Color = color.WithAlpha((byte)Math.Min((int)color.Alpha, Palette.FillAlpha));
        return Palette.Fill;
    }

    private SKPaint PrepareStroke(SKColor color, float width, bool dashed)
    {
        SKPaint paint = dashed ? Palette.DashedStroke : Palette.Stroke;
        paint.Color = color;
        paint.StrokeWidth = width;
        return paint;
    }
}
