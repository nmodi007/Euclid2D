using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop.Animations;

/// <summary>
/// One timed, eased segment of an animation: progress goes from 0 at <see cref="Start"/> to 1 at
/// <see cref="Start"/> + <see cref="Duration"/>, shaped by an easing function, and holds at 0
/// before and 1 after (like a Manim <c>play</c> call with a rate function).
/// </summary>
internal readonly struct Clip
{
    /// <summary>Creates a clip.</summary>
    /// <param name="start">Start time in seconds.</param>
    /// <param name="duration">Length in seconds; must be positive.</param>
    /// <param name="ease">The rate function; defaults to <see cref="Eases.Smooth"/>.</param>
    public Clip(float start, float duration, Func<float, float>? ease = null)
    {
        if (!(duration > 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be positive.");
        }

        Start = start;
        Duration = duration;
        Ease = ease ?? Eases.Smooth;
    }

    public float Start { get; }

    public float Duration { get; }

    public float End => Start + Duration;

    public Func<float, float> Ease { get; }

    /// <summary>The eased progress in [0, 1] at time <paramref name="t"/> (seconds).</summary>
    public float Progress(float t) => Ease(Math2D.Clamp01((t - Start) / Duration));

    /// <summary>Interpolates a scalar with this clip's progress.</summary>
    public float Lerp(float a, float b, float t) => Math2D.Lerp(a, b, Progress(t));

    /// <summary>Interpolates a point with this clip's progress.</summary>
    public Point2D Lerp(Point2D a, Point2D b, float t) => Point2D.Lerp(a, b, Progress(t));

    /// <summary>Interpolates a vector with this clip's progress.</summary>
    public Vector2D Lerp(Vector2D a, Vector2D b, float t) => Vector2D.Lerp(a, b, Progress(t));

    /// <summary>Interpolates a transform element by element with this clip's progress.</summary>
    public Matrix2D Lerp(in Matrix2D a, in Matrix2D b, float t) => Interpolate.Matrix(a, b, Progress(t));
}

/// <summary>Interpolation helpers for types Core does not interpolate directly.</summary>
internal static class Interpolate
{
    /// <summary>
    /// Element-wise interpolation of two affine transforms. Unlike interpolating angles, this
    /// passes through the "in-between" linear maps, as a grid morph in Manim does.
    /// </summary>
    public static Matrix2D Matrix(in Matrix2D a, in Matrix2D b, float p) => new(
        Math2D.Lerp(a.M11, b.M11, p), Math2D.Lerp(a.M12, b.M12, p), Math2D.Lerp(a.M13, b.M13, p),
        Math2D.Lerp(a.M21, b.M21, p), Math2D.Lerp(a.M22, b.M22, p), Math2D.Lerp(a.M23, b.M23, p));

    /// <summary>Interpolates two world rectangles corner by corner.</summary>
    public static Rectangle2D Rectangle(in Rectangle2D a, in Rectangle2D b, float p) =>
        new(Point2D.Lerp(a.Min, b.Min, p), Point2D.Lerp(a.Max, b.Max, p));
}

/// <summary>
/// Rate functions, cached once as delegates over Core's <see cref="Easing"/> so frames create no
/// new delegates.
/// </summary>
internal static class Eases
{
    public static readonly Func<float, float> Linear = Easing.Linear;
    public static readonly Func<float, float> Smooth = Easing.SmootherStep;
    public static readonly Func<float, float> InOut = Easing.CubicInOut;
    public static readonly Func<float, float> Out = Easing.CubicOut;
    public static readonly Func<float, float> ThereAndBack = Easing.ThereAndBack;
}
