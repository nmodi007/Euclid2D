using System.Runtime.CompilerServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp;

// Shapes, arcs, polylines, and world-space paths. Every helper draws in a local y-up frame whose
// unit is one pixel, anchored at the shape, so stroke widths stay in pixels at any zoom and the
// caller's paint is never modified. Shapes entirely outside the visible area (plus the stroke
// width) are skipped without touching the canvas.
public static partial class SkiaDraw
{
    /// <summary>Draws an axis-aligned rectangle.</summary>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="rectangle">The rectangle, in y-up world coordinates. Must be valid.</param>
    /// <param name="paint">The paint: <see cref="SKPaintStyle.Fill"/>, <see cref="SKPaintStyle.Stroke"/> (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="rectangle"/> is not valid.</exception>
    public static void DrawRectangle(SKCanvas canvas, in SkiaViewport viewport, in Rectangle2D rectangle, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!rectangle.IsValid)
        {
            ThrowInvalid(nameof(rectangle));
        }

        if (!viewport.IsVisible(rectangle, ClipMarginPixels(paint)))
        {
            return;
        }

        float s = viewport.PixelsPerUnit;
        float halfWidth = 0.5f * rectangle.Width * s;
        float halfHeight = 0.5f * rectangle.Height * s;
        int restoreCount = PushPixelFrame(canvas, rectangle.Center, s);
        canvas.DrawRect(-halfWidth, -halfHeight, 2f * halfWidth, 2f * halfHeight, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>Draws an oriented (rotated) rectangle.</summary>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="rectangle">The rectangle, in y-up world coordinates; its rotation is counter-clockwise. Must be valid.</param>
    /// <param name="paint">The paint: fill, stroke (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="rectangle"/> is not valid.</exception>
    public static void DrawOrientedRectangle(SKCanvas canvas, in SkiaViewport viewport, in OrientedRectangle2D rectangle, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!rectangle.IsValid)
        {
            ThrowInvalid(nameof(rectangle));
        }

        if (!viewport.IsVisible(rectangle.Bounds, ClipMarginPixels(paint)))
        {
            return;
        }

        float s = viewport.PixelsPerUnit;
        float halfWidth = rectangle.HalfExtents.X * s;
        float halfHeight = rectangle.HalfExtents.Y * s;
        int restoreCount = PushPixelFrame(canvas, rectangle.Center, s);
        canvas.RotateRadians(rectangle.Rotation);   // counter-clockwise in this y-up frame
        canvas.DrawRect(-halfWidth, -halfHeight, 2f * halfWidth, 2f * halfHeight, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>Draws a circle (disk or ring, depending on the paint style).</summary>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="circle">The circle, in world coordinates; its radius scales with zoom. Must be valid.</param>
    /// <param name="paint">The paint: fill, stroke (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="circle"/> is not valid.</exception>
    public static void DrawCircle(SKCanvas canvas, in SkiaViewport viewport, Circle2D circle, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!circle.IsValid)
        {
            ThrowInvalid(nameof(circle));
        }

        if (!viewport.IsVisible(circle.Bounds, ClipMarginPixels(paint)))
        {
            return;
        }

        int restoreCount = PushPixelFrame(canvas, circle.Center, viewport.PixelsPerUnit);
        canvas.DrawCircle(0f, 0f, circle.Radius * viewport.PixelsPerUnit, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>Draws an ellipse, rotated by its <see cref="Ellipse2D.Rotation"/> (counter-clockwise).</summary>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="ellipse">The ellipse, in world coordinates. Must be valid.</param>
    /// <param name="paint">The paint: fill, stroke (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="ellipse"/> is not valid.</exception>
    public static void DrawEllipse(SKCanvas canvas, in SkiaViewport viewport, in Ellipse2D ellipse, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!ellipse.IsValid)
        {
            ThrowInvalid(nameof(ellipse));
        }

        if (!viewport.IsVisible(ellipse.Bounds, ClipMarginPixels(paint)))
        {
            return;
        }

        float s = viewport.PixelsPerUnit;
        int restoreCount = PushPixelFrame(canvas, ellipse.Center, s);
        canvas.RotateRadians(ellipse.Rotation);
        canvas.DrawOval(0f, 0f, ellipse.RadiusX * s, ellipse.RadiusY * s, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>Draws a capsule (a rounded rectangle along its core segment).</summary>
    /// <remarks>A capsule with coincident end points draws as a circle; a zero radius draws its core segment (stroke only).</remarks>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="capsule">The capsule, in world coordinates. Must be valid.</param>
    /// <param name="paint">The paint: fill, stroke (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="capsule"/> is not valid.</exception>
    public static void DrawCapsule(SKCanvas canvas, in SkiaViewport viewport, in Capsule2D capsule, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!capsule.IsValid)
        {
            ThrowInvalid(nameof(capsule));
        }

        if (!viewport.IsVisible(capsule.Bounds, ClipMarginPixels(paint)))
        {
            return;
        }

        float s = viewport.PixelsPerUnit;
        Vector2D axis = capsule.PointB - capsule.PointA;
        float halfLength = 0.5f * axis.Magnitude * s + capsule.Radius * s;
        float radius = capsule.Radius * s;

        int restoreCount = PushPixelFrame(canvas, capsule.Centroid, s);
        if (!axis.IsNearlyZero)
        {
            canvas.RotateRadians(axis.Angle);
        }

        canvas.DrawRoundRect(-halfLength, -radius, 2f * halfLength, 2f * radius, radius, radius, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>
    /// Draws a circular arc from its start angle through its signed sweep (positive is
    /// counter-clockwise in the y-up world).
    /// </summary>
    /// <remarks>
    /// Radians are converted to SkiaSharp's degrees. Because the canvas is y-up (Option A), the
    /// direction needs no change: positive sweeps appear counter-clockwise on screen. A sweep of a
    /// full turn or more draws the whole circle. With a fill paint, SkiaSharp fills the region
    /// between the arc and its chord.
    /// </remarks>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="arc">The arc, in world coordinates. Must be valid.</param>
    /// <param name="paint">The paint, normally a stroke (width in pixels).</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> or <paramref name="arc"/> is not valid.</exception>
    public static void DrawArc(SKCanvas canvas, in SkiaViewport viewport, in Arc2D arc, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (!arc.IsValid)
        {
            ThrowInvalid(nameof(arc));
        }

        if (!viewport.IsVisible(arc.Bounds, ClipMarginPixels(paint)))
        {
            return;
        }

        float r = arc.Radius * viewport.PixelsPerUnit;
        float sweepDegrees = Math2D.RadiansToDegrees(arc.SweepAngle);
        sweepDegrees = Math2D.Clamp(sweepDegrees, -360f, 360f);

        int restoreCount = PushPixelFrame(canvas, arc.Center, viewport.PixelsPerUnit);
        canvas.DrawArc(new SKRect(-r, -r, r, r), Math2D.RadiansToDegrees(arc.StartAngle), sweepDegrees, false, paint);
        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>
    /// Strokes a polyline through <paramref name="points"/>, optionally closing it, as one line
    /// per edge. Allocation-free, so suitable for per-frame <see cref="Tessellation2D"/> output.
    /// </summary>
    /// <remarks>
    /// Each edge is a separate line, so edges are joined by their caps rather than by a stroke
    /// join: use <see cref="SKStrokeCap.Round"/> for smooth corners on wide strokes. For true
    /// joins or fills, build a path with <see cref="SkiaPaths"/> and draw it with
    /// <see cref="DrawWorldPath"/>. Fewer than two points draw nothing.
    /// </remarks>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="points">The vertices, in y-up world coordinates. All must be finite.</param>
    /// <param name="closed"><see langword="true"/> to also draw the edge from the last point back to the first.</param>
    /// <param name="paint">The stroke paint; width in pixels.</param>
    /// <exception cref="ArgumentNullException"><paramref name="canvas"/> or <paramref name="paint"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> is not valid, or a point is not finite.</exception>
    public static void DrawPolyline(SKCanvas canvas, in SkiaViewport viewport, ReadOnlySpan<Point2D> points, bool closed, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        foreach (Point2D p in points)
        {
            ValidatePoint(p, nameof(points));
        }

        if (points.Length < 2)
        {
            return;
        }

        float s = viewport.PixelsPerUnit;
        Point2D anchor = points[0];
        int restoreCount = PushPixelFrame(canvas, anchor, s);

        int edges = closed && points.Length > 2 ? points.Length : points.Length - 1;
        for (int i = 0; i < edges; i++)
        {
            Point2D a = points[i];
            Point2D b = points[i + 1 == points.Length ? 0 : i + 1];
            canvas.DrawLine((a.X - anchor.X) * s, (a.Y - anchor.Y) * s, (b.X - anchor.X) * s, (b.Y - anchor.Y) * s, paint);
        }

        canvas.RestoreToCount(restoreCount);
    }

    /// <summary>
    /// Draws a path given in world coordinates (for example, built with <see cref="SkiaPaths"/>),
    /// keeping stroke widths in pixels at any zoom.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The path is transformed into a pixel-unit copy in <paramref name="scratch"/>, a
    /// caller-owned path that is overwritten on every call; reusing it makes the call
    /// allocation-free. <paramref name="worldPath"/> is not modified, so a path built once can be
    /// drawn every frame at any zoom or pan.
    /// </para>
    /// <para>
    /// Paths entirely outside the visible area (plus the stroke width) are skipped. Fill rules and
    /// contour directions are preserved.
    /// </para>
    /// </remarks>
    /// <param name="canvas">The canvas, inside a <see cref="SkiaWorldScope"/> for <paramref name="viewport"/>.</param>
    /// <param name="viewport">The viewport the canvas transform was pushed for. Must be valid.</param>
    /// <param name="worldPath">The path, in y-up world coordinates. Not modified.</param>
    /// <param name="scratch">A caller-owned path reused as working storage. Must not be <paramref name="worldPath"/>.</param>
    /// <param name="paint">The paint: fill, stroke (width in pixels), or both.</param>
    /// <exception cref="ArgumentNullException">A canvas, path, or paint argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> is not valid, or <paramref name="scratch"/> is the same object as <paramref name="worldPath"/>.</exception>
    public static void DrawWorldPath(SKCanvas canvas, in SkiaViewport viewport, SKPath worldPath, SKPath scratch, SKPaint paint)
    {
        ValidateCommon(canvas, viewport, paint);
        if (worldPath is null)
        {
            ThrowNull(nameof(worldPath));
        }

        if (scratch is null)
        {
            ThrowNull(nameof(scratch));
        }

        if (ReferenceEquals(worldPath, scratch))
        {
            ThrowSamePath();
        }

        if (worldPath.IsEmpty)
        {
            return;
        }

        SKRect bounds = worldPath.Bounds;
        if (!(float.IsFinite(bounds.Left) && float.IsFinite(bounds.Top) && float.IsFinite(bounds.Right) && float.IsFinite(bounds.Bottom)))
        {
            return;
        }

        // SKRect's names assume y-down; in world coordinates Top holds the minimum y.
        Rectangle2D worldBounds = bounds.ToRectangle2D();
        if (!viewport.IsVisible(worldBounds, ClipMarginPixels(paint)))
        {
            return;
        }

        // Re-express the path in a pixel frame anchored at its center, so coordinates stay small.
        float s = viewport.PixelsPerUnit;
        Point2D anchor = worldBounds.Center;
        var toPixels = new SKMatrix(s, 0f, -anchor.X * s, 0f, s, -anchor.Y * s, 0f, 0f, 1f);
        worldPath.Transform(in toPixels, scratch);

        int restoreCount = PushPixelFrame(canvas, anchor, s);
        canvas.DrawPath(scratch, paint);
        canvas.RestoreToCount(restoreCount);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowSamePath() =>
        throw new ArgumentException("The scratch path must be a different object from the world path.", "scratch");
}
