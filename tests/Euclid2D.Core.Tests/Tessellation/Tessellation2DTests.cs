using Xunit;

namespace Euclid2D.Core.Tests;

public class Tessellation2DTests
{
    private const float Precision = 1e-4f;

    // ---- Segment counts ----

    [Theory]
    [InlineData(1f, 0.01f)]
    [InlineData(10f, 0.01f)]
    [InlineData(100f, 0.5f)]
    [InlineData(0.5f, 1e-4f)]
    public void SegmentCount_IsTheFewestThatMeetTheError(float radius, float maxError)
    {
        int n = Tessellation2D.GetSegmentCount(radius, Math2D.Tau, maxError);

        float Sagitta(int segments) => radius * (1f - MathF.Cos(Math2D.Tau / segments / 2f));
        Assert.True(Sagitta(n) <= maxError * 1.001f);
        Assert.True(n == 1 || Sagitta(n - 1) > maxError * 0.999f);
    }

    [Fact]
    public void SegmentCount_EdgeCases_AndValidation()
    {
        Assert.Equal(1, Tessellation2D.GetSegmentCount(1f, 0f, 0.1f));
        Assert.Equal(2, Tessellation2D.GetSegmentCount(1f, Math2D.Tau, 5f));   // error larger than the radius: half turns
        Assert.Equal(Tessellation2D.GetSegmentCount(3f, 2f, 0.01f), Tessellation2D.GetSegmentCount(3f, -2f, 0.01f));
        Assert.Equal(Tessellation2D.MaxSegmentCount, Tessellation2D.GetSegmentCount(1e6f, Math2D.Tau, 1e-6f));

        Assert.Equal("maxError", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetSegmentCount(1f, 1f, 0f)).ParamName);
        Assert.Equal("maxError", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetSegmentCount(1f, 1f, float.NaN)).ParamName);
        Assert.Equal("maxError", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetSegmentCount(1f, 1f, float.PositiveInfinity)).ParamName);
        Assert.Equal("radius", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetSegmentCount(-1f, 1f, 0.1f)).ParamName);
        Assert.Equal("sweepAngle", Assert.Throws<ArgumentException>(() => Tessellation2D.GetSegmentCount(1f, float.NaN, 0.1f)).ParamName);
    }

    // ---- Circles & ellipses ----

    [Fact]
    public void Circle_PointsOnCircle_CounterClockwise_WithinError()
    {
        var circle = new Circle2D(new Point2D(2f, -1f), 3f);
        const float maxError = 0.01f;
        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetCirclePointCount(circle, maxError)];

        Assert.True(Tessellation2D.TrySampleCircle(circle, maxError, points, out int written));
        Assert.Equal(points.Length, written);
        Assert.Equal(5f, points[0].X, Precision);   // starts at angle 0
        foreach (Point2D p in points)
        {
            Assert.Equal(3f, p.DistanceTo(circle.Center), Precision);
        }

        Assert.True(new PolygonView2D(points).SignedArea > 0f);
        Assert.True(MaxChordDeviation(points, closed: true, p => circle.Radius - p.DistanceTo(circle.Center)) <= maxError + Precision);
    }

    [Fact]
    public void Circle_ByCount_And_SmallBuffer()
    {
        var circle = new Circle2D(Point2D.Origin, 1f);
        Span<Point2D> points = stackalloc Point2D[4];

        Assert.True(Tessellation2D.TrySampleCircle(circle, 4, points, out int written));
        Assert.Equal(4, written);
        Assert.Equal(1f, points[1].Y, Precision);
        Assert.False(Tessellation2D.TrySampleCircle(circle, 5, points, out written));
        Assert.Equal(0, written);
        Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.TrySampleCircle(circle, 2, new Point2D[4], out _));
        Assert.Equal(3, Tessellation2D.GetCirclePointCount(new Circle2D(Point2D.Origin, 0f), 0.1f));
    }

    [Fact]
    public void Ellipse_PointsOnEllipse_WithinError()
    {
        var ellipse = Ellipse2D.FromAngle(new Point2D(1f, 1f), 5f, 1f, 0.4f);
        const float maxError = 0.02f;
        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetEllipsePointCount(ellipse, maxError)];

        Assert.True(Tessellation2D.TrySampleEllipse(ellipse, maxError, points, out int written));
        Assert.Equal(points.Length, written);
        foreach (Point2D p in points)
        {
            Vector2D local = ellipse.ToLocal(p);
            Assert.Equal(1f, local.X * local.X / 25f + local.Y * local.Y, 1e-3f);
        }

        Assert.True(new PolygonView2D(points).SignedArea > 0f);
        Assert.True(DenseCurveDistance(points, closed: true, t => ellipse.PointAtAngle(t * Math2D.Tau)) <= maxError + 1e-3f);
    }

    // ---- Arcs & capsules ----

    [Fact]
    public void Arc_EndpointsAndError()
    {
        var arc = new Arc2D(new Point2D(1f, 0f), 2f, 0.5f, -2.5f);
        const float maxError = 0.005f;
        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetArcPointCount(arc, maxError)];

        Assert.True(Tessellation2D.TrySampleArc(arc, maxError, points, out int written));
        Assert.Equal(points.Length, written);
        Assert.True(points[0].ApproximatelyEquals(arc.StartPoint, Precision));
        Assert.True(points[^1].ApproximatelyEquals(arc.EndPoint, Precision));
        Assert.True(DenseCurveDistance(points, closed: false, t => arc.PointAt(t)) <= maxError + 1e-4f);
        Assert.False(Tessellation2D.TrySampleArc(arc, maxError, new Point2D[1], out written));
        Assert.Equal(0, written);
    }

    [Fact]
    public void Capsule_OutlineOnBoundary_CounterClockwise()
    {
        var capsule = new Capsule2D(new Point2D(0f, 0f), new Point2D(4f, 3f), 1f);
        const float maxError = 0.01f;
        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetCapsulePointCount(capsule, maxError)];

        Assert.True(Tessellation2D.TrySampleCapsule(capsule, maxError, points, out int written));
        Assert.Equal(points.Length, written);
        Assert.Equal(0, written % 2);
        foreach (Point2D p in points)
        {
            Assert.Equal(1f, capsule.Segment.DistanceTo(p), Precision);
        }

        var polygon = new PolygonView2D(points);
        Assert.True(polygon.SignedArea > 0f);
        Assert.Equal(capsule.Area, polygon.Area, 0.05f);
        Assert.True(polygon.IsConvex);
    }

    // ---- Béziers & paths ----

    [Fact]
    public void Beziers_WithinError_AndEndpointsExact()
    {
        var cubic = new CubicBezier2D(Point2D.Origin, new Point2D(1f, 3f), new Point2D(4f, -3f), new Point2D(5f, 0f));
        var quad = new QuadraticBezier2D(Point2D.Origin, new Point2D(2f, 4f), new Point2D(4f, 0f));
        const float maxError = 0.01f;

        Span<Point2D> c = stackalloc Point2D[Tessellation2D.GetBezierPointCount(cubic, maxError)];
        Assert.True(Tessellation2D.TrySampleBezier(cubic, maxError, c, out int written));
        Assert.Equal(c.Length, written);
        Assert.Equal(cubic.P0, c[0]);
        Assert.Equal(cubic.P3, c[^1]);
        Assert.True(DenseCurveDistance(c, closed: false, t => cubic.PointAt(t)) <= maxError);

        Span<Point2D> q = stackalloc Point2D[Tessellation2D.GetBezierPointCount(quad, maxError)];
        Assert.True(Tessellation2D.TrySampleBezier(quad, maxError, q, out written));
        Assert.Equal(quad.P2, q[^1]);
        Assert.True(DenseCurveDistance(q, closed: false, t => quad.PointAt(t)) <= maxError);

        // A straight cubic needs a single segment.
        var straight = CubicBezier2D.FromLineSegment(new LineSegment2D(Point2D.Origin, new Point2D(10f, 0f)));
        Assert.Equal(2, Tessellation2D.GetBezierPointCount(straight, 0.001f));
    }

    [Fact]
    public void Path_JointsWrittenOnce()
    {
        var arc = new Arc2D(Point2D.Origin, 2f, 0f, Math2D.Tau);
        Span<Point2D> controls = stackalloc Point2D[arc.GetCubicBezierPointCount()];
        arc.TryWriteCubicBeziers(controls, out _);
        var path = new PathView2D(controls);
        const float maxError = 0.01f;

        int expected = 1;
        for (int i = 0; i < path.SegmentCount; i++)
        {
            expected += Tessellation2D.GetBezierPointCount(path.GetSegment(i), maxError) - 1;
        }

        Span<Point2D> points = stackalloc Point2D[Tessellation2D.GetPathPointCount(path, maxError)];
        Assert.Equal(expected, points.Length);
        Assert.True(Tessellation2D.TrySamplePath(path, maxError, points, out int written));
        Assert.Equal(expected, written);
        Assert.Equal(path.StartPoint, points[0]);
        Assert.Equal(path.EndPoint, points[^1]);
        foreach (Point2D p in points)
        {
            Assert.Equal(2f, p.DistanceTo(Point2D.Origin), 2e-3f);
        }
    }

    // ---- Generic curves ----

    [Fact]
    public void GenericSampling_UniformParameterAndUniformLength()
    {
        var curve = new CubicBezier2D(Point2D.Origin, new Point2D(0.2f, 3f), new Point2D(5f, 3f), new Point2D(5f, 0f));
        Span<Point2D> byT = stackalloc Point2D[11];
        Span<Point2D> byLength = stackalloc Point2D[11];

        Assert.True(Tessellation2D.TrySampleCurve(curve, 10, byT, out int written));
        Assert.Equal(11, written);
        Assert.True(byT[5].ApproximatelyEquals(curve.PointAt(0.5f)));

        Assert.True(Tessellation2D.TrySampleCurveByLength(curve, 10, byLength, out written));
        Assert.Equal(11, written);
        Assert.Equal(curve.P3, byLength[^1]);
        float step = curve.Length / 10f;
        for (int i = 1; i <= 10; i++)
        {
            Assert.Equal(step, byLength[i - 1].DistanceTo(byLength[i]), 0.02f);
        }

        Assert.False(Tessellation2D.TrySampleCurve(curve, 10, stackalloc Point2D[10], out written));
        Assert.Equal(0, written);
        Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.TrySampleCurve(curve, 0, new Point2D[4], out _));
    }

    // ---- Triangle fans ----

    [Fact]
    public void TriangleFan()
    {
        Span<int> indices = stackalloc int[Tessellation2D.GetTriangleFanIndexCount(5)];

        Assert.True(Tessellation2D.TryWriteTriangleFan(5, indices, out int written));
        Assert.Equal(9, written);
        Assert.Equal(new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 }, indices.ToArray());
        Assert.False(Tessellation2D.TryWriteTriangleFan(5, stackalloc int[8], out written));
        Assert.Equal(0, written);
        Assert.Equal("vertexCount", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetTriangleFanIndexCount(2)).ParamName);
    }

    // ---- Ear clipping ----

    [Fact]
    public void Triangulate_ConvexConcaveAndClockwise()
    {
        Point2D[] square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];
        AssertTriangulation(square, expectedTriangles: 2);

        Point2D[] l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];
        AssertTriangulation(l, expectedTriangles: 4);

        Point2D[] clockwise = (Point2D[])l.Clone();
        Array.Reverse(clockwise);
        AssertTriangulation(clockwise, expectedTriangles: 4);

        Point2D[] triangle = [new(0f, 0f), new(1f, 0f), new(0f, 1f)];
        AssertTriangulation(triangle, expectedTriangles: 1);
    }

    [Fact]
    public void Triangulate_RandomStarShapedPolygons()
    {
        var rng = new Random(31);
        for (int round = 0; round < 100; round++)
        {
            int n = 3 + rng.Next(40);
            var polygon = new Point2D[n];
            for (int i = 0; i < n; i++)
            {
                float angle = Math2D.Tau * i / n;
                float radius = 0.3f + (float)rng.NextDouble() * 2f;
                polygon[i] = new Point2D(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
            }

            AssertTriangulation(polygon, expectedTriangles: -1);
        }
    }

    [Fact]
    public void Triangulate_CollinearVerticesAreDropped()
    {
        Point2D[] withCollinear = [new(0f, 0f), new(1f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];
        int written = AssertTriangulation(withCollinear, expectedTriangles: -1);

        Assert.True(written <= Tessellation2D.GetTriangulationIndexCount(5));
    }

    [Fact]
    public void Triangulate_Failures()
    {
        Point2D[] bowtie = [new(0f, 0f), new(2f, 2f), new(2f, 0f), new(0f, 2f)];
        Span<int> indices = stackalloc int[6];
        Assert.False(Tessellation2D.TryTriangulate(bowtie, indices, out int written));
        Assert.Equal(0, written);

        Point2D[] flat = [new(0f, 0f), new(1f, 0f), new(2f, 0f)];
        Assert.False(Tessellation2D.TryTriangulate(flat, stackalloc int[3], out written));

        Point2D[] square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];
        Assert.False(Tessellation2D.TryTriangulate(square, stackalloc int[5], out written));
        Assert.Equal(0, written);

        Assert.Equal("polygon", Assert.Throws<ArgumentException>(() => Tessellation2D.TryTriangulate(new Point2D[2], new int[3], out _)).ParamName);
    }

    // Checks that the triangles are valid, counter-clockwise, and tile the polygon's area.
    private static int AssertTriangulation(Point2D[] polygon, int expectedTriangles)
    {
        var indices = new int[Tessellation2D.GetTriangulationIndexCount(polygon.Length)];
        Assert.True(Tessellation2D.TryTriangulate(polygon, indices, out int written));
        Assert.Equal(0, written % 3);
        if (expectedTriangles >= 0)
        {
            Assert.Equal(expectedTriangles * 3, written);
        }

        float area = 0f;
        for (int i = 0; i < written; i += 3)
        {
            var t = new Triangle2D(polygon[indices[i]], polygon[indices[i + 1]], polygon[indices[i + 2]]);
            Assert.True(t.SignedArea > 0f, "Triangles must be counter-clockwise");
            area += t.Area;
            Assert.True(new PolygonView2D(polygon).Contains(t.Centroid));
        }

        Assert.Equal(new PolygonView2D(polygon).Area, area, 1e-3f * MathF.Max(1f, area));
        return written;
    }

    // ---- Convex hull ----

    [Fact]
    public void Hull_OfSquareWithInteriorAndEdgePoints()
    {
        Point2D[] points = [new(1f, 1f), new(0f, 0f), new(2f, 2f), new(2f, 0f), new(0f, 2f), new(1f, 0f), new(0.5f, 1.5f), new(0f, 0f)];
        Span<Point2D> hull = stackalloc Point2D[Tessellation2D.GetMaxConvexHullCount(points.Length)];

        Assert.True(Tessellation2D.TryComputeConvexHull(points, hull, out int written));
        Assert.Equal(4, written);
        Assert.Equal(new Point2D(0f, 0f), hull[0]);
        Assert.Equal(new Point2D(2f, 0f), hull[1]);
        Assert.Equal(new Point2D(2f, 2f), hull[2]);
        Assert.Equal(new Point2D(0f, 2f), hull[3]);
        Assert.Equal(new Point2D(1f, 1f), points[0]);   // input untouched
    }

    [Fact]
    public void Hull_RandomPoints_IsConvexCcwAndContainsAll()
    {
        var rng = new Random(41);
        for (int round = 0; round < 100; round++)
        {
            int n = 1 + rng.Next(300);
            var points = new Point2D[n];
            for (int i = 0; i < n; i++)
            {
                points[i] = new Point2D((float)rng.NextDouble() * 10f - 5f, (float)rng.NextDouble() * 6f - 3f);
            }

            var hull = new Point2D[n];
            Assert.True(Tessellation2D.TryComputeConvexHull(points, hull, out int written));
            Assert.InRange(written, 1, n);

            foreach (Point2D h in hull.AsSpan(0, written))
            {
                Assert.Contains(h, points);
            }

            if (written >= 3)
            {
                var polygon = new PolygonView2D(hull.AsSpan(0, written));
                Assert.True(polygon.SignedArea > 0f);
                Assert.True(polygon.IsConvex);
                foreach (Point2D p in points)
                {
                    Assert.True(polygon.Contains(p));
                }
            }
        }
    }

    [Fact]
    public void Hull_DegenerateInputs()
    {
        Span<Point2D> hull = stackalloc Point2D[8];

        Assert.True(Tessellation2D.TryComputeConvexHull([], hull, out int written));
        Assert.Equal(0, written);

        Point2D p = new(3f, 4f);
        Assert.True(Tessellation2D.TryComputeConvexHull([p, p, p], hull, out written));
        Assert.Equal(1, written);
        Assert.Equal(p, hull[0]);

        Assert.True(Tessellation2D.TryComputeConvexHull([new(2f, 2f), new(0f, 0f), new(1f, 1f), new(3f, 3f)], hull, out written));
        Assert.Equal(2, written);
        Assert.Equal(new Point2D(0f, 0f), hull[0]);
        Assert.Equal(new Point2D(3f, 3f), hull[1]);

        Assert.False(Tessellation2D.TryComputeConvexHull([p, p, p], stackalloc Point2D[2], out written));
        Assert.Equal(0, written);
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Tessellation2D.TryComputeConvexHull([Point2D.Origin + Vector2D.Zero / 0f], new Point2D[1], out _)).ParamName);
        Assert.Equal("pointCount", Assert.Throws<ArgumentOutOfRangeException>(() => Tessellation2D.GetMaxConvexHullCount(-1)).ParamName);
    }

    // ---- Allocation ----

    [Fact]
    public void Tessellation_DoesNotAllocate()
    {
        Point2D[] cloud = new Point2D[64];
        for (int i = 0; i < cloud.Length; i++)
        {
            cloud[i] = new Point2D(MathF.Cos(i * 1.3f) * (1 + i % 5), MathF.Sin(i * 0.7f) * (2 + i % 3));
        }

        Point2D[] l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];
        var points = new Point2D[512];
        var indices = new int[64];

        float sink = RunAll(cloud, l, points, indices);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            sink += RunAll(cloud, l, points, indices);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunAll(Point2D[] cloud, Point2D[] l, Point2D[] points, int[] indices)
    {
        int total = 0;
        Tessellation2D.TrySampleCircle(new Circle2D(Point2D.Origin, 2f), 0.01f, points, out int w); total += w;
        Tessellation2D.TrySampleEllipse(new Ellipse2D(Point2D.Origin, 3f, 1f, Vector2D.UnitX), 0.01f, points, out w); total += w;
        Tessellation2D.TrySampleArc(new Arc2D(Point2D.Origin, 2f, 0f, 2f), 0.01f, points, out w); total += w;
        Tessellation2D.TrySampleCapsule(new Capsule2D(Point2D.Origin, new Point2D(3f, 0f), 1f), 0.01f, points, out w); total += w;
        var cubic = new CubicBezier2D(Point2D.Origin, new Point2D(1f, 3f), new Point2D(4f, -3f), new Point2D(5f, 0f));
        Tessellation2D.TrySampleBezier(cubic, 0.01f, points, out w); total += w;
        Tessellation2D.TrySampleCurveByLength(cubic, 16, points, out w); total += w;
        Span<Point2D> controls = [cubic.P0, cubic.P1, cubic.P2, cubic.P3];
        Tessellation2D.TrySamplePath(new PathView2D(controls), 0.01f, points, out w); total += w;
        Tessellation2D.TryWriteTriangleFan(8, indices, out w); total += w;
        Tessellation2D.TryTriangulate(l, indices, out w); total += w;
        Tessellation2D.TryComputeConvexHull(cloud, points, out w); total += w;
        return total + points[1].X;
    }

    // ---- Helpers ----

    // The largest distance from the true curve to the polyline, found by densely sampling the curve.
    private static float DenseCurveDistance(ReadOnlySpan<Point2D> polyline, bool closed, Func<float, Point2D> curve)
    {
        float worst = 0f;
        for (int k = 0; k <= 4000; k++)
        {
            Point2D c = curve(k / 4000f);
            float best = float.PositiveInfinity;
            int segments = closed ? polyline.Length : polyline.Length - 1;
            for (int i = 0; i < segments; i++)
            {
                var s = new LineSegment2D(polyline[i], polyline[(i + 1) % polyline.Length]);
                best = MathF.Min(best, s.DistanceTo(c));
            }

            worst = MathF.Max(worst, best);
        }

        return worst;
    }

    private static float MaxChordDeviation(ReadOnlySpan<Point2D> polygon, bool closed, Func<Point2D, float> depth)
    {
        float worst = 0f;
        int segments = closed ? polygon.Length : polygon.Length - 1;
        for (int i = 0; i < segments; i++)
        {
            Point2D mid = Point2D.Midpoint(polygon[i], polygon[(i + 1) % polygon.Length]);
            worst = MathF.Max(worst, depth(mid));
        }

        return worst;
    }
}

