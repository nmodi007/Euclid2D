using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// The result of a successful raycast: where the ray first meets a shape, how far along the ray
/// that is, and the surface normal there.
/// </summary>
/// <remarks>
/// <para>
/// Produced by the <c>Intersection2D.Raycast</c> methods. Because <see cref="Ray2D.Direction"/>
/// is unit length, <see cref="Distance"/> is both the ray parameter and the Euclidean distance
/// from the ray's origin.
/// </para>
/// <para>
/// <see cref="Normal"/> is a unit vector facing back toward the ray
/// (<c>Dot(Normal, ray.Direction) ≤ 0</c>): the outward surface normal for solid shapes, and the
/// side of a segment the ray came from. When the ray starts inside a shape, or runs along a
/// segment, the hit is reported at the first shared point with <c>Normal = −ray.Direction</c>.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions (y-up). The struct is 20 bytes, so methods take
/// it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct RaycastHit2D
{
    /// <summary>The hit point.</summary>
    public Point2D Point { get; }

    /// <summary>The unit surface normal at the hit, facing back toward the ray.</summary>
    public Vector2D Normal { get; }

    /// <summary>The non-negative distance from the ray's origin to <see cref="Point"/>.</summary>
    public float Distance { get; }

    /// <summary>Creates a raycast hit.</summary>
    /// <param name="point">The hit point. Must be finite.</param>
    /// <param name="normal">The surface normal. Must be finite and unit length.</param>
    /// <param name="distance">The distance along the ray. Must be finite and non-negative.</param>
    /// <exception cref="ArgumentException">An argument is not finite, or <paramref name="normal"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> is negative.</exception>
    public RaycastHit2D(Point2D point, Vector2D normal, float distance)
    {
        Math2D.ValidateFinite(point, nameof(point));
        Math2D.ValidateUnitLength(normal, nameof(normal));
        Math2D.ValidateFinite(distance, nameof(distance));
        if (distance < 0f)
        {
            ThrowNegativeDistance(distance);
        }

        Point = point;
        Normal = normal;
        Distance = distance;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private RaycastHit2D(Point2D point, Vector2D normal, float distance, bool _)
    {
        Point = point;
        Normal = normal;
        Distance = distance;
    }

    /// <summary>Creates a hit without validation, for query code whose results are known to be valid.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static RaycastHit2D CreateUnchecked(Point2D point, Vector2D normal, float distance) =>
        new(point, normal, distance, false);

    /// <summary><see langword="true"/> if all fields are finite, the distance is non-negative, and the normal is unit length.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Point.IsValid && Normal.IsValid && Normal.IsNormalized && float.IsFinite(Distance) && Distance >= 0f;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the points are closer than <see cref="Math2D.DefaultTolerance"/>
    /// (1e-5) and the normals and distances each differ by less than it.
    /// </summary>
    /// <param name="other">The hit to compare with.</param>
    /// <returns><see langword="true"/> if the hits are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in RaycastHit2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if the points are closer than <paramref name="tolerance"/> and
    /// the normals and distances each differ by less than it.
    /// </summary>
    /// <param name="other">The hit to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the hits are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in RaycastHit2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in RaycastHit2D other, float tolerance) =>
        Point.DistanceSquaredTo(other.Point) < tolerance * tolerance
        && (Normal - other.Normal).MagnitudeSquared < tolerance * tolerance
        && MathF.Abs(Distance - other.Distance) < tolerance;

    /// <summary>Deconstructs the hit.</summary>
    /// <param name="point">The hit point.</param>
    /// <param name="normal">The surface normal.</param>
    /// <param name="distance">The distance along the ray.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D point, out Vector2D normal, out float distance)
    {
        point = Point;
        normal = Normal;
        distance = Distance;
    }

    /// <summary>Returns <see langword="true"/> if all fields are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in RaycastHit2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The hit to compare with.</param>
    /// <returns><see langword="true"/> if the hits are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(RaycastHit2D other) =>
        Point.Equals(other.Point) && Normal.Equals(other.Normal) && Distance.Equals(other.Distance);

    /// <summary>Returns a hash code consistent with <see cref="Equals(RaycastHit2D)"/>.</summary>
    /// <returns>A hash code for this hit.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Point.X), Math2D.NormalizeForHash(Point.Y),
        Math2D.NormalizeForHash(Normal.X), Math2D.NormalizeForHash(Normal.Y),
        Math2D.NormalizeForHash(Distance));

    /// <summary>
    /// Returns the hit formatted as <c>RaycastHit2D { Point = (x, y), Normal = &lt;x, y&gt;, Distance = d }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the hit.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "RaycastHit2D {{ Point = {0}, Normal = {1}, Distance = {2} }}", Point, Normal, Distance);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeDistance(float distance) =>
        throw new ArgumentOutOfRangeException(nameof(distance), distance, "Distance must be non-negative.");
}
