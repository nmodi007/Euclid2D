using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>Value semantics of the query result types and the bounding-volume factories.</summary>
public class QueryResultTypesTests
{
    // ---- RaycastHit2D ----

    [Fact]
    public void RaycastHit_ValidatesAndFormats()
    {
        var hit = new RaycastHit2D(new Point2D(1f, 2f), Vector2D.UnitY, 3f);
        Assert.True(hit.IsValid);
        var (point, normal, distance) = hit;
        Assert.Equal((new Point2D(1f, 2f), Vector2D.UnitY, 3f), (point, normal, distance));

        Assert.Equal("normal", Assert.Throws<ArgumentException>(() => new RaycastHit2D(Point2D.Origin, new Vector2D(2f, 0f), 1f)).ParamName);
        Assert.Equal("distance", Assert.Throws<ArgumentOutOfRangeException>(() => new RaycastHit2D(Point2D.Origin, Vector2D.UnitX, -1f)).ParamName);

        Assert.True(hit.ApproximatelyEquals(new RaycastHit2D(new Point2D(1f, 2f + 1e-6f), Vector2D.UnitY, 3f)));
        Assert.False(hit == new RaycastHit2D(new Point2D(1f, 2f + 1e-6f), Vector2D.UnitY, 3f));
        Assert.True(hit.ApproximatelyEquals(new RaycastHit2D(new Point2D(1f, 2.01f), Vector2D.UnitY, 3f), 0.1f));
        Assert.Equal(new RaycastHit2D(Point2D.Origin, Vector2D.UnitX, 0f).GetHashCode(),
            new RaycastHit2D(new Point2D(-0f, -0f), new Vector2D(1f, -0f), -0f).GetHashCode());

        WithGermanCulture(() => Assert.Equal("RaycastHit2D { Point = (1, 2.5), Normal = <0, 1>, Distance = 3.5 }",
            new RaycastHit2D(new Point2D(1f, 2.5f), Vector2D.UnitY, 3.5f).ToString()));
    }

    // ---- Manifold2D ----

    [Fact]
    public void Manifold_ConstructionAndContacts()
    {
        var one = new Manifold2D(Vector2D.UnitX, 0.5f, new Point2D(1f, 1f));
        Assert.Equal(1, one.ContactCount);
        Assert.Equal(one.Contact1, one.Contact2);
        Assert.Equal(new Point2D(1f, 1f), one.GetContact(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => one.GetContact(1));

        var two = new Manifold2D(Vector2D.UnitY, 0f, new Point2D(0f, 0f), new Point2D(2f, 0f));
        Assert.Equal(2, two.ContactCount);
        Assert.Equal(new Point2D(2f, 0f), two.GetContact(1));
        Assert.True(two.IsValid);

        Manifold2D flipped = two.Flip();
        Assert.Equal(-Vector2D.UnitY, flipped.Normal);
        Assert.Equal(two.Depth, flipped.Depth);
        Assert.Equal(two.Contact2, flipped.Contact2);
        Assert.Equal(two, flipped.Flip());

        Assert.Equal("normal", Assert.Throws<ArgumentException>(() => new Manifold2D(Vector2D.Zero, 1f, Point2D.Origin)).ParamName);
        Assert.Equal("depth", Assert.Throws<ArgumentOutOfRangeException>(() => new Manifold2D(Vector2D.UnitX, -1f, Point2D.Origin)).ParamName);
        Assert.Equal("contact", Assert.Throws<ArgumentException>(() => new Manifold2D(Vector2D.UnitX, 1f, Point2D.Origin + Vector2D.Zero / 0f)).ParamName);
        Assert.False(default(Manifold2D).IsValid);
    }

    [Fact]
    public void Manifold_EqualityAndFormatting()
    {
        var a = new Manifold2D(Vector2D.UnitX, 0.5f, new Point2D(1f, 1f));

        Assert.True(a.ApproximatelyEquals(new Manifold2D(Vector2D.UnitX, 0.5f + 1e-6f, new Point2D(1f, 1f))));
        Assert.False(a.ApproximatelyEquals(new Manifold2D(Vector2D.UnitX, 0.5f, new Point2D(1f, 1f), new Point2D(1f, 1f))));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, -1f)).ParamName);
        Assert.Equal(new Manifold2D(Vector2D.UnitX, 0f, Point2D.Origin).GetHashCode(),
            new Manifold2D(new Vector2D(1f, -0f), -0f, new Point2D(-0f, 0f)).GetHashCode());

        WithGermanCulture(() => Assert.Equal(
            "Manifold2D { Normal = <1, 0>, Depth = 0.5, ContactCount = 1, Contact1 = (1, 1.5), Contact2 = (1, 1.5) }",
            new Manifold2D(Vector2D.UnitX, 0.5f, new Point2D(1f, 1.5f)).ToString()));
    }

    // ---- SegmentIntersection2D ----

    [Fact]
    public void SegmentIntersection_ValueSemantics()
    {
        SegmentIntersection2D r = Intersection2D.Intersect(
            new LineSegment2D(Point2D.Origin, new Point2D(2f, 0f)), new LineSegment2D(new Point2D(1f, -1f), new Point2D(1f, 1f)));

        Assert.Equal(r, Intersection2D.Intersect(
            new LineSegment2D(Point2D.Origin, new Point2D(2f, 0f)), new LineSegment2D(new Point2D(1f, -1f), new Point2D(1f, 1f))));
        Assert.Equal(0f, r.Segment.Length);
        Assert.False(SegmentIntersection2D.None.Intersects);
        Assert.Equal("SegmentIntersection2D { Kind = Point, Start = (1, 0), End = (1, 0) }", r.ToString());
    }

    // ---- Circle2D.FromPoints (minimum enclosing circle) ----

    [Fact]
    public void EnclosingCircle_SmallCases()
    {
        var p = new Point2D(2f, 3f);
        Assert.Equal(new Circle2D(p, 0f), Circle2D.FromPoints([p]));

        Circle2D two = Circle2D.FromPoints([new Point2D(0f, 0f), new Point2D(4f, 0f)]);
        Assert.True(two.ApproximatelyEquals(new Circle2D(new Point2D(2f, 0f), 2f)));

        // Obtuse triangle: the circle is on the longest side, not the circumcircle.
        Circle2D obtuse = Circle2D.FromPoints([new Point2D(0f, 0f), new Point2D(4f, 0f), new Point2D(2f, 0.5f)]);
        Assert.True(obtuse.ApproximatelyEquals(new Circle2D(new Point2D(2f, 0f), 2f)));

        // Acute triangle: the circumcircle.
        Circle2D acute = Circle2D.FromPoints([new Point2D(0f, 0f), new Point2D(2f, 0f), new Point2D(1f, 1.5f)]);
        Assert.True(acute.ApproximatelyEquals(new Triangle2D(new Point2D(0f, 0f), new Point2D(2f, 0f), new Point2D(1f, 1.5f)).Circumcircle, 1e-4f));

        Circle2D collinear = Circle2D.FromPoints([new Point2D(1f, 1f), new Point2D(3f, 3f), new Point2D(2f, 2f), new Point2D(0f, 0f)]);
        Assert.True(collinear.ApproximatelyEquals(new Circle2D(new Point2D(1.5f, 1.5f), MathF.Sqrt(4.5f)), 1e-4f));

        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Circle2D.FromPoints([])).ParamName);
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Circle2D.FromPoints([Point2D.Origin + Vector2D.Zero / 0f])).ParamName);
    }

    [Fact]
    public void EnclosingCircle_ContainsAllPoints_AndIsMinimal()
    {
        var rng = new Random(21);
        for (int round = 0; round < 50; round++)
        {
            int n = 1 + rng.Next(200);
            var points = new Point2D[n];
            for (int i = 0; i < n; i++)
            {
                points[i] = new Point2D((float)rng.NextDouble() * 10f - 5f, (float)rng.NextDouble() * 6f - 3f);
            }

            Circle2D circle = Circle2D.FromPoints(points);
            int onBoundary = 0;
            foreach (Point2D p in points)
            {
                float d = circle.Center.DistanceTo(p);
                Assert.True(d <= circle.Radius * (1f + 1e-4f) + 1e-4f);
                if (d >= circle.Radius - 1e-3f * MathF.Max(1f, circle.Radius))
                {
                    onBoundary++;
                }
            }

            // A minimum enclosing circle is pinned by at least two points (one if n = 1).
            Assert.True(onBoundary >= Math.Min(2, n));
        }
    }

    [Fact]
    public void EnclosingCircle_SortedInputAndAllocation()
    {
        // Points on a circle in angular order: a structured input the stride visit order handles.
        var ring = new Point2D[500];
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * Math2D.Tau / ring.Length;
            ring[i] = new Point2D(3f + 2f * MathF.Cos(angle), -1f + 2f * MathF.Sin(angle));
        }

        Circle2D circle = Circle2D.FromPoints(ring);
        Assert.True(circle.ApproximatelyEquals(new Circle2D(new Point2D(3f, -1f), 2f), 1e-3f));

        float sink = Circle2D.FromPoints(ring).Radius;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++)
        {
            sink += Circle2D.FromPoints(ring).Radius;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink > 0f);
    }

    // ---- PolygonView2D.ClosestPointOnBoundary ----

    [Fact]
    public void PolygonBoundary_ProjectsInsideAndOutsidePoints()
    {
        ReadOnlySpan<Point2D> square = [new(0f, 0f), new(4f, 0f), new(4f, 4f), new(0f, 4f)];
        var polygon = new PolygonView2D(square);

        Assert.Equal(new Point2D(4f, 1f), polygon.ClosestPointOnBoundary(new Point2D(3.5f, 1f), out int edge));
        Assert.Equal(1, edge);
        Assert.Equal(new Point2D(2f, 0f), polygon.ClosestPointOnBoundary(new Point2D(2f, -3f), out edge));
        Assert.Equal(0, edge);
        Assert.Equal(new Point2D(2f, 2f), polygon.ClosestPoint(new Point2D(2f, 2f)));
        Assert.NotEqual(new Point2D(2f, 2f), polygon.ClosestPointOnBoundary(new Point2D(2f, 2f), out _));
    }

    private static void WithGermanCulture(Action action)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
