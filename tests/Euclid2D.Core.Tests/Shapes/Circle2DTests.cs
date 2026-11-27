using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Circle2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    private static void AssertApprox(float expectedX, float expectedY, Vector2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    private static readonly Circle2D Sample = new(new Point2D(1f, 2f), 3f);

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresCenterAndRadius()
    {
        Assert.Equal(new Point2D(1f, 2f), Sample.Center);
        Assert.Equal(3f, Sample.Radius);
        Assert.True(Sample.IsValid);
    }

    [Fact]
    public void Constructor_NegativeRadius_ThrowsArgumentOutOfRange()
    {
        Assert.Equal("radius", Assert.Throws<ArgumentOutOfRangeException>(() => new Circle2D(Point2D.Origin, -0.1f)).ParamName);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Constructor_NonFiniteRadius_ThrowsArgumentException(float radius)
    {
        Assert.Equal("radius", Assert.Throws<ArgumentException>(() => new Circle2D(Point2D.Origin, radius)).ParamName);
    }

    [Fact]
    public void Constructor_NonFiniteCenter_ThrowsArgumentException()
    {
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;

        Assert.Equal("center", Assert.Throws<ArgumentException>(() => new Circle2D(bad, 1f)).ParamName);
    }

    [Fact]
    public void ZeroRadius_IsAValidPointCircle()
    {
        var c = new Circle2D(new Point2D(2f, 3f), 0f);

        Assert.True(c.IsValid);
        Assert.Equal(0f, c.Area);
        Assert.Equal(0f, c.Perimeter);
        Assert.True(c.Contains(new Point2D(2f, 3f)));
        Assert.False(c.Contains(new Point2D(2f, 3.0001f)));
        Assert.Equal(new Point2D(2f, 3f), c.ClosestPoint(new Point2D(10f, -4f)));
        Assert.True(c.Bounds.IsDegenerate);
    }

    // ---- Properties ----

    [Fact]
    public void ShapeProperties()
    {
        Assert.Equal(6f, Sample.Diameter);
        Assert.Equal(6f * MathF.PI, Sample.Circumference, Precision);
        Assert.Equal(Sample.Circumference, Sample.Perimeter);
        Assert.Equal(9f * MathF.PI, Sample.Area, Precision);
        Assert.Equal(Sample.Center, Sample.Centroid);
        Assert.Equal(new Rectangle2D(new Point2D(-2f, -1f), new Point2D(4f, 5f)), Sample.Bounds);
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(1f, 2f, true)]
    [InlineData(4f, 2f, true)]
    [InlineData(1f, -1f, true)]
    [InlineData(4.0001f, 2f, false)]
    [InlineData(3.2f, 4.2f, false)]
    public void Contains_IncludesBoundary(float x, float y, bool expected)
    {
        Assert.Equal(expected, Sample.Contains(new Point2D(x, y)));
    }

    [Fact]
    public void ClosestPoint_InsideReturnsPoint_OutsideProjectsOntoCircle()
    {
        var inside = new Point2D(2f, 2.5f);
        Assert.Equal(inside, Sample.ClosestPoint(inside));
        Assert.Equal(Sample.Center, Sample.ClosestPoint(Sample.Center));

        AssertApprox(4f, 2f, Sample.ClosestPoint(new Point2D(10f, 2f)));
        AssertApprox(1f - 3f * 0.6f, 2f - 3f * 0.8f, Sample.ClosestPoint(new Point2D(1f - 6f, 2f - 8f)));
    }

    [Fact]
    public void Overlaps_TangentCounts_SeparatedDoesNot()
    {
        var a = new Circle2D(Point2D.Origin, 1f);

        Assert.True(a.Overlaps(new Circle2D(new Point2D(1.5f, 0f), 1f)));
        Assert.True(a.Overlaps(new Circle2D(new Point2D(3f, 0f), 2f)));   // externally tangent
        Assert.True(a.Overlaps(new Circle2D(new Point2D(0.1f, 0f), 0.1f))); // contained
        Assert.False(a.Overlaps(new Circle2D(new Point2D(3.01f, 0f), 2f)));
    }

    // ---- Parametric evaluation ----

    [Fact]
    public void PointAtAngle_TracesCounterClockwise()
    {
        AssertApprox(4f, 2f, Sample.PointAtAngle(0f));
        AssertApprox(1f, 5f, Sample.PointAtAngle(Math2D.HalfPi));
        AssertApprox(-2f, 2f, Sample.PointAtAngle(Math2D.Pi));
        AssertApprox(1f, -1f, Sample.PointAtAngle(-Math2D.HalfPi));
    }

    [Fact]
    public void TangentAndNormal_AreUnitOrthogonal_AndTangentIsCounterClockwise()
    {
        for (float angle = -3f; angle <= 3f; angle += 0.25f)
        {
            Vector2D tangent = Sample.TangentAtAngle(angle);
            Vector2D normal = Sample.NormalAtAngle(angle);

            Assert.Equal(1f, tangent.Magnitude, Precision);
            Assert.Equal(1f, normal.Magnitude, Precision);
            Assert.Equal(0f, Vector2D.Dot(tangent, normal), Precision);
            Assert.True(Vector2D.Cross(normal, tangent) > 0f); // tangent is CCW (left) of the outward normal
            Assert.True(normal.ApproximatelyEquals((Sample.PointAtAngle(angle) - Sample.Center) / Sample.Radius));
        }

        AssertApprox(0f, 1f, Sample.TangentAtAngle(0f));
        AssertApprox(1f, 0f, new Circle2D(Point2D.Origin, 0f).NormalAtAngle(0f));
    }

    [Fact]
    public void ParametricMethods_RejectNonFiniteAngles()
    {
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Sample.PointAtAngle(float.NaN)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Sample.TangentAtAngle(float.PositiveInfinity)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Sample.NormalAtAngle(float.NegativeInfinity)).ParamName);
    }

    // ---- Transformations ----

    [Fact]
    public void Translate_MovesCenter_KeepsRadius()
    {
        Assert.Equal(new Circle2D(new Point2D(3f, 1f), 3f), Sample.Translate(new Vector2D(2f, -1f)));
        Assert.Equal("offset", Assert.Throws<ArgumentException>(() => Sample.Translate(Vector2D.Zero / 0f)).ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
    {
        var b = new Circle2D(new Point2D(1f, 2f), 3f + 1e-6f);

        Assert.False(Sample == b);
        Assert.True(Sample.ApproximatelyEquals(b));
        Assert.False(Sample.ApproximatelyEquals(new Circle2D(new Point2D(1f, 2f), 3.001f)));
        Assert.True(Sample.ApproximatelyEquals(new Circle2D(new Point2D(1f, 2f), 3.001f), 0.01f));
        Assert.False(Sample.ApproximatelyEquals(new Circle2D(new Point2D(1.001f, 2f), 3f)));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Sample.ApproximatelyEquals(Sample, -1f)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new Circle2D(new Point2D(0f, 0f), 0f);
        var b = new Circle2D(new Point2D(-0f, -0f), -0f);

        Assert.True(a == b);
        Assert.True(b.IsValid);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_ReturnsCenterAndRadius()
    {
        var (center, radius) = Sample;

        Assert.Equal(new Point2D(1f, 2f), center);
        Assert.Equal(3f, radius);
    }

    [Fact]
    public void ToString_UsesInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.Equal(
                "Circle2D { Center = (1.5, -2), Radius = 0.25 }",
                new Circle2D(new Point2D(1.5f, -2f), 0.25f).ToString());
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
        var b = new Circle2D(new Point2D(3f, 3f), 1f);
        var p = new Point2D(7f, -1f);

        float sink = RunHotPath(Sample, b, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Sample, b, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(Circle2D a, Circle2D b, Point2D p)
    {
        float total = a.Diameter + a.Circumference + a.Perimeter + a.Area + a.Centroid.X + a.Bounds.Max.Y;
        total += a.Contains(p) ? 1f : 0f;
        total += a.Overlaps(b) ? 1f : 0f;
        total += a.ClosestPoint(p).X + a.PointAtAngle(0.5f).Y;
        total += a.TangentAtAngle(0.5f).X + a.NormalAtAngle(0.5f).Y + a.Translate(Vector2D.UnitX).Center.X;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
