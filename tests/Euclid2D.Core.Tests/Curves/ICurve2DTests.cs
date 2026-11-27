using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Exercises every curve through the <see cref="ICurve2D"/> contract via a generic constraint
/// (including the ref struct <see cref="PathView2D"/>), checking shared invariants and that the
/// constrained calls do not box.
/// </summary>
public class ICurve2DTests
{
    private static void AssertContract<T>(in T curve) where T : struct, ICurve2D, allows ref struct
    {
        Assert.Equal(curve.StartPoint, curve.PointAt(0f));
        Assert.True(curve.EndPoint.ApproximatelyEquals(curve.PointAt(1f), 1e-4f));
        Assert.True(curve.Length > 0f);

        // Bounds contain the sampled curve.
        Rectangle2D bounds = curve.Bounds.Expand(1e-4f);
        for (int i = 0; i <= 64; i++)
        {
            Assert.True(bounds.Contains(curve.PointAt(i / 64f)));
        }

        // Tangent and normal are unit, orthogonal, and the normal is to the left.
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f;
            Vector2D tangent = curve.TangentAt(t);
            Vector2D normal = curve.NormalAt(t);
            Assert.Equal(1f, tangent.Magnitude, 1e-5f);
            Assert.Equal(1f, Vector2D.Cross(tangent, normal), 1e-5f);
            Assert.True(tangent.ApproximatelyEquals(curve.DerivativeAt(t).Normalize(), 1e-4f));
        }

        // Arc-length lookup hits the ends and is monotonic.
        Assert.Equal(curve.StartPoint, curve.PointAtLength(0f));
        Assert.True(curve.EndPoint.ApproximatelyEquals(curve.PointAtLength(curve.Length), 1e-4f));
        float previous = 0f;
        for (int i = 1; i <= 10; i++)
        {
            float t = curve.ParameterAtLength(curve.Length * i / 10f);
            Assert.True(t >= previous);
            previous = t;
        }
    }

    private static float Probe<T>(in T curve) where T : struct, ICurve2D, allows ref struct =>
        curve.PointAt(0.4f).X + curve.DerivativeAt(0.4f).Y + curve.TangentAt(0.4f).X + curve.NormalAt(0.4f).Y
        + curve.Length + curve.Bounds.Width + curve.ParameterAtLength(0.5f) + curve.PointAtLength(0.5f).X
        + curve.StartPoint.X + curve.EndPoint.Y;

    private static readonly Arc2D Arc = new(new Point2D(1f, 0f), 2f, 0.3f, -2f);
    private static readonly QuadraticBezier2D Quad = new(Point2D.Origin, new Point2D(2f, 3f), new Point2D(4f, -1f));
    private static readonly CubicBezier2D Cubic = new(Point2D.Origin, new Point2D(1f, 3f), new Point2D(4f, 3f), new Point2D(5f, -1f));

    [Fact]
    public void Arc_SatisfiesContract() => AssertContract(Arc);

    [Fact]
    public void Quadratic_SatisfiesContract() => AssertContract(Quad);

    [Fact]
    public void Cubic_SatisfiesContract() => AssertContract(Cubic);

    [Fact]
    public void Path_SatisfiesContract()
    {
        ReadOnlySpan<Point2D> points = [Cubic.P0, Cubic.P1, Cubic.P2, Cubic.P3, new(6f, -3f), new(8f, 0f), new(9f, 2f)];
        AssertContract(new PathView2D(points));
    }

    [Fact]
    public void GenericConstrainedCalls_DoNotBox()
    {
        ReadOnlySpan<Point2D> points = [Cubic.P0, Cubic.P1, Cubic.P2, Cubic.P3];
        float sink = Probe(Arc) + Probe(Quad) + Probe(Cubic) + Probe(new PathView2D(points));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            sink += Probe(Arc) + Probe(Quad) + Probe(Cubic) + Probe(new PathView2D(points));
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }
}
