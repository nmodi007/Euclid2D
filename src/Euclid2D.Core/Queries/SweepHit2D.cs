using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// The result of a successful swept-collision test (continuous collision detection): when a
/// moving shape first touches a static one, where, and the contact normal.
/// </summary>
/// <remarks>
/// <para>
/// Produced by the <c>Intersection2D.Sweep</c> methods. <see cref="Time"/> is the fraction of the
/// displacement in [0, 1] at which contact begins: the moving shape's position at impact is its
/// start position plus <c>displacement · Time</c>. When the displacement is
/// <c>velocity · dt</c>, the time of impact in seconds is <c>Time · dt</c>.
/// </para>
/// <para>
/// <see cref="Normal"/> is a unit vector pointing from the static shape toward the moving one
/// (the static surface's normal at the contact), suitable for sliding responses such as removing
/// the velocity component along <c>−Normal</c>. <see cref="Point"/> lies on both shapes at the
/// time of impact.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions (y-up). The struct is 20 bytes, so methods take
/// it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SweepHit2D
{
    /// <summary>The contact point at the time of impact.</summary>
    public Point2D Point { get; }

    /// <summary>The unit contact normal, pointing from the static shape toward the moving shape.</summary>
    public Vector2D Normal { get; }

    /// <summary>The fraction of the displacement, in [0, 1], at which contact begins; 0 if the shapes already overlap.</summary>
    public float Time { get; }

    /// <summary>Creates a sweep hit.</summary>
    /// <param name="point">The contact point. Must be finite.</param>
    /// <param name="normal">The contact normal. Must be finite and unit length.</param>
    /// <param name="time">The fraction of the displacement at impact. Must be in [0, 1].</param>
    /// <exception cref="ArgumentException"><paramref name="point"/> or <paramref name="normal"/> is not finite, or <paramref name="normal"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="time"/> is outside [0, 1] or NaN.</exception>
    public SweepHit2D(Point2D point, Vector2D normal, float time)
    {
        Math2D.ValidateFinite(point, nameof(point));
        Math2D.ValidateUnitLength(normal, nameof(normal));
        if (!(time >= 0f && time <= 1f))
        {
            ThrowTime(time);
        }

        Point = point;
        Normal = normal;
        Time = time;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SweepHit2D(Point2D point, Vector2D normal, float time, bool _)
    {
        Point = point;
        Normal = normal;
        Time = time;
    }

    /// <summary>Creates a hit without validation, for query code whose results are known to be valid.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SweepHit2D CreateUnchecked(Point2D point, Vector2D normal, float time) => new(point, normal, time, false);

    /// <summary><see langword="true"/> if all fields are finite, the normal is unit length, and the time is in [0, 1].</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Point.IsValid && Normal.IsValid && Normal.IsNormalized && Time >= 0f && Time <= 1f;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the points are closer than <see cref="Math2D.DefaultTolerance"/>
    /// (1e-5) and the normals and times each differ by less than it.
    /// </summary>
    /// <param name="other">The hit to compare with.</param>
    /// <returns><see langword="true"/> if the hits are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in SweepHit2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if the points are closer than <paramref name="tolerance"/> and
    /// the normals and times each differ by less than it.
    /// </summary>
    /// <param name="other">The hit to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the hits are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in SweepHit2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in SweepHit2D other, float tolerance) =>
        Point.DistanceSquaredTo(other.Point) < tolerance * tolerance
        && (Normal - other.Normal).MagnitudeSquared < tolerance * tolerance
        && MathF.Abs(Time - other.Time) < tolerance;

    /// <summary>Deconstructs the hit.</summary>
    /// <param name="point">The contact point.</param>
    /// <param name="normal">The contact normal.</param>
    /// <param name="time">The fraction of the displacement at impact.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D point, out Vector2D normal, out float time)
    {
        point = Point;
        normal = Normal;
        time = Time;
    }

    /// <summary>Returns <see langword="true"/> if all fields are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in SweepHit2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The hit to compare with.</param>
    /// <returns><see langword="true"/> if the hits are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(SweepHit2D other) => Point.Equals(other.Point) && Normal.Equals(other.Normal) && Time.Equals(other.Time);

    /// <summary>Returns a hash code consistent with <see cref="Equals(SweepHit2D)"/>.</summary>
    /// <returns>A hash code for this hit.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Point.X), Math2D.NormalizeForHash(Point.Y),
        Math2D.NormalizeForHash(Normal.X), Math2D.NormalizeForHash(Normal.Y),
        Math2D.NormalizeForHash(Time));

    /// <summary>
    /// Returns the hit formatted as <c>SweepHit2D { Point = (x, y), Normal = &lt;x, y&gt;, Time = t }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the hit.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "SweepHit2D {{ Point = {0}, Normal = {1}, Time = {2} }}", Point, Normal, Time);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowTime(float time) =>
        throw new ArgumentOutOfRangeException(nameof(time), time, "Time must be in [0, 1].");
}
