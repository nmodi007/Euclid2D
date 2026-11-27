using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

// Circle pairs: circle–circle, and circles against rectangles, oriented rectangles, triangles,
// segments, and capsules.
public static partial class Intersection2D
{
    // ---- Circle–Circle ----

    /// <summary>Returns <see langword="true"/> if two circles overlap or touch (same as <see cref="Circle2D.Overlaps"/>).</summary>
    /// <param name="a">The first circle.</param>
    /// <param name="b">The second circle.</param>
    /// <returns><see langword="true"/> if the disks share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D a, Circle2D b) => a.Overlaps(b);

    /// <summary>
    /// Computes the contact manifold of two circles. The normal points from
    /// <paramref name="a"/>'s center toward <paramref name="b"/>'s (+x if the centers coincide), and
    /// the single contact is the middle of the overlap along it.
    /// </summary>
    /// <param name="a">The first circle.</param>
    /// <param name="b">The second circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circles overlap or touch.</returns>
    public static bool TryIntersect(Circle2D a, Circle2D b, out Manifold2D manifold) =>
        CollideCircles(a.Center, a.Radius, b.Center, b.Radius, true, out manifold);

    // ---- Circle–Rectangle ----

    /// <summary>Returns <see langword="true"/> if a circle and an axis-aligned rectangle overlap or touch.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D circle, in Rectangle2D rectangle) =>
        rectangle.ClosestPoint(circle.Center).DistanceSquaredTo(circle.Center) <= circle.Radius * circle.Radius;

    /// <summary>Returns <see langword="true"/> if an axis-aligned rectangle and a circle overlap or touch.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="circle">The circle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(in Rectangle2D rectangle, Circle2D circle) => Intersects(circle, rectangle);

    /// <summary>
    /// Computes the contact manifold of a circle and an axis-aligned rectangle; the normal points
    /// from the circle toward the rectangle.
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold (one contact, on the rectangle's boundary); otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(Circle2D circle, in Rectangle2D rectangle, out Manifold2D manifold)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        rectangle.GetCorners(corners);
        bool hit = CollideCircleConvex(circle.Center, circle.Radius, corners, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    /// <summary>
    /// Computes the contact manifold of an axis-aligned rectangle and a circle; the normal points
    /// from the rectangle toward the circle.
    /// </summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in Rectangle2D rectangle, Circle2D circle, out Manifold2D manifold)
    {
        bool hit = TryIntersect(circle, rectangle, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    // ---- Circle–OrientedRectangle ----

    /// <summary>Returns <see langword="true"/> if a circle and an oriented rectangle overlap or touch.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="rectangle">The oriented rectangle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D circle, in OrientedRectangle2D rectangle) =>
        rectangle.ClosestPoint(circle.Center).DistanceSquaredTo(circle.Center) <= circle.Radius * circle.Radius;

    /// <summary>Returns <see langword="true"/> if an oriented rectangle and a circle overlap or touch.</summary>
    /// <param name="rectangle">The oriented rectangle.</param>
    /// <param name="circle">The circle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(in OrientedRectangle2D rectangle, Circle2D circle) => Intersects(circle, rectangle);

    /// <summary>
    /// Computes the contact manifold of a circle and an oriented rectangle; the normal points
    /// from the circle toward the rectangle.
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="rectangle">The oriented rectangle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold (one contact, on the rectangle's boundary); otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(Circle2D circle, in OrientedRectangle2D rectangle, out Manifold2D manifold)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        rectangle.GetCorners(corners);
        bool hit = CollideCircleConvex(circle.Center, circle.Radius, corners, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    /// <summary>
    /// Computes the contact manifold of an oriented rectangle and a circle; the normal points
    /// from the rectangle toward the circle.
    /// </summary>
    /// <param name="rectangle">The oriented rectangle.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in OrientedRectangle2D rectangle, Circle2D circle, out Manifold2D manifold)
    {
        bool hit = TryIntersect(circle, rectangle, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    // ---- Circle–Triangle ----

    /// <summary>Returns <see langword="true"/> if a circle and a triangle overlap or touch.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="triangle">The triangle (either winding; may be degenerate).</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D circle, in Triangle2D triangle) =>
        triangle.ClosestPoint(circle.Center).DistanceSquaredTo(circle.Center) <= circle.Radius * circle.Radius;

    /// <summary>Returns <see langword="true"/> if a triangle and a circle overlap or touch.</summary>
    /// <param name="triangle">The triangle.</param>
    /// <param name="circle">The circle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(in Triangle2D triangle, Circle2D circle) => Intersects(circle, triangle);

    /// <summary>
    /// Computes the contact manifold of a circle and a triangle; the normal points from the
    /// circle toward the triangle.
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="triangle">The triangle (either winding; may be degenerate).</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold (one contact, on the triangle's boundary); otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(Circle2D circle, in Triangle2D triangle, out Manifold2D manifold)
    {
        Span<Point2D> vertices = stackalloc Point2D[3];
        triangle.ToCounterClockwise().GetVertices(vertices);
        bool hit = CollideCircleConvex(circle.Center, circle.Radius, vertices, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    /// <summary>
    /// Computes the contact manifold of a triangle and a circle; the normal points from the
    /// triangle toward the circle.
    /// </summary>
    /// <param name="triangle">The triangle.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in Triangle2D triangle, Circle2D circle, out Manifold2D manifold)
    {
        bool hit = TryIntersect(circle, triangle, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    // ---- Circle–LineSegment ----

    /// <summary>Returns <see langword="true"/> if a circle and a segment share at least one point.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="segment">The segment.</param>
    /// <returns><see langword="true"/> if the segment comes within the circle's radius of its center.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D circle, in LineSegment2D segment) =>
        segment.DistanceSquaredTo(circle.Center) <= circle.Radius * circle.Radius;

    /// <summary>Returns <see langword="true"/> if a segment and a circle share at least one point.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="circle">The circle.</param>
    /// <returns><see langword="true"/> if the segment comes within the circle's radius of its center.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(in LineSegment2D segment, Circle2D circle) => Intersects(circle, segment);

    /// <summary>
    /// Computes the contact manifold of a circle and a segment (treated as having no thickness).
    /// The normal points from the circle toward the segment; the contact is the segment point
    /// closest to the center.
    /// </summary>
    /// <remarks>If the center lies on the segment, the normal is the segment's right normal or +x for a degenerate segment.</remarks>
    /// <param name="circle">The circle.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool TryIntersect(Circle2D circle, in LineSegment2D segment, out Manifold2D manifold)
    {
        Span<Point2D> points = [segment.Start, segment.End];
        bool hit = CollideCircleConvex(circle.Center, circle.Radius, points, true, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    /// <summary>
    /// Computes the contact manifold of a segment and a circle; the normal points from the
    /// segment toward the circle.
    /// </summary>
    /// <param name="segment">The segment.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    public static bool TryIntersect(in LineSegment2D segment, Circle2D circle, out Manifold2D manifold)
    {
        bool hit = TryIntersect(circle, segment, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    // ---- Circle–Capsule ----

    /// <summary>Returns <see langword="true"/> if a circle and a capsule overlap or touch.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="capsule">The capsule.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(Circle2D circle, in Capsule2D capsule)
    {
        float radiusSum = circle.Radius + capsule.Radius;
        return capsule.Segment.DistanceSquaredTo(circle.Center) <= radiusSum * radiusSum;
    }

    /// <summary>Returns <see langword="true"/> if a capsule and a circle overlap or touch.</summary>
    /// <param name="capsule">The capsule.</param>
    /// <param name="circle">The circle.</param>
    /// <returns><see langword="true"/> if the shapes share at least one point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Intersects(in Capsule2D capsule, Circle2D circle) => Intersects(circle, capsule);

    /// <summary>
    /// Computes the contact manifold of a circle and a capsule: a circle–circle contact against
    /// the capsule's core point nearest the circle. The normal points from the circle toward the
    /// capsule.
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="capsule">The capsule.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(Circle2D circle, in Capsule2D capsule, out Manifold2D manifold)
    {
        Point2D core = capsule.Segment.ClosestPoint(circle.Center);
        return CollideCircles(circle.Center, circle.Radius, core, capsule.Radius, true, out manifold);
    }

    /// <summary>
    /// Computes the contact manifold of a capsule and a circle; the normal points from the
    /// capsule toward the circle.
    /// </summary>
    /// <param name="capsule">The capsule.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="manifold">When this method returns <see langword="true"/>, the contact manifold; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the shapes overlap or touch.</returns>
    public static bool TryIntersect(in Capsule2D capsule, Circle2D circle, out Manifold2D manifold)
    {
        bool hit = TryIntersect(circle, capsule, out manifold);
        manifold = hit ? manifold.Flip() : default;
        return hit;
    }

    // ---- Closest features ----

    /// <summary>
    /// Returns the distance between a circle and a triangle, with the closest pair of points.
    /// </summary>
    /// <remarks>If the shapes overlap, the distance is 0 and both points are the triangle point nearest the circle's center.</remarks>
    /// <param name="circle">The circle.</param>
    /// <param name="triangle">The triangle.</param>
    /// <param name="onCircle">The closest point of the disk.</param>
    /// <param name="onTriangle">The closest point of the triangle.</param>
    /// <returns>The non-negative distance between the shapes.</returns>
    public static float ClosestPoints(Circle2D circle, in Triangle2D triangle, out Point2D onCircle, out Point2D onTriangle)
    {
        onTriangle = triangle.ClosestPoint(circle.Center);
        Vector2D offset = onTriangle - circle.Center;
        float distance = offset.Magnitude;
        if (distance <= circle.Radius)
        {
            onCircle = onTriangle;
            return 0f;
        }

        onCircle = circle.Center + offset * (circle.Radius / distance);
        return distance - circle.Radius;
    }
}
