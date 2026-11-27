using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp;

/// <summary>
/// An immutable mapping between y-up world coordinates and y-down canvas pixels: the canvas
/// size, the zoom (pixels per world unit), and the pan (the world point shown at the canvas
/// center).
/// </summary>
/// <remarks>
/// <para>
/// World coordinates follow the Euclid2D conventions: y-up, angles counter-clockwise from +x.
/// Screen coordinates follow SkiaSharp: origin at the top-left of the canvas, +x right, +y down,
/// measured in pixels. The mapping is
/// </para>
/// <code>
/// screen.x = width  / 2 + (world.x − center.x) · pixelsPerUnit
/// screen.y = height / 2 − (world.y − center.y) · pixelsPerUnit
/// </code>
/// <para>
/// The y-flip happens here, once (Option A in <c>docs/UNITY7-AND-SKIASHARP-INTEGRATION.md</c>):
/// <see cref="SkiaWorldScope"/> applies <see cref="WorldToScreenMatrix"/> to an
/// <see cref="SKCanvas"/>, after which Core coordinates and counter-clockwise angles are passed
/// to SkiaSharp unchanged.
/// </para>
/// <para>
/// The struct is 20 bytes, so methods take it as an <see langword="in"/> parameter.
/// <c>default(SkiaViewport)</c> has a zero size and is not valid (see <see cref="IsValid"/>).
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SkiaViewport
{
    /// <summary>The canvas width in pixels. Always positive for a valid viewport.</summary>
    public float CanvasWidth { get; }

    /// <summary>The canvas height in pixels. Always positive for a valid viewport.</summary>
    public float CanvasHeight { get; }

    /// <summary>
    /// The zoom: how many canvas pixels one world unit spans. Always positive for a valid viewport.
    /// </summary>
    public float PixelsPerUnit { get; }

    /// <summary>The pan: the world point (y-up) drawn at the center of the canvas.</summary>
    public Point2D Center { get; }

    /// <summary>
    /// Creates a viewport.
    /// </summary>
    /// <param name="canvasWidth">The canvas width in pixels. Must be finite and positive.</param>
    /// <param name="canvasHeight">The canvas height in pixels. Must be finite and positive.</param>
    /// <param name="pixelsPerUnit">Canvas pixels per world unit (the zoom). Must be finite and positive.</param>
    /// <param name="center">The world point (y-up) to draw at the canvas center (the pan). Must be finite.</param>
    /// <exception cref="ArgumentException">An argument is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="canvasWidth"/>, <paramref name="canvasHeight"/>, or
    /// <paramref name="pixelsPerUnit"/> is zero or negative.
    /// </exception>
    public SkiaViewport(float canvasWidth, float canvasHeight, float pixelsPerUnit, Point2D center)
    {
        ValidatePositive(canvasWidth, nameof(canvasWidth));
        ValidatePositive(canvasHeight, nameof(canvasHeight));
        ValidatePositive(pixelsPerUnit, nameof(pixelsPerUnit));
        if (!center.IsValid)
        {
            ThrowNotFinite(nameof(center));
        }

        CanvasWidth = canvasWidth;
        CanvasHeight = canvasHeight;
        PixelsPerUnit = pixelsPerUnit;
        Center = center;
    }

    /// <summary>
    /// Creates a viewport that fits the world rectangle from <paramref name="min"/> to
    /// <paramref name="max"/> inside the canvas, centered, with uniform scale.
    /// </summary>
    /// <param name="canvasWidth">The canvas width in pixels. Must be finite and positive.</param>
    /// <param name="canvasHeight">The canvas height in pixels. Must be finite and positive.</param>
    /// <param name="min">The bottom-left (minimum x and y) world corner to show.</param>
    /// <param name="max">The top-right (maximum x and y) world corner to show. Must be strictly greater than <paramref name="min"/> on both axes.</param>
    /// <param name="paddingPixels">Empty margin to keep on every side, in pixels. Must be finite, non-negative, and leave room on both axes.</param>
    /// <returns>A viewport in which the whole rectangle is visible; the axis with more room shows extra world space.</returns>
    /// <exception cref="ArgumentException">An argument is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The canvas size is not positive, <paramref name="max"/> is not greater than
    /// <paramref name="min"/> on both axes, or the padding is negative or leaves no room.
    /// </exception>
    public static SkiaViewport FromWorldBounds(
        float canvasWidth, float canvasHeight, Point2D min, Point2D max, float paddingPixels = 0f)
    {
        ValidatePositive(canvasWidth, nameof(canvasWidth));
        ValidatePositive(canvasHeight, nameof(canvasHeight));
        if (!min.IsValid)
        {
            ThrowNotFinite(nameof(min));
        }

        if (!max.IsValid)
        {
            ThrowNotFinite(nameof(max));
        }

        if (!float.IsFinite(paddingPixels))
        {
            ThrowNotFinite(nameof(paddingPixels));
        }

        if (paddingPixels < 0f)
        {
            ThrowOutOfRange(nameof(paddingPixels), "Padding must not be negative.");
        }

        float worldWidth = max.X - min.X;
        float worldHeight = max.Y - min.Y;
        if (!(worldWidth > 0f && worldHeight > 0f))
        {
            ThrowOutOfRange(nameof(max), "Max must be strictly greater than min on both axes.");
        }

        float usableWidth = canvasWidth - 2f * paddingPixels;
        float usableHeight = canvasHeight - 2f * paddingPixels;
        if (!(usableWidth > 0f && usableHeight > 0f))
        {
            ThrowOutOfRange(nameof(paddingPixels), "Padding leaves no room on the canvas.");
        }

        float pixelsPerUnit = MathF.Min(usableWidth / worldWidth, usableHeight / worldHeight);
        return new SkiaViewport(canvasWidth, canvasHeight, pixelsPerUnit, Point2D.Midpoint(min, max));
    }

    /// <summary>
    /// Creates a viewport that fits the world rectangle <paramref name="bounds"/> into the canvas,
    /// keeping the aspect ratio (uniform zoom) and centering it, with optional padding in pixels.
    /// </summary>
    /// <param name="canvasWidth">The canvas width in pixels. Must be finite and positive.</param>
    /// <param name="canvasHeight">The canvas height in pixels. Must be finite and positive.</param>
    /// <param name="bounds">The world region to show (y-up). Must be valid and have positive width and height.</param>
    /// <param name="paddingPixels">Empty space to leave on every side, in pixels. Must be finite and non-negative.</param>
    /// <returns>A viewport in which all of <paramref name="bounds"/> is visible.</returns>
    /// <exception cref="ArgumentException">An argument is NaN or infinite, or <paramref name="bounds"/> is not valid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The canvas size is not positive, <paramref name="bounds"/> has zero width or height, or the
    /// padding is negative or leaves no room.
    /// </exception>
    public static SkiaViewport FromWorldBounds(float canvasWidth, float canvasHeight, in Rectangle2D bounds, float paddingPixels = 0f)
    {
        if (!bounds.IsValid)
        {
            ThrowInvalidArgument(nameof(bounds));
        }

        if (!(bounds.Width > 0f && bounds.Height > 0f))
        {
            ThrowOutOfRange(nameof(bounds), "Bounds must have positive width and height.");
        }

        return FromWorldBounds(canvasWidth, canvasHeight, bounds.Min, bounds.Max, paddingPixels);
    }

    /// <summary>
    /// <see langword="true"/> if every field is finite and the canvas size and zoom are positive.
    /// </summary>
    /// <remarks>Viewports built with the public constructor are always valid; <c>default</c> is not.</remarks>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => IsPositiveFinite(CanvasWidth) && IsPositiveFinite(CanvasHeight)
            && IsPositiveFinite(PixelsPerUnit) && Center.IsValid;
    }

    /// <summary>The size in world units of one canvas pixel (the reciprocal of <see cref="PixelsPerUnit"/>).</summary>
    public float UnitsPerPixel
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 1f / PixelsPerUnit;
    }

    /// <summary>
    /// The bottom-left (minimum x and y) world corner visible on the canvas. It maps to the
    /// canvas's bottom-left pixel corner (0, <see cref="CanvasHeight"/>).
    /// </summary>
    public Point2D VisibleMin
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new Point2D(
            Center.X - 0.5f * CanvasWidth / PixelsPerUnit,
            Center.Y - 0.5f * CanvasHeight / PixelsPerUnit);
    }

    /// <summary>
    /// The top-right (maximum x and y) world corner visible on the canvas. It maps to the
    /// canvas's top-right pixel corner (<see cref="CanvasWidth"/>, 0).
    /// </summary>
    public Point2D VisibleMax
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new Point2D(
            Center.X + 0.5f * CanvasWidth / PixelsPerUnit,
            Center.Y + 0.5f * CanvasHeight / PixelsPerUnit);
    }

    /// <summary>
    /// The world rectangle (y-up) visible on the canvas, from <see cref="VisibleMin"/> to
    /// <see cref="VisibleMax"/>.
    /// </summary>
    public Rectangle2D VisibleBounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new Rectangle2D(VisibleMin, VisibleMax);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the world rectangle <paramref name="bounds"/> overlaps the
    /// visible area expanded by <paramref name="marginPixels"/> on every side. Use it to skip
    /// drawing off-screen shapes (pass a shape's <c>Bounds</c> and its stroke width as the margin).
    /// </summary>
    /// <param name="bounds">The world-space bounds to test.</param>
    /// <param name="marginPixels">Extra margin in pixels (for example, stroke width and antialiasing). Must be finite and non-negative.</param>
    /// <returns><see langword="true"/> if any part of <paramref name="bounds"/> may be visible; touching counts.</returns>
    /// <exception cref="ArgumentException"><paramref name="marginPixels"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="marginPixels"/> is negative.</exception>
    public bool IsVisible(in Rectangle2D bounds, float marginPixels = 0f)
    {
        if (!float.IsFinite(marginPixels))
        {
            ThrowNotFinite(nameof(marginPixels));
        }

        if (marginPixels < 0f)
        {
            ThrowOutOfRange(nameof(marginPixels), "Margin must not be negative.");
        }

        float halfWidth = (0.5f * CanvasWidth + marginPixels) / PixelsPerUnit;
        float halfHeight = (0.5f * CanvasHeight + marginPixels) / PixelsPerUnit;
        return bounds.Min.X <= Center.X + halfWidth && bounds.Max.X >= Center.X - halfWidth
            && bounds.Min.Y <= Center.Y + halfHeight && bounds.Max.Y >= Center.Y - halfHeight;
    }

    /// <summary>
    /// The affine matrix that maps y-up world coordinates to y-down canvas pixels.
    /// </summary>
    /// <remarks>
    /// Its scale is (<see cref="PixelsPerUnit"/>, −<see cref="PixelsPerUnit"/>); the negative y
    /// scale is the y-flip. <see cref="SkiaWorldScope"/> applies this matrix to a canvas.
    /// </remarks>
    public SKMatrix WorldToScreenMatrix
    {
        get
        {
            float s = PixelsPerUnit;
            return new SKMatrix(
                s, 0f, TranslateX,
                0f, -s, TranslateY,
                0f, 0f, 1f);
        }
    }

    /// <summary>
    /// The affine matrix that maps y-down canvas pixels back to y-up world coordinates; the
    /// inverse of <see cref="WorldToScreenMatrix"/>.
    /// </summary>
    public SKMatrix ScreenToWorldMatrix
    {
        get
        {
            float inv = 1f / PixelsPerUnit;
            return new SKMatrix(
                inv, 0f, Center.X - 0.5f * CanvasWidth * inv,
                0f, -inv, Center.Y + 0.5f * CanvasHeight * inv,
                0f, 0f, 1f);
        }
    }

    /// <summary>The x translation of <see cref="WorldToScreenMatrix"/>, in pixels.</summary>
    internal float TranslateX
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 0.5f * CanvasWidth - Center.X * PixelsPerUnit;
    }

    /// <summary>The y translation of <see cref="WorldToScreenMatrix"/>, in pixels.</summary>
    internal float TranslateY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 0.5f * CanvasHeight + Center.Y * PixelsPerUnit;
    }

    /// <summary>
    /// Maps a y-up world point to y-down canvas pixel coordinates.
    /// </summary>
    /// <param name="world">The world point.</param>
    /// <returns>The pixel position, with the origin at the canvas's top-left and +y downward.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SKPoint WorldToScreen(Point2D world) => new SKPoint(
        0.5f * CanvasWidth + (world.X - Center.X) * PixelsPerUnit,
        0.5f * CanvasHeight - (world.Y - Center.Y) * PixelsPerUnit);

    /// <summary>
    /// Maps a y-up world displacement to a y-down pixel displacement (scaled by the zoom, y negated, no pan).
    /// </summary>
    /// <param name="world">The world displacement.</param>
    /// <returns>The displacement in pixels, with +y downward.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SKPoint WorldToScreen(Vector2D world) =>
        new SKPoint(world.X * PixelsPerUnit, -world.Y * PixelsPerUnit);

    /// <summary>
    /// Maps y-down canvas pixel coordinates (for example, a mouse position) to a y-up world point.
    /// </summary>
    /// <param name="screen">The pixel position, with the origin at the canvas's top-left and +y downward. Must be finite.</param>
    /// <returns>The world point under that pixel position.</returns>
    /// <exception cref="ArgumentException">A coordinate of <paramref name="screen"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D ScreenToWorld(SKPoint screen) => new Point2D(
        Center.X + (screen.X - 0.5f * CanvasWidth) / PixelsPerUnit,
        Center.Y - (screen.Y - 0.5f * CanvasHeight) / PixelsPerUnit);

    /// <summary>
    /// Maps a y-down pixel displacement (for example, a mouse drag) to a y-up world displacement.
    /// </summary>
    /// <param name="screen">The displacement in pixels, with +y downward. Must be finite.</param>
    /// <returns>The world displacement.</returns>
    /// <exception cref="ArgumentException">A component of <paramref name="screen"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D ScreenToWorldVector(SKPoint screen) =>
        new Vector2D(screen.X / PixelsPerUnit, -screen.Y / PixelsPerUnit);

    /// <summary>Returns a copy with a different zoom.</summary>
    /// <param name="pixelsPerUnit">The new canvas pixels per world unit. Must be finite and positive.</param>
    /// <returns>A viewport with the same canvas size and center.</returns>
    /// <exception cref="ArgumentException"><paramref name="pixelsPerUnit"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pixelsPerUnit"/> is zero or negative.</exception>
    public SkiaViewport WithPixelsPerUnit(float pixelsPerUnit) =>
        new SkiaViewport(CanvasWidth, CanvasHeight, pixelsPerUnit, Center);

    /// <summary>Returns a copy with a different pan.</summary>
    /// <param name="center">The world point (y-up) to draw at the canvas center. Must be finite.</param>
    /// <returns>A viewport with the same canvas size and zoom.</returns>
    /// <exception cref="ArgumentException"><paramref name="center"/> is not finite.</exception>
    public SkiaViewport WithCenter(Point2D center) =>
        new SkiaViewport(CanvasWidth, CanvasHeight, PixelsPerUnit, center);

    /// <summary>Returns a copy for a resized canvas, keeping the zoom and the world point at the center.</summary>
    /// <param name="canvasWidth">The new canvas width in pixels. Must be finite and positive.</param>
    /// <param name="canvasHeight">The new canvas height in pixels. Must be finite and positive.</param>
    /// <returns>A viewport with the same zoom and center.</returns>
    /// <exception cref="ArgumentException">A size is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A size is zero or negative.</exception>
    public SkiaViewport WithCanvasSize(float canvasWidth, float canvasHeight) =>
        new SkiaViewport(canvasWidth, canvasHeight, PixelsPerUnit, Center);

    /// <summary>
    /// Clips an infinite line to the visible world area, expanded on every side by
    /// <paramref name="marginPixels"/>.
    /// </summary>
    /// <param name="line">The line to clip.</param>
    /// <param name="marginPixels">Extra margin in pixels (for example, to cover stroke width and caps). Must be finite and non-negative.</param>
    /// <param name="clipped">
    /// When this method returns <see langword="true"/>, the visible part of the line as a
    /// segment running in the line's direction; otherwise <c>default</c>.
    /// </param>
    /// <returns><see langword="true"/> if any part of the line is inside the expanded visible area.</returns>
    /// <exception cref="ArgumentException"><paramref name="line"/> is not valid, or <paramref name="marginPixels"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="marginPixels"/> is negative.</exception>
    public bool TryClipToVisible(in Line2D line, float marginPixels, out LineSegment2D clipped)
    {
        if (!line.IsValid)
        {
            ThrowInvalidArgument(nameof(line));
        }

        return TryClip(line.Origin, line.Direction, float.NegativeInfinity, float.PositiveInfinity, marginPixels, out clipped);
    }

    /// <summary>
    /// Clips a ray to the visible world area, expanded on every side by <paramref name="marginPixels"/>.
    /// </summary>
    /// <param name="ray">The ray to clip.</param>
    /// <param name="marginPixels">Extra margin in pixels. Must be finite and non-negative.</param>
    /// <param name="clipped">
    /// When this method returns <see langword="true"/>, the visible part of the ray as a segment
    /// running in the ray's direction (starting at the ray's origin if the origin is visible);
    /// otherwise <c>default</c>.
    /// </param>
    /// <returns><see langword="true"/> if any part of the ray is inside the expanded visible area.</returns>
    /// <exception cref="ArgumentException"><paramref name="ray"/> is not valid, or <paramref name="marginPixels"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="marginPixels"/> is negative.</exception>
    public bool TryClipToVisible(in Ray2D ray, float marginPixels, out LineSegment2D clipped)
    {
        if (!ray.IsValid)
        {
            ThrowInvalidArgument(nameof(ray));
        }

        return TryClip(ray.Origin, ray.Direction, 0f, float.PositiveInfinity, marginPixels, out clipped);
    }

    /// <summary>
    /// Clips a segment to the visible world area, expanded on every side by <paramref name="marginPixels"/>.
    /// </summary>
    /// <param name="segment">The segment to clip. A degenerate (zero-length) segment is kept if its point is inside.</param>
    /// <param name="marginPixels">Extra margin in pixels. Must be finite and non-negative.</param>
    /// <param name="clipped">
    /// When this method returns <see langword="true"/>, the visible part of the segment, in the
    /// same order (start toward end); otherwise <c>default</c>.
    /// </param>
    /// <returns><see langword="true"/> if any part of the segment is inside the expanded visible area.</returns>
    /// <exception cref="ArgumentException"><paramref name="segment"/> is not valid, or <paramref name="marginPixels"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="marginPixels"/> is negative.</exception>
    public bool TryClipToVisible(in LineSegment2D segment, float marginPixels, out LineSegment2D clipped)
    {
        if (!segment.IsValid)
        {
            ThrowInvalidArgument(nameof(segment));
        }

        return TryClip(segment.Start, segment.Displacement, 0f, 1f, marginPixels, out clipped);
    }

    // Liang–Barsky clipping of origin + t·direction, t in [tMin, tMax], against the expanded
    // visible rectangle. The rectangle is closed, so a line touching an edge is kept.
    private bool TryClip(
        Point2D origin, Vector2D direction, float tMin, float tMax, float marginPixels, out LineSegment2D clipped)
    {
        if (!float.IsFinite(marginPixels))
        {
            ThrowNotFinite(nameof(marginPixels));
        }

        if (marginPixels < 0f)
        {
            ThrowOutOfRange(nameof(marginPixels), "Margin must not be negative.");
        }

        float halfWidth = (0.5f * CanvasWidth + marginPixels) / PixelsPerUnit;
        float halfHeight = (0.5f * CanvasHeight + marginPixels) / PixelsPerUnit;
        float minX = Center.X - halfWidth;
        float maxX = Center.X + halfWidth;
        float minY = Center.Y - halfHeight;
        float maxY = Center.Y + halfHeight;

        float t0 = tMin;
        float t1 = tMax;
        if (ClipEdge(-direction.X, origin.X - minX, ref t0, ref t1)
            && ClipEdge(direction.X, maxX - origin.X, ref t0, ref t1)
            && ClipEdge(-direction.Y, origin.Y - minY, ref t0, ref t1)
            && ClipEdge(direction.Y, maxY - origin.Y, ref t0, ref t1))
        {
            // A valid line or ray has a unit direction, so at least one edge test bounded t0 and t1.
            clipped = new LineSegment2D(origin + direction * t0, origin + direction * t1);
            return true;
        }

        clipped = default;
        return false;
    }

    // One Liang–Barsky edge test: the edge keeps points where p·t <= q.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool ClipEdge(float p, float q, ref float t0, ref float t1)
    {
        if (p == 0f)
        {
            // Parallel to this edge: inside only if the origin is inside it.
            return q >= 0f;
        }

        float r = q / p;
        if (p < 0f)
        {
            // Entering.
            if (r > t1)
            {
                return false;
            }

            if (r > t0)
            {
                t0 = r;
            }
        }
        else
        {
            // Leaving.
            if (r < t0)
            {
                return false;
            }

            if (r < t1)
            {
                t1 = r;
            }
        }

        return true;
    }

    /// <summary>
    /// Indicates whether this viewport has exactly the same fields as <paramref name="other"/>.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The viewport to compare with.</param>
    /// <returns><see langword="true"/> if every field is equal.</returns>
    public bool Equals(SkiaViewport other) =>
        CanvasWidth.Equals(other.CanvasWidth)
        && CanvasHeight.Equals(other.CanvasHeight)
        && PixelsPerUnit.Equals(other.PixelsPerUnit)
        && Center.Equals(other.Center);

    /// <summary>Returns a hash code consistent with <see cref="Equals(SkiaViewport)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(
        NormalizeForHash(CanvasWidth),
        NormalizeForHash(CanvasHeight),
        NormalizeForHash(PixelsPerUnit),
        Center);

    /// <summary>Returns a description using the invariant culture.</summary>
    /// <returns>A string such as <c>SkiaViewport(800 x 600 px, 50 px/unit, center (0, 0))</c>.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "SkiaViewport({0} x {1} px, {2} px/unit, center {3})",
        CanvasWidth,
        CanvasHeight,
        PixelsPerUnit,
        Center.ToString());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsPositiveFinite(float value) => value > 0f && float.IsFinite(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float NormalizeForHash(float value) =>
        value == 0f ? 0f : float.IsNaN(value) ? float.NaN : value;

    private static void ValidatePositive(float value, string paramName)
    {
        if (!float.IsFinite(value))
        {
            ThrowNotFinite(paramName);
        }

        if (value <= 0f)
        {
            ThrowOutOfRange(paramName, "Value must be positive.");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNotFinite(string paramName) =>
        throw new ArgumentException("Value must be finite (not NaN or infinity).", paramName);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowOutOfRange(string paramName, string message) =>
        throw new ArgumentOutOfRangeException(paramName, message);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalidArgument(string paramName) =>
        throw new ArgumentException("Value is not valid (see its IsValid property).", paramName);
}
