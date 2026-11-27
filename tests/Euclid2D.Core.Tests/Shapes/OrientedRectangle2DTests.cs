using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class OrientedRectangle2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // 4 × 2 rectangle centered at (1, 1), rotated a quarter turn: it spans x ∈ [0, 2], y ∈ [−1, 3].
    private static readonly OrientedRectangle2D Quarter =
        OrientedRectangle2D.FromAngle(new Point2D(1f, 1f), new Vector2D(2f, 1f), Math2D.HalfPi);

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresFields()
    {
        var r = new OrientedRectangle2D(new Point2D(1f, 2f), new Vector2D(3f, 4f), Vector2D.UnitY);

        Assert.Equal(new Point2D(1f, 2f), r.Center);
        Assert.Equal(new Vector2D(3f, 4f), r.HalfExtents);
        Assert.Equal(Vector2D.UnitY, r.AxisX);
        Assert.True(r.IsValid);
    }

    [Fact]
    public void Constructor_Validates()
    {
        Assert.Equal("halfExtents", Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrientedRectangle2D(Point2D.Origin, new Vector2D(-1f, 1f), Vector2D.UnitX)).ParamName);
        Assert.Equal("axisX", Assert.Throws<ArgumentException>(
            () => new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 1f), new Vector2D(1f, 1f))).ParamName);
        Assert.Equal("axisX", Assert.Throws<ArgumentException>(
            () => new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 1f), Vector2D.Zero)).ParamName);
        Assert.Equal("center", Assert.Throws<ArgumentException>(
            () => new OrientedRectangle2D(Point2D.Origin + Vector2D.Zero / 0f, new Vector2D(1f, 1f), Vector2D.UnitX)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(
            () => OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), float.NaN)).ParamName);
    }

    [Fact]
    public void Default_IsNotValid_ZeroExtentsAre()
    {
        Assert.False(default(OrientedRectangle2D).IsValid);
        Assert.True(new OrientedRectangle2D(Point2D.Origin, Vector2D.Zero, Vector2D.UnitX).IsValid);
    }

    // ---- Factories & properties ----

    [Fact]
    public void FromAngle_SetsAxes()
    {
        Assert.Equal(0f, Quarter.AxisX.X, Precision);
        Assert.Equal(1f, Quarter.AxisX.Y, Precision);
        Assert.Equal(-1f, Quarter.AxisY.X, Precision);
        Assert.Equal(0f, Quarter.AxisY.Y, Precision);
        Assert.Equal(Math2D.HalfPi, Quarter.Rotation, Precision);
    }

    [Fact]
    public void FromRectangle_CoversTheSameRegion()
    {
        var aabb = new Rectangle2D(1f, 2f, 4f, 2f);
        var r = OrientedRectangle2D.FromRectangle(aabb);

        Assert.Equal(aabb.Center, r.Center);
        Assert.Equal(new Vector2D(2f, 1f), r.HalfExtents);
        Assert.Equal(0f, r.Rotation);
        Assert.Equal(aabb, r.Bounds);
    }

    [Fact]
    public void Measures()
    {
        Assert.Equal(4f, Quarter.Width);
        Assert.Equal(2f, Quarter.Height);
        Assert.Equal(8f, Quarter.Area);
        Assert.Equal(12f, Quarter.Perimeter);
        Assert.Equal(Quarter.Center, Quarter.Centroid);
    }

    [Fact]
    public void Bounds_OfRotatedRectangle()
    {
        Assert.True(Quarter.Bounds.ApproximatelyEquals(new Rectangle2D(new Point2D(0f, -1f), new Point2D(2f, 3f))));

        var diamond = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f);
        float h = MathF.Sqrt(2f);
        Assert.True(diamond.Bounds.ApproximatelyEquals(new Rectangle2D(new Point2D(-h, -h), new Point2D(h, h))));
    }

    // ---- Local frame & queries ----

    [Fact]
    public void ToLocal_FromLocal_RoundTrip()
    {
        var p = new Point2D(0.5f, 2.5f);

        Vector2D local = Quarter.ToLocal(p);

        Assert.Equal(1.5f, local.X, Precision);   // along AxisX = +y
        Assert.Equal(0.5f, local.Y, Precision);   // along AxisY = −x
        AssertApprox(p.X, p.Y, Quarter.FromLocal(local));
    }

    [Theory]
    [InlineData(1f, 1f, true)]
    [InlineData(0f, 3f, true)]       // corner
    [InlineData(2f, -1f, true)]      // corner
    [InlineData(1.9f, 2.9f, true)]
    [InlineData(2.1f, 1f, false)]
    [InlineData(1f, 3.1f, false)]
    [InlineData(3f, 1f, false)]      // inside the unrotated rectangle, outside the rotated one
    public void Contains_UsesRotatedFrame(float x, float y, bool expected)
    {
        Assert.Equal(expected, Quarter.Contains(new Point2D(x, y)));
    }

    [Fact]
    public void ClosestPoint_InsideAndOutside()
    {
        var inside = new Point2D(1.5f, 2f);
        Assert.Equal(inside, Quarter.ClosestPoint(inside));

        AssertApprox(2f, 1f, Quarter.ClosestPoint(new Point2D(5f, 1f)));
        AssertApprox(0f, 3f, Quarter.ClosestPoint(new Point2D(-1f, 5f)));
    }

    [Fact]
    public void GetCorners_AreCounterClockwise()
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        Quarter.GetCorners(corners);

        AssertApprox(2f, -1f, corners[0]);
        AssertApprox(2f, 3f, corners[1]);
        AssertApprox(0f, 3f, corners[2]);
        AssertApprox(0f, -1f, corners[3]);
        Assert.Equal(Quarter.Area, new PolygonView2D(corners).SignedArea, 1e-4f);
        Assert.Equal("destination", Assert.Throws<ArgumentException>(() => Quarter.GetCorners(new Point2D[3])).ParamName);
    }

    // ---- Transformations ----

    [Fact]
    public void Translate_And_Rotate()
    {
        var moved = Quarter.Translate(new Vector2D(1f, -1f));
        Assert.Equal(new Point2D(2f, 0f), moved.Center);
        Assert.Equal(Quarter.AxisX, moved.AxisX);

        var rotated = Quarter.Rotate(Math2D.HalfPi);
        Assert.Equal(Math2D.Pi, MathF.Abs(rotated.Rotation), Precision);
        Assert.True(rotated.IsValid);

        OrientedRectangle2D spun = Quarter;
        for (int i = 0; i < 1000; i++)
        {
            spun = spun.Rotate(0.1f);
        }

        Assert.True(spun.AxisX.IsNormalized);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Quarter.Rotate(float.NaN)).ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
    {
        var a = new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 2f), Vector2D.UnitX);
        var b = new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 2f + 1e-6f), Vector2D.UnitX);

        Assert.False(a == b);
        Assert.True(a.ApproximatelyEquals(b));
        Assert.False(a.ApproximatelyEquals(new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 2.001f), Vector2D.UnitX)));
        Assert.True(a.ApproximatelyEquals(new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 2.001f), Vector2D.UnitX), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, -1f)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new OrientedRectangle2D(Point2D.Origin, new Vector2D(1f, 0f), new Vector2D(1f, 0f));
        var b = new OrientedRectangle2D(new Point2D(-0f, -0f), new Vector2D(1f, -0f), new Vector2D(1f, -0f));

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_And_ToString()
    {
        var r = new OrientedRectangle2D(new Point2D(1.5f, -2f), new Vector2D(0.5f, 1f), Vector2D.UnitY);
        var (center, half, axis) = r;
        Assert.Equal(r.Center, center);
        Assert.Equal(r.HalfExtents, half);
        Assert.Equal(r.AxisX, axis);

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("OrientedRectangle2D { Center = (1.5, -2), HalfExtents = <0.5, 1>, AxisX = <0, 1> }", r.ToString());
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
        var other = OrientedRectangle2D.FromAngle(new Point2D(2f, 0f), new Vector2D(1f, 1f), 0.3f);
        var p = new Point2D(4f, 4f);
        float sink = RunHotPath(Quarter, other, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Quarter, other, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in OrientedRectangle2D a, in OrientedRectangle2D b, Point2D p)
    {
        Span<Point2D> corners = stackalloc Point2D[4];
        a.GetCorners(corners);
        float total = corners[1].X + a.AxisY.X + a.Rotation + a.Width + a.Height + a.Area + a.Perimeter;
        total += a.Bounds.Max.X + a.Centroid.Y + a.ToLocal(p).X + a.FromLocal(Vector2D.UnitX).Y;
        total += a.Contains(p) ? 1f : 0f;
        total += a.ClosestPoint(p).X + a.Translate(Vector2D.UnitX).Center.X + a.Rotate(0.1f).AxisX.X;
        total += OrientedRectangle2D.FromAngle(p, Vector2D.UnitX, 0.2f).AxisX.Y;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
