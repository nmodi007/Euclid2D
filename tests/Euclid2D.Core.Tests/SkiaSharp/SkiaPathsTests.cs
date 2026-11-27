using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Paths built with <see cref="SkiaPaths"/>: they are in y-up world coordinates (no flip), closed
/// outlines run counter-clockwise in the y-up world, and fills cover exactly the Core shape.
/// </summary>
public class SkiaPathsTests
{
    private static SKPath Build(Action<SKPathBuilder> add)
    {
        using var builder = new SKPathBuilder();
        add(builder);
        return builder.Detach();
    }

    // Signed area of the path's points taken as a polygon (shoelace); positive = counter-clockwise in y-up.
    private static float SignedArea(SKPath path)
    {
        SKPoint[] p = path.Points;
        float twice = 0f;
        for (int i = 0; i < p.Length; i++)
        {
            SKPoint a = p[i], b = p[(i + 1) % p.Length];
            twice += a.X * b.Y - b.X * a.Y;
        }

        return 0.5f * twice;
    }

    // ---- Polygons ----

    [Fact]
    public void AddPolygon_KeepsPointsAndWinding()
    {
        Point2D[] square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];

        using SKPath closed = Build(b => SkiaPaths.AddPolygon(b, square, close: true));
        Assert.Equal(4, closed.PointCount);
        Assert.Equal(new SKPoint(2f, 2f), closed.Points[2]);
        Assert.True(closed.Contains(1f, 1f));
        Assert.Equal(4f, SignedArea(closed), 1e-4f);

        using SKPath view = Build(b => SkiaPaths.AddPolygon(b, new PolygonView2D(square)));
        Assert.Equal(closed.Points, view.Points);

        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Build(b => SkiaPaths.AddPolygon(b, [Point2D.Origin], true))).ParamName);
        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("points", Assert.Throws<ArgumentException>(() => Build(b => SkiaPaths.AddPolygon(b, [Point2D.Origin, bad], true))).ParamName);
        Assert.Equal("builder", Assert.Throws<ArgumentNullException>(() => SkiaPaths.AddPolygon(null!, square, true)).ParamName);
    }

    [Fact]
    public void AddTriangle_IsCounterClockwiseForEitherWinding()
    {
        var clockwise = new Triangle2D(new Point2D(0f, 0f), new Point2D(0f, 2f), new Point2D(2f, 0f));

        using SKPath path = Build(b => SkiaPaths.AddTriangle(b, clockwise));

        Assert.True(SignedArea(path) > 0f);
        Assert.True(path.Contains(0.5f, 0.5f));
        Assert.False(path.Contains(1.5f, 1.5f));
    }

    [Fact]
    public void AddTriangles_FromTessellation()
    {
        Point2D[] l = [new(0f, 0f), new(3f, 0f), new(3f, 1f), new(1f, 1f), new(1f, 3f), new(0f, 3f)];
        var indices = new int[Tessellation2D.GetTriangulationIndexCount(l.Length)];
        Assert.True(Tessellation2D.TryTriangulate(l, indices, out int written));

        using SKPath path = Build(b => SkiaPaths.AddTriangles(b, l, indices.AsSpan(0, written)));

        Assert.Equal(3 * (written / 3), path.PointCount);
        Assert.True(path.Contains(0.5f, 2.5f));
        Assert.True(path.Contains(2.5f, 0.5f));
        Assert.False(path.Contains(2f, 2f));   // the notch

        Assert.Equal("indices", Assert.Throws<ArgumentException>(() => Build(b => SkiaPaths.AddTriangles(b, l, [0, 1]))).ParamName);
        Assert.Equal("indices", Assert.Throws<ArgumentOutOfRangeException>(() => Build(b => SkiaPaths.AddTriangles(b, l, [0, 1, 9]))).ParamName);
    }

    // ---- Rectangles & round shapes ----

    [Fact]
    public void AddRectangle_And_OrientedRectangle()
    {
        var rect = new Rectangle2D(new Point2D(-1f, 2f), new Point2D(3f, 4f));
        using SKPath r = Build(b => SkiaPaths.AddRectangle(b, rect));
        Assert.Equal(new SKRect(-1f, 2f, 3f, 4f), r.Bounds);
        Assert.Equal(8f, SignedArea(r), 1e-4f);

        var diamond = OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 1f), MathF.PI / 4f);
        using SKPath d = Build(b => SkiaPaths.AddOrientedRectangle(b, diamond));
        Assert.True(d.Contains(1.3f, 0f));
        Assert.False(d.Contains(0.9f, 0.9f));
        Assert.Equal(4f, SignedArea(d), 1e-3f);
    }

    [Fact]
    public void AddCircle_And_Ellipse_MatchCoreContainment()
    {
        var circle = new Circle2D(new Point2D(1f, -1f), 2f);
        var ellipse = Ellipse2D.FromAngle(new Point2D(-1f, 1f), 3f, 1f, 0.7f);

        using SKPath c = Build(b => SkiaPaths.AddCircle(b, circle));
        using SKPath e = Build(b => SkiaPaths.AddEllipse(b, ellipse));

        var rng = new Random(3);
        for (int i = 0; i < 400; i++)
        {
            var p = new Point2D((float)rng.NextDouble() * 8f - 4f, (float)rng.NextDouble() * 8f - 4f);

            // Skip points within the curve approximation error of the boundary.
            if (MathF.Abs(p.DistanceTo(circle.Center) - circle.Radius) > 0.01f)
            {
                Assert.Equal(circle.Contains(p), c.Contains(p.X, p.Y));
            }

            if (!NearEllipseBoundary(ellipse, p))
            {
                Assert.Equal(ellipse.Contains(p), e.Contains(p.X, p.Y));
            }
        }

        Assert.True(SignedArea(e) > 0f);   // counter-clockwise in the y-up world
    }

    private static bool NearEllipseBoundary(in Ellipse2D ellipse, Point2D p)
    {
        Vector2D local = ellipse.ToLocal(p);
        float value = local.X * local.X / (ellipse.RadiusX * ellipse.RadiusX) + local.Y * local.Y / (ellipse.RadiusY * ellipse.RadiusY);
        return MathF.Abs(value - 1f) < 0.02f;
    }

    [Fact]
    public void AddCapsule_CoversTheCapsule()
    {
        var capsule = new Capsule2D(new Point2D(-2f, -1f), new Point2D(2f, 1f), 0.75f);
        using SKPath path = Build(b => SkiaPaths.AddCapsule(b, capsule));

        var rng = new Random(5);
        for (int i = 0; i < 400; i++)
        {
            var p = new Point2D((float)rng.NextDouble() * 7f - 3.5f, (float)rng.NextDouble() * 5f - 2.5f);
            if (MathF.Abs(capsule.Segment.DistanceTo(p) - capsule.Radius) > 0.01f)
            {
                Assert.Equal(capsule.Contains(p), path.Contains(p.X, p.Y));
            }
        }

        using SKPath dot = Build(b => SkiaPaths.AddCapsule(b, new Capsule2D(Point2D.Origin, Point2D.Origin, 1f)));
        Assert.True(dot.Contains(0.9f, 0f));
        using SKPath flat = Build(b => SkiaPaths.AddCapsule(b, new Capsule2D(Point2D.Origin, new Point2D(2f, 0f), 0f)));
        Assert.Equal(new SKRect(0f, 0f, 2f, 0f), flat.Bounds);
    }

    // ---- Curves ----

    [Fact]
    public void AddArc_FollowsTheArc_IncludingMultipleTurns()
    {
        var arc = new Arc2D(new Point2D(1f, 1f), 2f, 0.3f, -4f);
        using SKPath path = Build(b => SkiaPaths.AddArc(b, arc));

        SKPoint[] points = path.Points;
        Assert.Equal(arc.StartPoint.X, points[0].X, 1e-4f);
        Assert.Equal(arc.EndPoint.Y, points[^1].Y, 1e-4f);
        Assert.True(path.TightBounds.ToRectangle2D().ApproximatelyEquals(arc.Bounds, 0.02f));   // Bounds would include control points

        // Multi-turn arcs keep every turn as Béziers (one per quarter).
        using SKPath turns = Build(b => SkiaPaths.AddArc(b, new Arc2D(Point2D.Origin, 1f, 0f, 3f * MathF.Tau)));
        Assert.Equal(1 + 3 * 12, turns.PointCount);
    }

    [Fact]
    public void AddArc_Connected_DrawsLineFromCurrentPoint()
    {
        using SKPath path = Build(b =>
        {
            b.MoveTo(-5f, 0f);
            SkiaPaths.AddArc(b, new Arc2D(Point2D.Origin, 1f, 0f, MathF.PI), startContour: false);
        });

        Assert.Equal(new SKPoint(-5f, 0f), path.Points[0]);
        Assert.Equal(new SKPoint(1f, 0f), path.Points[1]);
    }

    [Fact]
    public void AddBeziers_And_PathView_AreExact()
    {
        var quad = new QuadraticBezier2D(Point2D.Origin, new Point2D(1f, 2f), new Point2D(2f, 0f));
        var cubic = new CubicBezier2D(Point2D.Origin, new Point2D(1f, 3f), new Point2D(3f, -3f), new Point2D(4f, 0f));

        using SKPath q = Build(b => SkiaPaths.AddQuadraticBezier(b, quad));
        Assert.Equal(new[] { new SKPoint(0f, 0f), new SKPoint(1f, 2f), new SKPoint(2f, 0f) }, q.Points);

        using SKPath c = Build(b => SkiaPaths.AddCubicBezier(b, cubic));
        Assert.Equal(4, c.PointCount);
        Assert.Equal(new SKPoint(3f, -3f), c.Points[2]);

        Point2D[] controls = [cubic.P0, cubic.P1, cubic.P2, cubic.P3, new(5f, 3f), new(7f, 3f), new(8f, 0f)];
        using SKPath p = Build(b => SkiaPaths.AddPath(b, new PathView2D(controls), close: false));
        Assert.Equal(controls.Length, p.PointCount);
        Assert.Equal(new SKPoint(8f, 0f), p.Points[^1]);
        Assert.True(p.Bounds.ToRectangle2D().Contains(new PathView2D(controls).Bounds));

        using SKPath segment = Build(b => SkiaPaths.AddLineSegment(b, new LineSegment2D(Point2D.Origin, new Point2D(3f, 4f))));
        Assert.Equal(2, segment.PointCount);

        CubicBezier2D overflowed = cubic.Transform(Matrix2D.CreateScale(float.MaxValue));
        Assert.False(overflowed.IsValid);
        Assert.Equal("curve", Assert.Throws<ArgumentException>(() => Build(b => SkiaPaths.AddCubicBezier(b, overflowed))).ParamName);
    }

    // ---- Allocation ----

    [Fact]
    public void AddMethods_DoNotAllocate()
    {
        Point2D[] square = [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(0f, 2f)];
        int[] indices = [0, 1, 2, 0, 2, 3];
        Point2D[] controls = [Point2D.Origin, new(1f, 3f), new(3f, -3f), new(4f, 0f)];
        using var builder = new SKPathBuilder();

        // Warm up, including Reset, which SkiaSharp initializes lazily on first use.
        AddAll(builder, square, indices, controls);
        builder.Reset();
        AddAll(builder, square, indices, controls);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            builder.Reset();
            AddAll(builder, square, indices, controls);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
    }

    private static void AddAll(SKPathBuilder builder, Point2D[] square, int[] indices, Point2D[] controls)
    {
        SkiaPaths.AddLineSegment(builder, new LineSegment2D(Point2D.Origin, new Point2D(1f, 1f)));
        SkiaPaths.AddPolygon(builder, square, true);
        SkiaPaths.AddPolygon(builder, new PolygonView2D(square));
        SkiaPaths.AddTriangle(builder, new Triangle2D(Point2D.Origin, new Point2D(1f, 0f), new Point2D(0f, 1f)));
        SkiaPaths.AddTriangles(builder, square, indices);
        SkiaPaths.AddRectangle(builder, new Rectangle2D(0f, 0f, 1f, 1f));
        SkiaPaths.AddOrientedRectangle(builder, OrientedRectangle2D.FromAngle(Point2D.Origin, new Vector2D(1f, 2f), 0.4f));
        SkiaPaths.AddCircle(builder, new Circle2D(Point2D.Origin, 1f));
        SkiaPaths.AddEllipse(builder, new Ellipse2D(Point2D.Origin, 2f, 1f, Vector2D.UnitX));
        SkiaPaths.AddCapsule(builder, new Capsule2D(Point2D.Origin, new Point2D(2f, 1f), 0.5f));
        SkiaPaths.AddArc(builder, new Arc2D(Point2D.Origin, 1f, 0f, 2f));
        SkiaPaths.AddQuadraticBezier(builder, new QuadraticBezier2D(Point2D.Origin, new Point2D(1f, 1f), new Point2D(2f, 0f)));
        SkiaPaths.AddCubicBezier(builder, new CubicBezier2D(controls[0], controls[1], controls[2], controls[3]));
        SkiaPaths.AddPath(builder, new PathView2D(controls), close: true);
    }
}
