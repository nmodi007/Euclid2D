using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable, possibly rotated ellipse, stored as its center, the radii along its own axes,
/// and a unit x-axis.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. <see cref="RadiusX"/> is
/// measured along <see cref="AxisX"/> (equal to (cos θ, sin θ) for the rotation θ, in radians
/// counter-clockwise from +x) and <see cref="RadiusY"/> along <see cref="AxisY"/>, which is
/// <see cref="AxisX"/> rotated +π/2. See <c>docs/ARCHITECTURE.md</c> §5.6.
/// </para>
/// <para>
/// The ellipse is a closed region. Radii may be zero: one zero radius gives a segment, two give a
/// point. The public constructor validates and does not normalize: <see cref="AxisX"/> must be
/// unit length and the radii non-negative. Use <see cref="FromAngle"/> to build one from an angle.
/// <c>default(Ellipse2D)</c> has a zero axis and is not valid.
/// </para>
/// <para>
/// The parametric methods (<see cref="PointAtAngle"/>, <see cref="TangentAtAngle"/>,
/// <see cref="NormalAtAngle"/>) take the <b>parametric angle</b> (eccentric anomaly) t, giving
/// <c>Center + RadiusX·cos t·AxisX + RadiusY·sin t·AxisY</c>. Increasing t traces the ellipse
/// counter-clockwise. For a non-circular ellipse, t is not the polar angle of the point.
/// </para>
/// <para>
/// Equality is exact on the stored fields. Use <see cref="ApproximatelyEquals(in Ellipse2D)"/>
/// for computed values. The struct is 24 bytes, so methods take it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Ellipse2D : IShape2D
{
    // Iterations of the closest-point solver; each roughly squares the error, and three or four
    // already reach float precision.
    private const int ClosestPointIterations = 5;

    /// <summary>The center of the ellipse.</summary>
    public Point2D Center { get; }

    /// <summary>The radius along <see cref="AxisX"/>. Non-negative for a valid ellipse.</summary>
    public float RadiusX { get; }

    /// <summary>The radius along <see cref="AxisY"/>. Non-negative for a valid ellipse.</summary>
    public float RadiusY { get; }

    /// <summary>The unit-length local x-axis: (cos θ, sin θ) for the rotation θ.</summary>
    public Vector2D AxisX { get; }

    /// <summary>
    /// Creates an ellipse from its center, radii, and unit x-axis.
    /// </summary>
    /// <param name="center">The center. Must be finite.</param>
    /// <param name="radiusX">The radius along <paramref name="axisX"/>. Must be finite and non-negative.</param>
    /// <param name="radiusY">The radius along the perpendicular axis (<paramref name="axisX"/> rotated +π/2). Must be finite and non-negative.</param>
    /// <param name="axisX">The local x-axis. Must be finite and unit length.</param>
    /// <exception cref="ArgumentException">An argument is not finite, or <paramref name="axisX"/> is not unit length.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A radius is negative.</exception>
    public Ellipse2D(Point2D center, float radiusX, float radiusY, Vector2D axisX)
    {
        Math2D.ValidateFinite(center, nameof(center));
        ValidateRadius(radiusX, nameof(radiusX));
        ValidateRadius(radiusY, nameof(radiusY));
        Math2D.ValidateUnitLength(axisX, nameof(axisX));

        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
        AxisX = axisX;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Ellipse2D(Point2D center, float radiusX, float radiusY, Vector2D axisX, bool _)
    {
        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
        AxisX = axisX;
    }

    /// <summary>
    /// Creates an ellipse without validation. Intended for internal code whose results are
    /// already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Ellipse2D CreateUnchecked(Point2D center, float radiusX, float radiusY, Vector2D axisX) =>
        new(center, radiusX, radiusY, axisX, false);

    // ---- Factories ----

    /// <summary>
    /// Creates an ellipse rotated by <paramref name="radians"/>, measured counter-clockwise from +x.
    /// </summary>
    /// <param name="center">The center. Must be finite.</param>
    /// <param name="radiusX">The radius along the rotated x-axis. Must be finite and non-negative.</param>
    /// <param name="radiusY">The radius along the rotated y-axis. Must be finite and non-negative.</param>
    /// <param name="radians">The rotation in radians (positive = counter-clockwise). Must be finite.</param>
    /// <returns>The ellipse with <c>AxisX = (cos θ, sin θ)</c>.</returns>
    /// <exception cref="ArgumentException">An argument is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A radius is negative.</exception>
    public static Ellipse2D FromAngle(Point2D center, float radiusX, float radiusY, float radians)
    {
        Math2D.ValidateFinite(center, nameof(center));
        ValidateRadius(radiusX, nameof(radiusX));
        ValidateRadius(radiusY, nameof(radiusY));
        Math2D.ValidateFinite(radians, nameof(radians));

        (float sin, float cos) = MathF.SinCos(radians);
        return CreateUnchecked(center, radiusX, radiusY, Vector2D.CreateUnchecked(cos, sin));
    }

    /// <summary>Creates the unrotated ellipse equal to <paramref name="circle"/>.</summary>
    /// <param name="circle">The circle.</param>
    /// <returns>An ellipse with both radii equal to the circle's radius and <c>AxisX = +x</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Ellipse2D FromCircle(Circle2D circle) =>
        CreateUnchecked(circle.Center, circle.Radius, circle.Radius, Vector2D.UnitX);

    // ---- Properties ----

    /// <summary>
    /// <see langword="true"/> if all fields are finite, the radii are non-negative, and
    /// <see cref="AxisX"/> is unit length.
    /// </summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center.IsValid && float.IsFinite(RadiusX) && float.IsFinite(RadiusY)
            && RadiusX >= 0f && RadiusY >= 0f && AxisX.IsValid && AxisX.IsNormalized;
    }

    /// <summary>The unit local y-axis: <see cref="AxisX"/> rotated +π/2 (counter-clockwise).</summary>
    public Vector2D AxisY
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AxisX.PerpendicularLeft();
    }

    /// <summary>The rotation in radians, counter-clockwise from +x, in the range (−π, π].</summary>
    public float Rotation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AxisX.Angle;
    }

    /// <summary>The area, <c>π · RadiusX · RadiusY</c>.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Math2D.Pi * RadiusX * RadiusY;
    }

    /// <summary>
    /// The perimeter, using Ramanujan's second approximation
    /// <c>π (a + b) (1 + 3h / (10 + √(4 − 3h)))</c> with <c>h = ((a − b) / (a + b))²</c>.
    /// </summary>
    /// <remarks>
    /// Exact for circles and accurate to float precision for moderate eccentricities (radius ratio
    /// up to about 1:5). The worst case is a fully flattened ellipse (one radius zero), where it
    /// gives ≈ 3.9984·a instead of 4·a, a relative error of about 0.04%.
    /// </remarks>
    public float Perimeter
    {
        get
        {
            float sum = RadiusX + RadiusY;
            if (sum == 0f)
            {
                return 0f;
            }

            float ratio = (RadiusX - RadiusY) / sum;
            float h = ratio * ratio;
            return Math2D.Pi * sum * (1f + 3f * h / (10f + MathF.Sqrt(4f - 3f * h)));
        }
    }

    /// <summary>The centroid, which is the <see cref="Center"/>.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Center;
    }

    /// <summary>The smallest axis-aligned rectangle containing the ellipse.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            Vector2D axisY = AxisY;
            float ax = RadiusX * AxisX.X, ay = RadiusX * AxisX.Y;
            float bx = RadiusY * axisY.X, by = RadiusY * axisY.Y;
            var extent = Vector2D.CreateUnchecked(MathF.Sqrt(ax * ax + bx * bx), MathF.Sqrt(ay * ay + by * by));
            return Rectangle2D.CreateUnchecked(Center - extent, Center + extent);
        }
    }

    // ---- Local frame ----

    /// <summary>
    /// Converts a world point to the ellipse's local frame: coordinates along
    /// <see cref="AxisX"/> and <see cref="AxisY"/>, relative to <see cref="Center"/>.
    /// </summary>
    /// <param name="point">The world point.</param>
    /// <returns>The local coordinates as a vector from the center.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D ToLocal(Point2D point)
    {
        Vector2D offset = point - Center;
        return Vector2D.CreateUnchecked(Vector2D.Dot(offset, AxisX), Vector2D.Dot(offset, AxisY));
    }

    /// <summary>Converts local coordinates (see <see cref="ToLocal"/>) back to a world point.</summary>
    /// <param name="local">The coordinates along <see cref="AxisX"/> and <see cref="AxisY"/>, relative to the center.</param>
    /// <returns>The world point <c>Center + local.X · AxisX + local.Y · AxisY</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D FromLocal(Vector2D local) => Center + AxisX * local.X + AxisY * local.Y;

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the ellipse or on its
    /// boundary.
    /// </summary>
    /// <remarks>
    /// Tests <c>(x·b)² + (y·a)² ≤ (a·b)²</c> in the local frame, which avoids dividing by a zero
    /// radius; a degenerate (segment or point) ellipse contains exactly the points of the segment
    /// or point.
    /// </remarks>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the point is inside or on the boundary.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Point2D point)
    {
        Vector2D local = ToLocal(point);
        float x = local.X, y = local.Y;
        if (MathF.Abs(x) > RadiusX || MathF.Abs(y) > RadiusY)
        {
            return false;
        }

        float xb = x * RadiusY, ya = y * RadiusX, ab = RadiusX * RadiusY;
        return xb * xb + ya * ya <= ab * ab;
    }

    /// <summary>
    /// Returns the point of the ellipse nearest to <paramref name="point"/>: the point itself if
    /// it is inside, otherwise the nearest point on the boundary.
    /// </summary>
    /// <remarks>
    /// Outside points are projected with a trig-free iterative method (curvature-center
    /// iteration on the first quadrant, then mirrored), accurate to float precision. Degenerate
    /// ellipses project onto their segment or point.
    /// </remarks>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the ellipse.</returns>
    public Point2D ClosestPoint(Point2D point)
    {
        if (Contains(point))
        {
            return point;
        }

        Vector2D local = ToLocal(point);
        float a = RadiusX, b = RadiusY;

        if (a == 0f || b == 0f)
        {
            return FromLocal(Vector2D.CreateUnchecked(
                Math2D.Clamp(local.X, -a, a), Math2D.Clamp(local.Y, -b, b)));
        }

        float px = MathF.Abs(local.X), py = MathF.Abs(local.Y);
        float tx = 0.70710678f, ty = 0.70710678f;
        float a2b2 = a * a - b * b;

        for (int i = 0; i < ClosestPointIterations; i++)
        {
            float x = a * tx, y = b * ty;

            // Center of curvature of the ellipse at (x, y).
            float ex = a2b2 * tx * tx * tx / a;
            float ey = -a2b2 * ty * ty * ty / b;

            float rx = x - ex, ry = y - ey;
            float qx = px - ex, qy = py - ey;
            float r = MathF.Sqrt(rx * rx + ry * ry);
            float q = MathF.Sqrt(qx * qx + qy * qy);

            tx = Math2D.Clamp01((qx * r / q + ex) / a);
            ty = Math2D.Clamp01((qy * r / q + ey) / b);
            float t = MathF.Sqrt(tx * tx + ty * ty);
            tx /= t;
            ty /= t;
        }

        return FromLocal(Vector2D.CreateUnchecked(
            MathF.CopySign(a * tx, local.X), MathF.CopySign(b * ty, local.Y)));
    }

    // ---- Parametric evaluation ----

    /// <summary>
    /// Returns the point on the ellipse at parametric angle <paramref name="radians"/>.
    /// </summary>
    /// <param name="radians">The parametric angle t in radians; increasing t moves counter-clockwise. Must be finite.</param>
    /// <returns><c>Center + RadiusX·cos t·AxisX + RadiusY·sin t·AxisY</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAtAngle(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return FromLocal(Vector2D.CreateUnchecked(RadiusX * cos, RadiusY * sin));
    }

    /// <summary>
    /// Returns the unit tangent at parametric angle <paramref name="radians"/>, pointing in the
    /// direction of increasing angle (counter-clockwise travel).
    /// </summary>
    /// <param name="radians">The parametric angle t in radians. Must be finite.</param>
    /// <returns>The normalized derivative, or <see cref="Vector2D.Zero"/> where it vanishes (a point ellipse, or the ends of a segment ellipse).</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D TangentAtAngle(float radians)
    {
        Math2D.ValidateFinite(radians, nameof(radians));
        (float sin, float cos) = MathF.SinCos(radians);
        return (AxisX * (-RadiusX * sin) + AxisY * (RadiusY * cos)).NormalizeSafe();
    }

    /// <summary>
    /// Returns the outward unit normal at parametric angle <paramref name="radians"/>: the
    /// tangent rotated −π/2.
    /// </summary>
    /// <param name="radians">The parametric angle t in radians. Must be finite.</param>
    /// <returns>The outward unit normal, or <see cref="Vector2D.Zero"/> where the tangent vanishes.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D NormalAtAngle(float radians) => TangentAtAngle(radians).PerpendicularRight();

    // ---- Transformations ----

    /// <summary>Returns this ellipse moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated ellipse.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Ellipse2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(Center + offset, RadiusX, RadiusY, AxisX);
    }

    /// <summary>
    /// Returns this ellipse rotated about its center by <paramref name="radians"/>; positive
    /// angles rotate counter-clockwise.
    /// </summary>
    /// <remarks>The new axis is renormalized, so repeated rotation does not drift from unit length.</remarks>
    /// <param name="radians">The rotation angle in radians. Must be finite.</param>
    /// <returns>The rotated ellipse.</returns>
    /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
    public Ellipse2D Rotate(float radians) =>
        CreateUnchecked(Center, RadiusX, RadiusY, AxisX.Rotate(radians).Normalize());

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if the centers, radii, and axes each differ by less than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The ellipse to compare with.</param>
    /// <returns><see langword="true"/> if the stored fields are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Ellipse2D other) => ApproximatelyEqualsCore(other, Math2D.DefaultTolerance);

    /// <summary>
    /// Returns <see langword="true"/> if the centers, radii, and axes each differ by less than
    /// <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The ellipse to compare with.</param>
    /// <param name="tolerance">The maximum difference. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the stored fields are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Ellipse2D other, float tolerance)
    {
        Math2D.ValidateTolerance(tolerance, nameof(tolerance));
        return ApproximatelyEqualsCore(other, tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ApproximatelyEqualsCore(in Ellipse2D other, float tolerance) =>
        Center.DistanceSquaredTo(other.Center) < tolerance * tolerance
        && MathF.Abs(RadiusX - other.RadiusX) < tolerance
        && MathF.Abs(RadiusY - other.RadiusY) < tolerance
        && (AxisX - other.AxisX).MagnitudeSquared < tolerance * tolerance;

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the ellipse into its stored fields.</summary>
    /// <param name="center">The center.</param>
    /// <param name="radiusX">The radius along <see cref="AxisX"/>.</param>
    /// <param name="radiusY">The radius along <see cref="AxisY"/>.</param>
    /// <param name="axisX">The unit local x-axis.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D center, out float radiusX, out float radiusY, out Vector2D axisX)
    {
        center = Center;
        radiusX = RadiusX;
        radiusY = RadiusY;
        axisX = AxisX;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the centers, radii, and axes are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Ellipse2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The ellipse to compare with.</param>
    /// <returns><see langword="true"/> if the ellipses are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Ellipse2D other) =>
        Center.Equals(other.Center) && RadiusX.Equals(other.RadiusX)
        && RadiusY.Equals(other.RadiusY) && AxisX.Equals(other.AxisX);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Ellipse2D)"/>.</summary>
    /// <returns>A hash code for this ellipse.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(Center.X), Math2D.NormalizeForHash(Center.Y),
        Math2D.NormalizeForHash(RadiusX), Math2D.NormalizeForHash(RadiusY),
        Math2D.NormalizeForHash(AxisX.X), Math2D.NormalizeForHash(AxisX.Y));

    /// <summary>
    /// Returns the ellipse formatted as
    /// <c>Ellipse2D { Center = (x, y), RadiusX = a, RadiusY = b, AxisX = &lt;x, y&gt; }</c> using the
    /// invariant culture.
    /// </summary>
    /// <returns>A string representation of the ellipse.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture,
        "Ellipse2D {{ Center = {0}, RadiusX = {1}, RadiusY = {2}, AxisX = {3} }}",
        Center, RadiusX, RadiusY, AxisX);

    // ---- Validation & throw helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateRadius(float radius, string paramName)
    {
        Math2D.ValidateFinite(radius, paramName);
        if (radius < 0f)
        {
            ThrowNegativeRadius(radius, paramName);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegativeRadius(float radius, string paramName) =>
        throw new ArgumentOutOfRangeException(paramName, radius, "Radius must be non-negative.");
}
