using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Rectangle2DTests
{
    private const float Precision = 1e-6f;

    private static readonly Rectangle2D Unit = new(Point2D.Origin, new Point2D(1f, 1f));

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresCorners()
    {
        var r = new Rectangle2D(new Point2D(-1f, 2f), new Point2D(3f, 5f));

        Assert.Equal(new Point2D(-1f, 2f), r.Min);
        Assert.Equal(new Point2D(3f, 5f), r.Max);
        Assert.True(r.IsValid);
    }

    [Fact]
    public void Constructor_InvertedCorners_ThrowArgumentOutOfRange()
    {
        Assert.Equal("max", Assert.Throws<ArgumentOutOfRangeException>(() => new Rectangle2D(new Point2D(2f, 0f), new Point2D(1f, 1f))).ParamName);
        Assert.Equal("max", Assert.Throws<ArgumentOutOfRangeException>(() => new Rectangle2D(new Point2D(0f, 2f), new Point2D(1f, 1f))).ParamName);
    }

    [Fact]
    public void Constructor_NonFiniteCorner_ThrowsArgumentException()
    {
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;

        Assert.Equal("min", Assert.Throws<ArgumentException>(() => new Rectangle2D(bad, Point2D.Origin)).ParamName);
        Assert.Equal("max", Assert.Throws<ArgumentException>(() => new Rectangle2D(Point2D.Origin, bad)).ParamName);
    }

    [Fact]
    public void Constructor_ZeroSize_IsValidAndDegenerate()
    {
        var p = new Point2D(2f, 3f);
        var r = new Rectangle2D(p, p);

        Assert.True(r.IsValid);
        Assert.True(r.IsDegenerate);
        Assert.Equal(0f, r.Area);
        Assert.True(r.Contains(p));
        Assert.True(default(Rectangle2D).IsValid);
    }

    [Fact]
    public void XYWidthHeightConstructor()
    {
        var r = new Rectangle2D(1f, 2f, 3f, 4f);

        Assert.Equal(new Point2D(1f, 2f), r.Min);
        Assert.Equal(new Point2D(4f, 6f), r.Max);
        Assert.Equal(3f, r.Width);
        Assert.Equal(4f, r.Height);
    }

    [Fact]
    public void XYWidthHeightConstructor_Validates()
    {
        Assert.Equal("width", Assert.Throws<ArgumentOutOfRangeException>(() => new Rectangle2D(0f, 0f, -1f, 1f)).ParamName);
        Assert.Equal("height", Assert.Throws<ArgumentOutOfRangeException>(() => new Rectangle2D(0f, 0f, 1f, -1f)).ParamName);
        Assert.Equal("x", Assert.Throws<ArgumentException>(() => new Rectangle2D(float.NaN, 0f, 1f, 1f)).ParamName);
        Assert.Equal("width", Assert.Throws<ArgumentException>(() => new Rectangle2D(float.MaxValue, 0f, float.MaxValue, 1f)).ParamName);
    }

    // ---- Factories ----

    [Fact]
    public void FromCorners_OrdersAnyTwoCorners()
    {
        var expected = new Rectangle2D(new Point2D(-1f, 2f), new Point2D(3f, 5f));

        Assert.Equal(expected, Rectangle2D.FromCorners(new Point2D(3f, 5f), new Point2D(-1f, 2f)));
        Assert.Equal(expected, Rectangle2D.FromCorners(new Point2D(-1f, 5f), new Point2D(3f, 2f)));
        Assert.Equal(expected, Rectangle2D.FromCorners(new Point2D(-1f, 2f), new Point2D(3f, 5f)));
    }

    [Fact]
    public void FromCenterAndSize()
    {
        var r = Rectangle2D.FromCenterAndSize(new Point2D(1f, 1f), new Vector2D(4f, 2f));

        Assert.Equal(new Rectangle2D(new Point2D(-1f, 0f), new Point2D(3f, 2f)), r);
        Assert.Equal(new Point2D(1f, 1f), r.Center);
        Assert.Equal(new Vector2D(4f, 2f), r.Size);
        Assert.Equal("size", Assert.Throws<ArgumentOutOfRangeException>(() => Rectangle2D.FromCenterAndSize(Point2D.Origin, new Vector2D(-1f, 1f))).ParamName);
    }

    [Fact]
    public void FromPoints_ReturnsTightBounds()
    {
        ReadOnlySpan<Point2D> points = [new(1f, 5f), new(-2f, 3f), new(4f, -1f), new(0f, 0f)];

        Assert.Equal(new Rectangle2D(new Point2D(-2f, -1f), new Point2D(4f, 5f)), Rectangle2D.FromPoints(points));
    }

    [Fact]
    public void FromPoints_SinglePoint_IsZeroSize()
    {
        var p = new Point2D(2f, -3f);

        Assert.Equal(new Rectangle2D(p, p), Rectangle2D.FromPoints([p]));
    }

    [Fact]
    public void FromPoints_EmptyOrNonFinite_Throws()
    {
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Rectangle2D.FromPoints([])).ParamName);
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Rectangle2D.FromPoints([Point2D.Origin, bad])).ParamName);
    }

    // ---- Properties ----

    [Fact]
    public void ShapeProperties()
    {
        var r = new Rectangle2D(1f, 2f, 4f, 3f);

        Assert.Equal(12f, r.Area);
        Assert.Equal(14f, r.Perimeter);
        Assert.Equal(new Point2D(3f, 3.5f), r.Center);
        Assert.Equal(r.Center, r.Centroid);
        Assert.Equal(r, r.Bounds);
        Assert.False(r.IsDegenerate);
    }

    [Fact]
    public void IsValid_DetectsOverflowFromUncheckedArithmetic()
    {
        Rectangle2D overflowed = Matrix2D.CreateScale(float.MaxValue).TransformBounds(new Rectangle2D(0f, 0f, 10f, 10f));

        Assert.False(overflowed.IsValid);
        Assert.True(Matrix2D.CreateScale(-1f, 1f).TransformBounds(Unit).IsValid);
    }

    [Fact]
    public void Union_NonFinitePoint_Throws()
    {
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;

        Assert.Equal("point", Assert.Throws<ArgumentException>(() => Unit.Union(bad)).ParamName);
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(0.5f, 0.5f, true)]
    [InlineData(0f, 0f, true)]
    [InlineData(1f, 0.5f, true)]
    [InlineData(1f, 1f, true)]
    [InlineData(1.0001f, 0.5f, false)]
    [InlineData(0.5f, -0.0001f, false)]
    public void Contains_Point_IncludesBoundary(float x, float y, bool expected)
    {
        Assert.Equal(expected, Unit.Contains(new Point2D(x, y)));
    }

    [Theory]
    [InlineData(0.5f, 0.5f, 0.5f, 0.5f)]
    [InlineData(2f, 0.5f, 1f, 0.5f)]
    [InlineData(-3f, -4f, 0f, 0f)]
    [InlineData(0.25f, 9f, 0.25f, 1f)]
    public void ClosestPoint_ClampsToRectangle(float x, float y, float ex, float ey)
    {
        Assert.Equal(new Point2D(ex, ey), Unit.ClosestPoint(new Point2D(x, y)));
    }

    // ---- Rectangle relations ----

    [Fact]
    public void Contains_Rectangle()
    {
        Assert.True(Unit.Contains(Unit));
        Assert.True(Unit.Contains(new Rectangle2D(0.25f, 0.25f, 0.5f, 0.5f)));
        Assert.False(Unit.Contains(new Rectangle2D(0.5f, 0.5f, 1f, 0.25f)));
        Assert.False(new Rectangle2D(0.25f, 0.25f, 0.5f, 0.5f).Contains(Unit));
    }

    [Fact]
    public void Overlaps_TouchingCounts_SeparatedDoesNot()
    {
        Assert.True(Unit.Overlaps(new Rectangle2D(0.5f, 0.5f, 1f, 1f)));
        Assert.True(Unit.Overlaps(new Rectangle2D(1f, 0f, 1f, 1f)));   // shared edge
        Assert.True(Unit.Overlaps(new Rectangle2D(1f, 1f, 1f, 1f)));   // shared corner
        Assert.False(Unit.Overlaps(new Rectangle2D(1.01f, 0f, 1f, 1f)));
        Assert.False(Unit.Overlaps(new Rectangle2D(0f, -2f, 1f, 1f)));
    }

    [Fact]
    public void TryIntersect_ReturnsOverlapRegion()
    {
        Assert.True(Unit.TryIntersect(new Rectangle2D(0.5f, -1f, 2f, 1.5f), out Rectangle2D overlap));
        Assert.Equal(new Rectangle2D(new Point2D(0.5f, 0f), new Point2D(1f, 0.5f)), overlap);
    }

    [Fact]
    public void TryIntersect_TouchingGivesDegenerate_DisjointFails()
    {
        Assert.True(Unit.TryIntersect(new Rectangle2D(1f, 0f, 1f, 1f), out Rectangle2D edge));
        Assert.Equal(0f, edge.Width);
        Assert.True(edge.IsDegenerate);

        Assert.False(Unit.TryIntersect(new Rectangle2D(2f, 2f, 1f, 1f), out Rectangle2D none));
        Assert.Equal(default, none);
    }

    [Fact]
    public void Union_RectangleAndPoint()
    {
        Assert.Equal(new Rectangle2D(new Point2D(0f, -1f), new Point2D(3f, 1f)), Unit.Union(new Rectangle2D(2f, -1f, 1f, 1f)));
        Assert.Equal(new Rectangle2D(new Point2D(-1f, 0f), new Point2D(1f, 2f)), Unit.Union(new Point2D(-1f, 2f)));
        Assert.Equal(Unit, Unit.Union(new Point2D(0.5f, 0.5f)));
    }

    // ---- Transformations ----

    [Fact]
    public void Expand_GrowsAndShrinks()
    {
        Assert.Equal(new Rectangle2D(new Point2D(-1f, -1f), new Point2D(2f, 2f)), Unit.Expand(1f));
        Assert.Equal(new Rectangle2D(new Point2D(0.25f, 0.25f), new Point2D(0.75f, 0.75f)), Unit.Expand(-0.25f));
        Assert.True(Unit.Expand(-0.5f).IsDegenerate);
    }

    [Fact]
    public void Expand_InvertingOrNonFinite_Throws()
    {
        Assert.Equal("margin", Assert.Throws<ArgumentOutOfRangeException>(() => Unit.Expand(-0.6f)).ParamName);
        Assert.Equal("margin", Assert.Throws<ArgumentException>(() => Unit.Expand(float.NaN)).ParamName);
    }

    [Fact]
    public void Translate_MovesWithoutResizing()
    {
        Rectangle2D moved = Unit.Translate(new Vector2D(2f, -3f));

        Assert.Equal(new Rectangle2D(new Point2D(2f, -3f), new Point2D(3f, -2f)), moved);
        Assert.Equal(Unit.Size, moved.Size);
        Assert.Throws<ArgumentException>(() => Unit.Translate(Vector2D.Zero / 0f));
    }

    [Fact]
    public void GetCorners_AreCounterClockwiseFromMin()
    {
        var r = new Rectangle2D(1f, 2f, 3f, 4f);
        Span<Point2D> corners = stackalloc Point2D[5];
        corners[4] = new Point2D(99f, 99f);

        r.GetCorners(corners);

        Assert.Equal(new Point2D(1f, 2f), corners[0]);
        Assert.Equal(new Point2D(4f, 2f), corners[1]);
        Assert.Equal(new Point2D(4f, 6f), corners[2]);
        Assert.Equal(new Point2D(1f, 6f), corners[3]);
        Assert.Equal(new Point2D(99f, 99f), corners[4]);

        // Shoelace formula: positive signed area means counter-clockwise.
        float twiceArea = 0f;
        for (int i = 0; i < 4; i++)
        {
            Point2D a = corners[i];
            Point2D b = corners[(i + 1) % 4];
            twiceArea += a.X * b.Y - b.X * a.Y;
        }

        Assert.Equal(2f * r.Area, twiceArea, Precision);
    }

    [Fact]
    public void GetCorners_ShortSpan_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() => Unit.GetCorners(new Point2D[3]));
        Assert.Equal("destination", ex.ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
    {
        var a = new Rectangle2D(0f, 0f, 1f, 1f);
        var b = new Rectangle2D(0f, 0f, 1f, 1f + 1e-6f);

        Assert.False(a == b);
        Assert.True(a.ApproximatelyEquals(b));
        Assert.False(a.ApproximatelyEquals(new Rectangle2D(0f, 0f, 1f, 1.001f)));
        Assert.True(a.ApproximatelyEquals(new Rectangle2D(0f, 0f, 1f, 1.001f), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, float.NaN)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new Rectangle2D(new Point2D(0f, 0f), new Point2D(1f, 0f));
        var b = new Rectangle2D(new Point2D(-0f, -0f), new Point2D(1f, -0f));

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_ReturnsCorners()
    {
        var (min, max) = new Rectangle2D(1f, 2f, 3f, 4f);

        Assert.Equal(new Point2D(1f, 2f), min);
        Assert.Equal(new Point2D(4f, 6f), max);
    }

    [Fact]
    public void ToString_UsesInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.Equal(
                "Rectangle2D { Min = (-1.5, 0), Max = (2, 3.25) }",
                new Rectangle2D(new Point2D(-1.5f, 0f), new Point2D(2f, 3.25f)).ToString());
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
        var a = new Rectangle2D(0f, 0f, 2f, 1f);
        var b = new Rectangle2D(1f, 0.5f, 2f, 2f);
        var p = new Point2D(3f, -1f);

        float sink = RunHotPath(a, b, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(a, b, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Rectangle2D a, in Rectangle2D b, Point2D p)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        a.GetCorners(corners);
        float total = corners[2].X + Rectangle2D.FromPoints(corners).Max.Y;
        total += a.Width + a.Height + a.Area + a.Perimeter + a.Center.X + a.Size.Y;
        total += a.Contains(p) ? 1f : 0f;
        total += a.Contains(b) ? 1f : 0f;
        total += a.Overlaps(b) ? 1f : 0f;
        total += a.TryIntersect(b, out Rectangle2D overlap) ? overlap.Area : 0f;
        total += a.Union(b).Area + a.Union(p).Area + a.Expand(0.5f).Area + a.Translate(Vector2D.UnitX).Min.X;
        total += a.ClosestPoint(p).X + Rectangle2D.FromCorners(p, Point2D.Origin).Width;
        total += Rectangle2D.FromCenterAndSize(p, new Vector2D(1f, 1f)).Min.X;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid && !a.IsDegenerate ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
