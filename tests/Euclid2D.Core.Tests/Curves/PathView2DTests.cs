using Xunit;

namespace Euclid2D.Core.Tests;

public class PathView2DTests
{
    private const float Precision = 1e-4f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // Two straight segments: (0, 0) → (3, 0) (length 3), then (3, 0) → (3, 1) (length 1).
    private static Point2D[] LPath()
    {
        CubicBezier2D a = CubicBezier2D.FromLineSegment(new LineSegment2D(Point2D.Origin, new Point2D(3f, 0f)));
        CubicBezier2D b = CubicBezier2D.FromLineSegment(new LineSegment2D(new Point2D(3f, 0f), new Point2D(3f, 1f)));
        return [a.P0, a.P1, a.P2, a.P3, b.P1, b.P2, b.P3];
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_RequiresThreeNPlusOnePoints()
    {
        var path = new PathView2D(LPath());
        Assert.Equal(2, path.SegmentCount);
        Assert.Equal(7, path.ControlPoints.Length);
        Assert.True(path.IsValid);

        Assert.Equal("controlPoints", Assert.Throws<ArgumentException>(() => { _ = new PathView2D(new Point2D[3]); }).ParamName);
        Assert.Equal("controlPoints", Assert.Throws<ArgumentException>(() => { _ = new PathView2D(new Point2D[5]); }).ParamName);
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("controlPoints", Assert.Throws<ArgumentException>(() => { _ = new PathView2D(new[] { Point2D.Origin, bad, Point2D.Origin, Point2D.Origin }); }).ParamName);
        Assert.False(default(PathView2D).IsValid);
    }

    [Fact]
    public void Segments_ShareEndpoints()
    {
        var path = new PathView2D(LPath());

        Assert.Equal(path.GetSegment(0).P3, path.GetSegment(1).P0);
        Assert.Equal(Point2D.Origin, path.StartPoint);
        Assert.Equal(new Point2D(3f, 1f), path.EndPoint);
        Assert.False(path.IsClosed);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PathView2D(LPath()).GetSegment(2));
    }

    // ---- Evaluation ----

    [Fact]
    public void GlobalParameter_IsDividedEvenlyAcrossSegments()
    {
        var path = new PathView2D(LPath());

        AssertApprox(1.5f, 0f, path.PointAt(0.25f));    // halfway along segment 0
        AssertApprox(3f, 0f, path.PointAt(0.5f));       // the joint
        AssertApprox(3f, 0.5f, path.PointAt(0.75f));    // halfway along segment 1
        AssertApprox(3f, 1f, path.PointAt(1f));
        AssertApprox(-1.5f, 0f, path.PointAt(-0.25f));  // extrapolates segment 0
    }

    [Fact]
    public void Derivative_UsesChainRule_TangentFollowsSegments()
    {
        var path = new PathView2D(LPath());

        Assert.True(path.DerivativeAt(0.25f).ApproximatelyEquals(new Vector2D(6f, 0f), 1e-3f));   // 3 per unit local t, × 2
        Assert.True(path.DerivativeAt(0.75f).ApproximatelyEquals(new Vector2D(0f, 2f), 1e-3f));
        Assert.True(path.TangentAt(0.1f).ApproximatelyEquals(Vector2D.UnitX));
        Assert.True(path.TangentAt(0.9f).ApproximatelyEquals(Vector2D.UnitY));
        Assert.True(path.NormalAt(0.1f).ApproximatelyEquals(Vector2D.UnitY));
        Assert.Equal("t", Assert.Throws<ArgumentException>(() => new PathView2D(LPath()).PointAt(float.NaN)).ParamName);
    }

    // ---- Length & arc-length lookup ----

    [Fact]
    public void Length_And_ParameterAtLength()
    {
        var path = new PathView2D(LPath());

        Assert.Equal(4f, path.Length, Precision);
        AssertApprox(2f, 0f, path.PointAtLength(2f));
        AssertApprox(3f, 0.5f, path.PointAtLength(3.5f));
        Assert.Equal(0f, path.ParameterAtLength(-1f));
        Assert.Equal(1f, path.ParameterAtLength(10f));
        Assert.Equal(0.5f, path.ParameterAtLength(3f), Precision);
    }

    [Fact]
    public void ArcLengthTable_MatchesDirectLookup()
    {
        var path = new PathView2D(LPath());
        Span<float> table = stackalloc float[path.GetArcLengthTableLength()];

        Assert.True(path.TryBuildArcLengthTable(table, out int written));
        Assert.Equal(3, written);
        Assert.Equal(0f, table[0]);
        Assert.Equal(3f, table[1], Precision);
        Assert.Equal(4f, table[2], Precision);

        for (float d = -0.5f; d <= 4.5f; d += 0.25f)
        {
            Assert.Equal(path.ParameterAtLength(d), path.ParameterAtLength(d, table), Precision);
        }

        Assert.False(path.TryBuildArcLengthTable(stackalloc float[2], out written));
        Assert.Equal(0, written);
        Assert.Equal("arcLengthTable", Assert.Throws<ArgumentException>(() => new PathView2D(LPath()).ParameterAtLength(1f, new float[2])).ParamName);
    }

    [Fact]
    public void ConstantSpeedMotion_AcrossSegmentsOfDifferentLengths()
    {
        var circle = new Arc2D(Point2D.Origin, 2f, 0f, Math2D.Tau);
        Span<Point2D> points = stackalloc Point2D[circle.GetCubicBezierPointCount()];
        circle.TryWriteCubicBeziers(points, out _);
        var path = new PathView2D(points);
        Span<float> table = stackalloc float[path.GetArcLengthTableLength()];
        path.TryBuildArcLengthTable(table, out _);

        Assert.True(path.IsClosed);
        float length = table[^1];
        Point2D previous = path.PointAt(path.ParameterAtLength(0f, table));
        for (int i = 1; i <= 40; i++)
        {
            Point2D current = path.PointAt(path.ParameterAtLength(length * i / 40f, table));
            Assert.Equal(length / 40f, previous.DistanceTo(current), 2e-3f);
            previous = current;
        }
    }

    // ---- Bounds & formatting ----

    [Fact]
    public void Bounds_UnionOfSegments()
    {
        Assert.True(new PathView2D(LPath()).Bounds.ApproximatelyEquals(new Rectangle2D(Point2D.Origin, new Point2D(3f, 1f))));
        Assert.Equal("PathView2D { SegmentCount = 2 }", new PathView2D(LPath()).ToString());
    }

    // ---- Allocation ----

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        Point2D[] points = LPath();
        float sink = RunHotPath(points);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            sink += RunHotPath(points);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(ReadOnlySpan<Point2D> points)
    {
        var path = new PathView2D(points);
        Span<float> table = stackalloc float[3];
        path.TryBuildArcLengthTable(table, out int written);
        float total = written + path.SegmentCount + path.StartPoint.X + path.EndPoint.Y + path.GetSegment(1).P3.Y;
        total += path.PointAt(0.3f).X + path.DerivativeAt(0.3f).X + path.TangentAt(0.6f).Y + path.NormalAt(0.6f).X;
        total += path.Length + path.Bounds.Max.X + path.ParameterAtLength(1f) + path.ParameterAtLength(3.5f, table);
        total += path.PointAtLength(2f).X + path.GetArcLengthTableLength();
        total += path.IsClosed ? 1f : 0f;
        total += path.IsValid ? 1f : 0f;
        return total;
    }
}
