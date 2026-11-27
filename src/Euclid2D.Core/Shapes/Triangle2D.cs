using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core;

/// <summary>
/// An immutable triangle with vertices <see cref="A"/>, <see cref="B"/>, and <see cref="C"/>.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. The vertex order defines
/// the <see cref="WindingOrder"/>: counter-clockwise (positive <see cref="SignedArea"/>) is the
/// positive winding. Use <see cref="ToCounterClockwise"/> to canonicalize.
/// </para>
/// <para>
/// A degenerate triangle (collinear or coincident vertices) is allowed and valid, like a
/// zero-length segment. It has (nearly) zero area, no circumcircle, and no barycentric
/// coordinates; it contains only the points on its edges. Collinearity uses the
/// scale-independent rule <c>|cross(B − A, C − A)| ≤ ε · |B − A| · |C − A|</c> from
/// <c>docs/COORDINATE-AND-WINDING-CONVENTIONS.md</c>.
/// </para>
/// <para>
/// Equality is exact and order-sensitive: the same triangle with its vertices listed in a
/// different order is not equal. The struct is 24 bytes, so methods take it by
/// <see langword="in"/>.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Triangle2D : IShape2D
{
    /// <summary>The first vertex.</summary>
    public Point2D A { get; }

    /// <summary>The second vertex.</summary>
    public Point2D B { get; }

    /// <summary>The third vertex.</summary>
    public Point2D C { get; }

    /// <summary>
    /// Creates the triangle with vertices <paramref name="a"/>, <paramref name="b"/>, and
    /// <paramref name="c"/>, in that order.
    /// </summary>
    /// <param name="a">The first vertex. Must be finite.</param>
    /// <param name="b">The second vertex. Must be finite.</param>
    /// <param name="c">The third vertex. Must be finite.</param>
    /// <exception cref="ArgumentException">A vertex is not finite.</exception>
    public Triangle2D(Point2D a, Point2D b, Point2D c)
    {
        Math2D.ValidateFinite(a, nameof(a));
        Math2D.ValidateFinite(b, nameof(b));
        Math2D.ValidateFinite(c, nameof(c));

        A = a;
        B = b;
        C = c;
    }

    // The unused parameter only distinguishes this overload from the public constructor.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Triangle2D(Point2D a, Point2D b, Point2D c, bool _)
    {
        A = a;
        B = b;
        C = c;
    }

    /// <summary>
    /// Creates a triangle without validation. Intended for internal code whose results are
    /// already known to be valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Triangle2D CreateUnchecked(Point2D a, Point2D b, Point2D c) => new(a, b, c, false);

    // ---- Properties ----

    /// <summary><see langword="true"/> if all vertices are finite. Degenerate triangles are valid.</summary>
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => A.IsValid && B.IsValid && C.IsValid;
    }

    /// <summary>
    /// The signed area: positive when the vertices are counter-clockwise, negative when clockwise.
    /// </summary>
    public float SignedArea
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 0.5f * Vector2D.Cross(B - A, C - A);
    }

    /// <summary>The (unsigned) area.</summary>
    public float Area
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => MathF.Abs(SignedArea);
    }

    /// <summary>
    /// The orientation of the vertex order, or <see cref="Core.WindingOrder.Collinear"/> if the
    /// vertices are collinear within the scale-independent tolerance.
    /// </summary>
    public WindingOrder WindingOrder
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            Vector2D ab = B - A;
            Vector2D ac = C - A;
            float cross = Vector2D.Cross(ab, ac);
            float threshold = Math2D.DefaultTolerance * MathF.Sqrt(ab.MagnitudeSquared * ac.MagnitudeSquared);
            return cross > threshold ? WindingOrder.CounterClockwise
                : cross < -threshold ? WindingOrder.Clockwise
                : WindingOrder.Collinear;
        }
    }

    /// <summary>
    /// <see langword="true"/> if the vertices are collinear or coincident within tolerance (see
    /// <see cref="WindingOrder"/>).
    /// </summary>
    public bool IsDegenerate
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => WindingOrder == WindingOrder.Collinear;
    }

    /// <summary>The perimeter: the sum of the three edge lengths.</summary>
    public float Perimeter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => A.DistanceTo(B) + B.DistanceTo(C) + C.DistanceTo(A);
    }

    /// <summary>The centroid: the average of the three vertices.</summary>
    public Point2D Centroid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Point2D.CreateUnchecked((A.X + B.X + C.X) / 3f, (A.Y + B.Y + C.Y) / 3f);
    }

    /// <summary>The smallest axis-aligned rectangle containing the triangle.</summary>
    public Rectangle2D Bounds
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Rectangle2D.CreateUnchecked(
            Point2D.CreateUnchecked(MathF.Min(A.X, MathF.Min(B.X, C.X)), MathF.Min(A.Y, MathF.Min(B.Y, C.Y))),
            Point2D.CreateUnchecked(MathF.Max(A.X, MathF.Max(B.X, C.X)), MathF.Max(A.Y, MathF.Max(B.Y, C.Y))));
    }

    /// <summary>
    /// The incenter: the center of the inscribed circle, where the angle bisectors meet. Always
    /// inside the triangle.
    /// </summary>
    /// <remarks>
    /// The vertices weighted by the lengths of the opposite edges. For a triangle whose vertices
    /// all coincide, returns <see cref="A"/>.
    /// </remarks>
    public Point2D Incenter
    {
        get
        {
            float a = B.DistanceTo(C);
            float b = C.DistanceTo(A);
            float c = A.DistanceTo(B);
            float sum = a + b + c;
            if (sum == 0f)
            {
                return A;
            }

            return Point2D.CreateUnchecked(
                (a * A.X + b * B.X + c * C.X) / sum,
                (a * A.Y + b * B.Y + c * C.Y) / sum);
        }
    }

    /// <summary>The edge from <see cref="A"/> to <see cref="B"/>.</summary>
    public LineSegment2D EdgeAB
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LineSegment2D.CreateUnchecked(A, B);
    }

    /// <summary>The edge from <see cref="B"/> to <see cref="C"/>.</summary>
    public LineSegment2D EdgeBC
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LineSegment2D.CreateUnchecked(B, C);
    }

    /// <summary>The edge from <see cref="C"/> to <see cref="A"/>.</summary>
    public LineSegment2D EdgeCA
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LineSegment2D.CreateUnchecked(C, A);
    }

    // ---- Circumcircle & barycentric coordinates ----

    /// <summary>
    /// Attempts to compute the circumcircle: the circle through all three vertices.
    /// </summary>
    /// <param name="circumcircle">When this method returns <see langword="true"/>, the circumcircle; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the triangle is not degenerate (collinear vertices have no circumcircle).</returns>
    public bool TryGetCircumcircle(out Circle2D circumcircle)
    {
        if (IsDegenerate)
        {
            circumcircle = default;
            return false;
        }

        Vector2D b = B - A;
        Vector2D c = C - A;
        float d = 2f * Vector2D.Cross(b, c);
        float bb = b.MagnitudeSquared;
        float cc = c.MagnitudeSquared;
        var offset = Vector2D.CreateUnchecked((c.Y * bb - b.Y * cc) / d, (b.X * cc - c.X * bb) / d);
        circumcircle = Circle2D.CreateUnchecked(A + offset, offset.Magnitude);
        return true;
    }

    /// <summary>The circumcircle: the circle through all three vertices.</summary>
    /// <exception cref="InvalidOperationException">The triangle is degenerate (see <see cref="IsDegenerate"/>), so it has no circumcircle.</exception>
    public Circle2D Circumcircle
    {
        get
        {
            if (!TryGetCircumcircle(out Circle2D circle))
            {
                ThrowDegenerate("circumcircle");
            }

            return circle;
        }
    }

    /// <summary>
    /// Attempts to compute the barycentric coordinates of <paramref name="point"/>: the weights
    /// <c>(wa, wb, wc)</c>, summing to 1, with <c>point = wa·A + wb·B + wc·C</c>.
    /// </summary>
    /// <remarks>
    /// All three weights lie in [0, 1] exactly when the point is inside the triangle (or on its
    /// boundary). They are independent of the winding order. Useful for interpolating per-vertex
    /// values (colors, texture coordinates) across the triangle.
    /// </remarks>
    /// <param name="point">The point to express.</param>
    /// <param name="weightA">The weight of <see cref="A"/>.</param>
    /// <param name="weightB">The weight of <see cref="B"/>.</param>
    /// <param name="weightC">The weight of <see cref="C"/>.</param>
    /// <returns><see langword="true"/> if the triangle is not degenerate; otherwise <see langword="false"/> and all weights are 0.</returns>
    public bool TryGetBarycentricCoordinates(Point2D point, out float weightA, out float weightB, out float weightC)
    {
        if (IsDegenerate)
        {
            weightA = weightB = weightC = 0f;
            return false;
        }

        Vector2D v0 = B - A;
        Vector2D v1 = C - A;
        Vector2D v2 = point - A;
        float inverseDenominator = 1f / Vector2D.Cross(v0, v1);
        weightB = Vector2D.Cross(v2, v1) * inverseDenominator;
        weightC = Vector2D.Cross(v0, v2) * inverseDenominator;
        weightA = 1f - weightB - weightC;
        return true;
    }

    // ---- Point queries ----

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="point"/> lies inside the triangle or on
    /// its boundary, for either winding order.
    /// </summary>
    /// <remarks>
    /// Uses edge sign tests (no division). A degenerate triangle contains the points within
    /// <see cref="Math2D.DefaultTolerance"/> of its edges.
    /// </remarks>
    /// <param name="point">The point to test.</param>
    /// <returns><see langword="true"/> if the point is inside or on the boundary.</returns>
    public bool Contains(Point2D point)
    {
        if (IsDegenerate)
        {
            const float toleranceSquared = Math2D.DefaultTolerance * Math2D.DefaultTolerance;
            return EdgeAB.DistanceSquaredTo(point) <= toleranceSquared
                || EdgeBC.DistanceSquaredTo(point) <= toleranceSquared
                || EdgeCA.DistanceSquaredTo(point) <= toleranceSquared;
        }

        float d1 = Vector2D.Cross(B - A, point - A);
        float d2 = Vector2D.Cross(C - B, point - B);
        float d3 = Vector2D.Cross(A - C, point - C);
        bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNegative && hasPositive);
    }

    /// <summary>
    /// Returns the point of the triangle nearest to <paramref name="point"/>: the point itself if
    /// it is inside, otherwise the nearest point on an edge.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <returns>The nearest point in the triangle.</returns>
    public Point2D ClosestPoint(Point2D point)
    {
        if (Contains(point))
        {
            return point;
        }

        Point2D best = EdgeAB.ClosestPoint(point);
        float bestDistance = best.DistanceSquaredTo(point);

        Point2D candidate = EdgeBC.ClosestPoint(point);
        float distance = candidate.DistanceSquaredTo(point);
        if (distance < bestDistance)
        {
            best = candidate;
            bestDistance = distance;
        }

        candidate = EdgeCA.ClosestPoint(point);
        if (candidate.DistanceSquaredTo(point) < bestDistance)
        {
            best = candidate;
        }

        return best;
    }

    // ---- Vertices & transformations ----

    /// <summary>
    /// Writes the vertices <see cref="A"/>, <see cref="B"/>, <see cref="C"/> into
    /// <paramref name="destination"/>, in order.
    /// </summary>
    /// <param name="destination">The buffer to write to. Must have room for at least 3 points; only the first 3 are written.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is shorter than 3.</exception>
    public void GetVertices(Span<Point2D> destination)
    {
        if (destination.Length < 3)
        {
            ThrowVerticesTooShort(destination.Length);
        }

        destination[0] = A;
        destination[1] = B;
        destination[2] = C;
    }

    /// <summary>
    /// Returns this triangle with counter-clockwise winding: unchanged if it is already
    /// counter-clockwise or degenerate, otherwise with <see cref="B"/> and <see cref="C"/> swapped.
    /// </summary>
    /// <returns>The same triangle with positive (or zero) signed area.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Triangle2D ToCounterClockwise() =>
        WindingOrder == WindingOrder.Clockwise ? CreateUnchecked(A, C, B) : this;

    /// <summary>Returns this triangle moved by <paramref name="offset"/>.</summary>
    /// <param name="offset">The displacement. Must be finite.</param>
    /// <returns>The translated triangle.</returns>
    /// <exception cref="ArgumentException"><paramref name="offset"/> is not finite.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Triangle2D Translate(Vector2D offset)
    {
        Math2D.ValidateFinite(offset, nameof(offset));
        return CreateUnchecked(A + offset, B + offset, C + offset);
    }

    /// <summary>
    /// Returns this triangle with each vertex transformed by <paramref name="matrix"/>. Triangles
    /// are closed under affine transforms, so the result is exact.
    /// </summary>
    /// <remarks>
    /// A matrix with a negative determinant reverses the winding order. Not validated against
    /// overflow.
    /// </remarks>
    /// <param name="matrix">The affine transform to apply.</param>
    /// <returns>The transformed triangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Triangle2D Transform(in Matrix2D matrix) =>
        CreateUnchecked(matrix.TransformPoint(A), matrix.TransformPoint(B), matrix.TransformPoint(C));

    // ---- Approximate equality ----

    /// <summary>
    /// Returns <see langword="true"/> if corresponding vertices are each closer than
    /// <see cref="Math2D.DefaultTolerance"/> (1e-5).
    /// </summary>
    /// <remarks>Order-sensitive.</remarks>
    /// <param name="other">The triangle to compare with.</param>
    /// <returns><see langword="true"/> if all three vertices are approximately equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Triangle2D other) =>
        A.ApproximatelyEquals(other.A) && B.ApproximatelyEquals(other.B) && C.ApproximatelyEquals(other.C);

    /// <summary>
    /// Returns <see langword="true"/> if corresponding vertices are each closer than
    /// <paramref name="tolerance"/>.
    /// </summary>
    /// <remarks>Order-sensitive.</remarks>
    /// <param name="other">The triangle to compare with.</param>
    /// <param name="tolerance">The maximum distance between corresponding vertices. Must be non-negative.</param>
    /// <returns><see langword="true"/> if all three vertices are approximately equal.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ApproximatelyEquals(in Triangle2D other, float tolerance) =>
        A.ApproximatelyEquals(other.A, tolerance) && B.ApproximatelyEquals(other.B, tolerance)
        && C.ApproximatelyEquals(other.C, tolerance);

    // ---- Deconstruct, equality, formatting ----

    /// <summary>Deconstructs the triangle into its vertices.</summary>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out Point2D a, out Point2D b, out Point2D c)
    {
        a = A;
        b = B;
        c = C;
    }

    /// <summary>
    /// Returns <see langword="true"/> if corresponding vertices are exactly equal.
    /// </summary>
    /// <remarks>
    /// Exact, order-sensitive comparison following <see cref="float.Equals(float)"/> semantics.
    /// Use <see cref="ApproximatelyEquals(in Triangle2D)"/> for computed values.
    /// The compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> of this record struct
    /// delegate to this method, so they share its semantics (NaN equals NaN, -0 equals +0).
    /// </remarks>
    /// <param name="other">The triangle to compare with.</param>
    /// <returns><see langword="true"/> if the triangles are exactly equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Triangle2D other) => A.Equals(other.A) && B.Equals(other.B) && C.Equals(other.C);

    /// <summary>Returns a hash code consistent with <see cref="Equals(Triangle2D)"/>.</summary>
    /// <returns>A hash code for this triangle.</returns>
    public override int GetHashCode() => HashCode.Combine(
        Math2D.NormalizeForHash(A.X), Math2D.NormalizeForHash(A.Y),
        Math2D.NormalizeForHash(B.X), Math2D.NormalizeForHash(B.Y),
        Math2D.NormalizeForHash(C.X), Math2D.NormalizeForHash(C.Y));

    /// <summary>
    /// Returns the triangle formatted as <c>Triangle2D { A = (x, y), B = (x, y), C = (x, y) }</c>
    /// using the invariant culture.
    /// </summary>
    /// <returns>A string representation of the triangle.</returns>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "Triangle2D {{ A = {0}, B = {1}, C = {2} }}", A, B, C);

    // ---- Throw helpers ----

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowDegenerate(string what) =>
        throw new InvalidOperationException($"A degenerate (collinear) triangle has no {what}.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowVerticesTooShort(int length) =>
        throw new ArgumentException($"Destination must have room for 3 vertices, but its length is {length}.", "destination");
}
