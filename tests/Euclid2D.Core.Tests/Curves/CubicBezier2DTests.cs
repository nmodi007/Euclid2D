using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class CubicBezier2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // An S-shaped curve.
    private static readonly CubicBezier2D S = new(new Point2D(0f, 0f), new Point2D(1f, 2f), new Point2D(3f, -2f), new Point2D(4f, 0f));

    private static float PolylineLength(in CubicBezier2D curve, int samples)
    {
        float length = 0f;
        Point2D previous = curve.PointAt(0f);
        for (int i = 1; i <= samples; i++)
        {
            Point2D current = curve.PointAt(i / (float)samples);
            length += previous.DistanceTo(current);
            previous = current;
        }

        return length;
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_StoresControlPoints_AndValidates()
    {
        Assert.Equal(new Point2D(3f, -2f), S.P2);
        Assert.Equal(S.P0, S.StartPoint);
        Assert.Equal(S.P3, S.EndPoint);
        Assert.True(S.IsValid);

        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("p2", Assert.Throws<ArgumentException>(() => new CubicBezier2D(Point2D.Origin, Point2D.Origin, bad, Point2D.Origin)).ParamName);
    }

    [Fact]
    public void FromLineSegment_IsStraightAndConstantSpeed()
    {
        var c = CubicBezier2D.FromLineSegment(new LineSegment2D(new Point2D(1f, 1f), new Point2D(4f, 5f)));

        AssertApprox(2.5f, 3f, c.PointAt(0.5f));
        Assert.Equal(5f, c.DerivativeAt(0.2f).Magnitude, 1e-4f);
        Assert.Equal(5f, c.DerivativeAt(0.9f).Magnitude, 1e-4f);
        Assert.Equal(5f, c.Length, 1e-4f);
    }

    // ---- Evaluation ----

    [Fact]
    public void PointAt_EndpointsAndMidpoint()
    {
        Assert.Equal(S.P0, S.PointAt(0f));
        Assert.Equal(S.P3, S.PointAt(1f));
        // B(0.5) = (P0 + 3P1 + 3P2 + P3) / 8
        AssertApprox(2f, 0f, S.PointAt(0.5f));
        Assert.Equal("t", Assert.Throws<ArgumentException>(() => S.PointAt(float.NaN)).ParamName);
    }

    [Fact]
    public void Derivative_AtEndsPointsAlongHandles()
    {
        Assert.Equal(new Vector2D(3f, 6f), S.DerivativeAt(0f));   // 3(P1 − P0)
        Assert.Equal(new Vector2D(3f, 6f), S.DerivativeAt(1f));   // 3(P3 − P2)
    }

    [Fact]
    public void Derivative_MatchesFiniteDifference()
    {
        for (float t = 0.05f; t < 1f; t += 0.1f)
        {
            Vector2D numeric = (S.PointAt(t + 1e-3f) - S.PointAt(t - 1e-3f)) / 2e-3f;
            Assert.True(S.DerivativeAt(t).ApproximatelyEquals(numeric, 2e-2f));
        }
    }

    [Fact]
    public void TangentAndNormal_AreUnitAndOrthogonal()
    {
        for (float t = 0f; t <= 1f; t += 0.125f)
        {
            Vector2D tangent = S.TangentAt(t);
            Vector2D normal = S.NormalAt(t);
            Assert.Equal(1f, tangent.Magnitude, Precision);
            Assert.Equal(0f, Vector2D.Dot(tangent, normal), Precision);
            Assert.True(Vector2D.Cross(tangent, normal) > 0f); // normal is to the left
        }
    }

    [Fact]
    public void Tangent_WhereDerivativeVanishes_UsesLimitingDirection()
    {
        // P1 coincides with P0, so the derivative at t = 0 is zero; the curve still leaves toward P2.
        var c = new CubicBezier2D(Point2D.Origin, Point2D.Origin, new Point2D(1f, 1f), new Point2D(2f, 0f));

        Assert.Equal(Vector2D.Zero, c.DerivativeAt(0f));
        Vector2D tangent = c.TangentAt(0f);
        Assert.Equal(1f, tangent.Magnitude, Precision);
        Assert.True(tangent.ApproximatelyEquals(new Vector2D(1f, 1f).Normalize(), 1e-2f));

        var still = new CubicBezier2D(new Point2D(1f, 1f), new Point2D(1f, 1f), new Point2D(1f, 1f), new Point2D(1f, 1f));
        Assert.Equal(Vector2D.Zero, still.TangentAt(0.5f));
        Assert.Equal(Vector2D.Zero, still.NormalAt(0.5f));
    }

    // ---- Length ----

    [Fact]
    public void Length_MatchesFinePolyline()
    {
        Assert.Equal(PolylineLength(S, 20000), S.Length, 1e-3f);

        var loop = new CubicBezier2D(Point2D.Origin, new Point2D(5f, 5f), new Point2D(-5f, 5f), new Point2D(0.5f, 0f));
        Assert.Equal(PolylineLength(loop, 20000), loop.Length, 2e-3f);
    }

    [Fact]
    public void Length_OfQuarterCircleApproximation()
    {
        Span<Point2D> points = stackalloc Point2D[4];
        new Arc2D(Point2D.Origin, 1f, 0f, Math2D.HalfPi).TryWriteCubicBeziers(points, out _);
        var quarter = new CubicBezier2D(points[0], points[1], points[2], points[3]);

        Assert.Equal(Math2D.HalfPi, quarter.Length, 1e-3f);
    }

    [Fact]
    public void ParameterAtLength_IsInverseOfArcLength()
    {
        float length = S.Length;

        Assert.Equal(0f, S.ParameterAtLength(-1f));
        Assert.Equal(0f, S.ParameterAtLength(0f));
        Assert.Equal(1f, S.ParameterAtLength(length));
        Assert.Equal(1f, S.ParameterAtLength(length + 10f));

        for (int i = 1; i < 10; i++)
        {
            float distance = length * i / 10f;
            float t = S.ParameterAtLength(distance);
            Assert.InRange(t, 0f, 1f);

            Split(S, t, out CubicBezier2D first);
            Assert.Equal(distance, first.Length, 1e-3f);
        }

        Assert.Equal("distance", Assert.Throws<ArgumentException>(() => S.ParameterAtLength(float.NaN)).ParamName);
    }

    private static void Split(in CubicBezier2D curve, float t, out CubicBezier2D first) => curve.Split(t, out first, out _);

    [Fact]
    public void PointAtLength_MovesAtConstantSpeed()
    {
        float length = S.Length;
        Point2D previous = S.PointAtLength(0f);
        float step = length / 50f;

        for (int i = 1; i <= 50; i++)
        {
            Point2D current = S.PointAtLength(i * step);
            Assert.Equal(step, previous.DistanceTo(current), 5e-3f);
            previous = current;
        }

        Assert.Equal(S.P3, S.PointAtLength(length));
    }

    // ---- Bounds ----

    [Fact]
    public void Bounds_AreTight()
    {
        Rectangle2D bounds = S.Bounds;

        Span<Point2D> samples = stackalloc Point2D[4001];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = S.PointAt(i / 4000f);
        }

        Assert.True(bounds.ApproximatelyEquals(Rectangle2D.FromPoints(samples), 1e-4f));
        Assert.True(bounds.Max.Y < 2f); // tighter than the control-point hull
    }

    [Fact]
    public void Bounds_StraightAndDegenerate()
    {
        var straight = CubicBezier2D.FromLineSegment(new LineSegment2D(new Point2D(1f, 1f), new Point2D(3f, 2f)));
        Assert.True(straight.Bounds.ApproximatelyEquals(new Rectangle2D(new Point2D(1f, 1f), new Point2D(3f, 2f))));

        var p = new Point2D(2f, 2f);
        Assert.Equal(new Rectangle2D(p, p), new CubicBezier2D(p, p, p, p).Bounds);
    }

    // ---- Subdivision & transformation ----

    [Fact]
    public void Split_PiecesTraceTheSameCurve()
    {
        S.Split(0.3f, out CubicBezier2D first, out CubicBezier2D second);

        Assert.Equal(S.P0, first.P0);
        Assert.Equal(S.P3, second.P3);
        Assert.Equal(first.P3, second.P0);
        AssertApprox(S.PointAt(0.3f).X, S.PointAt(0.3f).Y, first.P3);

        for (float u = 0f; u <= 1f; u += 0.25f)
        {
            Point2D a = first.PointAt(u);
            Point2D b = S.PointAt(0.3f * u);
            AssertApprox(b.X, b.Y, a);
            Point2D c = second.PointAt(u);
            Point2D d = S.PointAt(0.3f + 0.7f * u);
            AssertApprox(d.X, d.Y, c);
        }

        Assert.Equal(S.Length, first.Length + second.Length, 1e-4f);
        Assert.Equal("t", Assert.Throws<ArgumentOutOfRangeException>(() => S.Split(1.5f, out _, out _)).ParamName);
        Assert.Equal("t", Assert.Throws<ArgumentOutOfRangeException>(() => S.Split(float.NaN, out _, out _)).ParamName);
    }

    [Fact]
    public void Reverse_Translate_Transform()
    {
        CubicBezier2D reversed = S.Reverse();
        Point2D a = S.PointAt(0.2f), b = reversed.PointAt(0.8f);
        AssertApprox(a.X, a.Y, b);

        Assert.Equal(new Point2D(1f, 1f), S.Translate(new Vector2D(1f, 1f)).P0);

        var m = Matrix2D.CreateTRS(new Vector2D(2f, -1f), 0.7f, new Vector2D(1.5f, 0.5f));
        CubicBezier2D transformed = S.Transform(m);
        Point2D expected = m.TransformPoint(S.PointAt(0.37f));
        AssertApprox(expected.X, expected.Y, transformed.PointAt(0.37f), 1e-4f);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_HashAndToString()
    {
        var b = new CubicBezier2D(S.P0, S.P1, S.P2, new Point2D(4f, 1e-6f));
        Assert.False(S == b);
        Assert.True(S.ApproximatelyEquals(b));
        Assert.True(S.ApproximatelyEquals(S.Translate(new Vector2D(1e-3f, 0f)), 1e-2f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => S.ApproximatelyEquals(S, -1f)).ParamName);

        var z1 = new CubicBezier2D(Point2D.Origin, Point2D.Origin, Point2D.Origin, Point2D.Origin);
        var z2 = new CubicBezier2D(new Point2D(-0f, -0f), new Point2D(-0f, 0f), new Point2D(0f, -0f), Point2D.Origin);
        Assert.True(z1 == z2);
        Assert.Equal(z1.GetHashCode(), z2.GetHashCode());

        var (p0, p1, p2, p3) = S;
        Assert.Equal((S.P0, S.P1, S.P2, S.P3), (p0, p1, p2, p3));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal(
                "CubicBezier2D { P0 = (0, 0), P1 = (0.5, 1), P2 = (1.5, 1), P3 = (2, 0) }",
                new CubicBezier2D(Point2D.Origin, new Point2D(0.5f, 1f), new Point2D(1.5f, 1f), new Point2D(2f, 0f)).ToString());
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
        float sink = RunHotPath(S);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            sink += RunHotPath(S);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in CubicBezier2D c)
    {
        c.Split(0.4f, out CubicBezier2D a, out CubicBezier2D b);
        float total = c.PointAt(0.3f).X + c.DerivativeAt(0.3f).Y + c.TangentAt(0.3f).X + c.NormalAt(0.3f).Y;
        total += c.Length + c.Bounds.Max.X + c.ParameterAtLength(2f) + c.PointAtLength(3f).X;
        total += a.P3.X + b.P0.Y + c.Reverse().P0.X + c.Translate(Vector2D.UnitX).P1.X;
        total += c.Transform(Matrix2D.CreateRotation(0.2f)).P2.Y;
        total += CubicBezier2D.FromLineSegment(new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f))).P1.X;
        total += c.ApproximatelyEquals(a) ? 1f : 0f;
        total += c == a ? 1f : 0f;
        total += c.GetHashCode() & 1;
        return total;
    }
}
