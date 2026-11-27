using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Overlap tests and contact manifolds for every shape pair, checked against fixed cases and
/// against invariants: a manifold's normal and depth resolve the overlap exactly, swapped
/// argument orders flip the normal, and SAT agrees with a brute-force test on random inputs.
/// </summary>
public class Intersection2DShapeTests
{
    private const float Precision = 1e-4f;
    private const float Nudge = 2e-3f;

    private static void AssertApprox(float expectedX, float expectedY, Vector2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    private static void AssertManifoldShape(in Manifold2D m)
    {
        Assert.True(m.IsValid);
        Assert.True(m.Depth >= 0f);
        Assert.InRange(m.ContactCount, 1, 2);
    }

    // ---- Circle–Circle ----

    [Fact]
    public void CircleCircle_Manifold()
    {
        var a = new Circle2D(Point2D.Origin, 2f);
        var b = new Circle2D(new Point2D(3f, 0f), 2f);

        Assert.True(Intersection2D.Intersects(a, b));
        Assert.True(Intersection2D.TryIntersect(a, b, out Manifold2D m));
        AssertManifoldShape(m);
        AssertApprox(1f, 0f, m.Normal);
        Assert.Equal(1f, m.Depth, Precision);
        Assert.Equal(1.5f, m.Contact1.X, Precision);   // middle of the overlap [1, 2]
        Assert.Equal(1, m.ContactCount);
    }

    [Fact]
    public void CircleCircle_TouchingSeparatedAndConcentric()
    {
        var a = new Circle2D(Point2D.Origin, 1f);

        Assert.True(Intersection2D.TryIntersect(a, new Circle2D(new Point2D(2f, 0f), 1f), out Manifold2D touching));
        Assert.Equal(0f, touching.Depth, Precision);
        Assert.False(Intersection2D.TryIntersect(a, new Circle2D(new Point2D(2.01f, 0f), 1f), out Manifold2D none));
        Assert.Equal(default, none);

        Assert.True(Intersection2D.TryIntersect(a, new Circle2D(Point2D.Origin, 0.5f), out Manifold2D concentric));
        Assert.Equal(Vector2D.UnitX, concentric.Normal);
        Assert.Equal(1.5f, concentric.Depth, Precision);
    }

    // ---- Circle vs polygons ----

    [Fact]
    public void CircleRectangle_FaceVertexAndInside()
    {
        var rect = new Rectangle2D(0f, 0f, 4f, 2f);

        // Face contact from above: circle → rectangle normal points down.
        Assert.True(Intersection2D.TryIntersect(new Circle2D(new Point2D(2f, 2.5f), 1f), rect, out Manifold2D face));
        AssertApprox(0f, -1f, face.Normal);
        Assert.Equal(0.5f, face.Depth, Precision);
        Assert.Equal(new Point2D(2f, 2f), face.Contact1);

        // Vertex region: diagonal from the top-right corner.
        var corner = new Circle2D(new Point2D(4.3f, 2.4f), 1f);
        Assert.True(Intersection2D.TryIntersect(corner, rect, out Manifold2D vertex));
        AssertApprox(-0.6f, -0.8f, vertex.Normal);
        Assert.Equal(0.5f, vertex.Depth, Precision);
        Assert.Equal(new Point2D(4f, 2f), vertex.Contact1);
        Assert.False(Intersection2D.Intersects(new Circle2D(new Point2D(4.7f, 2.9f), 1f), rect));

        // Center inside: push out through the nearest face (left, x = 0).
        Assert.True(Intersection2D.TryIntersect(new Circle2D(new Point2D(0.5f, 1f), 0.25f), rect, out Manifold2D inside));
        AssertApprox(1f, 0f, inside.Normal);   // circle → rectangle: rectangle moves +x to separate
        Assert.Equal(0.75f, inside.Depth, Precision);
    }

    [Fact]
    public void CirclePolygonPairs_ManifoldsResolveOverlap()
    {
        var rect = new Rectangle2D(0f, 0f, 4f, 2f);
        var obb = OrientedRectangle2D.FromAngle(new Point2D(1f, 1f), new Vector2D(2f, 0.5f), 0.6f);
        var tri = new Triangle2D(new Point2D(0f, 0f), new Point2D(4f, 0.5f), new Point2D(1f, 3f));
        var seg = new LineSegment2D(new Point2D(-1f, -1f), new Point2D(3f, 2f));
        var capsule = new Capsule2D(new Point2D(0f, 0f), new Point2D(3f, 1f), 0.5f);

        for (int i = 0; i < 60; i++)
        {
            float angle = i * 0.37f;
            var center = new Point2D(1.5f + 2.2f * MathF.Cos(angle), 1f + 1.8f * MathF.Sin(angle));
            var circle = new Circle2D(center, 0.4f + 0.02f * i);

            CheckResolution(circle, rect, static (Circle2D c, in Rectangle2D r) => (Intersection2D.TryIntersect(c, r, out Manifold2D m), m),
                static (Circle2D c, in Rectangle2D r, Vector2D o) => Intersection2D.Intersects(c, r.Translate(o)));
            CheckResolution(circle, obb, static (Circle2D c, in OrientedRectangle2D r) => (Intersection2D.TryIntersect(c, r, out Manifold2D m), m),
                static (Circle2D c, in OrientedRectangle2D r, Vector2D o) => Intersection2D.Intersects(c, r.Translate(o)));
            CheckResolution(circle, tri, static (Circle2D c, in Triangle2D t) => (Intersection2D.TryIntersect(c, t, out Manifold2D m), m),
                static (Circle2D c, in Triangle2D t, Vector2D o) => Intersection2D.Intersects(c, t.Translate(o)));
            CheckResolution(circle, seg, static (Circle2D c, in LineSegment2D s) => (Intersection2D.TryIntersect(c, s, out Manifold2D m), m),
                static (Circle2D c, in LineSegment2D s, Vector2D o) => Intersection2D.Intersects(c, new LineSegment2D(s.Start + o, s.End + o)));
            CheckResolution(circle, capsule, static (Circle2D c, in Capsule2D k) => (Intersection2D.TryIntersect(c, k, out Manifold2D m), m),
                static (Circle2D c, in Capsule2D k, Vector2D o) => Intersection2D.Intersects(c, k.Translate(o)));
        }
    }

    private delegate (bool Hit, Manifold2D Manifold) Collide<TA, TB>(TA a, in TB b);

    private delegate bool IntersectsAfterMove<TA, TB>(TA a, in TB b, Vector2D offset);

    // If the shapes overlap, moving b by normal · (depth + nudge) must separate them, and by
    // normal · (depth − nudge) must not (when the depth is large enough).
    private static void CheckResolution<TA, TB>(TA a, TB b, Collide<TA, TB> collide, IntersectsAfterMove<TA, TB> intersectsAfter)
    {
        (bool hit, Manifold2D m) = collide(a, b);
        Assert.Equal(hit, intersectsAfter(a, b, Vector2D.Zero));
        if (!hit)
        {
            return;
        }

        AssertManifoldShape(m);
        Assert.False(intersectsAfter(a, b, m.Normal * (m.Depth + Nudge)), $"Not separated by {m}");
        if (m.Depth > 2f * Nudge)
        {
            Assert.True(intersectsAfter(a, b, m.Normal * (m.Depth - Nudge)), $"Separated too early by {m}");
        }
    }

    [Fact]
    public void CircleSegment_CenterOnSegment_UsesSegmentNormal()
    {
        var seg = new LineSegment2D(Point2D.Origin, new Point2D(4f, 0f));

        Assert.True(Intersection2D.TryIntersect(new Circle2D(new Point2D(2f, 0f), 1f), seg, out Manifold2D m));
        Assert.Equal(1f, m.Depth, Precision);
        Assert.Equal(1f, MathF.Abs(m.Normal.Y), Precision);
        Assert.Equal(new Point2D(2f, 0f), m.Contact1);
    }

    [Fact]
    public void CircleCapsule_ContactAgainstCoreSegment()
    {
        var capsule = new Capsule2D(Point2D.Origin, new Point2D(4f, 0f), 1f);

        Assert.True(Intersection2D.TryIntersect(new Circle2D(new Point2D(2f, 2.5f), 2f), capsule, out Manifold2D m));
        AssertApprox(0f, -1f, m.Normal);
        Assert.Equal(0.5f, m.Depth, Precision);
        Assert.True(Intersection2D.Intersects(capsule, new Circle2D(new Point2D(5.5f, 0f), 0.5f)));
        Assert.False(Intersection2D.Intersects(capsule, new Circle2D(new Point2D(5.6f, 0f), 0.5f)));
    }

    [Fact]
    public void SwappedOrders_FlipTheNormal()
    {
        var circle = new Circle2D(new Point2D(1f, 2.5f), 1f);
        var rect = new Rectangle2D(0f, 0f, 4f, 2f);
        var obb = OrientedRectangle2D.FromRectangle(rect);
        var tri = new Triangle2D(Point2D.Origin, new Point2D(4f, 0f), new Point2D(1f, 3f));
        var seg = new LineSegment2D(new Point2D(0f, 2f), new Point2D(3f, 2f));
        var capsule = new Capsule2D(new Point2D(0f, 1f), new Point2D(3f, 1f), 0.8f);

        AssertFlipped(Intersection2D.TryIntersect(circle, rect, out Manifold2D m1), m1, Intersection2D.TryIntersect(rect, circle, out Manifold2D n1), n1);
        AssertFlipped(Intersection2D.TryIntersect(circle, obb, out Manifold2D m2), m2, Intersection2D.TryIntersect(obb, circle, out Manifold2D n2), n2);
        AssertFlipped(Intersection2D.TryIntersect(circle, tri, out Manifold2D m3), m3, Intersection2D.TryIntersect(tri, circle, out Manifold2D n3), n3);
        AssertFlipped(Intersection2D.TryIntersect(circle, seg, out Manifold2D m4), m4, Intersection2D.TryIntersect(seg, circle, out Manifold2D n4), n4);
        AssertFlipped(Intersection2D.TryIntersect(circle, capsule, out Manifold2D m5), m5, Intersection2D.TryIntersect(capsule, circle, out Manifold2D n5), n5);
        AssertFlipped(Intersection2D.TryIntersect(rect, tri, out Manifold2D m6), m6, Intersection2D.TryIntersect(tri, rect, out Manifold2D n6), n6);
        AssertFlipped(Intersection2D.TryIntersect(rect, seg, out Manifold2D m7), m7, Intersection2D.TryIntersect(seg, rect, out Manifold2D n7), n7);

        Assert.Equal(Intersection2D.Intersects(circle, rect), Intersection2D.Intersects(rect, circle));
        Assert.Equal(Intersection2D.Intersects(circle, obb), Intersection2D.Intersects(obb, circle));
        Assert.Equal(Intersection2D.Intersects(circle, tri), Intersection2D.Intersects(tri, circle));
        Assert.Equal(Intersection2D.Intersects(circle, seg), Intersection2D.Intersects(seg, circle));
        Assert.Equal(Intersection2D.Intersects(circle, capsule), Intersection2D.Intersects(capsule, circle));
        Assert.Equal(Intersection2D.Intersects(rect, tri), Intersection2D.Intersects(tri, rect));
        Assert.Equal(Intersection2D.Intersects(rect, seg), Intersection2D.Intersects(seg, rect));
    }

    private static void AssertFlipped(bool hitA, in Manifold2D a, bool hitB, in Manifold2D b)
    {
        Assert.True(hitA);
        Assert.True(hitB);
        Assert.True(a.Normal.ApproximatelyEquals(-b.Normal));
        Assert.Equal(a.Depth, b.Depth, Precision);
    }

    // ---- Polygon pairs ----

    [Fact]
    public void RectangleRectangle_TwoContactsOnTheIncidentEdge()
    {
        var a = new Rectangle2D(0f, 0f, 4f, 2f);
        var b = new Rectangle2D(1f, 1.5f, 2f, 2f);   // overlaps a's top by 0.5

        Assert.True(Intersection2D.Intersects(a, b));
        Assert.True(Intersection2D.TryIntersect(a, b, out Manifold2D m));
        AssertManifoldShape(m);
        AssertApprox(0f, 1f, m.Normal);
        Assert.Equal(0.5f, m.Depth, Precision);
        Assert.Equal(2, m.ContactCount);
        Assert.Equal(1.5f, m.Contact1.Y, Precision);   // b's bottom edge, clipped to a's top face
        Assert.Equal(1.5f, m.Contact2.Y, Precision);
        Assert.Equal(4f, MathF.Abs(m.Contact1.X - 2f) + MathF.Abs(m.Contact2.X - 2f) + 2f, Precision);
    }

    [Fact]
    public void RectangleRectangle_TouchingAndSeparated()
    {
        var a = new Rectangle2D(0f, 0f, 1f, 1f);

        Assert.True(Intersection2D.TryIntersect(a, new Rectangle2D(1f, 0f, 1f, 1f), out Manifold2D touching));
        Assert.Equal(0f, touching.Depth, Precision);
        AssertApprox(1f, 0f, touching.Normal);
        Assert.False(Intersection2D.TryIntersect(a, new Rectangle2D(1.01f, 0f, 1f, 1f), out _));
    }

    [Fact]
    public void OrientedRectangles_SatDetectsDiagonalSeparation()
    {
        // Two 45° squares offset diagonally: their AABBs overlap, but they are separated along (1, 1)/√2,
        // where each extends 1 from its center and the centers are 1.6√2 ≈ 2.26 apart.
        var a = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f);
        var b = OrientedRectangle2D.FromAngle(new Point2D(1.6f, 1.6f), new Vector2D(1f, 1f), MathF.PI / 4f);

        Assert.True(a.Bounds.Overlaps(b.Bounds));
        Assert.False(Intersection2D.Intersects(a, b));
        Assert.True(Intersection2D.Intersects(a, b.Translate(new Vector2D(-0.2f, -0.2f))));
    }

    [Fact]
    public void PolygonPairs_ManifoldsResolveOverlap()
    {
        var rng = new Random(1234);
        for (int i = 0; i < 300; i++)
        {
            var a = RandomObb(rng);
            var b = RandomObb(rng);
            CheckResolution(a, b, static (OrientedRectangle2D x, in OrientedRectangle2D y) => (Intersection2D.TryIntersect(x, y, out Manifold2D m), m),
                static (OrientedRectangle2D x, in OrientedRectangle2D y, Vector2D o) => Intersection2D.Intersects(x, y.Translate(o)));

            var ra = RandomRect(rng);
            var rb = RandomRect(rng);
            CheckResolution(ra, rb, static (Rectangle2D x, in Rectangle2D y) => (Intersection2D.TryIntersect(x, y, out Manifold2D m), m),
                static (Rectangle2D x, in Rectangle2D y, Vector2D o) => Intersection2D.Intersects(x, y.Translate(o)));

            var ta = RandomTriangle(rng);
            var tb = RandomTriangle(rng);
            CheckResolution(ta, tb, static (Triangle2D x, in Triangle2D y) => (Intersection2D.TryIntersect(x, y, out Manifold2D m), m),
                static (Triangle2D x, in Triangle2D y, Vector2D o) => Intersection2D.Intersects(x, y.Translate(o)));
            CheckResolution(ra, ta, static (Rectangle2D x, in Triangle2D y) => (Intersection2D.TryIntersect(x, y, out Manifold2D m), m),
                static (Rectangle2D x, in Triangle2D y, Vector2D o) => Intersection2D.Intersects(x, y.Translate(o)));

            var s = new LineSegment2D(RandomPoint(rng), RandomPoint(rng));
            CheckResolution(ra, s, static (Rectangle2D x, in LineSegment2D y) => (Intersection2D.TryIntersect(x, y, out Manifold2D m), m),
                static (Rectangle2D x, in LineSegment2D y, Vector2D o) => Intersection2D.Intersects(x, new LineSegment2D(y.Start + o, y.End + o)));
        }
    }

    [Fact]
    public void PolygonPairs_AgreeWithBruteForce()
    {
        var rng = new Random(99);
        Span<Point2D> pa = stackalloc Point2D[4];
        Span<Point2D> pb = stackalloc Point2D[4];

        for (int i = 0; i < 500; i++)
        {
            var a = RandomObb(rng);
            var b = RandomObb(rng);
            a.GetCorners(pa);
            b.GetCorners(pb);
            Assert.Equal(BruteForce(pa, pb), Intersection2D.Intersects(a, b));

            var ta = RandomTriangle(rng);
            var tb = RandomTriangle(rng);
            ta.GetVertices(pa);
            tb.GetVertices(pb);
            Assert.Equal(BruteForce(pa[..3], pb[..3]), Intersection2D.Intersects(ta, tb));

            var r = RandomRect(rng);
            r.GetCorners(pa);
            Assert.Equal(BruteForce(pa, pb[..3]), Intersection2D.Intersects(r, tb));
        }
    }

    // Two convex polygons intersect iff some edges cross or one contains a vertex of the other.
    private static bool BruteForce(ReadOnlySpan<Point2D> a, ReadOnlySpan<Point2D> b)
    {
        for (int i = 0; i < a.Length; i++)
        {
            var ea = new LineSegment2D(a[i], a[(i + 1) % a.Length]);
            for (int j = 0; j < b.Length; j++)
            {
                if (Intersection2D.Intersects(ea, new LineSegment2D(b[j], b[(j + 1) % b.Length])))
                {
                    return true;
                }
            }
        }

        return new PolygonView2D(a).Contains(b[0]) || new PolygonView2D(b).Contains(a[0]);
    }

    [Fact]
    public void Contacts_LieOnBothShapes()
    {
        var rng = new Random(7);
        Span<Point2D> pa = stackalloc Point2D[4];
        Span<Point2D> pb = stackalloc Point2D[4];
        for (int i = 0; i < 300; i++)
        {
            var a = RandomObb(rng);
            var b = RandomObb(rng);
            if (!Intersection2D.TryIntersect(a, b, out Manifold2D m))
            {
                continue;
            }

            a.GetCorners(pa);
            b.GetCorners(pb);
            for (int c = 0; c < m.ContactCount; c++)
            {
                Point2D contact = m.GetContact(c);
                float slack = m.Depth + 1e-3f;
                Assert.True(new PolygonView2D(pa).ClosestPoint(contact).DistanceTo(contact) <= slack);
                Assert.True(new PolygonView2D(pb).ClosestPoint(contact).DistanceTo(contact) <= slack);
            }
        }
    }

    [Fact]
    public void DegenerateTriangles_ActAsSegments()
    {
        var flat = new Triangle2D(new Point2D(0f, 1f), new Point2D(2f, 1f), new Point2D(4f, 1f));
        var rect = new Rectangle2D(1f, 0f, 1f, 2f);

        Assert.True(Intersection2D.Intersects(rect, flat));
        Assert.True(Intersection2D.TryIntersect(flat, new Triangle2D(new Point2D(1f, 0f), new Point2D(3f, 0f), new Point2D(2f, 3f)), out Manifold2D m));
        AssertManifoldShape(m);
        Assert.False(Intersection2D.Intersects(flat, new Triangle2D(new Point2D(0f, 2f), new Point2D(4f, 2f), new Point2D(2f, 5f))));
    }

    // ---- Random generators ----

    private static Point2D RandomPoint(Random rng) => new((float)rng.NextDouble() * 6f - 3f, (float)rng.NextDouble() * 6f - 3f);

    private static OrientedRectangle2D RandomObb(Random rng) => OrientedRectangle2D.FromAngle(
        RandomPoint(rng), new Vector2D(0.2f + (float)rng.NextDouble() * 1.5f, 0.2f + (float)rng.NextDouble() * 1.5f),
        (float)rng.NextDouble() * 6.28f);

    private static Rectangle2D RandomRect(Random rng) =>
        Rectangle2D.FromCenterAndSize(RandomPoint(rng), new Vector2D(0.3f + (float)rng.NextDouble() * 3f, 0.3f + (float)rng.NextDouble() * 3f));

    private static Triangle2D RandomTriangle(Random rng)
    {
        Point2D c = RandomPoint(rng);
        return new Triangle2D(c, c + new Vector2D((float)rng.NextDouble() * 3f - 1.5f, (float)rng.NextDouble() * 3f - 1.5f),
            c + new Vector2D((float)rng.NextDouble() * 3f - 1.5f, (float)rng.NextDouble() * 3f - 1.5f));
    }

    // ---- Allocation ----

    [Fact]
    public void Queries_DoNotAllocate()
    {
        float sink = RunAll();

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            sink += RunAll();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunAll()
    {
        var circle = new Circle2D(new Point2D(1f, 1.5f), 1f);
        var rect = new Rectangle2D(0f, 0f, 4f, 2f);
        var obb = OrientedRectangle2D.FromAngle(new Point2D(1f, 1f), new Vector2D(2f, 0.5f), 0.6f);
        var tri = new Triangle2D(Point2D.Origin, new Point2D(4f, 0.5f), new Point2D(1f, 3f));
        var seg = new LineSegment2D(new Point2D(-1f, -1f), new Point2D(3f, 2f));
        var capsule = new Capsule2D(Point2D.Origin, new Point2D(3f, 1f), 0.5f);
        float total = 0f;

        total += Intersection2D.TryIntersect(circle, circle, out Manifold2D m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(circle, rect, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(obb, circle, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(circle, tri, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(seg, circle, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(circle, capsule, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(rect, rect.Translate(Vector2D.UnitX), out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(tri, rect, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(rect, seg, out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(obb, obb.Translate(Vector2D.UnitX), out m) ? m.Depth : 0f;
        total += Intersection2D.TryIntersect(tri, tri.Translate(Vector2D.UnitY), out m) ? m.Depth : 0f;
        total += Intersection2D.Intersects(circle, rect) && Intersection2D.Intersects(obb, obb) && Intersection2D.Intersects(tri, tri) ? 1f : 0f;
        total += Intersection2D.Intersects(rect, tri) && Intersection2D.Intersects(seg, rect) && Intersection2D.Intersects(capsule, circle) ? 1f : 0f;
        total += Intersection2D.ClosestPoints(new Circle2D(new Point2D(9f, 9f), 1f), tri, out Point2D onCircle, out _) + onCircle.X;
        return total;
    }
}
