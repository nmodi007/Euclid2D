using Euclid2D.Core;

namespace Euclid2D.Samples.Desktop
{
    /// <summary>
    /// One demonstration scene, rendered to one PNG by <see cref="SampleRenderer"/>.
    /// </summary>
    internal interface ISample
    {
        /// <summary>The file name without extension, for example <c>02-points</c>. Also used for command-line filtering.</summary>
        string Name { get; }

        /// <summary>The title drawn at the top of the image.</summary>
        string Title { get; }

        /// <summary>One line of explanation drawn under the title.</summary>
        string Caption { get; }

        /// <summary>The bottom-left world corner that must be visible.</summary>
        Point2D WorldMin { get; }

        /// <summary>The top-right world corner that must be visible.</summary>
        Point2D WorldMax { get; }

        /// <summary>
        /// Draws the scene. The canvas is already inside a world scope with the grid drawn, so all
        /// coordinates are y-up world coordinates.
        /// </summary>
        void Draw(SampleContext ctx);
    }
}
