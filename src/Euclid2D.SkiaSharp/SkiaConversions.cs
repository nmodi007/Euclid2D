using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp;

/// <summary>
/// Conversions between Euclid2D Core values and SkiaSharp's <see cref="SKPoint"/>,
/// <see cref="SKRect"/>, and <see cref="SKMatrix"/>, plus a zero-copy view of point spans.
/// </summary>
/// <remarks>
/// <para>
/// These conversions copy the components unchanged; they do <b>not</b> flip y. Euclid2D draws
/// with the canvas-transform approach (Option A in <c>docs/UNITY7-AND-SKIASHARP-INTEGRATION.md</c>):
/// <see cref="SkiaWorldScope"/> applies a y-up world transform to the <see cref="SKCanvas"/>, so
/// Core coordinates (y-up, counter-clockwise positive) are passed to SkiaSharp as they are.
/// </para>
/// <para>
/// To convert between world coordinates and screen pixels (y-down, origin at the top-left),
/// use <see cref="SkiaViewport.WorldToScreen(Point2D)"/> and
/// <see cref="SkiaViewport.ScreenToWorld(SKPoint)"/> instead.
/// </para>
/// <para>Both libraries use <see cref="float"/>, so every conversion is exact.</para>
/// </remarks>
public static class SkiaConversions
{
    /// <summary>
    /// Converts a point to an <see cref="SKPoint"/> with the same coordinates (no y-flip).
    /// </summary>
    /// <param name="point">The point, in y-up world coordinates.</param>
    /// <returns>An <see cref="SKPoint"/> with the same x and y.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SKPoint ToSKPoint(this Point2D point) => new SKPoint(point.X, point.Y);

    /// <summary>
    /// Converts a vector to an <see cref="SKPoint"/> with the same components (no y-flip).
    /// </summary>
    /// <remarks>SkiaSharp has no separate vector type; <see cref="SKPoint"/> is used for both.</remarks>
    /// <param name="vector">The vector, in y-up world units.</param>
    /// <returns>An <see cref="SKPoint"/> with the same x and y.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SKPoint ToSKPoint(this Vector2D vector) => new SKPoint(vector.X, vector.Y);

    /// <summary>
    /// Converts an <see cref="SKPoint"/> to a <see cref="Point2D"/> with the same coordinates
    /// (no y-flip).
    /// </summary>
    /// <param name="point">The SkiaSharp point. Both coordinates must be finite.</param>
    /// <returns>A point with the same x and y.</returns>
    /// <exception cref="System.ArgumentException">A coordinate is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Point2D ToPoint2D(this SKPoint point) => new Point2D(point.X, point.Y);

    /// <summary>
    /// Converts an <see cref="SKPoint"/> to a <see cref="Vector2D"/> with the same components
    /// (no y-flip).
    /// </summary>
    /// <param name="point">The SkiaSharp point, read as a displacement. Both components must be finite.</param>
    /// <returns>A vector with the same x and y.</returns>
    /// <exception cref="System.ArgumentException">A component is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2D ToVector2D(this SKPoint point) => new Vector2D(point.X, point.Y);

    /// <summary>
    /// Converts a rectangle to an <see cref="SKRect"/> with the same coordinates (no y-flip):
    /// <c>Left = Min.X</c>, <c>Top = Min.Y</c>, <c>Right = Max.X</c>, <c>Bottom = Max.Y</c>.
    /// </summary>
    /// <remarks>
    /// SkiaSharp's names assume a y-down canvas. Under the y-up world transform applied by
    /// <see cref="SkiaWorldScope"/>, the <c>Top</c> field holds the world's lower edge
    /// (<see cref="Rectangle2D.Min"/>.Y), which is drawn at the bottom of the screen, as intended.
    /// </remarks>
    /// <param name="rectangle">The rectangle, in y-up world coordinates.</param>
    /// <returns>An <see cref="SKRect"/> covering the same region.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SKRect ToSKRect(this in Rectangle2D rectangle) =>
        new SKRect(rectangle.Min.X, rectangle.Min.Y, rectangle.Max.X, rectangle.Max.Y);

    /// <summary>
    /// Converts an <see cref="SKRect"/> to a <see cref="Rectangle2D"/> with the same coordinates
    /// (no y-flip).
    /// </summary>
    /// <remarks>
    /// An <see cref="SKRect"/> may be unsorted (<c>Left &gt; Right</c> or <c>Top &gt; Bottom</c>);
    /// the corners are ordered with <see cref="Rectangle2D.FromCorners"/>.
    /// </remarks>
    /// <param name="rect">The SkiaSharp rectangle. All edges must be finite.</param>
    /// <returns>The rectangle spanned by (<c>Left</c>, <c>Top</c>) and (<c>Right</c>, <c>Bottom</c>).</returns>
    /// <exception cref="System.ArgumentException">An edge is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Rectangle2D ToRectangle2D(this SKRect rect) =>
        Rectangle2D.FromCorners(new Point2D(rect.Left, rect.Top), new Point2D(rect.Right, rect.Bottom));

    /// <summary>
    /// Converts an affine transform to an <see cref="SKMatrix"/>. Both use column vectors, so the
    /// elements are copied directly: <c>ScaleX = M11</c>, <c>SkewX = M12</c>, <c>TransX = M13</c>,
    /// <c>SkewY = M21</c>, <c>ScaleY = M22</c>, <c>TransY = M23</c>, and the perspective row is
    /// (0, 0, 1).
    /// </summary>
    /// <remarks>
    /// No y-flip is applied; the result is a world-space transform to be used inside a
    /// <see cref="SkiaWorldScope"/>, where positive rotation angles appear counter-clockwise.
    /// </remarks>
    /// <param name="matrix">The transform, in y-up world coordinates.</param>
    /// <returns>The equivalent <see cref="SKMatrix"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SKMatrix ToSKMatrix(this in Matrix2D matrix) => new SKMatrix(
        matrix.M11, matrix.M12, matrix.M13,
        matrix.M21, matrix.M22, matrix.M23,
        0f, 0f, 1f);

    /// <summary>
    /// Converts an affine <see cref="SKMatrix"/> to a <see cref="Matrix2D"/> by copying its
    /// elements (see <see cref="ToSKMatrix"/> for the mapping).
    /// </summary>
    /// <param name="matrix">The SkiaSharp matrix. Must be affine (perspective row exactly 0, 0, 1) with finite elements.</param>
    /// <returns>The equivalent <see cref="Matrix2D"/>.</returns>
    /// <exception cref="System.ArgumentException">The matrix has a perspective component, or an element is NaN or infinite.</exception>
    public static Matrix2D ToMatrix2D(this SKMatrix matrix)
    {
        if (matrix.Persp0 != 0f || matrix.Persp1 != 0f || matrix.Persp2 != 1f)
        {
            ThrowPerspective();
        }

        return new Matrix2D(
            matrix.ScaleX, matrix.SkewX, matrix.TransX,
            matrix.SkewY, matrix.ScaleY, matrix.TransY);
    }

    /// <summary>
    /// Reinterprets a span of points as <see cref="SKPoint"/>s without copying (no y-flip), for
    /// passing Core point buffers (for example <see cref="Tessellation2D"/> output) straight to
    /// SkiaSharp APIs such as <c>SKPathBuilder.AddPoly</c>.
    /// </summary>
    /// <remarks>
    /// Valid because both types are two sequential <see cref="float"/> fields (x, then y) with the
    /// same size; the returned span aliases <paramref name="points"/>. Allocates nothing.
    /// </remarks>
    /// <param name="points">The points, in y-up world coordinates.</param>
    /// <returns>The same memory viewed as <see cref="SKPoint"/>s.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlySpan<SKPoint> AsSKPoints(this ReadOnlySpan<Point2D> points) =>
        MemoryMarshal.Cast<Point2D, SKPoint>(points);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowPerspective() =>
        throw new System.ArgumentException(
            "Only affine matrices can be converted: the perspective row must be (0, 0, 1).", "matrix");
}
