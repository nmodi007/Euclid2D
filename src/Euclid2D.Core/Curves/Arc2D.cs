using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable circular arc: the part of the circle with <see cref="Center"/> and
/// <see cref="Radius"/> swept from <see cref="StartAngle"/> through the signed
/// <see cref="SweepAngle"/>.
/// </summary>
/// <remarks>
/// <para>
/// Angles are radians measured counter-clockwise from +x (y-up). A positive
/// <see cref="SweepAngle"/> runs counter-clockwise, a negative one clockwise. The parameter
/// <c>t</c> maps linearly to the angle <c>StartAngle + t · SweepAngle</c>, so arcs move at
/// constant speed and their arc-length functions are exact. Sweeps beyond ±2π wrap around more
/// than once and are allowed.
/// </para>
/// <para>
/// A zero radius or zero sweep is valid and degenerates to a point. The public constructor
/// rejects negative radii. Use <see cref="TryWriteCubicBeziers"/> to convert the arc to cubic
/// Bézier control points for a <see cref="PathView2D"/>.
/// </para>
/// <para>
/// Equality is exact on the stored fields. The struct is 20 bytes, so methods take it by
/// <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Arc2D : ICurve2D
{
    // Each cubic approximates at most a quarter turn; the radial error is then below 2.7e-4 · r.
    private const float MaxSweepPerCubic = Math2D.HalfPi;

    /// <summary>The center of the arc's circle.</summary>
    public Point2D Center { get; }

    /// <summary>The radius. Non-negative for a valid arc.</summary>
    public float Radius { get; }

    /// <summary>The angle of the start point, in radians counter-clockwise from +x.</summary>
    public float StartAngle { get; }

    /// <summary>The signed angle swept from the start, in radians: positive counter-clockwise, negative clockwise.</summary>
    public float SweepAngle { get; }

    /// <summary>Creates an arc.</summary>
    /// <param name="center">The center of the circle. Must be finite.</param>
    /// <param name="radius">The radius. Must be finite and non-negative.</param>
    /// <param name="startAngle">The start angle in radians, counter-clockwise from +x. Must be finite.</param>
    /// <param name="sweepAngle">The signed sweep in radians (positive = counter-clockwise). Must be finite.</param>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> is negative.</exception>
    public Arc2D(Point2D center, float radius, float startAngle, float sweepAngle)
    {
        Math2D.ValidateFinite(center, nameof(center));
        Math2D.ValidateFinite(radius, nameof(radius));
        Math2D.ValidateFinite(startAngle, nameof(startAngle));
        Math2D.ValidateFinite(sweepAngle, nameof(sweepAngle));
        if (radius < 0f)
        {
            ThrowNegativeRadius(radius);
        }

        Center = center;
        Radius = radius;
        StartAngle = startAngle;
        SweepAngle = sweepAngle;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Arc2D(Point2D center, float radius, float startAngle, float sweepAngle, bool _)
    {
        Center = center;
        Radius = radius;
        StartAngle = startAngle;
        SweepAngle = sweepAngle;
    }

    /// <summary>
    /// Creates an arc without validation. Intended for internal code whose results are already
    /// known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Arc2D CreateUnchecked(Point2D center, float radius, float startAngle, float sweepAngle) =>
        new(center, radius, startAngle, sweepAngle, false);

    // ---- Properties ----

    /// <summary><see langword="true"/> if all fields are finite and the radius is non-negative.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center.IsValid && float.IsFinite(Radius) && Radius >= 0f
            && float.IsFinite(StartAngle) && float.IsFinite(SweepAngle);
    }

    /// <summary>The angle of the end point: <c>StartAngle + SweepAngle</c> (not wrapped).</summary>
    public float EndAngle
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => StartAngle + SweepAngle;
    }

    /// <summary>The circle the arc lies on.</summary>
    public Circle2D Circle
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Circle2D.CreateUnchecked(Center, Radius);
    }

    /// <summary>The start point (<c>t = 0</c>).</summary>
    public Point2D StartPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => PointOnCircle(StartAngle);
    }

    /// <summary>The end point (<c>t = 1</c>).</summary>
    public Point2D EndPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => PointOnCircle(EndAngle);
    }

    /// <summary>The exact arc length, <c>Radius · |SweepAngle|</c>.</summary>
    public float Length
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Radius * MathF.Abs(SweepAngle);
    }

    /// <summary>
    /// The tight axis-aligned bounds: the end points plus every axis extreme (angles 0, π/2, π,
    /// 3π/2) that the sweep passes through. A sweep of a full turn or more gives the circle's bounds.
    /// </summary>
    public Rectangle2D Bounds
    {
        get
        {
            if (MathF.Abs(SweepAngle) >= Math2D.Tau)
            {
                return Circle.Bounds;
            }

            Point2D start = StartPoint, end = EndPoint;
            float minX = MathF.Min(start.X, end.X), maxX = MathF.Max(start.X, end.X);
            float minY = MathF.Min(start.Y, end.Y), maxY = MathF.Max(start.Y, end.Y);

            // Measure each axis extreme's angle from the start in the direction of the sweep.
            float sweep = MathF.Abs(SweepAngle);
            float direction = SweepAngle >= 0f ? 1f : -1f;
            for (int k = 0; k < 4; k++)
            {
                float extreme = k * Math2D.HalfPi;
                if (Math2D.WrapAnglePositive(direction * (extreme - StartAngle)) <= sweep)
                {
                    switch (k)
                    {
                        case 0: maxX = Center.X + Radius; break;
                        case 1: maxY = Center.Y + Radius; break;
                        case 2: minX = Center.X - Radius; break;
                        default: minY = Center.Y - Radius; break;
                    }
                }
            }

            return Rectangle2D.CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
        }
    }

    // ---- Evaluation ----

    /// <summary>Returns the point at parameter <paramref name="t"/>, at angle <c>StartAngle + t · SweepAngle</c>.</summary>
    /// <param name="t">The curve parameter: 0 at the start, 1 at the end. Values outside [0, 1] continue around the circle. Must be finite.</param>
    /// <returns>The point on the arc's circle.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        return PointOnCircle(StartAngle + t * SweepAngle);
    }

    /// <summary>Returns the derivative <c>dP/dt = Radius · SweepAngle · (−sin θ, cos θ)</c>, whose length is the constant speed.</summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>The derivative.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D DerivativeAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        (float sin, float cos) = MathF.SinCos(StartAngle + t * SweepAngle);
        float speed = Radius * SweepAngle;
        return Vector2D.CreateUnchecked(-speed * sin, speed * cos);
    }

    /// <summary>
    /// Returns the unit direction of travel at <paramref name="t"/>: counter-clockwise around the
    /// circle for a positive sweep, clockwise for a negative one.
    /// </summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if the radius or sweep is zero.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D TangentAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        if (Radius == 0f || SweepAngle == 0f)
        {
            return Vector2D.Zero;
        }

        (float sin, float cos) = MathF.SinCos(StartAngle + t * SweepAngle);
        float sign = SweepAngle > 0f ? 1f : -1f;
        return Vector2D.CreateUnchecked(-sign * sin, sign * cos);
    }

    /// <summary>
    /// Returns the left unit normal at <paramref name="t"/>: the tangent rotated +π/2. It points
    /// toward the center for a counter-clockwise arc and away from it for a clockwise arc.
    /// </summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if the radius or sweep is zero.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D NormalAt(float t) => TangentAt(t).PerpendicularLeft();

    /// <summary>Returns the parameter at arc length <paramref name="distance"/> from the start (exact: <c>distance / Length</c>).</summary>
    /// <param name="distance">The distance along the arc. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>A parameter in [0, 1]; 0 for a zero-length arc.</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float ParameterAtLength(float distance)
    {
        Math2D.ValidateFinite(distance, nameof(distance));
        float length = Length;
        return length > 0f ? Math2D.Clamp01(distance / length) : 0f;
    }

    /// <summary>Returns the point at arc length <paramref name="distance"/> from the start.</summary>
    /// <param name="distance">The distance along the arc. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>The point on the arc.</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAtLength(float distance) => PointAt(ParameterAtLength(distance));

    // ---- Subdivision & transformation ----

    /// <summary>Splits the arc at <paramref name="t"/> into two arcs that together trace the same arc.</summary>
    /// <param name="t">The split parameter, in [0, 1].</param>
    /// <param name="first">The part from <c>t = 0</c> to <paramref name="t"/>.</param>
    /// <param name="second">The part from <paramref name="t"/> to <c>t = 1</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="t"/> is outside [0, 1] or NaN.</exception>
    public void Split(float t, out Arc2D first, out Arc2D second)
    {
        CubicBezier2D.ValidateUnitParameter(t);
        float firstSweep = t * SweepAngle;
        first = CreateUnchecked(Center, Radius, StartAngle, firstSweep);
        second = CreateUnchecked(Center, Radius, StartAngle + firstSweep, SweepAngle - firstSweep);
    }

    /// <summary>Returns the same arc traversed from its end to its start.</summary>
    /// <returns>The arc starting at <see cref="EndAngle"/> with the negated sweep.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Arc2D Reverse() => CreateUnchecked(Center, Radius, EndAngle, -SweepAngle);

    /// <summary>Returns this arc moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated arc.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Arc2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(Center + offset, Radius, StartAngle, SweepAngle);
    }

    // ---- Conversion to cubic Béziers ----

    /// <summary>
    /// Returns the number of control points <see cref="TryWriteCubicBeziers"/> writes for this
    /// arc: <c>3n + 1</c>, where <c>n</c> is the number of cubic segments (one per quarter turn,
    /// at least one).
    /// </summary>
    /// <returns>The exact number of control points needed.</returns>
    public int GetCubicBezierPointCount() => 3 * CubicSegmentCount() + 1;

    /// <summary>
    /// Writes cubic Bézier control points approximating the arc into
    /// <paramref name="destination"/>, in the <c>3n + 1</c> layout read by <see cref="PathView2D"/>.
    /// </summary>
    /// <remarks>
    /// Each segment spans at most a quarter turn and uses the standard handle length
    /// <c>(4/3)·tan(φ/4)·r</c>, which keeps the radial error below 2.7e-4 of the radius. End
    /// points lie exactly on the arc (up to float rounding) and tangents are continuous.
    /// </remarks>
    /// <param name="destination">The buffer to write to; size it with <see cref="GetCubicBezierPointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written; <see langword="false"/> if <paramref name="destination"/> is too small.</returns>
    public bool TryWriteCubicBeziers(Span<Point2D> destination, out int written)
    {
        int segments = CubicSegmentCount();
        int count = 3 * segments + 1;
        if (destination.Length < count)
        {
            written = 0;
            return false;
        }

        float step = SweepAngle / segments;
        float handle = 4f / 3f * MathF.Tan(step / 4f) * Radius;
        float angle = StartAngle;
        (float sin, float cos) = MathF.SinCos(angle);
        destination[0] = Point2D.CreateUnchecked(Center.X + Radius * cos, Center.Y + Radius * sin);

        for (int i = 0; i < segments; i++)
        {
            Point2D start = destination[3 * i];
            Vector2D startTangent = Vector2D.CreateUnchecked(-sin, cos);

            angle = StartAngle + (i + 1) * step;
            (sin, cos) = MathF.SinCos(angle);
            Point2D end = Point2D.CreateUnchecked(Center.X + Radius * cos, Center.Y + Radius * sin);
            Vector2D endTangent = Vector2D.CreateUnchecked(-sin, cos);

            destination[3 * i + 1] = start + startTangent * handle;
            destination[3 * i + 2] = end - endTangent * handle;
            destination[3 * i + 3] = end;
        }

        written = count;
        return true;
    }

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the centers are closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5) and the radius, start angle, and sweep each
    /// differ by less than it.
    /// </summary>
    /// <remarks>Compares stored fields: start angles that differ by 2π are not equal.</remarks>
    /// <param name="other">The arc to compare with.</param>
    /// <returns><see langword="true"/> if the arcs are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Arc2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if the centers are closer than <paramref name="tolerance"/>
    /// and the radius, start angle, and sweep each differ by less than it.
    /// </summary>
    /// <param name="other">The arc to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the arcs are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Arc2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in Arc2D other, float tolerance) =>
        Center.DistanceSquaredTo(other.Center) < tolerance * tolerance
        && MathF.Abs(Radius - other.Radius) < tolerance
        && MathF.Abs(StartAngle - other.StartAngle) < tolerance
        && MathF.Abs(SweepAngle - other.SweepAngle) < tolerance;

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the arc into its stored fields.</summary>
    /// <param name="center">The center.</param>
    /// <param name="radius">The radius.</param>
    /// <param name="startAngle">The start angle in radians.</param>
    /// <param name="sweepAngle">The signed sweep in radians.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D center, out float radius, out float startAngle, out float sweepAngle)
    {
        center = Center;
        radius = Radius;
        startAngle = StartAngle;
        sweepAngle = SweepAngle;
    }

    /// <summary>Returns <see langword="true"/> if all stored fields are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Arc2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The arc to compare with.</param>
    /// <returns><see langword="true"/> if the arcs are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Arc2D other) =>
        Center.Equals(other.Center) && Radius.Equals(other.Radius)
        && StartAngle.Equals(other.StartAngle) && SweepAngle.Equals(other.SweepAngle);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Arc2D)"/>.</summary>
    /// <returns>A hash code for this arc.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Center.X), Math2D.NormalizeForHash(Center.Y), Math2D.NormalizeForHash(Radius),
        Math2D.NormalizeForHash(StartAngle), Math2D.NormalizeForHash(SweepAngle));

    /// <summary>
    /// Returns the arc formatted as
    /// <c>Arc2D { Center = (x, y), Radius = r, StartAngle = a, SweepAngle = s }</c> using the
    /// invariant culture (angles in radians).
    /// </summary>
    /// <returns>A string representation of the arc.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "Arc2D {{ Center = {0}, Radius = {1}, StartAngle = {2}, SweepAngle = {3} }}",
        Center, Radius, StartAngle, SweepAngle);

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Point2D PointOnCircle(float angle)
    {
        (float sin, float cos) = MathF.SinCos(angle);
        return Point2D.CreateUnchecked(Center.X + Radius * cos, Center.Y + Radius * sin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int CubicSegmentCount() =>
        Math.Max(1, (int)MathF.Ceiling(MathF.Abs(SweepAngle) / MaxSweepPerCubic - 1e-4f));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeRadius(float radius) =>
        throw new ArgumentOutOfRangeException(nameof(radius), radius, "Radius must be non-negative.");
}
