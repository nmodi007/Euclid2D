using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Capsule2DTests
{
    private const float Precision = 1e-5f;

    // Horizontal capsule: core segment (0, 0)–(4, 0), radius 1.
    private static readonly Capsule2D Pill = new(Point2D.Origin, new Point2D(4f, 0f), 1f);

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresFields_AndValidates()
    {
        Assert.Equal(new Point2D(4f, 0f), Pill.PointB);
        Assert.Equal(1f, Pill.Radius);
        Assert.True(Pill.IsValid);

        Assert.Equal("radius", Assert.Throws<ArgumentOutOfRangeException>(() => new Capsule2D(Point2D.Origin, Point2D.Origin, -1f)).ParamName);
        Assert.Equal("radius", Assert.Throws<ArgumentException>(() => new Capsule2D(Point2D.Origin, Point2D.Origin, float.NaN)).ParamName);
        Assert.Equal("pointB", Assert.Throws<ArgumentException>(() => new Capsule2D(Point2D.Origin, Point2D.Origin + Vector2D.Zero / 0f, 1f)).ParamName);
    }

    // ---- Measures ----

    [Fact]
    public void Measures()
    {
        Assert.Equal(4f, Pill.SegmentLength);
        Assert.Equal(8f + MathF.PI, Pill.Area, Precision);
        Assert.Equal(8f + 2f * MathF.PI, Pill.Perimeter, Precision);
        Assert.Equal(new Point2D(2f, 0f), Pill.Centroid);
        Assert.Equal(new Rectangle2D(new Point2D(-1f, -1f), new Point2D(5f, 1f)), Pill.Bounds);
        Assert.Equal(new LineSegment2D(Point2D.Origin, new Point2D(4f, 0f)), Pill.Segment);
    }

    [Fact]
    public void Degenerate_CoincidentEndsIsACircle_ZeroRadiusIsASegment()
    {
        var circleLike = new Capsule2D(new Point2D(1f, 1f), new Point2D(1f, 1f), 2f);
        var circle = new Circle2D(new Point2D(1f, 1f), 2f);
        Assert.Equal(circle.Area, circleLike.Area, Precision);
        Assert.Equal(circle.Perimeter, circleLike.Perimeter, Precision);
        Assert.Equal(circle.Bounds, circleLike.Bounds);
        Assert.Equal(circle.ClosestPoint(new Point2D(5f, 1f)), circleLike.ClosestPoint(new Point2D(5f, 1f)));

        var segment = new Capsule2D(Point2D.Origin, new Point2D(2f, 0f), 0f);
        Assert.Equal(0f, segment.Area);
        Assert.True(segment.Contains(new Point2D(1f, 0f)));
        Assert.False(segment.Contains(new Point2D(1f, 0.01f)));
        Assert.Equal(new Point2D(1f, 0f), segment.ClosestPoint(new Point2D(1f, 3f)));
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(2f, 0f, true)]
    [InlineData(2f, 1f, true)]      // flat side
    [InlineData(5f, 0f, true)]      // cap tip
    [InlineData(-0.7f, 0.7f, true)] // inside the left cap
    [InlineData(-0.8f, 0.8f, false)]
    [InlineData(2f, 1.01f, false)]
    [InlineData(4.8f, 0.8f, false)] // inside the bounds, outside the cap
    public void Contains_IncludesBoundary(float x, float y, bool expected)
    {
        Assert.Equal(expected, Pill.Contains(new Point2D(x, y)));
    }

    [Fact]
    public void ClosestPoint_ProjectsFromCoreSegment()
    {
        var inside = new Point2D(3f, 0.5f);
        Assert.Equal(inside, Pill.ClosestPoint(inside));
        Assert.Equal(new Point2D(2f, 1f), Pill.ClosestPoint(new Point2D(2f, 7f)));
        Assert.Equal(new Point2D(2f, -1f), Pill.ClosestPoint(new Point2D(2f, -7f)));

        Point2D capPoint = Pill.ClosestPoint(new Point2D(7f, 4f)); // direction (3, 4) from (4, 0)
        Assert.Equal(4.6f, capPoint.X, Precision);
        Assert.Equal(0.8f, capPoint.Y, Precision);
    }

    [Fact]
    public void Translate()
    {
        Assert.Equal(new Capsule2D(new Point2D(1f, 2f), new Point2D(5f, 2f), 1f), Pill.Translate(new Vector2D(1f, 2f)));
        Assert.Equal("offset", Assert.Throws<ArgumentException>(() => Pill.Translate(Vector2D.Zero / 0f)).ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExactAndOrderSensitive()
    {
        var b = new Capsule2D(Point2D.Origin, new Point2D(4f, 0f), 1f + 1e-6f);

        Assert.False(Pill == b);
        Assert.True(Pill.ApproximatelyEquals(b));
        Assert.False(Pill.ApproximatelyEquals(new Capsule2D(new Point2D(4f, 0f), Point2D.Origin, 1f)));
        Assert.True(Pill.ApproximatelyEquals(new Capsule2D(Point2D.Origin, new Point2D(4f, 0f), 1.001f), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Pill.ApproximatelyEquals(Pill, -1f)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new Capsule2D(Point2D.Origin, new Point2D(4f, 0f), 0f);
        var b = new Capsule2D(new Point2D(-0f, -0f), new Point2D(4f, -0f), -0f);

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_And_ToString()
    {
        var (a, b, r) = Pill;
        Assert.Equal((Pill.PointA, Pill.PointB, Pill.Radius), (a, b, r));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal(
                "Capsule2D { PointA = (0, 0), PointB = (1.5, 0), Radius = 0.25 }",
                new Capsule2D(Point2D.Origin, new Point2D(1.5f, 0f), 0.25f).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // ---- Allocation ----

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        var other = new Capsule2D(new Point2D(1f, 1f), new Point2D(2f, 3f), 0.5f);
        var p = new Point2D(7f, 4f);
        float sink = RunHotPath(Pill, other, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Pill, other, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Capsule2D a, in Capsule2D b, Point2D p)
    {
        float total = a.SegmentLength + a.Area + a.Perimeter + a.Centroid.X + a.Bounds.Max.X + a.Segment.Length;
        total += a.Contains(p) ? 1f : 0f;
        total += a.ClosestPoint(p).X + a.Translate(Vector2D.UnitX).PointA.X;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
