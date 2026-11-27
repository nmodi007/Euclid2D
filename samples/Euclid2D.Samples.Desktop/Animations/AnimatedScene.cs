using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop.Animations;

/// <summary>
/// A Manim-style animated scene: a pure function of time. <see cref="Draw"/> must depend only on
/// <c>t</c> (no wall clock, no unseeded randomness), so any frame can be rendered in any order
/// and every export is reproducible.
/// </summary>
internal abstract class AnimatedScene
{
    /// <summary>The short name used on the command line (<c>--scene epicycles</c>) and in file names.</summary>
    public abstract string Id { get; }

    /// <summary>The title drawn in the header.</summary>
    public abstract string Title { get; }

    /// <summary>One line of explanation drawn under the title.</summary>
    public abstract string Caption { get; }

    /// <summary>The length of the animation in seconds.</summary>
    public abstract float Duration { get; }

    /// <summary>The world rectangle the camera shows at time <paramref name="t"/>.</summary>
    public abstract Rectangle2D CameraBounds(float t);

    /// <summary>
    /// Draws the scene at time <paramref name="t"/> (seconds). The canvas is inside a world scope
    /// with the grid drawn; coordinates are y-up world units.
    /// </summary>
    public abstract void Draw(SampleContext ctx, float t);
}
