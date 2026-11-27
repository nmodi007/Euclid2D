using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Arc2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // Upper half of the circle of radius 2 at (1, 1), counter-clockwise from +x.
    private static readonly Arc2D Upper = new(new Point2D(1f, 1f), 2f, 0f, Math2D.Pi);

    // ---- Construction ----

    [Fact]
    public void Constructor_Validates()
    {
        Assert.True(Upper.IsValid);
        Assert.Equal("radius", Assert.Throws<ArgumentOutOfRangeException>(() => new Arc2D(Point2D.Origin, -1f, 0f, 1f)).ParamName);
        Assert.Equal("sweepAngle", Assert.Throws<ArgumentException>(() => new Arc2D(Point2D.Origin, 1f, 0f, float.NaN)).ParamName);
        Assert.Equal("startAngle", Assert.Throws<ArgumentException>(() => new Arc2D(Point2D.Origin, 1f, float.PositiveInfinity, 1f)).ParamName);
    }

    // ---- Evaluation ----

    [Fact]
    public void Points_TraceCounterClockwise()
    {
        AssertApprox(3f, 1f, Upper.StartPoint);
        AssertApprox(-1f, 1f, Upper.EndPoint);
        AssertApprox(1f, 3f, Upper.PointAt(0.5f));
        Assert.Equal(Math2D.Pi, Upper.EndAngle);
        Assert.Equal(new Circle2D(new Point2D(1f, 1f), 2f), Upper.Circle);
    }

    [Fact]
    public void NegativeSweep_RunsClockwise()
    {
        var lower = new Arc2D(new Point2D(1f, 1f), 2f, 0f, -Math2D.Pi);

        AssertApprox(1f, -1f, lower.PointAt(0.5f));
        Assert.True(lower.TangentAt(0f).ApproximatelyEquals(new Vector2D(0f, -1f)));
        Assert.True(lower.NormalAt(0f).ApproximatelyEquals(Vector2D.UnitX)); // left of clockwise travel = outward
    }

    [Fact]
    public void DerivativeTangentNormal()
    {
        Assert.True(Upper.DerivativeAt(0f).ApproximatelyEquals(new Vector2D(0f, 2f * Math2D.Pi), 1e-4f));
        Assert.Equal(Upper.Length, Upper.DerivativeAt(0.3f).Magnitude, 1e-4f); // constant speed
        Assert.True(Upper.TangentAt(0.5f).ApproximatelyEquals(new Vector2D(-1f, 0f)));
        Assert.True(Upper.NormalAt(0.5f).ApproximatelyEquals(new Vector2D(0f, -1f))); // toward the center

        var point = new Arc2D(Point2D.Origin, 0f, 0f, 1f);
        Assert.Equal(Vector2D.Zero, point.TangentAt(0.5f));
        Assert.Equal(Vector2D.Zero, new Arc2D(Point2D.Origin, 1f, 0f, 0f).NormalAt(0.5f));
    }

    // ---- Length ----

    [Fact]
    public void Length_IsExact_AndParameterizationIsLinear()
    {
        Assert.Equal(2f * Math2D.Pi, Upper.Length, Precision);
        Assert.Equal(0.25f, Upper.ParameterAtLength(Upper.Length / 4f), Precision);
        Assert.Equal(0f, Upper.ParameterAtLength(-3f));
        Assert.Equal(1f, Upper.ParameterAtLength(99f));
        AssertApprox(1f, 3f, Upper.PointAtLength(Math2D.Pi));
        Assert.Equal(0f, new Arc2D(Point2D.Origin, 0f, 0f, 1f).ParameterAtLength(5f));
        Assert.Equal(2f * Math2D.Pi, new Arc2D(Point2D.Origin, 1f, 0f, -2f * Math2D.Pi).Length, Precision);
    }

    // ---- Bounds ----

    [Theory]
    [InlineData(0f, MathF.PI)]                    // upper half: includes the top extreme
    [InlineData(0f, -MathF.PI)]                   // lower half (clockwise): includes the bottom extreme
    [InlineData(0.1f, 0.2f)]                      // small arc, no extremes: end-point bounds
    [InlineData(-MathF.PI / 4f, MathF.PI / 2f)]   // crosses +x
    [InlineData(3f, 1f)]                          // crosses π
    [InlineData(0f, 7f)]                          // more than a full turn
    public void Bounds_MatchDenseSampling(float start, float sweep)
    {
        var arc = new Arc2D(new Point2D(1f, 1f), 2f, start, sweep);
        Rectangle2D bounds = arc.Bounds;

        Span<Point2D> samples = stackalloc Point2D[2001];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = arc.PointAt(i / 2000f);
        }

        Assert.True(bounds.ApproximatelyEquals(Rectangle2D.FromPoints(samples), 1e-3f));
    }

    // ---- Subdivision & transformation ----

    [Fact]
    public void Split_Reverse_Translate()
    {
        Upper.Split(0.25f, out Arc2D first, out Arc2D second);
        Assert.Equal(Math2D.Pi / 4f, first.SweepAngle, Precision);
        Assert.Equal(first.EndAngle, second.StartAngle);
        Assert.Equal(Upper.Length, first.Length + second.Length, 1e-4f);
        Assert.Throws<ArgumentOutOfRangeException>(() => Upper.Split(2f, out _, out _));

        Arc2D reversed = Upper.Reverse();
        AssertApprox(Upper.EndPoint.X, Upper.EndPoint.Y, reversed.StartPoint);
        Point2D a = Upper.PointAt(0.3f);
        AssertApprox(a.X, a.Y, reversed.PointAt(0.7f));

        Assert.Equal(new Point2D(2f, 1f), Upper.Translate(Vector2D.UnitX).Center);
    }

    // ---- Cubic conversion ----

    [Theory]
    [InlineData(MathF.PI / 2f, 4)]
    [InlineData(MathF.PI, 7)]
    [InlineData(-3f * MathF.PI / 2f, 10)]
    [InlineData(2f * MathF.PI, 13)]
    [InlineData(0.1f, 4)]
    [InlineData(0f, 4)]
    public void CubicPointCount(float sweep, int expected)
    {
        Assert.Equal(expected, new Arc2D(Point2D.Origin, 1f, 0f, sweep).GetCubicBezierPointCount());
    }

    [Fact]
    public void TryWriteCubicBeziers_StaysOnTheCircle()
    {
        var arc = new Arc2D(new Point2D(1f, -2f), 3f, 0.4f, -4f);
        Span<Point2D> points = stackalloc Point2D[arc.GetCubicBezierPointCount()];

        Assert.True(arc.TryWriteCubicBeziers(points, out int written));
        Assert.Equal(points.Length, written);

        var path = new PathView2D(points);
        AssertApprox(arc.StartPoint.X, arc.StartPoint.Y, path.StartPoint, 1e-4f);
        AssertApprox(arc.EndPoint.X, arc.EndPoint.Y, path.EndPoint, 1e-4f);

        for (int i = 0; i <= 100; i++)
        {
            Point2D p = path.PointAt(i / 100f);
            Assert.Equal(arc.Radius, p.DistanceTo(arc.Center), 3f * 3e-4f);
        }

        Assert.Equal(arc.Length, path.Length, 1e-2f);
        Assert.True(path.TangentAt(0f).ApproximatelyEquals(arc.TangentAt(0f), 1e-3f));
    }

    [Fact]
    public void TryWriteCubicBeziers_ShortBuffer_ReturnsFalse()
    {
        Assert.False(Upper.TryWriteCubicBeziers(new Point2D[6], out int written));
        Assert.Equal(0, written);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_HashAndToString()
    {
        var b = new Arc2D(new Point2D(1f, 1f), 2f, 0f, Math2D.Pi + 1e-6f);
        Assert.False(Upper == b);
        Assert.True(Upper.ApproximatelyEquals(b));
        Assert.False(Upper.ApproximatelyEquals(new Arc2D(new Point2D(1f, 1f), 2f, Math2D.Tau, Math2D.Pi)));
        Assert.True(Upper.ApproximatelyEquals(new Arc2D(new Point2D(1f, 1f), 2.001f, 0f, Math2D.Pi), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Upper.ApproximatelyEquals(Upper, -1f)).ParamName);

        var z1 = new Arc2D(Point2D.Origin, 0f, 0f, 0f);
        var z2 = new Arc2D(new Point2D(-0f, -0f), -0f, -0f, -0f);
        Assert.True(z1 == z2);
        Assert.Equal(z1.GetHashCode(), z2.GetHashCode());

        var (center, radius, start, sweep) = Upper;
        Assert.Equal((Upper.Center, Upper.Radius, Upper.StartAngle, Upper.SweepAngle), (center, radius, start, sweep));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal(
                "Arc2D { Center = (1, 1), Radius = 2.5, StartAngle = 0.5, SweepAngle = -1.5 }",
                new Arc2D(new Point2D(1f, 1f), 2.5f, 0.5f, -1.5f).ToString());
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
        float sink = RunHotPath(Upper);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Upper);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Arc2D arc)
    {
        Span<Point2D> points = stackalloc Point2D[16];
        arc.TryWriteCubicBeziers(points, out int written);
        arc.Split(0.5f, out Arc2D a, out _);
        float total = written + points[3].X + arc.StartPoint.X + arc.EndPoint.Y + arc.EndAngle + arc.Circle.Radius;
        total += arc.PointAt(0.3f).X + arc.DerivativeAt(0.3f).Y + arc.TangentAt(0.3f).X + arc.NormalAt(0.3f).Y;
        total += arc.Length + arc.Bounds.Max.X + arc.ParameterAtLength(1f) + arc.PointAtLength(1f).Y;
        total += a.SweepAngle + arc.Reverse().StartAngle + arc.Translate(Vector2D.UnitX).Center.X;
        total += arc.GetCubicBezierPointCount();
        total += arc.ApproximatelyEquals(a) ? 1f : 0f;
        total += arc == a ? 1f : 0f;
        total += arc.IsValid ? 1f : 0f;
        total += arc.GetHashCode() & 1;
        return total;
    }
}
