using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// Easing (rate) functions that reshape a normalized animation time <c>t</c> in [0, 1] into
/// an interpolation parameter, for use with <see cref="Math2D.Lerp"/>,
/// <see cref="Point2D.Lerp"/>, and other interpolation methods.
/// </summary>
/// <remarks>
/// <para>
/// Every function clamps <c>t</c> to [0, 1] and returns exactly 0 at <c>t = 0</c> and exactly 1 at
/// <c>t = 1</c> (except <see cref="ThereAndBack"/>, which returns 0 at both ends), so an animation
/// always starts and ends exactly on its keyframes. A NaN <c>t</c> returns NaN.
/// </para>
/// <para>
/// "In" functions start slowly and accelerate; "Out" functions start quickly and decelerate;
/// "InOut" functions do both and are symmetric about <c>t = 0.5</c>.
/// </para>
/// <para>
/// These are plain static methods: calling them allocates nothing. To select one at runtime
/// without allocating, use a function pointer (<c>delegate*&lt;float, float&gt;</c>) or a
/// cached <c>static</c> lambda.
/// </para>
/// </remarks>
public static class Easing
{
    /// <summary>Constant speed: returns <paramref name="t"/> clamped to [0, 1].</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Linear(float t) => Math2D.Clamp01(t);

    /// <summary>Smoothstep (<c>3t² − 2t³</c>): eases in and out with zero slope at both ends.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SmoothStep(float t) => Math2D.SmoothStep(0f, 1f, t);

    /// <summary>
    /// Smootherstep (<c>6t⁵ − 15t⁴ + 10t³</c>): eases in and out with zero slope and zero
    /// acceleration at both ends. A good default for scene animations.
    /// </summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SmootherStep(float t) => Math2D.SmootherStep(0f, 1f, t);

    // ---- Quadratic ----

    /// <summary>Quadratic ease-in: <c>t²</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float QuadIn(float t)
    {
        t = Math2D.Clamp01(t);
        return t * t;
    }

    /// <summary>Quadratic ease-out: <c>1 − (1 − t)²</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float QuadOut(float t)
    {
        float u = 1f - Math2D.Clamp01(t);
        return 1f - u * u;
    }

    /// <summary>Quadratic ease-in-out: <see cref="QuadIn"/> for the first half, <see cref="QuadOut"/> for the second.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float QuadInOut(float t)
    {
        t = Math2D.Clamp01(t);
        if (t < 0.5f)
        {
            return 2f * t * t;
        }

        float u = 2f - 2f * t;
        return 1f - u * u * 0.5f;
    }

    // ---- Cubic ----

    /// <summary>Cubic ease-in: <c>t³</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float CubicIn(float t)
    {
        t = Math2D.Clamp01(t);
        return t * t * t;
    }

    /// <summary>Cubic ease-out: <c>1 − (1 − t)³</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float CubicOut(float t)
    {
        float u = 1f - Math2D.Clamp01(t);
        return 1f - u * u * u;
    }

    /// <summary>Cubic ease-in-out: <see cref="CubicIn"/> for the first half, <see cref="CubicOut"/> for the second.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float CubicInOut(float t)
    {
        t = Math2D.Clamp01(t);
        if (t < 0.5f)
        {
            return 4f * t * t * t;
        }

        float u = 2f - 2f * t;
        return 1f - u * u * u * 0.5f;
    }

    // ---- Sine ----

    /// <summary>Sine ease-in: <c>1 − cos(t · π/2)</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SineIn(float t) =>
        t <= 0f ? 0f : t >= 1f ? 1f : 1f - MathF.Cos(t * Math2D.HalfPi);

    /// <summary>Sine ease-out: <c>sin(t · π/2)</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SineOut(float t) =>
        t <= 0f ? 0f : t >= 1f ? 1f : MathF.Sin(t * Math2D.HalfPi);

    /// <summary>Sine ease-in-out: <c>(1 − cos(t · π)) / 2</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SineInOut(float t) =>
        t <= 0f ? 0f : t >= 1f ? 1f : (1f - MathF.Cos(t * Math2D.Pi)) * 0.5f;

    // ---- Exponential ----

    /// <summary>Exponential ease-in: <c>2^(10t − 10)</c>, with exactly 0 at <c>t = 0</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ExpoIn(float t) =>
        t <= 0f ? 0f : t >= 1f ? 1f : MathF.Pow(2f, 10f * t - 10f);

    /// <summary>Exponential ease-out: <c>1 − 2^(−10t)</c>, with exactly 1 at <c>t = 1</c>.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ExpoOut(float t) =>
        t <= 0f ? 0f : t >= 1f ? 1f : 1f - MathF.Pow(2f, -10f * t);

    /// <summary>Exponential ease-in-out: <see cref="ExpoIn"/> for the first half, <see cref="ExpoOut"/> for the second.</summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ExpoInOut(float t)
    {
        if (t <= 0f)
        {
            return 0f;
        }

        if (t >= 1f)
        {
            return 1f;
        }

        return t < 0.5f
            ? MathF.Pow(2f, 20f * t - 10f) * 0.5f
            : (2f - MathF.Pow(2f, 10f - 20f * t)) * 0.5f;
    }

    // ---- Round trip ----

    /// <summary>
    /// Goes from 0 up to 1 at <c>t = 0.5</c> and back to 0 at <c>t = 1</c>, easing with
    /// smoothstep in both halves. Useful for pulses and "indicate" animations.
    /// </summary>
    /// <param name="t">The normalized time.</param>
    /// <returns>The eased parameter: 0 at both ends and 1 at the midpoint.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ThereAndBack(float t)
    {
        t = Math2D.Clamp01(t);
        float u = t < 0.5f ? 2f * t : 2f - 2f * t;
        return u * u * (3f - 2f * u);
    }
}
