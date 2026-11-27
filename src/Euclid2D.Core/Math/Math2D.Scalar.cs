using System.Globalization;
using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

// Scalar constants, clamping, interpolation, and approximate comparison.
public static partial class Math2D
{
    /// <summary>The constant π (half a turn, 180°), in radians.</summary>
    public const float Pi = MathF.PI;

    /// <summary>The constant τ = 2π (a full turn, 360°), in radians.</summary>
    public const float Tau = MathF.Tau;

    /// <summary>The constant π/2 (a quarter turn, 90°), in radians.</summary>
    public const float HalfPi = MathF.PI / 2f;

    /// <summary>Multiply an angle in degrees by this factor (π/180) to convert it to radians.</summary>
    public const float DegreesToRadiansFactor = MathF.PI / 180f;

    /// <summary>Multiply an angle in radians by this factor (180/π) to convert it to degrees.</summary>
    public const float RadiansToDegreesFactor = 180f / MathF.PI;

    // ---- Clamping ----

    /// <summary>
    /// Restricts <paramref name="value"/> to the closed range [<paramref name="min"/>, <paramref name="max"/>].
    /// </summary>
    /// <remarks>
    /// Like <see cref="MathF"/>, the value is not validated: a NaN <paramref name="value"/> is
    /// returned unchanged. The bounds are validated.
    /// </remarks>
    /// <param name="value">The value to clamp.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound. Must be greater than or equal to <paramref name="min"/>.</param>
    /// <returns><paramref name="min"/> if the value is below it, <paramref name="max"/> if above it, otherwise the value.</returns>
    /// <exception cref="ArgumentException"><paramref name="min"/> is greater than <paramref name="max"/>, or either bound is NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp(float value, float min, float max)
    {
        // Written as !(min <= max) so that NaN bounds fail the check.
        if (!(min <= max))
        {
            ThrowInvalidRange(min, max);
        }

        return value < min ? min : value > max ? max : value;
    }

    /// <summary>
    /// Restricts <paramref name="value"/> to the closed range [0, 1].
    /// </summary>
    /// <remarks>A NaN <paramref name="value"/> is returned unchanged.</remarks>
    /// <param name="value">The value to clamp.</param>
    /// <returns>0 if the value is negative, 1 if it is greater than 1, otherwise the value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

    // ---- Interpolation ----

    /// <summary>
    /// Linearly interpolates between <paramref name="a"/> and <paramref name="b"/>.
    /// </summary>
    /// <remarks>
    /// <paramref name="t"/> is not clamped: <c>t = 0</c> returns <paramref name="a"/>,
    /// <c>t = 1</c> returns <paramref name="b"/> (up to rounding), and values outside [0, 1]
    /// extrapolate. Uses the same formula as <see cref="Point2D.Lerp"/>. NaN propagates.
    /// </remarks>
    /// <param name="a">The value at <c>t = 0</c>.</param>
    /// <param name="b">The value at <c>t = 1</c>.</param>
    /// <param name="t">The interpolation parameter.</param>
    /// <returns><c>a + (b − a) · t</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>
    /// Returns the parameter <c>t</c> for which <see cref="Lerp"/>(<paramref name="a"/>,
    /// <paramref name="b"/>, t) equals <paramref name="value"/>.
    /// </summary>
    /// <remarks>
    /// The result is not clamped; values outside [<paramref name="a"/>, <paramref name="b"/>]
    /// give results outside [0, 1]. If <paramref name="a"/> equals <paramref name="b"/> the
    /// range is empty and the result is 0.
    /// </remarks>
    /// <param name="a">The value that maps to 0.</param>
    /// <param name="b">The value that maps to 1.</param>
    /// <param name="value">The value to locate.</param>
    /// <returns><c>(value − a) / (b − a)</c>, or 0 if <paramref name="a"/> equals <paramref name="b"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float InverseLerp(float a, float b, float value) => a == b ? 0f : (value - a) / (b - a);

    /// <summary>
    /// Maps <paramref name="value"/> linearly from the range [<paramref name="inMin"/>,
    /// <paramref name="inMax"/>] to the range [<paramref name="outMin"/>, <paramref name="outMax"/>].
    /// </summary>
    /// <remarks>
    /// Not clamped; values outside the input range extrapolate. Either range may be reversed.
    /// An empty input range (<paramref name="inMin"/> equals <paramref name="inMax"/>) maps
    /// every value to <paramref name="outMin"/>.
    /// </remarks>
    /// <param name="value">The value to map.</param>
    /// <param name="inMin">The input value that maps to <paramref name="outMin"/>.</param>
    /// <param name="inMax">The input value that maps to <paramref name="outMax"/>.</param>
    /// <param name="outMin">The output value for <paramref name="inMin"/>.</param>
    /// <param name="outMax">The output value for <paramref name="inMax"/>.</param>
    /// <returns>The remapped value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Remap(float value, float inMin, float inMax, float outMin, float outMax) =>
        Lerp(outMin, outMax, InverseLerp(inMin, inMax, value));

    /// <summary>
    /// Smooth Hermite interpolation (GLSL <c>smoothstep</c>): 0 at or below
    /// <paramref name="edge0"/>, 1 at or beyond <paramref name="edge1"/>, and
    /// <c>3t² − 2t³</c> in between, where <c>t</c> is the clamped position between the edges.
    /// </summary>
    /// <remarks>
    /// The curve has zero slope at both edges. The edges may be reversed
    /// (<paramref name="edge0"/> &gt; <paramref name="edge1"/>), which mirrors the curve. If the
    /// edges are equal the result is a step: 0 below the edge, 1 at or above it.
    /// </remarks>
    /// <param name="edge0">The input value that maps to 0.</param>
    /// <param name="edge1">The input value that maps to 1.</param>
    /// <param name="x">The input value.</param>
    /// <returns>A value in [0, 1].</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SmoothStep(float edge0, float edge1, float x)
    {
        if (edge0 == edge1)
        {
            return x < edge0 ? 0f : 1f;
        }

        float t = Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Ken Perlin's smoother step: like <see cref="SmoothStep"/>, but <c>6t⁵ − 15t⁴ + 10t³</c>,
    /// which also has zero second derivative at both edges.
    /// </summary>
    /// <remarks>
    /// The edges may be reversed, which mirrors the curve. If the edges are equal the result is
    /// a step: 0 below the edge, 1 at or above it.
    /// </remarks>
    /// <param name="edge0">The input value that maps to 0.</param>
    /// <param name="edge1">The input value that maps to 1.</param>
    /// <param name="x">The input value.</param>
    /// <returns>A value in [0, 1].</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SmootherStep(float edge0, float edge1, float x)
    {
        if (edge0 == edge1)
        {
            return x < edge0 ? 0f : 1f;
        }

        float t = Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * t * (t * (6f * t - 15f) + 10f);
    }

    // ---- Approximate comparison ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="a"/> and <paramref name="b"/> differ by
    /// less than <see cref="DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <returns><see langword="true"/> if <c>|a − b| &lt; 1e-5</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ApproximatelyEquals(float a, float b) => MathF.Abs(a - b) < DefaultTolerance;

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="a"/> and <paramref name="b"/> differ by
    /// less than <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <param name="tolerance">The maximum difference at which the values are considered equal. Must be non-negative.</param>
    /// <returns><see langword="true"/> if <c>|a − b| &lt; tolerance</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ApproximatelyEquals(float a, float b, float tolerance)
    {
        ValidateTolerance(tolerance, nameof(tolerance));
        return MathF.Abs(a - b) < tolerance;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is closer to zero than
    /// <see cref="DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <param name="value">The value to test.</param>
    /// <returns><see langword="true"/> if <c>|value| &lt; 1e-5</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearlyZero(float value) => MathF.Abs(value) < DefaultTolerance;

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is closer to zero than
    /// <paramref name="tolerance"/>.
    /// </summary>
    /// <param name="value">The value to test.</param>
    /// <param name="tolerance">The threshold. Must be non-negative.</param>
    /// <returns><see langword="true"/> if <c>|value| &lt; tolerance</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearlyZero(float value, float tolerance)
    {
        ValidateTolerance(tolerance, nameof(tolerance));
        return MathF.Abs(value) < tolerance;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalidRange(float min, float max) =>
        throw new ArgumentException(string.Format(
            CultureInfo.InvariantCulture,
            "The minimum ({0}) must be less than or equal to the maximum ({1}), and neither may be NaN.",
            min,
            max));
}
