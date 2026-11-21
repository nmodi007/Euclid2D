using System.Runtime.CompilerServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp
{
    /// <summary>
    /// Conversions between Euclid2D Core values and SkiaSharp's <see cref="SKPoint"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// These conversions copy the components unchanged; they do <b>not</b> flip y. Euclid2D draws
    /// with the canvas-transform approach (Option A in <c>docs/UNITY6-AND-SKIASHARP-INTEGRATION.md</c>):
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
    }
}
