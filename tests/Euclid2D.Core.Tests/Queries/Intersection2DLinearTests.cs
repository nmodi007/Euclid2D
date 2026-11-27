using Xunit;

namespace Euclid2D.Core.Tests;

public class Intersection2DLinearTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float x, float y, Point2D actual, float precision = Precision)
    {
        Assert.Equal(x, actual.X, precision);
        Assert.Equal(y, actual.Y, precision);
    }

    private static LineSegment2D Seg(float x0, float y0, float x1, float y1) => new(new Point2D(x0, y0), new Point2D(x1, y1));

    // ---- Line–Line ----

    [Fact]
    public void Lines_CrossAtOnePoint()
    {
        Line2D a = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(2f, 2f));
        Line2D b = Line2D.FromPoints(new Point2D(0f, 2f), new Point2D(2f, 0f));

        Assert.True(Intersection2D.TryIntersect(a, b, out Point2D p));
        AssertApprox(1f, 1f, p);
    }

    [Fact]
    public void Lines_ParallelOrCoincident_HaveNoSinglePoint()
    {
        Line2D a = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(1f, 0f));

        Assert.False(Intersection2D.TryIntersect(a, Line2D.FromPoints(new Point2D(0f, 1f), new Point2D(1f, 1f)), out Point2D p));
        Assert.Equal(default, p);
        Assert.False(Intersection2D.TryIntersect(a, a.Reverse(), out _));
    }

    // ---- Segment–Segment ----

    [Fact]
    public void Segments_Crossing()
    {
        SegmentIntersection2D r = Intersection2D.Intersect(Seg(0f, 0f, 4f, 4f), Seg(0f, 4f, 4f, 0f));

        Assert.Equal(SegmentIntersectionKind.Point, r.Kind);
        AssertApprox(2f, 2f, r.Start);
        Assert.Equal(r.Start, r.End);
        Assert.True(r.Intersects);
    }

    [Theory]
    [InlineData(0f, 0f, 2f, 0f, 2f, 0f, 3f, 5f, 2f, 0f)]    // touching at an end point
    [InlineData(0f, 0f, 4f, 0f, 2f, 0f, 2f, 3f, 2f, 0f)]    // T junction
    [InlineData(0f, 0f, 2f, 0f, 2f, 0f, 5f, 0f, 2f, 0f)]    // collinear, meeting end to end
    public void Segments_TouchingAtOnePoint(float a0, float a1, float a2, float a3, float b0, float b1, float b2, float b3, float x, float y)
    {
        SegmentIntersection2D r = Intersection2D.Intersect(Seg(a0, a1, a2, a3), Seg(b0, b1, b2, b3));

        Assert.Equal(SegmentIntersectionKind.Point, r.Kind);
        AssertApprox(x, y, r.Start);
    }

    [Fact]
    public void Segments_CollinearOverlap_IsOrderedAlongFirst()
    {
        SegmentIntersection2D r = Intersection2D.Intersect(Seg(0f, 0f, 4f, 0f), Seg(6f, 0f, 2f, 0f));

        Assert.Equal(SegmentIntersectionKind.Overlap, r.Kind);
        AssertApprox(2f, 0f, r.Start);
        AssertApprox(4f, 0f, r.End);
        Assert.Equal(2f, r.Segment.Length, Precision);

        SegmentIntersection2D reversed = Intersection2D.Intersect(Seg(4f, 0f, 0f, 0f), Seg(2f, 0f, 6f, 0f));
        AssertApprox(4f, 0f, reversed.Start);
        AssertApprox(2f, 0f, reversed.End);

        SegmentIntersection2D contained = Intersection2D.Intersect(Seg(0f, 0f, 10f, 10f), Seg(2f, 2f, 3f, 3f));
        Assert.Equal(SegmentIntersectionKind.Overlap, contained.Kind);
        AssertApprox(2f, 2f, contained.Start);
        AssertApprox(3f, 3f, contained.End);
    }

    [Theory]
    [InlineData(0f, 0f, 1f, 0f, 0f, 1f, 1f, 1f)]      // parallel
    [InlineData(0f, 0f, 1f, 0f, 2f, 0f, 3f, 0f)]      // collinear, disjoint
    [InlineData(0f, 0f, 1f, 1f, 2f, 0f, 1.6f, 0.5f)]  // lines cross beyond the segments
    public void Segments_NotIntersecting(float a0, float a1, float a2, float a3, float b0, float b1, float b2, float b3)
    {
        SegmentIntersection2D r = Intersection2D.Intersect(Seg(a0, a1, a2, a3), Seg(b0, b1, b2, b3));

        Assert.Equal(SegmentIntersectionKind.None, r.Kind);
        Assert.Equal(SegmentIntersection2D.None, r);
        Assert.False(Intersection2D.Intersects(Seg(a0, a1, a2, a3), Seg(b0, b1, b2, b3)));
        Assert.Throws<InvalidOperationException>(() => r.Segment);
    }

    [Fact]
    public void Segments_Degenerate_AreTreatedAsPoints()
    {
        Assert.Equal(SegmentIntersectionKind.Point, Intersection2D.Intersect(Seg(1f, 0f, 1f, 0f), Seg(0f, 0f, 2f, 0f)).Kind);
        Assert.Equal(SegmentIntersectionKind.Point, Intersection2D.Intersect(Seg(0f, 0f, 2f, 0f), Seg(1f, 0f, 1f, 0f)).Kind);
        Assert.Equal(SegmentIntersectionKind.None, Intersection2D.Intersect(Seg(1f, 1f, 1f, 1f), Seg(0f, 0f, 2f, 0f)).Kind);
        Assert.Equal(SegmentIntersectionKind.Point, Intersection2D.Intersect(Seg(1f, 1f, 1f, 1f), Seg(1f, 1f, 1f, 1f)).Kind);
    }

    [Fact]
    public void Segments_AreSymmetric()
    {
        var rng = new Random(5);
        for (int i = 0; i < 500; i++)
        {
            var a = Seg((float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f);
            var b = Seg((float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f);

            SegmentIntersection2D ab = Intersection2D.Intersect(a, b);
            SegmentIntersection2D ba = Intersection2D.Intersect(b, a);
            Assert.Equal(ab.Kind, ba.Kind);
            if (ab.Kind == SegmentIntersectionKind.Point)
            {
                Assert.True(ab.Start.ApproximatelyEquals(ba.Start, 1e-4f));
                Assert.True(a.DistanceTo(ab.Start) < 1e-4f && b.DistanceTo(ab.Start) < 1e-4f);
            }

            // Closest-point distance is zero exactly when the segments intersect.
            float distance = Intersection2D.ClosestPoints(a, b, out _, out _);
            Assert.Equal(ab.Kind != SegmentIntersectionKind.None, distance < 1e-4f);
        }
    }

    // ---- Closest points ----

    [Fact]
    public void ClosestPoints_BetweenSegments()
    {
        float d = Intersection2D.ClosestPoints(Seg(0f, 0f, 4f, 0f), Seg(1f, 2f, 3f, 5f), out Point2D onA, out Point2D onB);

        Assert.Equal(2f, d, Precision);
        AssertApprox(1f, 0f, onA);
        AssertApprox(1f, 2f, onB);

        d = Intersection2D.ClosestPoints(Seg(0f, 0f, 2f, 2f), Seg(0f, 2f, 2f, 0f), out onA, out onB);
        Assert.Equal(0f, d, Precision);
        AssertApprox(1f, 1f, onA);

        d = Intersection2D.ClosestPoints(Seg(0f, 0f, 4f, 0f), Seg(1f, 1f, 3f, 1f), out onA, out onB);
        Assert.Equal(1f, d, Precision);   // parallel: any pair one unit apart

        d = Intersection2D.ClosestPoints(Seg(5f, 5f, 5f, 5f), Seg(0f, 0f, 4f, 0f), out onA, out onB);
        Assert.Equal(new Point2D(5f, 5f), onA);
        AssertApprox(4f, 0f, onB);

        d = Intersection2D.ClosestPoints(Seg(1f, 1f, 1f, 1f), Seg(4f, 5f, 4f, 5f), out _, out _);
        Assert.Equal(5f, d, Precision);
    }

    [Fact]
    public void ClosestPoints_MatchBruteForce()
    {
        var rng = new Random(11);
        for (int i = 0; i < 200; i++)
        {
            var a = Seg((float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f);
            var b = Seg((float)rng.NextDouble() * 4f + 3f, (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 4f + 3f, (float)rng.NextDouble() * 4f);

            float d = Intersection2D.ClosestPoints(a, b, out Point2D onA, out Point2D onB);
            float brute = float.PositiveInfinity;
            for (int k = 0; k <= 400; k++)
            {
                brute = MathF.Min(brute, b.DistanceTo(a.GetPoint(k / 400f)));
            }

            Assert.True(d <= brute + 1e-4f);
            Assert.Equal(d, onA.DistanceTo(onB), Precision);
            Assert.True(a.DistanceTo(onA) < 1e-4f && b.DistanceTo(onB) < 1e-4f);
        }
    }

    [Fact]
    public void Queries_DoNotAllocate()
    {
        float sink = RunAll();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 500; i++)
        {
            sink += RunAll();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunAll()
    {
        var a = Seg(0f, 0f, 4f, 4f);
        var b = Seg(0f, 4f, 4f, 0f);
        float total = Intersection2D.Intersect(a, b).Start.X + Intersection2D.Intersect(a, Seg(1f, 1f, 6f, 6f)).End.X;
        total += Intersection2D.Intersects(a, b) ? 1f : 0f;
        total += Intersection2D.ClosestPoints(a, Seg(5f, 0f, 9f, 1f), out Point2D p, out _) + p.X;
        total += Intersection2D.TryIntersect(a.ToLine(), b.ToLine(), out Point2D q) ? q.Y : 0f;
        return total;
    }
}
