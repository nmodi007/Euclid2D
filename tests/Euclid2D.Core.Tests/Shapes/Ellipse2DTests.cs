using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Ellipse2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // Radii 3 (along +y after rotation) and 1 (along −x), centered at (1, 2).
    private static readonly Ellipse2D Tall = Ellipse2D.FromAngle(new Point2D(1f, 2f), 3f, 1f, Math2D.HalfPi);

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresFields_AndValidates()
    {
        var e = new Ellipse2D(new Point2D(1f, 2f), 3f, 1f, Vector2D.UnitX);
        Assert.Equal(3f, e.RadiusX);
        Assert.Equal(1f, e.RadiusY);
        Assert.True(e.IsValid);

        Assert.Equal("radiusX", Assert.Throws<ArgumentOutOfRangeException>(() => new Ellipse2D(Point2D.Origin, -1f, 1f, Vector2D.UnitX)).ParamName);
        Assert.Equal("radiusY", Assert.Throws<ArgumentException>(() => new Ellipse2D(Point2D.Origin, 1f, float.NaN, Vector2D.UnitX)).ParamName);
        Assert.Equal("axisX", Assert.Throws<ArgumentException>(() => new Ellipse2D(Point2D.Origin, 1f, 1f, new Vector2D(2f, 0f))).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Ellipse2D.FromAngle(Point2D.Origin, 1f, 1f, float.PositiveInfinity)).ParamName);
        Assert.False(default(Ellipse2D).IsValid);
    }

    [Fact]
    public void FromCircle_MatchesCircle()
    {
        var circle = new Circle2D(new Point2D(1f, -1f), 2f);
        var e = Ellipse2D.FromCircle(circle);

        Assert.Equal(circle.Area, e.Area, Precision);
        Assert.Equal(circle.Perimeter, e.Perimeter, Precision);
        Assert.Equal(circle.Bounds, e.Bounds);
        Assert.Equal(circle.ClosestPoint(new Point2D(5f, 3f)).X, e.ClosestPoint(new Point2D(5f, 3f)).X, Precision);
    }

    // ---- Measures ----

    [Fact]
    public void AreaAndPerimeter()
    {
        Assert.Equal(3f * MathF.PI, Tall.Area, Precision);

        // Reference perimeter of a 3:1 ellipse: 4a·E(e) ≈ 13.364893.
        Assert.Equal(13.364893f, Tall.Perimeter, 1e-3f);

        // Degenerate cases.
        Assert.Equal(0f, new Ellipse2D(Point2D.Origin, 0f, 0f, Vector2D.UnitX).Perimeter);
        Assert.Equal(4f, new Ellipse2D(Point2D.Origin, 1f, 0f, Vector2D.UnitX).Perimeter, 4f * 5e-4f);
    }

    [Fact]
    public void Bounds_OfRotatedEllipse()
    {
        Assert.True(Tall.Bounds.ApproximatelyEquals(new Rectangle2D(new Point2D(0f, -1f), new Point2D(2f, 5f))));

        var tilted = Ellipse2D.FromAngle(Point2D.Origin, 2f, 1f, 0.6f);
        Span<Point2D> samples = stackalloc Point2D[720];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = tilted.PointAtAngle(i * Math2D.Tau / samples.Length);
        }

        Assert.True(tilted.Bounds.ApproximatelyEquals(Rectangle2D.FromPoints(samples), 1e-3f));
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(1f, 2f, true)]
    [InlineData(1f, 5f, true)]       // end of the long axis
    [InlineData(0f, 2f, true)]       // end of the short axis
    [InlineData(1f, 5.01f, false)]
    [InlineData(2.01f, 2f, false)]
    [InlineData(1.9f, 4f, false)]    // inside the bounds, outside the ellipse
    public void Contains_IncludesBoundary(float x, float y, bool expected)
    {
        Assert.Equal(expected, Tall.Contains(new Point2D(x, y)));
    }

    [Fact]
    public void Contains_DegenerateEllipses()
    {
        var segment = new Ellipse2D(Point2D.Origin, 2f, 0f, Vector2D.UnitX);
        Assert.True(segment.Contains(new Point2D(1.5f, 0f)));
        Assert.False(segment.Contains(new Point2D(1.5f, 0.001f)));
        Assert.False(segment.Contains(new Point2D(2.5f, 0f)));

        var point = new Ellipse2D(new Point2D(1f, 1f), 0f, 0f, Vector2D.UnitX);
        Assert.True(point.Contains(new Point2D(1f, 1f)));
        Assert.False(point.Contains(new Point2D(1f, 1.001f)));
    }

    [Fact]
    public void ClosestPoint_InsideReturnsPoint_OnAxesIsExact()
    {
        var inside = new Point2D(1.2f, 3f);
        Assert.Equal(inside, Tall.ClosestPoint(inside));

        AssertApprox(1f, 5f, Tall.ClosestPoint(new Point2D(1f, 9f)));
        AssertApprox(2f, 2f, Tall.ClosestPoint(new Point2D(6f, 2f)), 1e-4f);
    }

    [Fact]
    public void ClosestPoint_MatchesDenseSampling()
    {
        var e = Ellipse2D.FromAngle(new Point2D(-1f, 0.5f), 4f, 1.5f, 0.4f);
        Point2D[] queries = [new(6f, 3f), new(-5f, -4f), new(0f, 5f), new(3f, -2f), new(-1f, 3f)];

        foreach (Point2D q in queries)
        {
            Point2D closest = e.ClosestPoint(q);
            float best = float.PositiveInfinity;
            for (int i = 0; i < 20000; i++)
            {
                best = MathF.Min(best, e.PointAtAngle(i * Math2D.Tau / 20000f).DistanceTo(q));
            }

            Assert.Equal(best, closest.DistanceTo(q), 1e-3f);
            Assert.True(e.Contains(closest) || e.ToLocal(closest).Magnitude < 4.01f);
        }
    }

    [Fact]
    public void ClosestPoint_DegenerateEllipses_ProjectOntoSegmentOrPoint()
    {
        var segment = Ellipse2D.FromAngle(Point2D.Origin, 2f, 0f, Math2D.HalfPi); // vertical, y ∈ [−2, 2]
        AssertApprox(0f, 2f, segment.ClosestPoint(new Point2D(3f, 5f)));
        AssertApprox(0f, 1f, segment.ClosestPoint(new Point2D(-3f, 1f)));

        var point = new Ellipse2D(new Point2D(1f, 1f), 0f, 0f, Vector2D.UnitX);
        Assert.Equal(new Point2D(1f, 1f), point.ClosestPoint(new Point2D(5f, 5f)));
    }

    // ---- Parametric evaluation ----

    [Fact]
    public void PointAtAngle_TracesCounterClockwise()
    {
        AssertApprox(1f, 5f, Tall.PointAtAngle(0f));
        AssertApprox(0f, 2f, Tall.PointAtAngle(Math2D.HalfPi));
        AssertApprox(1f, -1f, Tall.PointAtAngle(Math2D.Pi));

        for (float t = 0f; t < Math2D.Tau; t += 0.3f)
        {
            Vector2D local = Tall.ToLocal(Tall.PointAtAngle(t));
            Assert.Equal(1f, local.X * local.X / 9f + local.Y * local.Y, 1e-4f);
        }
    }

    [Fact]
    public void TangentAndNormal()
    {
        for (float t = 0f; t < Math2D.Tau; t += 0.25f)
        {
            Vector2D tangent = Tall.TangentAtAngle(t);
            Vector2D normal = Tall.NormalAtAngle(t);

            Assert.Equal(1f, tangent.Magnitude, Precision);
            Assert.Equal(0f, Vector2D.Dot(tangent, normal), Precision);

            // The tangent matches a finite difference of PointAtAngle.
            Vector2D difference = (Tall.PointAtAngle(t + 1e-3f) - Tall.PointAtAngle(t - 1e-3f)).Normalize();
            Assert.True(tangent.ApproximatelyEquals(difference, 1e-3f));

            // The normal points outward: a step along it leaves the ellipse.
            Assert.False(Tall.Contains(Tall.PointAtAngle(t) + normal * 0.01f));
        }

        Assert.Equal(Vector2D.Zero, new Ellipse2D(Point2D.Origin, 0f, 0f, Vector2D.UnitX).TangentAtAngle(1f));
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Tall.NormalAtAngle(float.NaN)).ParamName);
    }

    // ---- Transformations ----

    [Fact]
    public void Translate_And_Rotate()
    {
        Assert.Equal(new Point2D(2f, 2f), Tall.Translate(Vector2D.UnitX).Center);
        Assert.Equal(Math2D.Pi, MathF.Abs(Tall.Rotate(Math2D.HalfPi).Rotation), Precision);
        Assert.Equal("offset", Assert.Throws<ArgumentException>(() => Tall.Translate(Vector2D.Zero / 0f)).ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
    {
        var a = new Ellipse2D(Point2D.Origin, 2f, 1f, Vector2D.UnitX);
        var b = new Ellipse2D(Point2D.Origin, 2f + 1e-6f, 1f, Vector2D.UnitX);

        Assert.False(a == b);
        Assert.True(a.ApproximatelyEquals(b));
        Assert.False(a.ApproximatelyEquals(new Ellipse2D(Point2D.Origin, 2.001f, 1f, Vector2D.UnitX)));
        Assert.True(a.ApproximatelyEquals(new Ellipse2D(Point2D.Origin, 2.001f, 1f, Vector2D.UnitX), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, float.NaN)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new Ellipse2D(Point2D.Origin, 0f, 1f, Vector2D.UnitX);
        var b = new Ellipse2D(new Point2D(-0f, -0f), -0f, 1f, new Vector2D(1f, -0f));

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_And_ToString()
    {
        var e = new Ellipse2D(new Point2D(1.5f, -2f), 2.5f, 0.5f, Vector2D.UnitX);
        var (center, rx, ry, axis) = e;
        Assert.Equal((e.Center, e.RadiusX, e.RadiusY, e.AxisX), (center, rx, ry, axis));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("Ellipse2D { Center = (1.5, -2), RadiusX = 2.5, RadiusY = 0.5, AxisX = <1, 0> }", e.ToString());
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
        var other = new Ellipse2D(Point2D.Origin, 1f, 1f, Vector2D.UnitX);
        var p = new Point2D(6f, 5f);
        float sink = RunHotPath(Tall, other, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Tall, other, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Ellipse2D a, in Ellipse2D b, Point2D p)
    {
        float total = a.Area + a.Perimeter + a.Bounds.Max.X + a.Centroid.X + a.AxisY.Y + a.Rotation;
        total += a.Contains(p) ? 1f : 0f;
        total += a.ClosestPoint(p).X + a.ToLocal(p).Y + a.FromLocal(Vector2D.UnitX).X;
        total += a.PointAtAngle(0.4f).X + a.TangentAtAngle(0.4f).Y + a.NormalAtAngle(0.4f).X;
        total += a.Translate(Vector2D.UnitX).Center.X + a.Rotate(0.2f).AxisX.X;
        total += Ellipse2D.FromAngle(p, 1f, 2f, 0.3f).RadiusX + Ellipse2D.FromCircle(new Circle2D(p, 1f)).RadiusY;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
