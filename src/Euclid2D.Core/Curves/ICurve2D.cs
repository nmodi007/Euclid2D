namespace Euclid2D.Core;

/// <summary>
/// The common contract of parametric curves (<see cref="Arc2D"/>,
/// <see cref="QuadraticBezier2D"/>, <see cref="CubicBezier2D"/>, and the span-backed
/// <see cref="PathView2D"/>): a point for every parameter <c>t</c>, with <c>t = 0</c> at
/// <see cref="StartPoint"/> and <c>t = 1</c> at <see cref="EndPoint"/>.
/// </summary>
/// <remarks>
/// <para>
/// This is the motion model for Manim-style animation: moving an object "along" a curve
/// evaluates <see cref="PointAt"/> at an eased time, and moving it at constant speed evaluates
/// <see cref="PointAtLength"/> instead, because equal steps in <c>t</c> are generally not equal
/// steps in distance.
/// </para>
/// <para>
/// Consume this interface through a generic constraint,
/// <c>where T : struct, ICurve2D, allows ref struct</c>, so calls are specialized and nothing is
/// boxed (the <c>allows ref struct</c> clause also accepts <see cref="PathView2D"/>).
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. <see cref="NormalAt"/> is
/// the <b>left</b> normal of the direction of travel (the tangent rotated +π/2), consistent with
/// <see cref="LineSegment2D.Normal"/>.
/// </para>
/// </remarks>
public interface ICurve2D
{
    /// <summary>The point at <c>t = 0</c>.</summary>
    Point2D StartPoint { get; }

    /// <summary>The point at <c>t = 1</c>.</summary>
    Point2D EndPoint { get; }

    /// <summary>The arc length of the curve between <c>t = 0</c> and <c>t = 1</c>.</summary>
    float Length { get; }

    /// <summary>The smallest axis-aligned rectangle containing the curve for <c>t</c> in [0, 1].</summary>
    Rectangle2D Bounds { get; }

    /// <summary>Returns the point at parameter <paramref name="t"/>.</summary>
    /// <param name="t">The curve parameter: 0 at the start, 1 at the end. Values outside [0, 1] extrapolate. Must be finite.</param>
    /// <returns>The point on the curve.</returns>
    Point2D PointAt(float t);

    /// <summary>
    /// Returns the derivative of position with respect to <paramref name="t"/>: the velocity when
    /// <c>t</c> runs from 0 to 1 in unit time. Its length is the speed, which is generally not
    /// constant.
    /// </summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>The (unnormalized) derivative <c>dP/dt</c>.</returns>
    Vector2D DerivativeAt(float t);

    /// <summary>
    /// Returns the unit direction of travel at <paramref name="t"/>.
    /// </summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if the curve does not move (all its points coincide).</returns>
    Vector2D TangentAt(float t);

    /// <summary>
    /// Returns the left unit normal at <paramref name="t"/>: <see cref="TangentAt"/> rotated +π/2
    /// (counter-clockwise).
    /// </summary>
    /// <param name="t">The curve parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> where the tangent is zero.</returns>
    Vector2D NormalAt(float t);

    /// <summary>
    /// Returns the parameter <c>t</c> at which the arc length from the start equals
    /// <paramref name="distance"/>.
    /// </summary>
    /// <param name="distance">The distance along the curve from the start. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>A parameter in [0, 1].</returns>
    float ParameterAtLength(float distance);

    /// <summary>
    /// Returns the point at arc length <paramref name="distance"/> from the start, for
    /// constant-speed motion along the curve.
    /// </summary>
    /// <param name="distance">The distance along the curve from the start. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>The point on the curve.</returns>
    Point2D PointAtLength(float distance);
}
