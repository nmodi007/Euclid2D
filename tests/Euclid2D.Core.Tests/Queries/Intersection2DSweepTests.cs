using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Intersection2DSweepTests
{
    private const float Precision = 1e-4f;

    private static void AssertHit(float x, float y, float nx, float ny, float time, in SweepHit2D hit, float precision = Precision)
    {
        Assert.Equal(x, hit.Point.X, precision);
        Assert.Equal(y, hit.Point.Y, precision);
        Assert.Equal(nx, hit.Normal.X, precision);
        Assert.Equal(ny, hit.Normal.Y, precision);
        Assert.Equal(time, hit.Time, precision);
        Assert.True(hit.IsValid);
    }

    // ---- Moving circle ----

    [Fact]
    public void CircleCircle_HeadOn()
    {
        var moving = new Circle2D(new Point2D(-5f, 0f), 1f);
        var target = new Circle2D(Point2D.Origin, 1f);

        Assert.True(Intersection2D.Sweep(moving, new Vector2D(10f, 0f), target, out SweepHit2D hit));
        AssertHit(-1f, 0f, -1f, 0f, 0.3f, hit);

        Assert.False(Intersection2D.Sweep(moving, new Vector2D(10f, 0f), new Circle2D(new Point2D(0f, 2.1f), 1f), out hit));
        Assert.Equal(default, hit);
        Assert.False(Intersection2D.Sweep(moving, new Vector2D(2f, 0f), target, out _));   // stops short
        Assert.False(Intersection2D.Sweep(moving, new Vector2D(-10f, 0f), target, out _)); // moving away
    }

    [Fact]
    public void Circle_TouchingAtStart_HitsOnlyWhenMovingIn()
    {
        var touching = new Circle2D(new Point2D(-2f, 0f), 1f);
        var target = new Circle2D(Point2D.Origin, 1f);

        Assert.True(Intersection2D.Sweep(touching, new Vector2D(1f, 0f), target, out SweepHit2D hit));
        Assert.Equal(0f, hit.Time, Precision);
        Assert.False(Intersection2D.Sweep(touching, new Vector2D(-1f, 0f), target, out _));
        Assert.False(Intersection2D.Sweep(touching, new Vector2D(0f, 1f), target, out _));   // grazing past
    }

    [Fact]
    public void Circle_Penetrating_ReportsTimeZero()
    {
        var moving = new Circle2D(new Point2D(-1f, 0f), 1f);
        var target = new Circle2D(Point2D.Origin, 1f);

        Assert.True(Intersection2D.Sweep(moving, new Vector2D(-5f, 0f), target, out SweepHit2D hit));
        Assert.Equal(0f, hit.Time);
        Assert.Equal(-1f, hit.Normal.X, Precision);
        Assert.True(Intersection2D.Sweep(moving, Vector2D.Zero, target, out _));
        Assert.False(Intersection2D.Sweep(new Circle2D(new Point2D(-3f, 0f), 1f), Vector2D.Zero, target, out _));
    }

    [Fact]
    public void Circle_DoesNotTunnelThroughThinWall()
    {
        var bullet = new Circle2D(new Point2D(-100f, 0f), 0.1f);
        var wall = new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f));

        Assert.False(Intersection2D.Intersects(bullet.Translate(new Vector2D(200f, 0f)), wall)); // the end position is past the wall
        Assert.True(Intersection2D.Sweep(bullet, new Vector2D(200f, 0f), wall, out SweepHit2D hit));
        AssertHit(0f, 0f, -1f, 0f, 99.9f / 200f, hit);
    }

    [Fact]
    public void Circle_RestingOnFloor_SlidesFreely()
    {
        var ball = new Circle2D(new Point2D(0f, 1f), 1f);
        var floor = new LineSegment2D(new Point2D(-10f, 0f), new Point2D(10f, 0f));
        var box = new Rectangle2D(-10f, -1f, 20f, 1f);

        Assert.False(Intersection2D.Sweep(ball, new Vector2D(5f, 0f), floor, out _));
        Assert.False(Intersection2D.Sweep(ball, new Vector2D(5f, 0f), box, out _));
        Assert.False(Intersection2D.Sweep(ball, new Vector2D(5f, 1f), box, out _));   // lifting off
        Assert.True(Intersection2D.Sweep(ball, new Vector2D(5f, -1f), box, out SweepHit2D hit));
        Assert.Equal(0f, hit.Time, Precision);
        Assert.Equal(1f, hit.Normal.Y, Precision);
    }

    [Fact]
    public void Circle_HitsRoundedCorner()
    {
        var moving = new Circle2D(new Point2D(-3f, -3f), 1f);
        var rect = new Rectangle2D(0f, 0f, 2f, 2f);
        float s = MathF.Sqrt(0.5f);

        Assert.True(Intersection2D.Sweep(moving, new Vector2D(4f, 4f), rect, out SweepHit2D hit));
        AssertHit(0f, 0f, -s, -s, (3f - s) / 4f, hit);
    }

    [Fact]
    public void Circle_AgainstObbTriangleCapsuleAndConcavePolygon()
    {
        var moving = new Circle2D(new Point2D(-5f, 0f), 0.5f);
        var displacement = new Vector2D(10f, 0f);

        var obb = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f); // diamond, tip at −√2
        Assert.True(Intersection2D.Sweep(moving, displacement, obb, out SweepHit2D hit));
        Assert.Equal(-MathF.Sqrt(2f), hit.Point.X, Precision);
        Assert.True(Vector2D.Dot(hit.Normal, displacement) < 0f);

        var tri = new Triangle2D(new Point2D(0f, -1f), new Point2D(2f, 0f), new Point2D(0f, 1f));
        Assert.True(Intersection2D.Sweep(moving, displacement, tri, out hit));
        AssertHit(0f, 0f, -1f, 0f, 0.45f, hit);

        var capsule = new Capsule2D(new Point2D(0f, -2f), new Point2D(0f, 2f), 1f);
        Assert.True(Intersection2D.Sweep(moving, displacement, capsule, out hit));
        AssertHit(-1f, 0f, -1f, 0f, 0.35f, hit);

        // Concave L: moving left into the notch along y = 2 hits the inner wall at x = 1.
        ReadOnlySpan<Point2D> l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];
        var ball = new Circle2D(new Point2D(5f, 2f), 0.5f);
        Assert.True(Intersection2D.Sweep(ball, new Vector2D(-5f, 0f), new PolygonView2D(l), out hit));
        AssertHit(1f, 2f, 1f, 0f, 0.7f, hit);
    }

    // ---- Moving rectangle ----

    [Fact]
    public void RectangleRectangle_FaceContact()
    {
        var moving = new Rectangle2D(-5f, 0f, 1f, 1f);
        var target = new Rectangle2D(0f, 0f, 2f, 2f);

        Assert.True(Intersection2D.Sweep(moving, new Vector2D(10f, 0f), target, out SweepHit2D hit));
        AssertHit(0f, 0.5f, -1f, 0f, 0.4f, hit);

        Assert.False(Intersection2D.Sweep(moving, new Vector2D(10f, 0f), target.Translate(new Vector2D(0f, 1.01f)), out _));
        Assert.True(Intersection2D.Sweep(moving, new Vector2D(10f, 0f), target.Translate(new Vector2D(0f, 0.99f)), out hit));
        Assert.Equal(0.4f, hit.Time, Precision);
    }

    [Fact]
    public void RectangleRectangle_RestingContactSlides_AndPenetrationIsTimeZero()
    {
        var box = new Rectangle2D(0f, 1f, 1f, 1f);
        var floor = new Rectangle2D(-10f, 0f, 20f, 1f);

        Assert.False(Intersection2D.Sweep(box, new Vector2D(5f, 0f), floor, out _));
        Assert.False(Intersection2D.Sweep(box, new Vector2D(5f, 2f), floor, out _));
        Assert.True(Intersection2D.Sweep(box, new Vector2D(0f, -1f), floor, out SweepHit2D hit));
        Assert.Equal(0f, hit.Time, Precision);
        Assert.Equal(1f, hit.Normal.Y, Precision);

        Assert.True(Intersection2D.Sweep(box.Translate(new Vector2D(0f, -0.5f)), new Vector2D(3f, 0f), floor, out hit));
        Assert.Equal(0f, hit.Time);
        Assert.Equal(1f, hit.Normal.Y, Precision);
    }

    [Fact]
    public void Rectangle_AgainstOtherTargets()
    {
        var moving = new Rectangle2D(-5f, -0.5f, 1f, 1f);
        var displacement = new Vector2D(10f, 0f);

        Assert.True(Intersection2D.Sweep(moving, displacement, new Circle2D(Point2D.Origin, 1f), out SweepHit2D hit));
        AssertHit(-1f, 0f, -1f, 0f, 0.3f, hit);

        Assert.True(Intersection2D.Sweep(moving, displacement, new LineSegment2D(new Point2D(0f, -2f), new Point2D(0f, 2f)), out hit));
        AssertHit(0f, 0f, -1f, 0f, 0.4f, hit);

        Assert.True(Intersection2D.Sweep(moving, displacement, new Triangle2D(new Point2D(0f, -2f), new Point2D(3f, 0f), new Point2D(0f, 2f)), out hit));
        AssertHit(0f, 0f, -1f, 0f, 0.4f, hit);

        var diamond = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f);
        Assert.True(Intersection2D.Sweep(moving, displacement, diamond, out hit));
        Assert.Equal(-MathF.Sqrt(2f), hit.Point.X, Precision);
        Assert.True(Vector2D.Dot(hit.Normal, displacement) < 0f);

        ReadOnlySpan<Point2D> squareCw = [new(0f, -1f), new(0f, 1f), new(2f, 1f), new(2f, -1f)];
        Assert.True(Intersection2D.Sweep(moving, displacement, new PolygonView2D(squareCw), out hit));
        AssertHit(0f, 0f, -1f, 0f, 0.4f, hit);
    }

    [Fact]
    public void Rectangle_AgainstConcavePolygon_Throws()
    {
        Point2D[] l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];

        Assert.Equal("target", Assert.Throws<ArgumentException>(
            () => Intersection2D.Sweep(new Rectangle2D(-5f, 0f, 1f, 1f), Vector2D.UnitX, new PolygonView2D(l), out _)).ParamName);
    }

    [Fact]
    public void Sweeps_ValidateDisplacement()
    {
        Vector2D bad = Vector2D.Zero / 0f;

        Assert.Equal("displacement", Assert.Throws<ArgumentException>(
            () => Intersection2D.Sweep(new Circle2D(Point2D.Origin, 1f), bad, new Circle2D(Point2D.Origin, 1f), out _)).ParamName);
        Assert.Equal("displacement", Assert.Throws<ArgumentException>(
            () => Intersection2D.Sweep(new Rectangle2D(0f, 0f, 1f, 1f), bad, new Rectangle2D(0f, 0f, 1f, 1f), out _)).ParamName);
    }

    // ---- Properties on random motion ----

    [Fact]
    public void CircleSweeps_FirstContactIsExact()
    {
        var rng = new Random(17);
        var rect = new Rectangle2D(-1f, -0.5f, 2f, 1.5f);
        var tri = new Triangle2D(new Point2D(-1f, -1f), new Point2D(1.5f, -0.5f), new Point2D(0f, 1.2f));
        var seg = new LineSegment2D(new Point2D(-1.5f, 1f), new Point2D(1f, -1.2f));

        for (int i = 0; i < 300; i++)
        {
            var circle = new Circle2D(RandomPoint(rng, 5f), 0.2f + (float)rng.NextDouble());
            Vector2D d = RandomPoint(rng, 8f) - Point2D.Origin;

            CheckCircle(circle, d, Intersection2D.Sweep(circle, d, rect, out SweepHit2D h1), h1, c => Distance(rect.ClosestPoint(c.Center), c));
            CheckCircle(circle, d, Intersection2D.Sweep(circle, d, tri, out SweepHit2D h2), h2, c => Distance(tri.ClosestPoint(c.Center), c));
            CheckCircle(circle, d, Intersection2D.Sweep(circle, d, seg, out SweepHit2D h3), h3, c => Distance(seg.ClosestPoint(c.Center), c));
        }
    }

    // Signed gap between a circle and the target: distance from the target to the center minus the radius.
    private static float Distance(Point2D closest, Circle2D circle) => closest.DistanceTo(circle.Center) - circle.Radius;

    private static void CheckCircle(Circle2D circle, Vector2D d, bool hit, in SweepHit2D result, Func<Circle2D, float> gap)
    {
        if (gap(circle) < -1e-3f)
        {
            Assert.True(hit);
            Assert.Equal(0f, result.Time);
            return;
        }

        if (hit)
        {
            Assert.Equal(0f, gap(circle.Translate(d * result.Time)), 2e-3f);    // touching at impact
            if (result.Time > 0.01f)
            {
                Assert.True(gap(circle.Translate(d * (result.Time - 0.01f))) > 0f);   // separated just before
            }

            Assert.True(Vector2D.Dot(result.Normal, d) <= 1e-4f);
            Assert.True(MathF.Abs(gap(new Circle2D(result.Point, 0f))) <= 2e-3f);   // the contact lies on the target
        }
        else
        {
            for (int k = 0; k <= 100; k++)
            {
                Assert.True(gap(circle.Translate(d * (k / 100f))) > -2e-3f, "Missed contact along the path");
            }
        }
    }

    [Fact]
    public void RectangleSweeps_FirstContactIsExact()
    {
        var rng = new Random(23);
        var obb = OrientedRectangle2D.FromAngle(new Point2D(0.3f, -0.2f), new Vector2D(1.2f, 0.4f), 0.7f);
        var tri = new Triangle2D(new Point2D(-1f, -1f), new Point2D(1.5f, -0.5f), new Point2D(0f, 1.2f));

        for (int i = 0; i < 300; i++)
        {
            var box = Rectangle2D.FromCenterAndSize(RandomPoint(rng, 5f), new Vector2D(0.3f + (float)rng.NextDouble(), 0.3f + (float)rng.NextDouble()));
            Vector2D d = RandomPoint(rng, 8f) - Point2D.Origin;

            CheckBox(box, d, Intersection2D.Sweep(box, d, obb, out SweepHit2D h1), h1,
                b => Intersection2D.TryIntersect(OrientedRectangle2D.FromRectangle(b), obb, out Manifold2D m) ? m.Depth : -1f);
            CheckBox(box, d, Intersection2D.Sweep(box, d, tri, out SweepHit2D h2), h2, b => Intersection2D.TryIntersect(b, tri, out Manifold2D m) ? m.Depth : -1f);
        }
    }

    // penetration(box) is the overlap depth, or negative when separated.
    private static void CheckBox(Rectangle2D box, Vector2D d, bool hit, in SweepHit2D result, Func<Rectangle2D, float> penetration)
    {
        if (penetration(box) > 1e-3f)
        {
            Assert.True(hit);
            Assert.Equal(0f, result.Time);
            return;
        }

        if (hit)
        {
            // At impact the shapes touch (rounding may leave them 1e-7 apart), so just after it they
            // overlap by about the extra distance travelled.
            float after = MathF.Min(1f, result.Time + 1e-3f);
            float extra = d.Magnitude * (after - result.Time);
            Assert.InRange(penetration(box.Translate(d * after)), 0f, extra + 2e-3f);
            if (result.Time > 0.01f)
            {
                Assert.True(penetration(box.Translate(d * (result.Time - 0.01f))) < 0f);   // separated just before
            }

            Assert.True(Vector2D.Dot(result.Normal, d) <= 1e-4f);
        }
        else
        {
            for (int k = 0; k <= 100; k++)
            {
                Assert.True(penetration(box.Translate(d * (k / 100f))) < 2e-3f, "Missed contact along the path");
            }
        }
    }

    private static Point2D RandomPoint(Random rng, float extent) =>
        new(((float)rng.NextDouble() * 2f - 1f) * extent, ((float)rng.NextDouble() * 2f - 1f) * extent);

    // ---- SweepHit2D ----

    [Fact]
    public void SweepHit_ValueSemantics()
    {
        var hit = new SweepHit2D(new Point2D(1f, 2f), Vector2D.UnitY, 0.25f);
        Assert.True(hit.IsValid);
        var (point, normal, time) = hit;
        Assert.Equal((new Point2D(1f, 2f), Vector2D.UnitY, 0.25f), (point, normal, time));

        Assert.Equal("time", Assert.Throws<ArgumentOutOfRangeException>(() => new SweepHit2D(Point2D.Origin, Vector2D.UnitX, 1.5f)).ParamName);
        Assert.Equal("time", Assert.Throws<ArgumentOutOfRangeException>(() => new SweepHit2D(Point2D.Origin, Vector2D.UnitX, float.NaN)).ParamName);
        Assert.Equal("normal", Assert.Throws<ArgumentException>(() => new SweepHit2D(Point2D.Origin, Vector2D.Zero, 0f)).ParamName);

        Assert.True(hit.ApproximatelyEquals(new SweepHit2D(new Point2D(1f, 2f), Vector2D.UnitY, 0.25f + 1e-6f)));
        Assert.False(hit == new SweepHit2D(new Point2D(1f, 2f), Vector2D.UnitY, 0.25f + 1e-6f));
        Assert.True(hit.ApproximatelyEquals(new SweepHit2D(new Point2D(1f, 2f), Vector2D.UnitY, 0.3f), 0.1f));
        Assert.Equal(new SweepHit2D(Point2D.Origin, Vector2D.UnitX, 0f).GetHashCode(),
            new SweepHit2D(new Point2D(-0f, 0f), new Vector2D(1f, -0f), -0f).GetHashCode());

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("SweepHit2D { Point = (1, 2), Normal = <0, 1>, Time = 0.25 }", hit.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // ---- Allocation ----

    [Fact]
    public void Sweeps_DoNotAllocate()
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
        var circle = new Circle2D(new Point2D(-5f, 0f), 0.5f);
        var box = new Rectangle2D(-5f, -0.5f, 1f, 1f);
        var d = new Vector2D(10f, 0.3f);
        ReadOnlySpan<Point2D> square = [new(0f, -1f), new(2f, -1f), new(2f, 1f), new(0f, 1f)];
        var target = new Rectangle2D(0f, -1f, 2f, 2f);
        var obb = OrientedRectangle2D.FromRectangle(target);
        var tri = new Triangle2D(new Point2D(0f, -1f), new Point2D(2f, 0f), new Point2D(0f, 1f));
        var seg = new LineSegment2D(new Point2D(0f, -1f), new Point2D(0f, 1f));
        float total = 0f;

        total += Intersection2D.Sweep(circle, d, new Circle2D(Point2D.Origin, 1f), out SweepHit2D h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, new Capsule2D(new Point2D(0f, -1f), new Point2D(0f, 1f), 0.5f), out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, seg, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, target, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, obb, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, tri, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(circle, d, new PolygonView2D(square), out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, target, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, obb, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, tri, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, seg, out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, new PolygonView2D(square), out h) ? h.Time : 0f;
        total += Intersection2D.Sweep(box, d, new Circle2D(Point2D.Origin, 1f), out h) ? h.Time : 0f;
        return total;
    }
}
