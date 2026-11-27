using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class QuadraticBezier2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // Parabola y = x(2 − x) on [0, 2], peaking at (1, 1).
    private static readonly QuadraticBezier2D Arch = new(new Point2D(0f, 0f), new Point2D(1f, 2f), new Point2D(2f, 0f));

    [Fact]
    public void Constructor_AndEndpoints()
    {
        Assert.Equal(Arch.P0, Arch.StartPoint);
        Assert.Equal(Arch.P2, Arch.EndPoint);
        Assert.True(Arch.IsValid);
        Assert.Equal("p1", Assert.Throws<ArgumentException>(
            () => new QuadraticBezier2D(Point2D.Origin, Point2D.Origin + Vector2D.Zero / 0f, Point2D.Origin)).ParamName);
    }

    [Fact]
    public void PointAndDerivative()
    {
        AssertApprox(1f, 1f, Arch.PointAt(0.5f));
        Assert.Equal(new Vector2D(2f, 4f), Arch.DerivativeAt(0f));
        Assert.Equal(new Vector2D(2f, -4f), Arch.DerivativeAt(1f));
        Assert.Equal(new Vector2D(2f, 0f), Arch.DerivativeAt(0.5f));
        Assert.True(Arch.TangentAt(0.5f).ApproximatelyEquals(Vector2D.UnitX));
        Assert.True(Arch.NormalAt(0.5f).ApproximatelyEquals(Vector2D.UnitY));
    }

    [Fact]
    public void Tangent_WhereDerivativeVanishes()
    {
        var q = new QuadraticBezier2D(Point2D.Origin, Point2D.Origin, new Point2D(3f, 4f));

        Assert.True(q.TangentAt(0f).ApproximatelyEquals(new Vector2D(0.6f, 0.8f), 1e-3f));
    }

    [Fact]
    public void Length_MatchesClosedForm()
    {
        // Arc length of y = 2x − x² on [0, 2]: √5 + asinh(2) / 2.
        float expected = MathF.Sqrt(5f) + MathF.Asinh(2f) / 2f;

        Assert.Equal(expected, Arch.Length, 1e-4f);
    }

    [Fact]
    public void ArcLengthParameterization()
    {
        float half = Arch.Length / 2f;

        // Symmetric curve: half the length is reached at t = 0.5.
        Assert.Equal(0.5f, Arch.ParameterAtLength(half), 1e-4f);
        AssertApprox(1f, 1f, Arch.PointAtLength(half), 1e-4f);
        Assert.Equal(Arch.P2, Arch.PointAtLength(100f));
    }

    [Fact]
    public void Bounds_IncludesPeak()
    {
        Assert.True(Arch.Bounds.ApproximatelyEquals(new Rectangle2D(Point2D.Origin, new Point2D(2f, 1f))));

        var straight = new QuadraticBezier2D(Point2D.Origin, new Point2D(1f, 1f), new Point2D(2f, 2f));
        Assert.Equal(new Rectangle2D(Point2D.Origin, new Point2D(2f, 2f)), straight.Bounds);
    }

    [Fact]
    public void Split_And_ToCubic_TraceTheSameCurve()
    {
        Arch.Split(0.25f, out QuadraticBezier2D first, out QuadraticBezier2D second);
        CubicBezier2D cubic = Arch.ToCubic();

        for (float u = 0f; u <= 1f; u += 0.125f)
        {
            Point2D expected = Arch.PointAt(u);
            AssertApprox(expected.X, expected.Y, cubic.PointAt(u));
            Point2D e1 = Arch.PointAt(0.25f * u);
            AssertApprox(e1.X, e1.Y, first.PointAt(u));
            Point2D e2 = Arch.PointAt(0.25f + 0.75f * u);
            AssertApprox(e2.X, e2.Y, second.PointAt(u));
        }

        Assert.Equal(Arch.Length, cubic.Length, 1e-4f);
        Assert.Equal("t", Assert.Throws<ArgumentOutOfRangeException>(() => Arch.Split(-0.1f, out _, out _)).ParamName);
    }

    [Fact]
    public void Reverse_Translate_Transform()
    {
        Assert.Equal(new QuadraticBezier2D(Arch.P2, Arch.P1, Arch.P0), Arch.Reverse());
        Assert.Equal(new Point2D(1f, 0f), Arch.Translate(Vector2D.UnitX).P0);

        var m = Matrix2D.CreateRotation(1.1f, new Point2D(3f, 3f));
        Point2D expected = m.TransformPoint(Arch.PointAt(0.6f));
        AssertApprox(expected.X, expected.Y, Arch.Transform(m).PointAt(0.6f), 1e-4f);
    }

    [Fact]
    public void Equality_HashAndToString()
    {
        Assert.True(Arch.ApproximatelyEquals(new QuadraticBezier2D(Arch.P0, Arch.P1, new Point2D(2f, 1e-6f))));
        Assert.False(Arch == new QuadraticBezier2D(Arch.P0, Arch.P1, new Point2D(2f, 1e-6f)));

        var a = new QuadraticBezier2D(Point2D.Origin, Point2D.Origin, Point2D.Origin);
        var b = new QuadraticBezier2D(new Point2D(-0f, 0f), Point2D.Origin, new Point2D(0f, -0f));
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());

        var (p0, p1, p2) = Arch;
        Assert.Equal((Arch.P0, Arch.P1, Arch.P2), (p0, p1, p2));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("QuadraticBezier2D { P0 = (0, 0), P1 = (1, 2), P2 = (2, 0) }", Arch.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        float sink = RunHotPath(Arch);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            sink += RunHotPath(Arch);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in QuadraticBezier2D q)
    {
        q.Split(0.5f, out QuadraticBezier2D a, out _);
        float total = q.PointAt(0.3f).X + q.DerivativeAt(0.3f).Y + q.TangentAt(0.3f).X + q.NormalAt(0.3f).Y;
        total += q.Length + q.Bounds.Max.Y + q.ParameterAtLength(1f) + q.PointAtLength(1f).X;
        total += a.P2.X + q.ToCubic().P1.Y + q.Reverse().P0.X + q.Translate(Vector2D.UnitX).P1.X;
        total += q.Transform(Matrix2D.CreateScale(2f)).P2.X;
        total += q.ApproximatelyEquals(a, 0.1f) ? 1f : 0f;
        total += q == a ? 1f : 0f;
        total += q.GetHashCode() & 1;
        return total;
    }
}
