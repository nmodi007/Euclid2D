using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

// Angle conversion, wrapping, and interpolation. All angles are radians measured
// counter-clockwise from +x (see docs/COORDINATE-AND-WINDING-CONVENTIONS.md §2).
public static partial class Math2D
{
    /// <summary>Converts an angle from degrees to radians.</summary>
    /// <remarks>The direction is unchanged: positive is counter-clockwise in both units.</remarks>
    /// <param name="degrees">The angle in degrees.</param>
    /// <returns>The angle in radians.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DegreesToRadians(float degrees) => degrees * DegreesToRadiansFactor;

    /// <summary>Converts an angle from radians to degrees.</summary>
    /// <remarks>The direction is unchanged: positive is counter-clockwise in both units.</remarks>
    /// <param name="radians">The angle in radians.</param>
    /// <returns>The angle in degrees.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RadiansToDegrees(float radians) => radians * RadiansToDegreesFactor;

    /// <summary>
    /// Wraps an angle into the range (−π, π], the same range as <see cref="Vector2D.Angle"/>.
    /// </summary>
    /// <remarks>
    /// −π maps to π, and −0 maps to +0. NaN and infinite inputs return NaN.
    /// </remarks>
    /// <param name="radians">The angle in radians, counter-clockwise from +x.</param>
    /// <returns>The equivalent angle in (−π, π].</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float WrapAngle(float radians)
    {
        // IEEERemainder returns a value in [−π, π].
        float angle = MathF.IEEERemainder(radians, Tau);
        if (angle <= -Pi)
        {
            angle += Tau;
        }

        return PositiveZero(angle);
    }

    /// <summary>
    /// Wraps an angle into the range [0, 2π).
    /// </summary>
    /// <remarks>−0 maps to +0. NaN and infinite inputs return NaN.</remarks>
    /// <param name="radians">The angle in radians, counter-clockwise from +x.</param>
    /// <returns>The equivalent angle in [0, 2π).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float WrapAnglePositive(float radians)
    {
        float angle = radians % Tau;
        if (angle < 0f)
        {
            angle += Tau;

            // A tiny negative remainder can round up to exactly τ.
            if (angle >= Tau)
            {
                angle = 0f;
            }
        }

        return PositiveZero(angle);
    }

    /// <summary>
    /// Returns the shortest signed rotation from <paramref name="from"/> to <paramref name="to"/>,
    /// in the range (−π, π].
    /// </summary>
    /// <remarks>
    /// Positive when the shortest way from <paramref name="from"/> to <paramref name="to"/> is
    /// counter-clockwise. Angles a half turn apart give π.
    /// </remarks>
    /// <param name="from">The start angle in radians.</param>
    /// <param name="to">The end angle in radians.</param>
    /// <returns>The signed difference <c>to − from</c>, wrapped into (−π, π].</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DeltaAngle(float from, float to) => WrapAngle(to - from);

    /// <summary>
    /// Interpolates between two angles along the shortest arc.
    /// </summary>
    /// <remarks>
    /// <paramref name="t"/> is not clamped, matching <see cref="Lerp"/>. The result is
    /// <paramref name="a"/> plus a fraction of <see cref="DeltaAngle"/>, and is not wrapped; pass
    /// it to <see cref="WrapAngle"/> if a canonical angle is needed.
    /// </remarks>
    /// <param name="a">The start angle in radians, returned when <paramref name="t"/> is 0.</param>
    /// <param name="b">The end angle in radians, reached (modulo 2π) when <paramref name="t"/> is 1.</param>
    /// <param name="t">The interpolation parameter.</param>
    /// <returns>The interpolated angle in radians.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * t;
}
