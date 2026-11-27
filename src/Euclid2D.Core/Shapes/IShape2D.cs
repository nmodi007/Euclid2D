namespace Euclid2D.Core;

/// <summary>
/// The common contract implemented by every closed 2D shape (<see cref="Rectangle2D"/>,
/// <see cref="Circle2D"/>, and the shapes that follow).
/// </summary>
/// <remarks>
/// <para>
/// Consume this interface through a generic constraint, for example
/// <c>static float Density&lt;T&gt;(in T shape) where T : struct, IShape2D</c>. The JIT
/// specializes such methods per shape type, so calls are direct and nothing is boxed.
/// Storing a shape in a variable, field, or parameter typed <see cref="IShape2D"/> boxes it
/// (a heap allocation) and must not be done in hot paths.
/// </para>
/// <para>
/// Shapes are closed regions in the y-up, counter-clockwise-positive Euclid2D coordinate system
/// (see <c>docs/COORDINATE-AND-WINDING-CONVENTIONS.md</c>). Containment includes the boundary.
/// </para>
/// </remarks>
public interface IShape2D
{
    /// <summary>The area enclosed by the shape, in square length units. Never negative.</summary>
    float Area { get; }

    /// <summary>The length of the shape's boundary, in length units. Never negative.</summary>
    float Perimeter { get; }

    /// <summary>The centroid (center of area) of the shape.</summary>
    Point2D Centroid { get; }

    /// <summary>The smallest axis-aligned rectangle that contains the shape.</summary>
    Rectangle2D Bounds { get; }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the shape or on its
    /// boundary.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the point is inside or on the boundary.</returns>
    bool Contains(Point2D point);

    /// <summary>
    /// Returns the point of the shape's closed region nearest to <paramref name="point"/>.
    /// </summary>
    /// <remarks>
    /// The shape is treated as solid: a point inside the shape (or on its boundary) is returned
    /// unchanged; a point outside is projected onto the boundary.
    /// </remarks>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the shape.</returns>
    Point2D ClosestPoint(Point2D point);
}
