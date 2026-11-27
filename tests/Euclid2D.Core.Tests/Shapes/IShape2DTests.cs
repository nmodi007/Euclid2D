using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Exercises shapes through the <see cref="IShape2D"/> contract via a generic struct
/// constraint, which must not box (and so must not allocate).
/// </summary>
public class IShape2DTests
{
    private static float Probe<T>(in T shape, Point2D point) where T : struct, IShape2D, allows ref struct
    {
        float total = shape.Area + shape.Perimeter + shape.Centroid.X + shape.Bounds.Width;
        total += shape.Contains(point) ? 1f : 0f;
        total += shape.ClosestPoint(point).Y;
        return total;
    }

    private static void AssertContract<T>(in T shape) where T : struct, IShape2D, allows ref struct
    {
        Assert.True(shape.Area >= 0f);
        Assert.True(shape.Perimeter >= 0f);
        Assert.True(shape.Contains(shape.Centroid));
        Assert.True(shape.Bounds.Contains(shape.Centroid));

        // A point inside is its own closest point; a point outside projects into the shape.
        Assert.Equal(shape.Centroid, shape.ClosestPoint(shape.Centroid));
        Point2D far = shape.Bounds.Max + new Vector2D(10f, 10f);
        Point2D projected = shape.ClosestPoint(far);
        Assert.False(shape.Contains(far));
        Assert.True(shape.Bounds.Expand(1e-4f).Contains(projected));
    }

    [Fact]
    public void Rectangle_SatisfiesContract()
    {
        var r = new Rectangle2D(1f, 2f, 3f, 4f);

        AssertContract(r);
        Assert.Equal(12f + 14f + 2.5f + 3f + 0f + 6f, Probe(r, new Point2D(2f, 10f)));
    }

    [Fact]
    public void Circle_SatisfiesContract()
    {
        var c = new Circle2D(new Point2D(-1f, 1f), 2f);

        AssertContract(c);
        Assert.Equal(c.Area + c.Perimeter - 1f + 4f + 1f + 1f, Probe(c, new Point2D(-1f, 1f)), 1e-4f);
    }

    [Fact]
    public void GenericConstrainedCalls_DoNotBox()
    {
        var r = new Rectangle2D(0f, 0f, 2f, 1f);
        var c = new Circle2D(Point2D.Origin, 1f);
        var p = new Point2D(3f, 0.5f);

        var o = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 2f), 0.3f);
        var e = Ellipse2D.FromAngle(Point2D.Origin, 2f, 1f, 0.3f);
        var t = new Triangle2D(Point2D.Origin, new Point2D(2f, 0f), new Point2D(0f, 2f));
        var k = new Capsule2D(Point2D.Origin, new Point2D(2f, 1f), 0.5f);
        ReadOnlySpan<Point2D> square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];

        float sink = Probe(r, p) + Probe(c, p);
        sink += Probe(o, p) + Probe(e, p) + Probe(t, p) + Probe(k, p) + Probe(new PolygonView2D(square), p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += Probe(r, p) + Probe(c, p);
            sink += Probe(o, p) + Probe(e, p) + Probe(t, p) + Probe(k, p) + Probe(new PolygonView2D(square), p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }
}
