using Xunit;

namespace Euclid2D.Core.Tests;

public class PolygonView2DTests
{
    private const float Precision = 1e-5f;

    // Counter-clockwise unit square scaled by 2.
    private static readonly Point2D[] Square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];

    // Concave "L": a 3×3 square with the top-right 2×2 removed (area 5), counter-clockwise.
    private static readonly Point2D[] LShape = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];

    // Pentagram (self-intersecting star), counter-clockwise turns.
    private static Point2D[] Pentagram()
    {
        var points = new Point2D[5];
        for (int i = 0; i < 5; i++)
        {
            float angle = Math2D.HalfPi + i * 2f * Math2D.Tau / 5f;
            points[i] = new Point2D(MathF.Cos(angle), MathF.Sin(angle));
        }

        return points;
    }

    private static Point2D[] Reversed(Point2D[] points)
    {
        var copy = (Point2D[])points.Clone();
        Array.Reverse(copy);
        return copy;
    }

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_WrapsVertices()
    {
        var polygon = new PolygonView2D(Square);

        Assert.Equal(4, polygon.Count);
        Assert.Equal(new Point2D(2f, 2f), polygon[2]);
        Assert.True(polygon.Vertices.SequenceEqual(Square));
        Assert.True(polygon.IsValid);
    }

    [Fact]
    public void Constructor_RejectsTooFewOrNonFiniteVertices()
    {
        Assert.Equal("vertices", Assert.Throws<ArgumentException>(() => { _ = new PolygonView2D(new Point2D[2]); }).ParamName);
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("vertices", Assert.Throws<ArgumentException>(() => { _ = new PolygonView2D(new[] { Point2D.Origin, bad, Point2D.Origin }); }).ParamName);
        Assert.False(default(PolygonView2D).IsValid);
    }

    [Fact]
    public void WorksOverStackMemory()
    {
        Span<Point2D> buffer = stackalloc Point2D[3];
        buffer[0] = Point2D.Origin;
        buffer[1] = new Point2D(1f, 0f);
        buffer[2] = new Point2D(0f, 1f);

        Assert.Equal(0.5f, new PolygonView2D(buffer).SignedArea);
    }

    // ---- Edges ----

    [Fact]
    public void GetEdge_WrapsToFirstVertex()
    {
        var polygon = new PolygonView2D(Square);

        Assert.Equal(new LineSegment2D(new Point2D(0f, 2f), Point2D.Origin), polygon.GetEdge(3));
        Assert.Equal(new Vector2D(0f, 1f), polygon.GetEdge(0).Normal); // inward for a CCW polygon
        Assert.Throws<ArgumentOutOfRangeException>(() => new PolygonView2D(Square).GetEdge(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PolygonView2D(Square).GetEdge(-1));
    }

    // ---- Measures ----

    [Fact]
    public void SignedArea_AndWinding()
    {
        Assert.Equal(4f, new PolygonView2D(Square).SignedArea, Precision);
        Assert.Equal(-4f, new PolygonView2D(Reversed(Square)).SignedArea, Precision);
        Assert.Equal(4f, new PolygonView2D(Reversed(Square)).Area, Precision);
        Assert.Equal(5f, new PolygonView2D(LShape).Area, Precision);

        Assert.Equal(WindingOrder.CounterClockwise, new PolygonView2D(Square).WindingOrder);
        Assert.Equal(WindingOrder.Clockwise, new PolygonView2D(Reversed(Square)).WindingOrder);
        Point2D[] line = [new(0f, 0f), new(1f, 1f), new(2f, 2f), new(1f, 1f)];
        Assert.Equal(WindingOrder.Collinear, new PolygonView2D(line).WindingOrder);
    }

    [Fact]
    public void SignedArea_IsAccurateFarFromOrigin()
    {
        var offset = new Vector2D(1e5f, -1e5f);
        Point2D[] far = [Square[0] + offset, Square[1] + offset, Square[2] + offset, Square[3] + offset];

        Assert.Equal(4f, new PolygonView2D(far).SignedArea, 1e-3f);
    }

    [Fact]
    public void Perimeter_Centroid_Bounds()
    {
        var l = new PolygonView2D(LShape);

        Assert.Equal(12f, l.Perimeter, Precision);
        Assert.Equal(new Rectangle2D(Point2D.Origin, new Point2D(3f, 3f)), l.Bounds);

        // L-shape centroid: (3·(1.5, 0.5) + 2·(0.5, 2)) / 5 = (1.1, 1.1).
        Assert.Equal(1.1f, l.Centroid.X, Precision);
        Assert.Equal(1.1f, l.Centroid.Y, Precision);

        // Winding does not move the centroid.
        Assert.True(l.Centroid.ApproximatelyEquals(new PolygonView2D(Reversed(LShape)).Centroid));

        // Zero-area polygons fall back to the vertex average.
        Point2D[] line = [new(0f, 0f), new(2f, 0f), new(4f, 0f)];
        Assert.Equal(new Point2D(2f, 0f), new PolygonView2D(line).Centroid);
    }

    // ---- Convexity ----

    [Fact]
    public void IsConvex()
    {
        Assert.True(new PolygonView2D(Square).IsConvex);
        Assert.True(new PolygonView2D(Reversed(Square)).IsConvex);
        Assert.False(new PolygonView2D(LShape).IsConvex);
        Assert.False(new PolygonView2D(Pentagram()).IsConvex);

        // Collinear and repeated vertices are ignored.
        Point2D[] withExtras = [new(0f, 0f), new(1f, 0f), new(2f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];
        Assert.True(new PolygonView2D(withExtras).IsConvex);

        Point2D[] line = [new(0f, 0f), new(1f, 0f), new(2f, 0f)];
        Assert.False(new PolygonView2D(line).IsConvex);
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(0.5f, 0.5f, true)]
    [InlineData(0.5f, 2.5f, true)]
    [InlineData(2.5f, 0.5f, true)]
    [InlineData(2f, 2f, false)]      // in the notch
    [InlineData(1f, 2f, true)]       // on the inner edge
    [InlineData(3f, 0.5f, true)]     // on the outer edge
    [InlineData(0f, 0f, true)]       // vertex
    [InlineData(-0.1f, 1f, false)]
    [InlineData(1f, 1f, true)]       // reflex vertex
    public void Contains_ConcavePolygon_EitherWinding(float x, float y, bool expected)
    {
        var p = new Point2D(x, y);

        Assert.Equal(expected, new PolygonView2D(LShape).Contains(p));
        Assert.Equal(expected, new PolygonView2D(Reversed(LShape)).Contains(p));
    }

    [Fact]
    public void Contains_Pentagram_UsesNonzeroRule()
    {
        var star = new PolygonView2D(Pentagram());

        Assert.True(star.Contains(Point2D.Origin));          // center, winding 2
        Assert.True(star.Contains(new Point2D(0f, 0.8f)));   // tip, winding 1
        Assert.False(star.Contains(new Point2D(0.9f, 0.9f)));
    }

    [Fact]
    public void ClosestPoint()
    {
        var l = new PolygonView2D(LShape);

        Assert.Equal(new Point2D(0.5f, 0.5f), l.ClosestPoint(new Point2D(0.5f, 0.5f)));
        Assert.Equal(new Point2D(1f, 2f), l.ClosestPoint(new Point2D(1.4f, 2f)));    // from the notch
        Assert.Equal(new Point2D(3f, 1f), l.ClosestPoint(new Point2D(4f, 2f)));      // vertex
    }

    [Fact]
    public void ToString_ShowsCount()
    {
        Assert.Equal("PolygonView2D { Count = 6 }", new PolygonView2D(LShape).ToString());
    }

    // ---- Allocation ----

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        var p = new Point2D(2f, 2f);
        float sink = RunHotPath(LShape, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(LShape, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(ReadOnlySpan<Point2D> vertices, Point2D p)
    {
        var polygon = new PolygonView2D(vertices);
        float total = polygon.SignedArea + polygon.Area + polygon.Perimeter + polygon.Centroid.X;
        total += polygon.Bounds.Max.X + (int)polygon.WindingOrder + polygon.Count + polygon[1].X;
        total += polygon.IsConvex ? 1f : 0f;
        total += polygon.Contains(p) ? 1f : 0f;
        total += polygon.ClosestPoint(p).X + polygon.GetEdge(2).Length;
        total += polygon.IsValid ? 1f : 0f;
        return total;
    }
}
