using System.Globalization;
using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// A zero-allocation, read-only view of a closed polygon over a caller-owned
/// <see cref="ReadOnlySpan{T}"/> of vertices.
/// </summary>
/// <remarks>
/// <para>
/// The polygon is closed implicitly: an edge runs from the last vertex back to the first, so the
/// first vertex is not repeated. Coordinates follow the Euclid2D conventions: right-handed and
/// y-up, with counter-clockwise vertex order giving positive <see cref="SignedArea"/>.
/// </para>
/// <para>
/// The view does not copy or own the vertices; it is a <see langword="ref struct"/>, so it can
/// wrap stack memory (<see langword="stackalloc"/>), arrays, or pooled buffers and can never
/// escape to the heap. Because a ref struct cannot be a record, it has no value equality; compare
/// <see cref="Vertices"/> with <see cref="MemoryExtensions.SequenceEqual{T}(ReadOnlySpan{T}, ReadOnlySpan{T})"/>
/// if needed.
/// </para>
/// <para>
/// It implements <see cref="IShape2D"/>. Generic code must declare
/// <c>where T : IShape2D, allows ref struct</c> to accept it.
/// </para>
/// <para>
/// Simple (non-self-intersecting) polygons are the intended input. For self-intersecting
/// polygons, <see cref="Contains"/> uses the nonzero winding rule, and <see cref="SignedArea"/> and
/// <see cref="Centroid"/> follow the shoelace formula (overlapping regions are counted with their
/// winding multiplicity).
/// </para>
/// </remarks>
public readonly ref struct PolygonView2D : IShape2D
{
    private readonly ReadOnlySpan<Point2D> _vertices;

    /// <summary>
    /// Creates a polygon view over <paramref name="vertices"/>.
    /// </summary>
    /// <remarks>Validation reads every vertex once (O(n)) and does not allocate.</remarks>
    /// <param name="vertices">The polygon's vertices in order, without repeating the first. Must contain at least 3 vertices, all finite.</param>
    /// <exception cref="ArgumentException"><paramref name="vertices"/> has fewer than 3 vertices or contains a non-finite vertex.</exception>
    public PolygonView2D(ReadOnlySpan<Point2D> vertices)
    {
        if (vertices.Length < 3)
        {
            ThrowTooFewVertices(vertices.Length);
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Math2D.ValidateFinite(vertices[i], nameof(vertices));
        }

        _vertices = vertices;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private PolygonView2D(ReadOnlySpan<Point2D> vertices, bool _) => _vertices = vertices;

    /// <summary>
    /// Creates a view without validation. Intended for internal code whose vertex buffers are
    /// already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static PolygonView2D CreateUnchecked(ReadOnlySpan<Point2D> vertices) => new(vertices, false);

    // ---- Vertices & edges ----

    /// <summary>The vertices, in order, without the repeated closing vertex.</summary>
    public ReadOnlySpan<Point2D> Vertices
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _vertices;
    }

    /// <summary>The number of vertices, which equals the number of edges.</summary>
    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _vertices.Length;
    }

    /// <summary>Gets the vertex at <paramref name="index"/>.</summary>
    /// <param name="index">The zero-based vertex index.</param>
    /// <returns>The vertex.</returns>
    /// <exception cref="IndexOutOfRangeException"><paramref name="index"/> is outside [0, <see cref="Count"/>).</exception>
    public Point2D this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _vertices[index];
    }

    /// <summary>
    /// Returns edge <paramref name="index"/>: from vertex <paramref name="index"/> to the next
    /// vertex, wrapping from the last vertex back to the first.
    /// </summary>
    /// <param name="index">The zero-based edge index, in [0, <see cref="Count"/>).</param>
    /// <returns>The directed edge. For a counter-clockwise polygon its <see cref="LineSegment2D.Normal"/> points inward.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside [0, <see cref="Count"/>).</exception>
    public LineSegment2D GetEdge(int index)
    {
        if ((uint)index >= (uint)_vertices.Length)
        {
            ThrowEdgeIndex(index, _vertices.Length);
        }

        int next = index + 1 == _vertices.Length ? 0 : index + 1;
        return LineSegment2D.CreateUnchecked(_vertices[index], _vertices[next]);
    }

    /// <summary>
    /// <see langword="true"/> if the view has at least 3 vertices and all of them are finite.
    /// </summary>
    /// <remarks>Views built with the public constructor are always valid; <c>default(PolygonView2D)</c> is not.</remarks>
    public bool IsValid
    {
        get
        {
            if (_vertices.Length < 3)
            {
                return false;
            }

            foreach (Point2D vertex in _vertices)
            {
                if (!vertex.IsValid)
                {
                    return false;
                }
            }

            return true;
        }
    }

    // ---- Measures ----

    /// <summary>
    /// The signed area (shoelace formula): positive when the vertices run counter-clockwise,
    /// negative when clockwise.
    /// </summary>
    /// <remarks>Coordinates are taken relative to the first vertex to reduce rounding error far from the origin.</remarks>
    public float SignedArea
    {
        get
        {
            ReadOnlySpan<Point2D> v = _vertices;
            if (v.Length < 3)
            {
                return 0f;
            }

            Point2D origin = v[0];
            float twiceArea = 0f;
            Vector2D previous = v[1] - origin;
            for (int i = 2; i < v.Length; i++)
            {
                Vector2D current = v[i] - origin;
                twiceArea += Vector2D.Cross(previous, current);
                previous = current;
            }

            return 0.5f * twiceArea;
        }
    }

    /// <summary>The (unsigned) area.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => MathF.Abs(SignedArea);
    }

    /// <summary>
    /// The orientation of the vertex order, or <see cref="Core.WindingOrder.Collinear"/> if the
    /// area is nearly zero relative to the polygon's size.
    /// </summary>
    /// <remarks>
    /// The zero-area test scales the tolerance by the size squared, as the conventions document
    /// specifies: <c>|SignedArea| ≤ ε · max(width, height)²</c> of the bounding box.
    /// </remarks>
    public WindingOrder WindingOrder
    {
        get
        {
            float signedArea = SignedArea;
            Rectangle2D bounds = Bounds;
            float size = MathF.Max(bounds.Width, bounds.Height);
            float threshold = Math2D.DefaultTolerance * size * size;
            return signedArea > threshold ? WindingOrder.CounterClockwise
                : signedArea < -threshold ? WindingOrder.Clockwise
                : WindingOrder.Collinear;
        }
    }

    /// <summary>The perimeter: the sum of all edge lengths, including the closing edge.</summary>
    public float Perimeter
    {
        get
        {
            ReadOnlySpan<Point2D> v = _vertices;
            if (v.IsEmpty)
            {
                return 0f;
            }

            float perimeter = v[^1].DistanceTo(v[0]);
            for (int i = 1; i < v.Length; i++)
            {
                perimeter += v[i - 1].DistanceTo(v[i]);
            }

            return perimeter;
        }
    }

    /// <summary>
    /// The centroid (center of area). For a polygon with (nearly) zero area, the average of the
    /// vertices.
    /// </summary>
    public Point2D Centroid
    {
        get
        {
            ReadOnlySpan<Point2D> v = _vertices;
            if (v.IsEmpty)
            {
                return Point2D.Origin;
            }

            Point2D origin = v[0];
            float twiceArea = 0f, cx = 0f, cy = 0f;
            Vector2D previous = v[1 % v.Length] - origin;
            for (int i = 2; i < v.Length; i++)
            {
                Vector2D current = v[i] - origin;
                float cross = Vector2D.Cross(previous, current);
                twiceArea += cross;
                cx += (previous.X + current.X) * cross;
                cy += (previous.Y + current.Y) * cross;
                previous = current;
            }

            if (WindingOrder == WindingOrder.Collinear)
            {
                float sx = 0f, sy = 0f;
                foreach (Point2D vertex in v)
                {
                    sx += vertex.X - origin.X;
                    sy += vertex.Y - origin.Y;
                }

                return Point2D.CreateUnchecked(origin.X + sx / v.Length, origin.Y + sy / v.Length);
            }

            float scale = 1f / (3f * twiceArea);
            return Point2D.CreateUnchecked(origin.X + cx * scale, origin.Y + cy * scale);
        }
    }

    /// <summary>The smallest axis-aligned rectangle containing all vertices.</summary>
    public Rectangle2D Bounds
    {
        get
        {
            ReadOnlySpan<Point2D> v = _vertices;
            if (v.IsEmpty)
            {
                return default;
            }

            float minX = v[0].X, minY = v[0].Y, maxX = minX, maxY = minY;
            for (int i = 1; i < v.Length; i++)
            {
                Point2D p = v[i];
                minX = MathF.Min(minX, p.X);
                minY = MathF.Min(minY, p.Y);
                maxX = MathF.Max(maxX, p.X);
                maxY = MathF.Max(maxY, p.Y);
            }

            return Rectangle2D.CreateUnchecked(Point2D.CreateUnchecked(minX, minY), Point2D.CreateUnchecked(maxX, maxY));
        }
    }

    /// <summary>
    /// <see langword="true"/> if the polygon is strictly convex or convex with collinear vertices:
    /// every turn is in the same direction and the boundary winds around exactly once.
    /// </summary>
    /// <remarks>
    /// Collinear and repeated vertices are ignored. Self-intersecting "star" polygons, whose
    /// turns all share a direction but wind around more than once, are not convex. A polygon with
    /// zero area (all vertices collinear) is not convex. Either winding order can be convex.
    /// </remarks>
    public bool IsConvex
    {
        get
        {
            ReadOnlySpan<Point2D> v = _vertices;
            int n = v.Length;
            if (n < 3)
            {
                return false;
            }

            int sign = 0;
            float totalTurn = 0f;
            Vector2D previousEdge = Vector2D.Zero;

            // Find the last non-degenerate edge to seed the turn sequence.
            for (int i = n - 1; i >= 0 && previousEdge.IsNearlyZero; i--)
            {
                previousEdge = v[(i + 1) % n] - v[i];
            }

            if (previousEdge.IsNearlyZero)
            {
                return false;
            }

            for (int i = 0; i < n; i++)
            {
                Vector2D edge = v[(i + 1) % n] - v[i];
                if (edge.IsNearlyZero)
                {
                    continue;
                }

                float cross = Vector2D.Cross(previousEdge, edge);
                float threshold = Math2D.DefaultTolerance * previousEdge.Magnitude * edge.Magnitude;
                if (cross > threshold || cross < -threshold)
                {
                    int turn = cross > 0f ? 1 : -1;
                    if (sign == 0)
                    {
                        sign = turn;
                    }
                    else if (turn != sign)
                    {
                        return false;
                    }
                }

                totalTurn += previousEdge.SignedAngleTo(edge);
                previousEdge = edge;
            }

            // A simple convex polygon turns through exactly ±2π in total.
            return sign != 0 && MathF.Abs(MathF.Abs(totalTurn) - Math2D.Tau) < 1e-3f;
        }
    }

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the polygon or on
    /// its boundary.
    /// </summary>
    /// <remarks>
    /// Points within <see cref="Math2D.DefaultTolerance"/> of an edge count as on the boundary.
    /// Otherwise the nonzero winding rule decides, which works for either winding order and for
    /// concave polygons.
    /// </remarks>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the point is inside or on the boundary.</returns>
    public bool Contains(Point2D point)
    {
        ReadOnlySpan<Point2D> v = _vertices;
        int n = v.Length;
        const float toleranceSquared = Math2D.DefaultTolerance * Math2D.DefaultTolerance;
        int winding = 0;

        for (int i = 0; i < n; i++)
        {
            Point2D a = v[i];
            Point2D b = v[i + 1 == n ? 0 : i + 1];

            if (LineSegment2D.CreateUnchecked(a, b).DistanceSquaredTo(point) <= toleranceSquared)
            {
                return true;
            }

            // Sunday's winding-number algorithm: count signed crossings of the upward ray.
            float side = Vector2D.Cross(b - a, point - a);
            if (a.Y <= point.Y)
            {
                if (b.Y > point.Y && side > 0f)
                {
                    winding++;
                }
            }
            else if (b.Y <= point.Y && side < 0f)
            {
                winding--;
            }
        }

        return winding != 0;
    }

    /// <summary>
    /// Returns the point of the polygon nearest to <paramref name="point"/>: the point itself if it
    /// is inside, otherwise the nearest point on an edge.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the polygon.</returns>
    public Point2D ClosestPoint(Point2D point)
    {
        if (Contains(point))
        {
            return point;
        }

        ReadOnlySpan<Point2D> v = _vertices;
        int n = v.Length;
        Point2D best = point;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < n; i++)
        {
            Point2D candidate = LineSegment2D.CreateUnchecked(v[i], v[i + 1 == n ? 0 : i + 1]).ClosestPoint(point);
            float distance = candidate.DistanceSquaredTo(point);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// Returns the point on the polygon's boundary (its edges) nearest to
    /// <paramref name="point"/>, whether the point is inside or outside.
    /// </summary>
    /// <remarks>Unlike <see cref="ClosestPoint"/>, a point inside the polygon is projected onto the nearest edge.</remarks>
    /// <param name="point">The query point.</param>
    /// <param name="edgeIndex">The index of the edge containing the returned point (see <see cref="GetEdge"/>); the lowest index wins ties.</param>
    /// <returns>The nearest boundary point.</returns>
    public Point2D ClosestPointOnBoundary(Point2D point, out int edgeIndex)
    {
        ReadOnlySpan<Point2D> v = _vertices;
        int n = v.Length;
        Point2D best = point;
        float bestDistance = float.PositiveInfinity;
        edgeIndex = -1;
        for (int i = 0; i < n; i++)
        {
            Point2D candidate = LineSegment2D.CreateUnchecked(v[i], v[i + 1 == n ? 0 : i + 1]).ClosestPoint(point);
            float distance = candidate.DistanceSquaredTo(point);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
                edgeIndex = i;
            }
        }

        return best;
    }

    // ---- Formatting ----

    /// <summary>
    /// Returns the view formatted as <c>PolygonView2D { Count = n }</c> using the invariant
    /// culture. The vertices are not listed.
    /// </summary>
    /// <returns>A string representation of the view.</returns>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "PolygonView2D {{ Count = {0} }}", _vertices.Length);

    // ---- Throw helpers ----

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowTooFewVertices(int count) =>
        throw new ArgumentException($"A polygon needs at least 3 vertices, but {count} were given.", "vertices");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowEdgeIndex(int index, int count) =>
        throw new ArgumentOutOfRangeException(nameof(index), index, $"Edge index must be in [0, {count}).");
}
