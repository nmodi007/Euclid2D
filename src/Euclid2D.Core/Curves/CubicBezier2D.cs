using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable cubic Bézier curve with control points <see cref="P0"/> through <see cref="P3"/>:
/// <c>B(t) = (1−t)³P0 + 3(1−t)²t·P1 + 3(1−t)t²·P2 + t³P3</c>.
/// </summary>
/// <remarks>
/// <para>
/// The curve starts at <see cref="P0"/> heading toward <see cref="P1"/> and ends at
/// <see cref="P3"/> arriving from <see cref="P2"/>. Cubic Béziers are the building block of
/// animated paths (as in Manim and SVG); chain them with <see cref="PathView2D"/>.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. Any control points are
/// valid, including coincident ones. The parameter <c>t</c> is not clamped: values outside
/// [0, 1] extrapolate the polynomial. Bézier curves are affine-invariant, so
/// <see cref="Transform"/> is exact.
/// </para>
/// <para>
/// Equality is exact on the control points. The struct is 32 bytes, so methods take it by
/// <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CubicBezier2D : ICurve2D
{
    /// <summary>The start point (<c>t = 0</c>).</summary>
    public Point2D P0 { get; }

    /// <summary>The first control point; the curve leaves <see cref="P0"/> heading toward it.</summary>
    public Point2D P1 { get; }

    /// <summary>The second control point; the curve arrives at <see cref="P3"/> coming from its direction.</summary>
    public Point2D P2 { get; }

    /// <summary>The end point (<c>t = 1</c>).</summary>
    public Point2D P3 { get; }

    /// <summary>Creates a cubic Bézier curve from its four control points.</summary>
    /// <param name="p0">The start point. Must be finite.</param>
    /// <param name="p1">The first control point. Must be finite.</param>
    /// <param name="p2">The second control point. Must be finite.</param>
    /// <param name="p3">The end point. Must be finite.</param>
    /// <exception cref="ArgumentException">A control point is not finite.</exception>
    public CubicBezier2D(Point2D p0, Point2D p1, Point2D p2, Point2D p3)
    {
        Math2D.ValidateFinite(p0, nameof(p0));
        Math2D.ValidateFinite(p1, nameof(p1));
        Math2D.ValidateFinite(p2, nameof(p2));
        Math2D.ValidateFinite(p3, nameof(p3));

        P0 = p0;
        P1 = p1;
        P2 = p2;
        P3 = p3;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CubicBezier2D(Point2D p0, Point2D p1, Point2D p2, Point2D p3, bool _)
    {
        P0 = p0;
        P1 = p1;
        P2 = p2;
        P3 = p3;
    }

    /// <summary>
    /// Creates a curve without validation. Intended for internal code whose results are already
    /// known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CubicBezier2D CreateUnchecked(Point2D p0, Point2D p1, Point2D p2, Point2D p3) =>
        new(p0, p1, p2, p3, false);

    // ---- Factories ----

    /// <summary>
    /// Creates the cubic that traces <paramref name="segment"/> as a straight line at constant
    /// speed (control points at one and two thirds).
    /// </summary>
    /// <param name="segment">The segment.</param>
    /// <returns>A straight cubic from <c>segment.Start</c> to <c>segment.End</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CubicBezier2D FromLineSegment(in LineSegment2D segment) => CreateUnchecked(
        segment.Start, Point2D.Lerp(segment.Start, segment.End, 1f / 3f),
        Point2D.Lerp(segment.Start, segment.End, 2f / 3f), segment.End);

    /// <summary>Creates the cubic that traces exactly the same curve as <paramref name="quadratic"/> (degree elevation).</summary>
    /// <param name="quadratic">The quadratic curve.</param>
    /// <returns>The equivalent cubic.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CubicBezier2D FromQuadratic(in QuadraticBezier2D quadratic) => CreateUnchecked(
        quadratic.P0,
        quadratic.P0 + (quadratic.P1 - quadratic.P0) * (2f / 3f),
        quadratic.P2 + (quadratic.P1 - quadratic.P2) * (2f / 3f),
        quadratic.P2);

    // ---- Properties ----

    /// <summary><see langword="true"/> if all control points are finite.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P0.IsValid && P1.IsValid && P2.IsValid && P3.IsValid;
    }

    /// <summary>The start point, <see cref="P0"/>.</summary>
    public Point2D StartPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P0;
    }

    /// <summary>The end point, <see cref="P3"/>.</summary>
    public Point2D EndPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P3;
    }

    /// <summary>
    /// The arc length, computed by composite Gauss–Legendre quadrature (32 samples of the speed).
    /// </summary>
    /// <remarks>Accurate to about 1e-5 relative for smooth curves; less accurate near cusps.</remarks>
    public float Length => CurveMath.ArcLength(this, 0f, 1f);

    /// <summary>
    /// The tight axis-aligned bounds of the curve for <c>t</c> in [0, 1]: the end points plus any
    /// interior extrema, found from the roots of the derivative. Usually smaller than the bounds
    /// of the control points.
    /// </summary>
    public Rectangle2D Bounds
    {
        get
        {
            float minX = MathF.Min(P0.X, P3.X), maxX = MathF.Max(P0.X, P3.X);
            float minY = MathF.Min(P0.Y, P3.Y), maxY = MathF.Max(P0.Y, P3.Y);
            Span<float> roots = stackalloc float[2];

            // dB/dt / 3 = a·t² + b·t + c per axis.
            int count = CurveMath.QuadraticRootsInUnitInterval(
                -P0.X + 3f * P1.X - 3f * P2.X + P3.X, 2f * (P0.X - 2f * P1.X + P2.X), P1.X - P0.X, roots);
            for (int i = 0; i < count; i++)
            {
                float x = Evaluate(P0.X, P1.X, P2.X, P3.X, roots[i]);
                minX = MathF.Min(minX, x);
                maxX = MathF.Max(maxX, x);
            }

            count = CurveMath.QuadraticRootsInUnitInterval(
                -P0.Y + 3f * P1.Y - 3f * P2.Y + P3.Y, 2f * (P0.Y - 2f * P1.Y + P2.Y), P1.Y - P0.Y, roots);
            for (int i = 0; i < count; i++)
            {
                float y = Evaluate(P0.Y, P1.Y, P2.Y, P3.Y, roots[i]);
                minY = MathF.Min(minY, y);
                maxY = MathF.Max(maxY, y);
            }

            return Rectangle2D.CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
        }
    }

    // ---- Evaluation ----

    /// <summary>Returns the point at parameter <paramref name="t"/>.</summary>
    /// <param name="t">The curve parameter: 0 at <see cref="P0"/>, 1 at <see cref="P3"/>. Not clamped. Must be finite.</param>
    /// <returns>The point <c>B(t)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        return Point2D.CreateUnchecked(Evaluate(P0.X, P1.X, P2.X, P3.X, t), Evaluate(P0.Y, P1.Y, P2.Y, P3.Y, t));
    }

    /// <summary>Returns the derivative <c>dB/dt</c> at <paramref name="t"/>.</summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns><c>3[(1−t)²(P1−P0) + 2(1−t)t(P2−P1) + t²(P3−P2)]</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D DerivativeAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        float u = 1f - t;
        float a = 3f * u * u, b = 6f * u * t, c = 3f * t * t;
        return Vector2D.CreateUnchecked(
            a * (P1.X - P0.X) + b * (P2.X - P1.X) + c * (P3.X - P2.X),
            a * (P1.Y - P0.Y) + b * (P2.Y - P1.Y) + c * (P3.Y - P2.Y));
    }

    /// <summary>Returns the unit direction of travel at <paramref name="t"/>.</summary>
    /// <remarks>
    /// Where the derivative vanishes (for example at <see cref="P0"/> when <see cref="P1"/>
    /// coincides with it), the direction is taken between nearby points on the curve, which gives
    /// the limiting direction of travel.
    /// </remarks>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if all control points coincide.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Vector2D TangentAt(float t) => CurveMath.TangentFromDerivative(this, t, DerivativeAt(t));

    /// <summary>Returns the left unit normal at <paramref name="t"/>: the tangent rotated +π/2.</summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if all control points coincide.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Vector2D NormalAt(float t) => TangentAt(t).PerpendicularLeft();

    /// <summary>Returns the parameter at arc length <paramref name="distance"/> from the start.</summary>
    /// <param name="distance">The distance along the curve. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>A parameter in [0, 1].</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    public float ParameterAtLength(float distance) => CurveMath.ParameterAtLength(this, distance, Length);

    /// <summary>Returns the point at arc length <paramref name="distance"/> from the start (constant-speed motion).</summary>
    /// <param name="distance">The distance along the curve. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>The point on the curve.</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    public Point2D PointAtLength(float distance) => PointAt(ParameterAtLength(distance));

    // ---- Subdivision & transformation ----

    /// <summary>
    /// Splits the curve at <paramref name="t"/> into two cubics that together trace the same
    /// curve (de Casteljau subdivision).
    /// </summary>
    /// <param name="t">The split parameter, in [0, 1].</param>
    /// <param name="first">The part from <c>t = 0</c> to <paramref name="t"/>.</param>
    /// <param name="second">The part from <paramref name="t"/> to <c>t = 1</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="t"/> is outside [0, 1] or NaN.</exception>
    public void Split(float t, out CubicBezier2D first, out CubicBezier2D second)
    {
        ValidateUnitParameter(t);

        Point2D p01 = Point2D.Lerp(P0, P1, t), p12 = Point2D.Lerp(P1, P2, t), p23 = Point2D.Lerp(P2, P3, t);
        Point2D p012 = Point2D.Lerp(p01, p12, t), p123 = Point2D.Lerp(p12, p23, t);
        Point2D mid = Point2D.Lerp(p012, p123, t);

        first = CreateUnchecked(P0, p01, p012, mid);
        second = CreateUnchecked(mid, p123, p23, P3);
    }

    /// <summary>Returns the same curve traversed from <see cref="P3"/> to <see cref="P0"/>.</summary>
    /// <returns>The reversed curve; its tangents and normals are negated.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CubicBezier2D Reverse() => CreateUnchecked(P3, P2, P1, P0);

    /// <summary>Returns this curve moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated curve.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CubicBezier2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(P0 + offset, P1 + offset, P2 + offset, P3 + offset);
    }

    /// <summary>
    /// Returns this curve transformed by <paramref name="matrix"/>. Exact, because Bézier curves
    /// are affine-invariant: transforming the control points transforms every point of the curve.
    /// </summary>
    /// <param name="matrix">The affine transform.</param>
    /// <returns>The transformed curve. Not validated against overflow.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CubicBezier2D Transform(in Matrix2D matrix) => CreateUnchecked(
        matrix.TransformPoint(P0), matrix.TransformPoint(P1), matrix.TransformPoint(P2), matrix.TransformPoint(P3));

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if corresponding control points are each closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The curve to compare with.</param>
    /// <returns><see langword="true"/> if the control points are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in CubicBezier2D other) =>
        P0.ApproximatelyEquals(other.P0) && P1.ApproximatelyEquals(other.P1)
        && P2.ApproximatelyEquals(other.P2) && P3.ApproximatelyEquals(other.P3);

    /// <summary>
    /// Returns <see langword="true"/> if corresponding control points are each closer than
    /// <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The curve to compare with.</param>
    /// <param name="tolerance">The maximum distance between corresponding control points. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the control points are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in CubicBezier2D other, float tolerance) =>
        P0.ApproximatelyEquals(other.P0, tolerance) && P1.ApproximatelyEquals(other.P1, tolerance)
        && P2.ApproximatelyEquals(other.P2, tolerance) && P3.ApproximatelyEquals(other.P3, tolerance);

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the curve into its control points.</summary>
    /// <param name="p0">The start point.</param>
    /// <param name="p1">The first control point.</param>
    /// <param name="p2">The second control point.</param>
    /// <param name="p3">The end point.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D p0, out Point2D p1, out Point2D p2, out Point2D p3)
    {
        p0 = P0;
        p1 = P1;
        p2 = P2;
        p3 = P3;
    }

    /// <summary>Returns <see langword="true"/> if all control points are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in CubicBezier2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The curve to compare with.</param>
    /// <returns><see langword="true"/> if the curves are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(CubicBezier2D other) =>
        P0.Equals(other.P0) && P1.Equals(other.P1) && P2.Equals(other.P2) && P3.Equals(other.P3);

    /// <summary>Returns a hash code consistent with <see cref="Equals(CubicBezier2D)"/>.</summary>
    /// <returns>A hash code for this curve.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(P0.X), Math2D.NormalizeForHash(P0.Y),
        Math2D.NormalizeForHash(P1.X), Math2D.NormalizeForHash(P1.Y),
        Math2D.NormalizeForHash(P2.X), Math2D.NormalizeForHash(P2.Y),
        Math2D.NormalizeForHash(P3.X), Math2D.NormalizeForHash(P3.Y));

    /// <summary>
    /// Returns the curve formatted as
    /// <c>CubicBezier2D { P0 = (x, y), P1 = (x, y), P2 = (x, y), P3 = (x, y) }</c> using the
    /// invariant culture.
    /// </summary>
    /// <returns>A string representation of the curve.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "CubicBezier2D {{ P0 = {0}, P1 = {1}, P2 = {2}, P3 = {3} }}", P0, P1, P2, P3);

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static float Evaluate(float p0, float p1, float p2, float p3, float t)
    {
        float u = 1f - t;
        return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ValidateUnitParameter(float t)
    {
        if (!(t >= 0f && t <= 1f))
        {
            ThrowParameterOutOfRange(t);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowParameterOutOfRange(float t) =>
        throw new ArgumentOutOfRangeException(nameof(t), t, "The split parameter must be in [0, 1].");
}
