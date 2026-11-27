using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Bitmap render checks for the shape, arc, polyline, and world-path helpers of
/// <see cref="SkiaDraw"/>. Antialiasing is off, so a pixel is inked exactly when its center is
/// inside the drawn shape. At zoom 10 on a 101-pixel canvas centered on the origin, the world point
/// (x, y) is the center of pixel (50 + 10x, 50 − 10y).
/// </summary>
public class SkiaShapeDrawTests
{
    private const int Size = 101;

    private static SkiaViewport Viewport(float pixelsPerUnit = 10f) => new(Size, Size, pixelsPerUnit, Point2D.Origin);

    private static SKBitmap RenderWorld(SkiaViewport viewport, Action<SKCanvas> draw) =>
        SkiaTestHelpers.Render(Size, Size, canvas =>
        {
            using (SkiaWorldScope.Push(canvas, viewport))
            {
                draw(canvas);
            }
        });

    // World point → pixel, at zoom 10.
    private static bool Inked(SKBitmap bitmap, float x, float y) =>
        SkiaTestHelpers.IsInked(bitmap, (int)MathF.Round(50f + 10f * x), (int)MathF.Round(50f - 10f * y));

    private static bool IsBlank(SKBitmap bitmap) => SkiaTestHelpers.CountInkedInRows(bitmap, 0, Size) == 0;

    // ---- Rectangles ----

    [Fact]
    public void DrawRectangle_FillCoversExactlyTheRectangle()
    {
        var viewport = Viewport();
        var rect = new Rectangle2D(new Point2D(-3f, -1f), new Point2D(2f, 1f));
        using SKPaint fill = SkiaTestHelpers.FillPaint();

        using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawRectangle(c, viewport, rect, fill));

        Assert.True(Inked(bitmap, 0f, 0f));
        Assert.True(Inked(bitmap, -2.9f, 0.9f));
        Assert.False(Inked(bitmap, 2.2f, 0f));
        Assert.False(Inked(bitmap, 0f, 1.2f));
    }

    [Fact]
    public void DrawRectangle_StrokeWidthIsInPixelsAtAnyZoom()
    {
        var rect = new Rectangle2D(new Point2D(-3f, -1f), new Point2D(3f, 1f));
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(3f);

        int Thickness(float zoom)
        {
            var viewport = Viewport(zoom);
            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawRectangle(c, viewport, rect, stroke));
            return SkiaTestHelpers.CountInkedInColumn(bitmap, 50);   // crosses the top and bottom edges
        }

        Assert.Equal(6, Thickness(10f));
        Assert.Equal(6, Thickness(5f));
    }

    [Fact]
    public void DrawOrientedRectangle_IsRotatedCounterClockwise()
    {
        var viewport = Viewport();
        var diamond = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f);
        var tilted = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(3f, 0.5f), 0.4f);
        using SKPaint fill = SkiaTestHelpers.FillPaint();

        using SKBitmap a = RenderWorld(viewport, c => SkiaDraw.DrawOrientedRectangle(c, viewport, diamond, fill));
        Assert.True(Inked(a, 1.3f, 0f));    // |x| + |y| < √2: inside the diamond
        Assert.False(Inked(a, 0.9f, 0.9f)); // inside the unrotated square, outside the diamond

        // A long bar rotated +0.4 rad rises to the right (y-up).
        using SKBitmap b = RenderWorld(viewport, c => SkiaDraw.DrawOrientedRectangle(c, viewport, tilted, fill));
        Assert.True(Inked(b, 2.5f * MathF.Cos(0.4f), 2.5f * MathF.Sin(0.4f)));
        Assert.False(Inked(b, 2.5f * MathF.Cos(0.4f), -2.5f * MathF.Sin(0.4f)));
    }

    // ---- Round shapes ----

    [Fact]
    public void DrawCircle_FillAndRing()
    {
        var viewport = Viewport();
        var circle = new Circle2D(new Point2D(1f, 0f), 2f);
        using SKPaint fill = SkiaTestHelpers.FillPaint();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);

        using SKBitmap disk = RenderWorld(viewport, c => SkiaDraw.DrawCircle(c, viewport, circle, fill));
        Assert.True(Inked(disk, 1f, 0f));
        Assert.True(Inked(disk, 2.8f, 0f));
        Assert.False(Inked(disk, 3.3f, 0f));

        using SKBitmap ring = RenderWorld(viewport, c => SkiaDraw.DrawCircle(c, viewport, circle, stroke));
        Assert.False(Inked(ring, 1f, 0f));
        Assert.True(Inked(ring, 3f, 0f));
        Assert.True(Inked(ring, 1f, 2f));
    }

    [Fact]
    public void DrawEllipse_RespectsRadiiAndRotation()
    {
        var viewport = Viewport();
        var upright = Ellipse2D.FromAngle(Point2D.Origin, 3f, 1f, MathF.PI / 2f);   // long axis along +y
        using SKPaint fill = SkiaTestHelpers.FillPaint();

        using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawEllipse(c, viewport, upright, fill));

        Assert.True(Inked(bitmap, 0f, 2.7f));
        Assert.False(Inked(bitmap, 2.7f, 0f));
        Assert.True(Inked(bitmap, 0.8f, 0f));
        Assert.False(Inked(bitmap, 0f, 3.3f));
    }

    [Fact]
    public void DrawCapsule_RoundedEndsAlongItsAxis()
    {
        var viewport = Viewport();
        var horizontal = new Capsule2D(new Point2D(-2f, 0f), new Point2D(2f, 0f), 1f);
        var vertical = new Capsule2D(new Point2D(0f, -2f), new Point2D(0f, 2f), 1f);
        using SKPaint fill = SkiaTestHelpers.FillPaint();

        using SKBitmap h = RenderWorld(viewport, c => SkiaDraw.DrawCapsule(c, viewport, horizontal, fill));
        Assert.True(Inked(h, 2.8f, 0f));     // tip of the right cap
        Assert.False(Inked(h, 2.8f, 0.9f));  // outside the rounded corner
        Assert.True(Inked(h, 0f, 0.9f));     // flat side
        Assert.False(Inked(h, 0f, 1.2f));

        using SKBitmap v = RenderWorld(viewport, c => SkiaDraw.DrawCapsule(c, viewport, vertical, fill));
        Assert.True(Inked(v, 0f, 2.8f));
        Assert.False(Inked(v, 2.8f, 0f));

        var dot = new Capsule2D(new Point2D(1f, 1f), new Point2D(1f, 1f), 1f);
        using SKBitmap d = RenderWorld(viewport, c => SkiaDraw.DrawCapsule(c, viewport, dot, fill));
        Assert.True(Inked(d, 1.8f, 1f));
        Assert.False(Inked(d, 1.8f, 1.8f));
    }

    // ---- Arcs & polylines ----

    [Fact]
    public void DrawArc_PositiveSweepIsCounterClockwise()
    {
        var viewport = Viewport();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(3f);

        using SKBitmap upper = RenderWorld(viewport, c => SkiaDraw.DrawArc(c, viewport, new Arc2D(Point2D.Origin, 3f, 0f, MathF.PI), stroke));
        Assert.True(Inked(upper, 0f, 3f));
        Assert.False(Inked(upper, 0f, -3f));

        using SKBitmap lower = RenderWorld(viewport, c => SkiaDraw.DrawArc(c, viewport, new Arc2D(Point2D.Origin, 3f, 0f, -MathF.PI), stroke));
        Assert.False(Inked(lower, 0f, 3f));
        Assert.True(Inked(lower, 0f, -3f));

        using SKBitmap full = RenderWorld(viewport, c => SkiaDraw.DrawArc(c, viewport, new Arc2D(Point2D.Origin, 3f, 1f, 20f), stroke));
        Assert.True(Inked(full, 0f, 3f) && Inked(full, 0f, -3f) && Inked(full, 3f, 0f) && Inked(full, -3f, 0f));
    }

    [Fact]
    public void DrawPolyline_OpenAndClosed()
    {
        var viewport = Viewport();
        Point2D[] triangle = [new(-3f, -3f), new(3f, -3f), new(0f, 3f)];
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(3f);

        using SKBitmap open = RenderWorld(viewport, c => SkiaDraw.DrawPolyline(c, viewport, triangle, false, stroke));
        Assert.True(Inked(open, 0f, -3f));     // first edge
        Assert.True(Inked(open, 1.5f, 0f));    // second edge
        Assert.False(Inked(open, -1.5f, 0f));  // closing edge absent

        using SKBitmap closed = RenderWorld(viewport, c => SkiaDraw.DrawPolyline(c, viewport, triangle, true, stroke));
        Assert.True(Inked(closed, -1.5f, 0f));

        using SKBitmap single = RenderWorld(viewport, c => SkiaDraw.DrawPolyline(c, viewport, triangle.AsSpan(0, 1), true, stroke));
        Assert.True(IsBlank(single));
    }

    [Fact]
    public void DrawPolyline_DrawsTessellationOutput()
    {
        var viewport = Viewport();
        var circle = new Circle2D(Point2D.Origin, 4f);
        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetCirclePointCount(circle, 0.01f)];
        Tessellation2D.TrySampleCircle(circle, 0.01f, points, out int written);
        Point2D[] outline = points[..written].ToArray();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);

        using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawPolyline(c, viewport, outline, true, stroke));

        Assert.True(Inked(bitmap, 4f, 0f) && Inked(bitmap, 0f, 4f) && Inked(bitmap, -4f, 0f) && Inked(bitmap, 0f, -4f));
        Assert.False(Inked(bitmap, 0f, 0f));
    }

    // ---- World paths ----

    [Fact]
    public void DrawWorldPath_FillsAndKeepsPixelStrokeWidth()
    {
        using var builder = new SKPathBuilder();
        SkiaPaths.AddCircle(builder, new Circle2D(Point2D.Origin, 2f));
        using SKPath path = builder.Detach();
        SKRect boundsBefore = path.Bounds;
        using var scratch = new SKPath();
        using SKPaint fill = SkiaTestHelpers.FillPaint();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(3f);

        var viewport = Viewport();
        using SKBitmap filled = RenderWorld(viewport, c => SkiaDraw.DrawWorldPath(c, viewport, path, scratch, fill));
        Assert.True(Inked(filled, 0f, 0f));
        Assert.False(Inked(filled, 2.3f, 0f));

        int RingThickness(float zoom)
        {
            var v = Viewport(zoom);
            using SKBitmap bitmap = RenderWorld(v, c => SkiaDraw.DrawWorldPath(c, v, path, scratch, stroke));
            return SkiaTestHelpers.CountInkedInRow(bitmap, 50);
        }

        Assert.Equal(6, RingThickness(10f));
        Assert.Equal(6, RingThickness(20f));
        Assert.Equal(boundsBefore, path.Bounds);   // the world path is not modified
    }

    [Fact]
    public void DrawWorldPath_EmptyPathAndSameScratch()
    {
        var viewport = Viewport();
        using var empty = new SKPath();
        using var scratch = new SKPath();
        using SKPaint fill = SkiaTestHelpers.FillPaint();

        using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawWorldPath(c, viewport, empty, scratch, fill));
        Assert.True(IsBlank(bitmap));

        using var canvasBitmap = SkiaTestHelpers.NewBitmap(4, 4);
        using var canvas = new SKCanvas(canvasBitmap);
        Assert.Equal("scratch", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawWorldPath(canvas, viewport, empty, empty, fill)).ParamName);
        Assert.Equal("worldPath", Assert.Throws<ArgumentNullException>(() => SkiaDraw.DrawWorldPath(canvas, viewport, null!, scratch, fill)).ParamName);
    }

    // ---- Culling, canvas state, validation, allocation ----

    [Fact]
    public void OffscreenShapes_DrawNothing()
    {
        var viewport = Viewport();
        using SKPaint fill = SkiaTestHelpers.FillPaint();
        var far = new Vector2D(100f, 100f);

        using SKBitmap bitmap = RenderWorld(viewport, c =>
        {
            SkiaDraw.DrawRectangle(c, viewport, new Rectangle2D(0f, 0f, 1f, 1f).Translate(far), fill);
            SkiaDraw.DrawCircle(c, viewport, new Circle2D(Point2D.Origin + far, 1f), fill);
            SkiaDraw.DrawEllipse(c, viewport, new Ellipse2D(Point2D.Origin + far, 2f, 1f, Vector2D.UnitX), fill);
            SkiaDraw.DrawCapsule(c, viewport, new Capsule2D(Point2D.Origin + far, new Point2D(101f, 100f), 1f), fill);
        });

        Assert.True(IsBlank(bitmap));
    }

    [Fact]
    public void Helpers_LeaveCanvasStateUnchanged()
    {
        var viewport = Viewport();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);
        using var builder = new SKPathBuilder();
        SkiaPaths.AddEllipse(builder, new Ellipse2D(Point2D.Origin, 2f, 1f, Vector2D.UnitX));
        using SKPath path = builder.Detach();
        using var scratch = new SKPath();
        using var bitmap = SkiaTestHelpers.NewBitmap(Size, Size);
        using var canvas = new SKCanvas(bitmap);

        using (SkiaWorldScope.Push(canvas, viewport))
        {
            SKMatrix matrix = canvas.TotalMatrix;
            int saveCount = canvas.SaveCount;
            DrawAll(canvas, viewport, stroke, path, scratch);
            Assert.Equal(saveCount, canvas.SaveCount);
            Assert.Equal(matrix, canvas.TotalMatrix);
        }
    }

    [Fact]
    public void Helpers_InvalidArguments_Throw()
    {
        var viewport = Viewport();
        using SKPaint paint = SkiaTestHelpers.StrokePaint(1f);
        using var bitmap = SkiaTestHelpers.NewBitmap(10, 10);
        using var canvas = new SKCanvas(bitmap);

        Assert.Equal("canvas", Assert.Throws<ArgumentNullException>(() => SkiaDraw.DrawCircle(null!, viewport, new Circle2D(Point2D.Origin, 1f), paint)).ParamName);
        Assert.Equal("paint", Assert.Throws<ArgumentNullException>(() => SkiaDraw.DrawCircle(canvas, viewport, new Circle2D(Point2D.Origin, 1f), null!)).ParamName);
        Assert.Equal("viewport", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawRectangle(canvas, default(SkiaViewport), default(Rectangle2D), paint)).ParamName);
        Assert.Equal("rectangle", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawOrientedRectangle(canvas, viewport, default(OrientedRectangle2D), paint)).ParamName);
        Assert.Equal("ellipse", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawEllipse(canvas, viewport, default(Ellipse2D), paint)).ParamName);
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawPolyline(canvas, viewport, [Point2D.Origin, bad], false, paint)).ParamName);
    }

    [Fact]
    public void Helpers_DoNotAllocate()
    {
        var viewport = Viewport();
        using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);
        using var builder = new SKPathBuilder();
        SkiaPaths.AddCircle(builder, new Circle2D(Point2D.Origin, 2f));
        using SKPath path = builder.Detach();
        using var scratch = new SKPath();
        using var bitmap = SkiaTestHelpers.NewBitmap(Size, Size);
        using var canvas = new SKCanvas(bitmap);

        DrawWithScope(canvas, viewport, stroke, path, scratch);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            DrawWithScope(canvas, viewport, stroke, path, scratch);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
    }

    private static void DrawWithScope(SKCanvas canvas, in SkiaViewport viewport, SKPaint paint, SKPath path, SKPath scratch)
    {
        using (SkiaWorldScope.Push(canvas, viewport))
        {
            DrawAll(canvas, viewport, paint, path, scratch);
        }
    }

    private static void DrawAll(SKCanvas canvas, in SkiaViewport viewport, SKPaint paint, SKPath path, SKPath scratch)
    {
        ReadOnlySpan<Point2D> polyline = [new(-3f, -3f), new(3f, -3f), new(0f, 3f)];
        SkiaDraw.DrawRectangle(canvas, viewport, new Rectangle2D(-1f, -1f, 2f, 2f), paint);
        SkiaDraw.DrawOrientedRectangle(canvas, viewport, OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(2f, 1f), 0.3f), paint);
        SkiaDraw.DrawCircle(canvas, viewport, new Circle2D(Point2D.Origin, 2f), paint);
        SkiaDraw.DrawEllipse(canvas, viewport, new Ellipse2D(Point2D.Origin, 3f, 1f, Vector2D.UnitY), paint);
        SkiaDraw.DrawCapsule(canvas, viewport, new Capsule2D(new Point2D(-2f, 0f), new Point2D(2f, 1f), 0.5f), paint);
        SkiaDraw.DrawArc(canvas, viewport, new Arc2D(Point2D.Origin, 3f, 0.5f, 2f), paint);
        SkiaDraw.DrawPolyline(canvas, viewport, polyline, true, paint);
        SkiaDraw.DrawWorldPath(canvas, viewport, path, scratch, paint);
    }
}
