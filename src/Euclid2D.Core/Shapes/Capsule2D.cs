using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable capsule (stadium): every point within <see cref="Radius"/> of the segment from
/// <see cref="PointA"/> to <see cref="PointB"/>.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. A capsule is the shape
/// swept by a circle moving along a segment, which makes it the standard collider for 2D
/// characters and swept-circle tests.
/// </para>
/// <para>
/// The capsule is a closed region. Coincident end points are allowed and give a circle; a radius
/// of 0 gives a segment. The public constructor rejects negative radii.
/// </para>
/// <para>
/// Equality is exact and order-sensitive in the end points. Use
/// <see cref="ApproximatelyEquals(in Capsule2D)"/> for computed values. The struct is 20 bytes,
/// so methods take it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Capsule2D : IShape2D
{
    /// <summary>The first end point of the core segment (the center of one end cap).</summary>
    public Point2D PointA { get; }

    /// <summary>The second end point of the core segment (the center of the other end cap).</summary>
    public Point2D PointB { get; }

    /// <summary>The radius around the core segment. Non-negative for a valid capsule.</summary>
    public float Radius { get; }

    /// <summary>
    /// Creates the capsule of the given <paramref name="radius"/> around the segment from
    /// <paramref name="pointA"/> to <paramref name="pointB"/>.
    /// </summary>
    /// <param name="pointA">The first end point. Must be finite.</param>
    /// <param name="pointB">The second end point. Must be finite. May equal <paramref name="pointA"/> (a circle).</param>
    /// <param name="radius">The radius. Must be finite and non-negative.</param>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> is negative.</exception>
    public Capsule2D(Point2D pointA, Point2D pointB, float radius)
    {
        Math2D.ValidateFinite(pointA, nameof(pointA));
        Math2D.ValidateFinite(pointB, nameof(pointB));
        Math2D.ValidateFinite(radius, nameof(radius));
        if (radius < 0f)
        {
            ThrowNegativeRadius(radius);
        }

        PointA = pointA;
        PointB = pointB;
        Radius = radius;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Capsule2D(Point2D pointA, Point2D pointB, float radius, bool _)
    {
        PointA = pointA;
        PointB = pointB;
        Radius = radius;
    }

    /// <summary>
    /// Creates a capsule without validation. Intended for internal code whose results are
    /// already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Capsule2D CreateUnchecked(Point2D pointA, Point2D pointB, float radius) =>
        new(pointA, pointB, radius, false);

    // ---- Properties ----

    /// <summary><see langword="true"/> if all fields are finite and the radius is non-negative.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => PointA.IsValid && PointB.IsValid && float.IsFinite(Radius) && Radius >= 0f;
    }

    /// <summary>The core segment from <see cref="PointA"/> to <see cref="PointB"/>.</summary>
    public LineSegment2D Segment
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LineSegment2D.CreateUnchecked(PointA, PointB);
    }

    /// <summary>The length of the core segment (the distance between the cap centers).</summary>
    public float SegmentLength
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => PointA.DistanceTo(PointB);
    }

    /// <summary>The area: the central rectangle plus the two half-disk caps, <c>2r·L + πr²</c>.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Radius * (2f * SegmentLength + Math2D.Pi * Radius);
    }

    /// <summary>The perimeter: two straight sides plus one full circle, <c>2L + 2πr</c>.</summary>
    public float Perimeter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 2f * SegmentLength + Math2D.Tau * Radius;
    }

    /// <summary>The centroid: the midpoint of the core segment.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Point2D.Midpoint(PointA, PointB);
    }

    /// <summary>The smallest axis-aligned rectangle containing the capsule: the segment's bounds expanded by the radius.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            var extent = Vector2D.CreateUnchecked(Radius, Radius);
            return Rectangle2D.CreateUnchecked(
                Point2D.CreateUnchecked(MathF.Min(PointA.X, PointB.X), MathF.Min(PointA.Y, PointB.Y)) - extent,
                Point2D.CreateUnchecked(MathF.Max(PointA.X, PointB.X), MathF.Max(PointA.Y, PointB.Y)) + extent);
        }
    }

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the capsule or on its
    /// boundary.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the distance from the point to the core segment is at most <see cref="Radius"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Point2D point) => Segment.DistanceSquaredTo(point) <= Radius * Radius;

    /// <summary>
    /// Returns the point of the capsule nearest to <paramref name="point"/>: the point itself if it
    /// is inside, otherwise the boundary point in the direction away from the core segment.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the capsule.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D ClosestPoint(Point2D point)
    {
        Point2D core = Segment.ClosestPoint(point);
        Vector2D offset = point - core;
        float distanceSquared = offset.MagnitudeSquared;
        if (distanceSquared <= Radius * Radius)
        {
            return point;
        }

        // distanceSquared > Radius² ≥ 0 here, so the division is safe.
        return core + offset * (Radius / MathF.Sqrt(distanceSquared));
    }

    // ---- Transformations ----

    /// <summary>Returns this capsule moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated capsule.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Capsule2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(PointA + offset, PointB + offset, Radius);
    }

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the end points are each closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5) and the radii differ by less than it.
    /// </summary>
    /// <remarks>Order-sensitive in the end points.</remarks>
    /// <param name="other">The capsule to compare with.</param>
    /// <returns><see langword="true"/> if the capsules are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Capsule2D other) =>
        PointA.ApproximatelyEquals(other.PointA) && PointB.ApproximatelyEquals(other.PointB)
        && MathF.Abs(Radius - other.Radius) < Math2D.DefaultTolerance;

    /// <summary>
    /// Returns <see langword="true"/> if the end points are each closer than
    /// <paramref name="tolerance"/> and the radii differ by less than it.
    /// </summary>
    /// <remarks>Order-sensitive in the end points.</remarks>
    /// <param name="other">The capsule to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the capsules are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Capsule2D other, float tolerance) =>
        PointA.ApproximatelyEquals(other.PointA, tolerance) && PointB.ApproximatelyEquals(other.PointB, tolerance)
        && MathF.Abs(Radius - other.Radius) < tolerance;

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the capsule into its fields.</summary>
    /// <param name="pointA">The first end point.</param>
    /// <param name="pointB">The second end point.</param>
    /// <param name="radius">The radius.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D pointA, out Point2D pointB, out float radius)
    {
        pointA = PointA;
        pointB = PointB;
        radius = Radius;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the end points and radii are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact, order-sensitive comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Capsule2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The capsule to compare with.</param>
    /// <returns><see langword="true"/> if the capsules are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Capsule2D other) =>
        PointA.Equals(other.PointA) && PointB.Equals(other.PointB) && Radius.Equals(other.Radius);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Capsule2D)"/>.</summary>
    /// <returns>A hash code for this capsule.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(PointA.X), Math2D.NormalizeForHash(PointA.Y),
        Math2D.NormalizeForHash(PointB.X), Math2D.NormalizeForHash(PointB.Y),
        Math2D.NormalizeForHash(Radius));

    /// <summary>
    /// Returns the capsule formatted as
    /// <c>Capsule2D { PointA = (x, y), PointB = (x, y), Radius = r }</c> using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the capsule.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "Capsule2D {{ PointA = {0}, PointB = {1}, Radius = {2} }}", PointA, PointB, Radius);

    // ---- Throw helpers ----

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeRadius(float radius) =>
        throw new ArgumentOutOfRangeException(nameof(radius), radius, "Radius must be non-negative.");
}
