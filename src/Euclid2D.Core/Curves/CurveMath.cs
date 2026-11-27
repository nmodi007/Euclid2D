using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// Shared numerics for parametric curves: arc length by Gauss–Legendre quadrature and its
/// inverse by safeguarded Newton iteration. Generic over <see cref="ICurve2D"/> so calls are
/// specialized per curve type and allocate nothing.
/// </summary>
internal static class CurveMath
{
    // Each interval is split into this many panels, each integrated with 8-point Gauss–Legendre
    // (exact for polynomials up to degree 15). Bézier speed is the square root of a polynomial,
    // so panels keep the error small near sharp bends.
    private const int Panels = 4;

    // Newton iterations for the inverse arc length; each step is bracketed, so it always converges.
    private const int MaxInverseIterations = 16;

    // 8-point Gauss–Legendre nodes and weights on [−1, 1] (symmetric halves). Constants rather
    // than a span literal, so the hot path cannot allocate.
    private const float Node0 = 0.18343464f, Node1 = 0.52553241f, Node2 = 0.79666648f, Node3 = 0.96028986f;
    private const float Weight0 = 0.36268378f, Weight1 = 0.31370665f, Weight2 = 0.22238103f, Weight3 = 0.10122854f;

    /// <summary>Returns the arc length of <paramref name="curve"/> between parameters <paramref name="t0"/> and <paramref name="t1"/> (negative if <c>t1 &lt; t0</c>).</summary>
    public static float ArcLength<T>(in T curve, float t0, float t1) where T : ICurve2D, allows ref struct
    {
        if (t0 == t1)
        {
            return 0f;
        }

        float panelWidth = (t1 - t0) / Panels;
        float halfWidth = 0.5f * panelWidth;
        float total = 0f;

        for (int panel = 0; panel < Panels; panel++)
        {
            float mid = t0 + (panel + 0.5f) * panelWidth;
            float sum = Weight0 * PairedSpeed(curve, mid, halfWidth * Node0)
                + Weight1 * PairedSpeed(curve, mid, halfWidth * Node1)
                + Weight2 * PairedSpeed(curve, mid, halfWidth * Node2)
                + Weight3 * PairedSpeed(curve, mid, halfWidth * Node3);

            total += sum * halfWidth;
        }

        return total;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float PairedSpeed<T>(in T curve, float mid, float offset) where T : ICurve2D, allows ref struct =>
        curve.DerivativeAt(mid - offset).Magnitude + curve.DerivativeAt(mid + offset).Magnitude;

    /// <summary>
    /// Returns the parameter in [0, 1] at which the arc length from the start equals
    /// <paramref name="distance"/>, given the curve's total <paramref name="length"/>.
    /// </summary>
    public static float ParameterAtLength<T>(in T curve, float distance, float length) where T : ICurve2D, allows ref struct
    {
        Math2D.ValidateFinite(distance, nameof(distance));
        if (distance <= 0f || length <= 0f)
        {
            return 0f;
        }

        if (distance >= length)
        {
            return 1f;
        }

        float lo = 0f, hi = 1f;
        float t = distance / length;
        float lengthAtT = ArcLength(curve, 0f, t);
        float tolerance = Math2D.DefaultTolerance * MathF.Max(1f, length) * 0.1f;

        for (int i = 0; i < MaxInverseIterations; i++)
        {
            float error = lengthAtT - distance;
            if (MathF.Abs(error) <= tolerance)
            {
                break;
            }

            if (error > 0f)
            {
                hi = t;
            }
            else
            {
                lo = t;
            }

            float speed = curve.DerivativeAt(t).Magnitude;
            float next = speed > 0f ? t - error / speed : 0.5f * (lo + hi);
            if (!(next > lo && next < hi))
            {
                next = 0.5f * (lo + hi);
            }

            // Integrate only the step, not from the start again.
            lengthAtT += ArcLength(curve, t, next);
            t = next;
        }

        return t;
    }

    /// <summary>
    /// The unit tangent from a derivative. Where the derivative vanishes (for example at a Bézier
    /// end point whose control point coincides with it), the derivative slightly inside the curve
    /// gives the limiting direction of travel. Returns <see cref="Vector2D.Zero"/> only if the curve
    /// does not move there.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector2D TangentFromDerivative<T>(in T curve, float t, Vector2D derivative) where T : ICurve2D, allows ref struct
    {
        if (!derivative.IsNearlyZero)
        {
            return derivative.Normalize();
        }

        return TangentFallback(curve, t);
    }

    private static Vector2D TangentFallback<T>(in T curve, float t) where T : ICurve2D, allows ref struct
    {
        // Step inward: after t when moving forward is possible, otherwise before it, so the
        // derivative there points the way the curve travels through t.
        const float step = 1e-3f;
        float near = t + step <= 1f ? t + step : t - step;
        Vector2D derivative = curve.DerivativeAt(near);
        float magnitude = derivative.Magnitude;
        return magnitude > 0f ? derivative / magnitude : Vector2D.Zero;
    }

    /// <summary>
    /// Writes the real roots in the open interval (0, 1) of <c>a·t² + b·t + c = 0</c> to
    /// <paramref name="roots"/> (which must hold at least 2) and returns how many were written.
    /// Used to find the axis extrema of Bézier curves.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int QuadraticRootsInUnitInterval(float a, float b, float c, Span<float> roots)
    {
        int count = 0;
        const float epsilon = 1e-12f;

        if (MathF.Abs(a) < epsilon)
        {
            if (MathF.Abs(b) >= epsilon)
            {
                count = AddRoot(-c / b, roots, count);
            }

            return count;
        }

        float discriminant = b * b - 4f * a * c;
        if (discriminant < 0f)
        {
            return 0;
        }

        // Numerically stable form: avoids cancellation between −b and √disc.
        float sqrt = MathF.Sqrt(discriminant);
        float q = -0.5f * (b + MathF.CopySign(sqrt, b));
        count = AddRoot(q / a, roots, count);
        if (q != 0f)
        {
            count = AddRoot(c / q, roots, count);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddRoot(float t, Span<float> roots, int count)
    {
        if (t > 0f && t < 1f)
        {
            roots[count++] = t;
        }

        return count;
    }
}
