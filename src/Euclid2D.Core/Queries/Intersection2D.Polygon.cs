namespace Euclid2D.Core;

// Polygon pairs, all through the shared SAT + clipping implementation: rectangle–rectangle,
// rectangle–triangle, rectangle–segment, oriented rectangle–oriented rectangle, and
// triangle–triangle.
public static partial class Intersection2D
{
    // ---- Rectangle–Rectangle ----

    /// <summary>Returns <see langword="true"/> if two axis-aligned rectangles overlap or touch (same as <see cref="Rectangle2D.Overlaps"/>).</summary>
    /// <param name="a">The first rectangle.</param>
    /// <param name="b">The second rectangle.</param>
    /// <returns><see langword="true"/> if the rectangles share at least one point.</returns>
    public static bool Intersects(in Rectangle2D a, in Rectangle2D b) => a.Overlaps(b);

    /// <summary>
    /// Computes the contact manifold of two axis-aligned rectangles. The normal is the axis of
    /// least penetration, pointing from <paramref name="a"/> toward <paramref name="b"/>; contacts are
    /// the ends of the clipped incident edge.
    /// </summary>
    /// <param name="a">The first rectangle.</param>
    /// <param name="b">The second rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangles overlap or touch.</returns>
    public static bool TryIntersect(in Rectangle2D a, in Rectangle2D b, out Manifold2D manifold)
    {
        Span<Point2D> pa = stackalloc Point2D[4];
        Span<Point2D> pb = stackalloc Point2D[4];
        a.GetCorners(pa);
        b.GetCorners(pb);
        return CollideConvex(pa, pb, true, out manifold);
    }

    // ---- Rectangle–Triangle ----

    /// <summary>Returns <see langword="true"/> if an axis-aligned rectangle and a triangle overlap or touch.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="triangle">The triangle (either winding; may be degenerate).</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool Intersects(in Rectangle2D rectangle, in Triangle2D triangle) =>
        RectangleTriangle(rectangle, triangle, false, out _);

    /// <summary>Returns <see langword="true"/> if a triangle and an axis-aligned rectangle overlap or touch.</summary>
    /// <param name="triangle">The triangle.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool Intersects(in Triangle2D triangle, in Rectangle2D rectangle) =>
        RectangleTriangle(rectangle, triangle, false, out _);

    /// <summary>
    /// Computes the contact manifold of an axis-aligned rectangle and a triangle; the normal
    /// points from the rectangle toward the triangle.
    /// </summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="triangle">The triangle (either winding; may be degenerate).</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in Rectangle2D rectangle, in Triangle2D triangle, out Manifold2D manifold) =>
        RectangleTriangle(rectangle, triangle, true, out manifold);

    /// <summary>
    /// Computes the contact manifold of a triangle and an axis-aligned rectangle; the normal
    /// points from the triangle toward the rectangle.
    /// </summary>
    /// <param name="triangle">The triangle.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in Triangle2D triangle, in Rectangle2D rectangle, out Manifold2D manifold)
    {
        bool hit = RectangleTriangle(rectangle, triangle, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    private static bool RectangleTriangle(in Rectangle2D rectangle, in Triangle2D triangle, bool computeManifold, out Manifold2D manifold)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        Span<Point2D> vertices = stackalloc Point2D[3];
        rectangle.GetCorners(corners);
        triangle.ToCounterClockwise().GetVertices(vertices);
        return CollideConvex(corners, vertices, computeManifold, out manifold);
    }

    // ---- Rectangle–LineSegment ----

    /// <summary>Returns <see langword="true"/> if an axis-aligned rectangle and a segment share at least one point.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="segment">The segment.</param>
    /// <returns><see langword="true"/> if the segment touches or crosses the rectangle.</returns>
    public static bool Intersects(in Rectangle2D rectangle, in LineSegment2D segment) =>
        RectangleSegment(rectangle, segment, false, out _);

    /// <summary>Returns <see langword="true"/> if a segment and an axis-aligned rectangle share at least one point.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns><see langword="true"/> if the segment touches or crosses the rectangle.</returns>
    public static bool Intersects(in LineSegment2D segment, in Rectangle2D rectangle) =>
        RectangleSegment(rectangle, segment, false, out _);

    /// <summary>
    /// Computes the contact manifold of an axis-aligned rectangle and a segment (treated as a
    /// polygon with no thickness); the normal points from the rectangle toward the segment.
    /// </summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool TryIntersect(in Rectangle2D rectangle, in LineSegment2D segment, out Manifold2D manifold) =>
        RectangleSegment(rectangle, segment, true, out manifold);

    /// <summary>
    /// Computes the contact manifold of a segment and an axis-aligned rectangle; the normal
    /// points from the segment toward the rectangle.
    /// </summary>
    /// <param name="segment">The segment.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool TryIntersect(in LineSegment2D segment, in Rectangle2D rectangle, out Manifold2D manifold)
    {
        bool hit = RectangleSegment(rectangle, segment, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    private static bool RectangleSegment(in Rectangle2D rectangle, in LineSegment2D segment, bool computeManifold, out Manifold2D manifold)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        rectangle.GetCorners(corners);
        Span<Point2D> points = [segment.Start, segment.End];
        return CollideConvex(corners, points, computeManifold, out manifold);
    }

    // ---- OrientedRectangle–OrientedRectangle ----

    /// <summary>Returns <see langword="true"/> if two oriented rectangles overlap or touch (Separating Axis Theorem).</summary>
    /// <param name="a">The first rectangle.</param>
    /// <param name="b">The second rectangle.</param>
    /// <returns><see langword="true"/> if the rectangles share at least one point.</returns>
    public static bool Intersects(in OrientedRectangle2D a, in OrientedRectangle2D b) =>
        OrientedRectangles(a, b, false, out _);

    /// <summary>
    /// Computes the contact manifold of two oriented rectangles (Separating Axis Theorem with
    /// edge clipping); the normal points from <paramref name="a"/> toward <paramref name="b"/>.
    /// </summary>
    /// <param name="a">The first rectangle.</param>
    /// <param name="b">The second rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangles overlap or touch.</returns>
    public static bool TryIntersect(in OrientedRectangle2D a, in OrientedRectangle2D b, out Manifold2D manifold) =>
        OrientedRectangles(a, b, true, out manifold);

    private static bool OrientedRectangles(in OrientedRectangle2D a, in OrientedRectangle2D b, bool computeManifold, out Manifold2D manifold)
    {
        Span<Point2D> pa = stackalloc Point2D[4];
        Span<Point2D> pb = stackalloc Point2D[4];
        a.GetCorners(pa);
        b.GetCorners(pb);
        return CollideConvex(pa, pb, computeManifold, out manifold);
    }

    // ---- Triangle–Triangle ----

    /// <summary>Returns <see langword="true"/> if two triangles overlap or touch (Separating Axis Theorem).</summary>
    /// <param name="a">The first triangle (either winding; may be degenerate).</param>
    /// <param name="b">The second triangle (either winding; may be degenerate).</param>
    /// <returns><see langword="true"/> if the triangles share at least one point.</returns>
    public static bool Intersects(in Triangle2D a, in Triangle2D b) => Triangles(a, b, false, out _);

    /// <summary>
    /// Computes the contact manifold of two triangles (Separating Axis Theorem with edge
    /// clipping); the normal points from <paramref name="a"/> toward <paramref name="b"/>.
    /// </summary>
    /// <param name="a">The first triangle.</param>
    /// <param name="b">The second triangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the triangles overlap or touch.</returns>
    public static bool TryIntersect(in Triangle2D a, in Triangle2D b, out Manifold2D manifold) => Triangles(a, b, true, out manifold);

    private static bool Triangles(in Triangle2D a, in Triangle2D b, bool computeManifold, out Manifold2D manifold)
    {
        Span<Point2D> pa = stackalloc Point2D[3];
        Span<Point2D> pb = stackalloc Point2D[3];
        a.ToCounterClockwise().GetVertices(pa);
        b.ToCounterClockwise().GetVertices(pb);
        return CollideConvex(pa, pb, computeManifold, out manifold);
    }
}
