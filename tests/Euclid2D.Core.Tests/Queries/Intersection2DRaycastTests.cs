using Xunit;

namespace Euclid2D.Core.Tests;

public class Intersection2DRaycastTests
{
    private const float Precision = 1e-4f;

    private static void AssertHit(float x, float y, float nx, float ny, float distance, in RaycastHit2D hit)
    {
        Assert.Equal(x, hit.Point.X, Precision);
        Assert.Equal(y, hit.Point.Y, Precision);
        Assert.Equal(nx, hit.Normal.X, Precision);
        Assert.Equal(ny, hit.Normal.Y, Precision);
        Assert.Equal(distance, hit.Distance, Precision);
        Assert.True(hit.IsValid);
    }

    private static readonly Ray2D RightFromOrigin = new(new Point2D(-5f, 0f), Vector2D.UnitX);

    // ---- Segment ----

    [Fact]
    public void Segment_HitFromEitherSide_NormalFacesRay()
    {
        var seg = new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f));

        Assert.True(Intersection2D.Raycast(RightFromOrigin, seg, out RaycastHit2D hit));
        AssertHit(0f, 0f, -1f, 0f, 5f, hit);

        var fromRight = new Ray2D(new Point2D(5f, 0.5f), -Vector2D.UnitX);
        Assert.True(Intersection2D.Raycast(fromRight, seg, out hit));
        AssertHit(0f, 0.5f, 1f, 0f, 5f, hit);
    }

    [Fact]
    public void Segment_MissesBehindBesideAndBeyondMaxDistance()
    {
        var seg = new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f));

        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(5f, 0f), Vector2D.UnitX), seg, out RaycastHit2D hit));
        Assert.Equal(default, hit);
        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 1.1f), Vector2D.UnitX), seg, out _));
        Assert.False(Intersection2D.Raycast(RightFromOrigin, seg, out _, maxDistance: 4.9f));
        Assert.True(Intersection2D.Raycast(RightFromOrigin, seg, out _, maxDistance: 5f));
        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 1f), Vector2D.UnitX), seg, out _)); // end point
    }

    [Fact]
    public void Segment_Collinear_HitsNearestSharedPoint()
    {
        var seg = new LineSegment2D(new Point2D(2f, 0f), new Point2D(4f, 0f));

        Assert.True(Intersection2D.Raycast(RightFromOrigin, seg, out RaycastHit2D hit));
        AssertHit(2f, 0f, -1f, 0f, 7f, hit);

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(3f, 0f), Vector2D.UnitX), seg, out hit));
        Assert.Equal(0f, hit.Distance, Precision);
        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(5f, 0f), Vector2D.UnitX), seg, out _));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void MaxDistance_Validated(float maxDistance)
    {
        var seg = new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f));

        Assert.Equal("maxDistance", Assert.Throws<ArgumentOutOfRangeException>(
            () => Intersection2D.Raycast(RightFromOrigin, seg, out _, maxDistance)).ParamName);
        Assert.Equal("maxDistance", Assert.Throws<ArgumentOutOfRangeException>(
            () => Intersection2D.Raycast(RightFromOrigin, new Circle2D(Point2D.Origin, 1f), out _, maxDistance)).ParamName);
    }

    // ---- Circle ----

    [Fact]
    public void Circle_HitMissTangentAndInside()
    {
        var circle = new Circle2D(Point2D.Origin, 2f);

        Assert.True(Intersection2D.Raycast(RightFromOrigin, circle, out RaycastHit2D hit));
        AssertHit(-2f, 0f, -1f, 0f, 3f, hit);

        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 2.1f), Vector2D.UnitX), circle, out _));
        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 2f), Vector2D.UnitX), circle, out hit)); // tangent
        Assert.Equal(0f, hit.Point.X, 1e-2f);
        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(5f, 0f), Vector2D.UnitX), circle, out _));   // pointing away

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(0.5f, 0f), Vector2D.UnitY), circle, out hit));
        AssertHit(0.5f, 0f, 0f, -1f, 0f, hit);
    }

    // ---- Rectangles ----

    [Fact]
    public void Rectangle_FaceNormals()
    {
        var rect = new Rectangle2D(0f, 0f, 2f, 2f);

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(-3f, 1f), Vector2D.UnitX), rect, out RaycastHit2D hit));
        AssertHit(0f, 1f, -1f, 0f, 3f, hit);

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(1f, 5f), -Vector2D.UnitY), rect, out hit));
        AssertHit(1f, 2f, 0f, 1f, 3f, hit);

        var diagonal = Ray2D.FromPoints(new Point2D(-1f, -3f), new Point2D(1f, 1f));
        Assert.True(Intersection2D.Raycast(diagonal, rect, out hit));
        AssertHit(0.5f, 0f, 0f, -1f, 1.5f * MathF.Sqrt(5f), hit);   // crosses x = 0 first, then enters through the bottom face

        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-3f, 3f), Vector2D.UnitX), rect, out _));
        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-3f, 1f), -Vector2D.UnitX), rect, out _));

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(1f, 1f), Vector2D.UnitX), rect, out hit));
        Assert.Equal(0f, hit.Distance);
    }

    [Fact]
    public void OrientedRectangle_MatchesRotatedFrame()
    {
        var obb = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f); // diamond, tip at x = −√2

        Assert.True(Intersection2D.Raycast(RightFromOrigin, obb, out RaycastHit2D hit));
        Assert.Equal(-MathF.Sqrt(2f), hit.Point.X, Precision);
        Assert.Equal(5f - MathF.Sqrt(2f), hit.Distance, Precision);
        Assert.True(Vector2D.Dot(hit.Normal, Vector2D.UnitX) < 0f);

        var ray = new Ray2D(new Point2D(-5f, 0.5f), Vector2D.UnitX);
        Assert.True(Intersection2D.Raycast(ray, obb, out hit));
        // Upper-left face: x + (−y)... normal is (−1, 1)/√2.
        Assert.Equal(-MathF.Sqrt(0.5f), hit.Normal.X, Precision);
        Assert.Equal(MathF.Sqrt(0.5f), hit.Normal.Y, Precision);
        Assert.True(obb.Contains(hit.Point) || obb.ClosestPoint(hit.Point).DistanceTo(hit.Point) < 1e-4f);
    }

    // ---- Triangle, polygon, ellipse ----

    [Fact]
    public void Triangle_And_Polygon()
    {
        var tri = new Triangle2D(new Point2D(0f, -1f), new Point2D(2f, 0f), new Point2D(0f, 1f));

        Assert.True(Intersection2D.Raycast(RightFromOrigin, tri, out RaycastHit2D hit));
        AssertHit(0f, 0f, -1f, 0f, 5f, hit);
        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 1.5f), Vector2D.UnitX), tri, out _));

        // Concave L: a ray along y = 2 passes the notch and hits the inner wall at x = 1.
        ReadOnlySpan<Point2D> l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];
        var fromRight = new Ray2D(new Point2D(5f, 2f), -Vector2D.UnitX);
        Assert.True(Intersection2D.Raycast(fromRight, new PolygonView2D(l), out hit));
        AssertHit(1f, 2f, 1f, 0f, 4f, hit);
    }

    [Fact]
    public void Ellipse_HitsAndNormals()
    {
        var ellipse = new Ellipse2D(Point2D.Origin, 3f, 1f, Vector2D.UnitX);

        Assert.True(Intersection2D.Raycast(RightFromOrigin, ellipse, out RaycastHit2D hit));
        AssertHit(-3f, 0f, -1f, 0f, 2f, hit);

        Assert.True(Intersection2D.Raycast(new Ray2D(new Point2D(0f, 5f), -Vector2D.UnitY), ellipse, out hit));
        AssertHit(0f, 1f, 0f, 1f, 4f, hit);

        // A general hit: the point lies on the ellipse and the normal matches the gradient.
        var ray = Ray2D.FromPoints(new Point2D(-4f, 3f), new Point2D(0f, 0f));
        Assert.True(Intersection2D.Raycast(ray, ellipse, out hit));
        Vector2D local = ellipse.ToLocal(hit.Point);
        Assert.Equal(1f, local.X * local.X / 9f + local.Y * local.Y, 1e-3f);
        Assert.True(hit.Normal.ApproximatelyEquals(new Vector2D(local.X / 9f, local.Y).Normalize(), 1e-3f));

        var rotated = Ellipse2D.FromAngle(Point2D.Origin, 3f, 1f, Math2D.HalfPi);
        Assert.True(Intersection2D.Raycast(RightFromOrigin, rotated, out hit));
        Assert.Equal(-1f, hit.Point.X, Precision);

        Assert.False(Intersection2D.Raycast(new Ray2D(new Point2D(-5f, 1.1f), Vector2D.UnitX), ellipse, out _));
        var flat = new Ellipse2D(Point2D.Origin, 0f, 2f, Vector2D.UnitX);  // vertical segment
        Assert.True(Intersection2D.Raycast(RightFromOrigin, flat, out hit));
        AssertHit(0f, 0f, -1f, 0f, 5f, hit);
    }

    // ---- Property: hits are on the surface and nothing is closer ----

    [Fact]
    public void Hits_AreFirstContact()
    {
        var rng = new Random(3);
        var circle = new Circle2D(new Point2D(0.5f, -0.2f), 1.3f);
        var obb = OrientedRectangle2D.FromAngle(new Point2D(-0.3f, 0.4f), new Vector2D(1.5f, 0.6f), 0.9f);

        for (int i = 0; i < 200; i++)
        {
            float angle = (float)rng.NextDouble() * Math2D.Tau;
            var origin = new Point2D(6f * MathF.Cos(angle), 6f * MathF.Sin(angle));
            Ray2D ray = Ray2D.FromPoints(origin, new Point2D((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f));

            if (Intersection2D.Raycast(ray, circle, out RaycastHit2D hit))
            {
                Assert.Equal(circle.Radius, hit.Point.DistanceTo(circle.Center), 1e-3f);
                Assert.False(circle.Contains(ray.GetPoint(hit.Distance * 0.99f)));
                Assert.True(Vector2D.Dot(hit.Normal, ray.Direction) <= 0f);
            }

            if (Intersection2D.Raycast(ray, obb, out hit))
            {
                Assert.True(obb.ClosestPoint(hit.Point).DistanceTo(hit.Point) < 1e-3f);
                Assert.False(obb.Contains(ray.GetPoint(MathF.Max(0f, hit.Distance - 1e-3f))));
                Assert.True(Vector2D.Dot(hit.Normal, ray.Direction) <= 0f);
            }
        }
    }

    // ---- Allocation ----

    [Fact]
    public void Raycasts_DoNotAllocate()
    {
        float sink = RunAll();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++)
        {
            sink += RunAll();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunAll()
    {
        Ray2D ray = RightFromOrigin;
        ReadOnlySpan<Point2D> square = [new(0f, -1f), new(2f, -1f), new(2f, 1f), new(0f, 1f)];
        float total = 0f;
        total += Intersection2D.Raycast(ray, new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f)), out RaycastHit2D h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, new Circle2D(Point2D.Origin, 1f), out h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, new Rectangle2D(0f, -1f, 2f, 2f), out h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, OrientedRectangle2D.FromAngle(Point2D.Origin, Vector2D.UnitX + Vector2D.UnitY, 0.3f), out h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, new Triangle2D(new Point2D(0f, -1f), new Point2D(2f, 0f), new Point2D(0f, 1f)), out h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, new PolygonView2D(square), out h) ? h.Distance : 0f;
        total += Intersection2D.Raycast(ray, new Ellipse2D(Point2D.Origin, 2f, 1f, Vector2D.UnitX), out h, 10f) ? h.Distance : 0f;
        return total;
    }
}
