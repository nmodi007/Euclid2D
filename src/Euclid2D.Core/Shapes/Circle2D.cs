using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable circle (disk), stored as its center and radius.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. Angles passed to
/// <see cref="PointAtAngle"/>, <see cref="TangentAtAngle"/>, and <see cref="NormalAtAngle"/> are
/// radians measured counter-clockwise from +x, so increasing the angle traces the circle
/// counter-clockwise (the positive winding).
/// </para>
/// <para>
/// The circle is a closed region: <see cref="Contains"/> includes the boundary. A radius of 0 is
/// valid and describes a single point. The public constructor rejects negative radii instead of
/// taking their absolute value.
/// </para>
/// <para>
/// Equality (<c>==</c>, <see cref="Equals(Circle2D)"/>, <see cref="GetHashCode"/>) is exact. Use
/// <see cref="ApproximatelyEquals(Circle2D)"/> to compare computed values. The struct is 12 bytes,
/// so it is passed by value.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Circle2D : IShape2D
{
    /// <summary>The center of the circle.</summary>
    public Point2D Center { get; }

    /// <summary>The radius, in length units. Never negative for a valid circle.</summary>
    public float Radius { get; }

    /// <summary>
    /// Creates the circle with the given <paramref name="center"/> and <paramref name="radius"/>.
    /// </summary>
    /// <param name="center">The center. Must be finite.</param>
    /// <param name="radius">The radius. Must be finite and non-negative; 0 gives a point circle.</param>
    /// <exception cref="ArgumentException"><paramref name="center"/> or <paramref name="radius"/> is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> is negative.</exception>
    public Circle2D(Point2D center, float radius)
    {
        Math2D.ValidateFinite(center, nameof(center));
        Math2D.ValidateFinite(radius, nameof(radius));
        if (radius < 0f)
        {
            ThrowNegativeRadius(radius);
        }

        Center = center;
        Radius = radius;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Circle2D(Point2D center, float radius, bool _)
    {
        Center = center;
        Radius = radius;
    }

    /// <summary>
    /// Creates a circle without validating it. Intended for internal code whose results are
    /// already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Circle2D CreateUnchecked(Point2D center, float radius) => new(center, radius, false);

    // ---- Properties ----

    /// <summary>
    /// <see langword="true"/> if the center and radius are finite and the radius is non-negative.
    /// </summary>
    /// <remarks>Circles built with the public constructor are always valid.</remarks>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center.IsValid && float.IsFinite(Radius) && Radius >= 0f;
    }

    /// <summary>The diameter, <c>2 · Radius</c>.</summary>
    public float Diameter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 2f * Radius;
    }

    /// <summary>The circumference, <c>2π · Radius</c>. Same as <see cref="Perimeter"/>.</summary>
    public float Circumference
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Math2D.Tau * Radius;
    }

    /// <summary>The perimeter (circumference), <c>2π · Radius</c>.</summary>
    public float Perimeter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Circumference;
    }

    /// <summary>The area, <c>π · Radius²</c>.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Math2D.Pi * Radius * Radius;
    }

    /// <summary>The centroid, which for a circle is its <see cref="Center"/>.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center;
    }

    /// <summary>The axis-aligned square that tightly contains the circle.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            var extent = Vector2D.CreateUnchecked(Radius, Radius);
            return Rectangle2D.CreateUnchecked(Center - extent, Center + extent);
        }
    }

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the circle or on its
    /// boundary.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the distance from the center is at most <see cref="Radius"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Point2D point) => Center.DistanceSquaredTo(point) <= Radius * Radius;

    /// <summary>
    /// Returns the point of the disk nearest to <paramref name="point"/>: the point itself if it is
    /// inside, otherwise the point on the circle in the direction of <paramref name="point"/>.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the disk. For a zero-radius circle, the center.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D ClosestPoint(Point2D point)
    {
        Vector2D offset = point - Center;
        float distanceSquared = offset.MagnitudeSquared;
        if (distanceSquared <= Radius * Radius)
        {
            return point;
        }

        // distanceSquared > Radius² ≥ 0 here, so the division is safe.
        return Center + offset * (Radius / MathF.Sqrt(distanceSquared));
    }

    /// <summary>
    /// Returns <see langword="true"/> if the two disks share at least one point; circles that
    /// touch externally overlap.
    /// </summary>
    /// <param name="other">The other circle.</param>
    /// <returns><see langword="true"/> if the distance between the centers is at most the sum of the radii.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(Circle2D other)
    {
        float radiusSum = Radius + other.Radius;
        return Center.DistanceSquaredTo(other.Center) <= radiusSum * radiusSum;
    }

    // ---- Parametric evaluation ----

    /// <summary>
    /// Returns the point on the circle at <paramref name="radians"/>, measured counter-clockwise
    /// from +x.
    /// </summary>
    /// <param name="radians">The angle in radians, counter-clockwise from +x. Must be finite.</param>
    /// <returns><c>Center + Radius · (cos θ, sin θ)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAtAngle(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return Point2D.CreateUnchecked(Center.X + Radius * cos, Center.Y + Radius * sin);
    }

    /// <summary>
    /// Returns the unit tangent at <paramref name="radians"/>, pointing in the direction of
    /// increasing angle (counter-clockwise travel around the circle).
    /// </summary>
    /// <remarks>
    /// Equal to <see cref="NormalAtAngle"/> rotated +π/2. Unit length regardless of
    /// <see cref="Radius"/>, including for a zero-radius circle.
    /// </remarks>
    /// <param name="radians">The angle in radians, counter-clockwise from +x. Must be finite.</param>
    /// <returns>The unit vector <c>(−sin θ, cos θ)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D TangentAtAngle(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return Vector2D.CreateUnchecked(-sin, cos);
    }

    /// <summary>
    /// Returns the outward unit normal at <paramref name="radians"/>.
    /// </summary>
    /// <remarks>Unit length regardless of <see cref="Radius"/>, including for a zero-radius circle.</remarks>
    /// <param name="radians">The angle in radians, counter-clockwise from +x. Must be finite.</param>
    /// <returns>The unit vector <c>(cos θ, sin θ)</c>, pointing away from the center.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D NormalAtAngle(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return Vector2D.CreateUnchecked(cos, sin);
    }

    // ---- Transformations ----

    /// <summary>
    /// Returns this circle moved by <paramref name="offset"/>.
    /// </summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated circle, with the same radius.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Circle2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(Center + offset, Radius);
    }

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the centers are closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5) and the radii differ by less than it.
    /// </summary>
    /// <param name="other">The circle to compare with.</param>
    /// <returns><see langword="true"/> if the circles are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(Circle2D other) =>
        Center.ApproximatelyEquals(other.Center) && MathF.Abs(Radius - other.Radius) < Math2D.DefaultTolerance;

    /// <summary>
    /// Returns <see langword="true"/> if the centers are closer than <paramref name="tolerance"/>
    /// and the radii differ by less than it.
    /// </summary>
    /// <param name="other">The circle to compare with.</param>
    /// <param name="tolerance">The maximum difference, in length units. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the circles are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(Circle2D other, float tolerance) =>
        Center.ApproximatelyEquals(other.Center, tolerance) && MathF.Abs(Radius - other.Radius) < tolerance;

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the circle into its center and radius.</summary>
    /// <param name="center">The center.</param>
    /// <param name="radius">The radius.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D center, out float radius)
    {
        center = Center;
        radius = Radius;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the centers and radii are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(Circle2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The circle to compare with.</param>
    /// <returns><see langword="true"/> if the circles are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Circle2D other) => Center.Equals(other.Center) && Radius.Equals(other.Radius);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Circle2D)"/>.</summary>
    /// <returns>A hash code for this circle.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Center.X), Math2D.NormalizeForHash(Center.Y), Math2D.NormalizeForHash(Radius));

    /// <summary>
    /// Returns the circle formatted as <c>Circle2D { Center = (x, y), Radius = r }</c> using the
    /// invariant culture.
    /// </summary>
    /// <returns>A string representation of the circle.</returns>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "Circle2D {{ Center = {0}, Radius = {1} }}", Center, Radius);

    // ---- Throw helpers ----

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeRadius(float radius) =>
        throw new ArgumentOutOfRangeException(nameof(radius), radius, "Radius must be non-negative.");
}
