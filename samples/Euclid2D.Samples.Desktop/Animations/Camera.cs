using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop.Animations;

/// <summary>
/// A camera defined by keyframes of the world rectangle that must be visible. Between keyframes
/// the rectangle eases corner by corner; the frame renderer fits it to the canvas with
/// <see cref="Euclid2D.SkiaSharp.SkiaViewport.FromWorldBounds(float, float, in Rectangle2D, float)"/>,
/// so pan and zoom follow from the rectangle.
/// </summary>
internal sealed class Camera
{
    private readonly (float Time, Rectangle2D Bounds)[] _keys;

    /// <summary>Creates a camera from keyframes in increasing time order (at least one).</summary>
    public Camera(params (float Time, Rectangle2D Bounds)[] keys)
    {
        if (keys.Length == 0)
        {
            throw new ArgumentException("At least one keyframe is required.", nameof(keys));
        }

        for (int i = 1; i < keys.Length; i++)
        {
            if (!(keys[i].Time > keys[i - 1].Time))
            {
                throw new ArgumentException("Keyframe times must increase.", nameof(keys));
            }
        }

        _keys = keys;
    }

    /// <summary>The world rectangle to show at time <paramref name="t"/> (seconds).</summary>
    public Rectangle2D BoundsAt(float t)
    {
        if (t <= _keys[0].Time)
        {
            return _keys[0].Bounds;
        }

        for (int i = 1; i < _keys.Length; i++)
        {
            if (t <= _keys[i].Time)
            {
                (float t0, Rectangle2D a) = _keys[i - 1];
                (float t1, Rectangle2D b) = _keys[i];
                return Interpolate.Rectangle(a, b, Easing.SmootherStep((t - t0) / (t1 - t0)));
            }
        }

        return _keys[^1].Bounds;
    }
}
