using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable quadratic Bézier curve with control points <see cref="P0"/>, <see cref="P1"/>,
/// and <see cref="P2"/>: <c>B(t) = (1−t)²P0 + 2(1−t)t·P1 + t²P2</c>.
/// </summary>
/// <remarks>
/// <para>
/// The curve starts at <see cref="P0"/> heading toward <see cref="P1"/> and ends at
/// <see cref="P2"/> arriving from <see cref="P1"/>. Convert to a cubic with
/// <see cref="ToCubic"/> to chain it in a <see cref="PathView2D"/>.
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. Any control points are
/// valid. The parameter <c>t</c> is not clamped. Equality is exact on the control points. The
/// struct is 24 bytes, so methods take it by <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct QuadraticBezier2D : ICurve2D
{
    /// <summary>The start point (<c>t = 0</c>).</summary>
    public Point2D P0 { get; }

    /// <summary>The control point; the curve leaves <see cref="P0"/> toward it and arrives at <see cref="P2"/> from it.</summary>
    public Point2D P1 { get; }

    /// <summary>The end point (<c>t = 1</c>).</summary>
    public Point2D P2 { get; }

    /// <summary>Creates a quadratic Bézier curve from its three control points.</summary>
    /// <param name="p0">The start point. Must be finite.</param>
    /// <param name="p1">The control point. Must be finite.</param>
    /// <param name="p2">The end point. Must be finite.</param>
    /// <exception cref="ArgumentException">A control point is not finite.</exception>
    public QuadraticBezier2D(Point2D p0, Point2D p1, Point2D p2)
    {
        Math2D.ValidateFinite(p0, nameof(p0));
        Math2D.ValidateFinite(p1, nameof(p1));
        Math2D.ValidateFinite(p2, nameof(p2));

        P0 = p0;
        P1 = p1;
        P2 = p2;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private QuadraticBezier2D(Point2D p0, Point2D p1, Point2D p2, bool _)
    {
        P0 = p0;
        P1 = p1;
        P2 = p2;
    }

    /// <summary>
    /// Creates a curve without validation. Intended for internal code whose results are already
    /// known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static QuadraticBezier2D CreateUnchecked(Point2D p0, Point2D p1, Point2D p2) => new(p0, p1, p2, false);

    // ---- Properties ----

    /// <summary><see langword="true"/> if all control points are finite.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P0.IsValid && P1.IsValid && P2.IsValid;
    }

    /// <summary>The start point, <see cref="P0"/>.</summary>
    public Point2D StartPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P0;
    }

    /// <summary>The end point, <see cref="P2"/>.</summary>
    public Point2D EndPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => P2;
    }

    /// <summary>The arc length, computed by composite Gauss–Legendre quadrature.</summary>
    public float Length => CurveMath.ArcLength(this, 0f, 1f);

    /// <summary>
    /// The tight axis-aligned bounds for <c>t</c> in [0, 1]: the end points plus the interior
    /// extremum on each axis, if any.
    /// </summary>
    public Rectangle2D Bounds
    {
        get
        {
            float minX = MathF.Min(P0.X, P2.X), maxX = MathF.Max(P0.X, P2.X);
            float minY = MathF.Min(P0.Y, P2.Y), maxY = MathF.Max(P0.Y, P2.Y);

            float t = ExtremumParameter(P0.X, P1.X, P2.X);
            if (t > 0f && t < 1f)
            {
                float x = Evaluate(P0.X, P1.X, P2.X, t);
                minX = MathF.Min(minX, x);
                maxX = MathF.Max(maxX, x);
            }

            t = ExtremumParameter(P0.Y, P1.Y, P2.Y);
            if (t > 0f && t < 1f)
            {
                float y = Evaluate(P0.Y, P1.Y, P2.Y, t);
                minY = MathF.Min(minY, y);
                maxY = MathF.Max(maxY, y);
            }

            return Rectangle2D.CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
        }
    }

    // ---- Evaluation ----

    /// <summary>Returns the point at parameter <paramref name="t"/>.</summary>
    /// <param name="t">The curve parameter: 0 at <see cref="P0"/>, 1 at <see cref="P2"/>. Not clamped. Must be finite.</param>
    /// <returns>The point <c>B(t)</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Point2D PointAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        return Point2D.CreateUnchecked(Evaluate(P0.X, P1.X, P2.X, t), Evaluate(P0.Y, P1.Y, P2.Y, t));
    }

    /// <summary>Returns the derivative <c>dB/dt</c> at <paramref name="t"/>.</summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns><c>2[(1−t)(P1−P0) + t(P2−P1)]</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2D DerivativeAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        float u = 2f * (1f - t), v = 2f * t;
        return Vector2D.CreateUnchecked(
            u * (P1.X - P0.X) + v * (P2.X - P1.X),
            u * (P1.Y - P0.Y) + v * (P2.Y - P1.Y));
    }

    /// <summary>Returns the unit direction of travel at <paramref name="t"/>.</summary>
    /// <remarks>Where the derivative vanishes (an end point whose control point coincides with it), the limiting direction of travel is used.</remarks>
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

    // ---- Subdivision, conversion & transformation ----

    /// <summary>
    /// Splits the curve at <paramref name="t"/> into two quadratics that together trace the same
    /// curve (de Casteljau subdivision).
    /// </summary>
    /// <param name="t">The split parameter, in [0, 1].</param>
    /// <param name="first">The part from <c>t = 0</c> to <paramref name="t"/>.</param>
    /// <param name="second">The part from <paramref name="t"/> to <c>t = 1</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="t"/> is outside [0, 1] or NaN.</exception>
    public void Split(float t, out QuadraticBezier2D first, out QuadraticBezier2D second)
    {
        CubicBezier2D.ValidateUnitParameter(t);

        Point2D p01 = Point2D.Lerp(P0, P1, t), p12 = Point2D.Lerp(P1, P2, t);
        Point2D mid = Point2D.Lerp(p01, p12, t);

        first = CreateUnchecked(P0, p01, mid);
        second = CreateUnchecked(mid, p12, P2);
    }

    /// <summary>Returns the cubic Bézier that traces exactly the same curve (degree elevation).</summary>
    /// <returns>The equivalent <see cref="CubicBezier2D"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CubicBezier2D ToCubic() => CubicBezier2D.FromQuadratic(this);

    /// <summary>Returns the same curve traversed from <see cref="P2"/> to <see cref="P0"/>.</summary>
    /// <returns>The reversed curve.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public QuadraticBezier2D Reverse() => CreateUnchecked(P2, P1, P0);

    /// <summary>Returns this curve moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated curve.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public QuadraticBezier2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(P0 + offset, P1 + offset, P2 + offset);
    }

    /// <summary>Returns this curve transformed by <paramref name="matrix"/> (exact; Bézier curves are affine-invariant).</summary>
    /// <param name="matrix">The affine transform.</param>
    /// <returns>The transformed curve. Not validated against overflow.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public QuadraticBezier2D Transform(in Matrix2D matrix) =>
        CreateUnchecked(matrix.TransformPoint(P0), matrix.TransformPoint(P1), matrix.TransformPoint(P2));

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if corresponding control points are each closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="other">The curve to compare with.</param>
    /// <returns><see langword="true"/> if the control points are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in QuadraticBezier2D other) =>
        P0.ApproximatelyEquals(other.P0) && P1.ApproximatelyEquals(other.P1) && P2.ApproximatelyEquals(other.P2);

    /// <summary>
    /// Returns <see langword="true"/> if corresponding control points are each closer than
    /// <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="other">The curve to compare with.</param>
    /// <param name="tolerance">The maximum distance between corresponding control points. Must be non-negative.</param>
    /// <returns><see langword="true"/> if the control points are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in QuadraticBezier2D other, float tolerance) =>
        P0.ApproximatelyEquals(other.P0, tolerance) && P1.ApproximatelyEquals(other.P1, tolerance)
        && P2.ApproximatelyEquals(other.P2, tolerance);

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the curve into its control points.</summary>
    /// <param name="p0">The start point.</param>
    /// <param name="p1">The control point.</param>
    /// <param name="p2">The end point.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D p0, out Point2D p1, out Point2D p2)
    {
        p0 = P0;
        p1 = P1;
        p2 = P2;
    }

    /// <summary>Returns <see langword="true"/> if all control points are exactly equal.</summary>
    /// <remarks>
    /// Exact comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in QuadraticBezier2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The curve to compare with.</param>
    /// <returns><see langword="true"/> if the curves are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(QuadraticBezier2D other) => P0.Equals(other.P0) && P1.Equals(other.P1) && P2.Equals(other.P2);

    /// <summary>Returns a hash code consistent with <see cref="Equals(QuadraticBezier2D)"/>.</summary>
    /// <returns>A hash code for this curve.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(P0.X), Math2D.NormalizeForHash(P0.Y),
        Math2D.NormalizeForHash(P1.X), Math2D.NormalizeForHash(P1.Y),
        Math2D.NormalizeForHash(P2.X), Math2D.NormalizeForHash(P2.Y));

    /// <summary>
    /// Returns the curve formatted as <c>QuadraticBezier2D { P0 = (x, y), P1 = (x, y), P2 = (x, y) }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the curve.</returns>
    public override string ToString() => string.Format(
        CultureInfo.InvariantCulture, "QuadraticBezier2D {{ P0 = {0}, P1 = {1}, P2 = {2} }}", P0, P1, P2);

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Evaluate(float p0, float p1, float p2, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }

    // The parameter where the derivative on one axis is zero, or NaN if there is none.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ExtremumParameter(float p0, float p1, float p2)
    {
        float denominator = p0 - 2f * p1 + p2;
        return denominator == 0f ? float.NaN : (p0 - p1) / denominator;
    }
}
