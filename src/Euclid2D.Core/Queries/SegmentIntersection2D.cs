using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// The result of intersecting two line segments with
/// <see cref="Intersection2D.Intersect(in LineSegment2D, in LineSegment2D)"/>: nothing, a single
/// point, or a collinear overlap.
/// </summary>
/// <remarks>
/// <para>
/// For <see cref="SegmentIntersectionKind.Point"/>, <see cref="Start"/> and <see cref="End"/> are
/// the same point. For <see cref="SegmentIntersectionKind.Overlap"/>, they are the ends of the
/// shared sub-segment, ordered along the first segment's direction. For
/// <see cref="SegmentIntersectionKind.None"/>, both are <see cref="Point2D.Origin"/>.
/// </para>
/// <para>The struct is 20 bytes, so methods take it by <see langword="in"/>.</para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SegmentIntersection2D
{
    /// <summary>The start of the shared point set (the point itself for <see cref="SegmentIntersectionKind.Point"/>).</summary>
    public Point2D Start { get; }

    /// <summary>The end of the shared point set (equal to <see cref="Start"/> for <see cref="SegmentIntersectionKind.Point"/>).</summary>
    public Point2D End { get; }

    /// <summary>How the segments intersect.</summary>
    public SegmentIntersectionKind Kind { get; }

    // Results are only produced by Intersection2D, so there is no public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SegmentIntersection2D(SegmentIntersectionKind kind, Point2D start, Point2D end)
    {
        Kind = kind;
        Start = start;
        End = end;
    }

    /// <summary>The empty result.</summary>
    public static SegmentIntersection2D None
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => default;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SegmentIntersection2D CreatePoint(Point2D point) => new(SegmentIntersectionKind.Point, point, point);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SegmentIntersection2D CreateOverlap(Point2D start, Point2D end) => new(SegmentIntersectionKind.Overlap, start, end);

    /// <summary><see langword="true"/> unless <see cref="Kind"/> is <see cref="SegmentIntersectionKind.None"/>.</summary>
    public bool Intersects
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Kind != SegmentIntersectionKind.None;
    }

    /// <summary>The shared point set as a segment (zero length for a single point).</summary>
    /// <exception cref="InvalidOperationException"><see cref="Kind"/> is <see cref="SegmentIntersectionKind.None"/>.</exception>
    public LineSegment2D Segment
    {
        get
        {
            if (Kind == SegmentIntersectionKind.None)
            {
                ThrowNone();
            }

            return LineSegment2D.CreateUnchecked(Start, End);
        }
    }

    /// <summary>Returns <see langword="true"/> if the kinds and the end points are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The result to compare with.</param>
    /// <returns><see langword="true"/> if the results are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(SegmentIntersection2D other) =>
        Kind == other.Kind && Start.Equals(other.Start) && End.Equals(other.End);

    /// <summary>Returns a hash code consistent with <see cref="Equals(SegmentIntersection2D)"/>.</summary>
    /// <returns>A hash code for this result.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Kind, Math2D.NormalizeForHash(Start.X), Math2D.NormalizeForHash(Start.Y),
        Math2D.NormalizeForHash(End.X), Math2D.NormalizeForHash(End.Y));

    /// <summary>
    /// Returns the result formatted as <c>SegmentIntersection2D { Kind = k, Start = (x, y), End = (x, y) }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the result.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "SegmentIntersection2D {{ Kind = {0}, Start = {1}, End = {2} }}", Kind, Start, End);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNone() =>
        throw new InvalidOperationException("The segments do not intersect, so there is no shared segment.");
}
