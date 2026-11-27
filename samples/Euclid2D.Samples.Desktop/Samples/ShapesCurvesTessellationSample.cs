using Euclid2D.Core;
using Euclid2D.SkiaSharp;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Samples;

/// <summary>
/// Core shapes drawn with the SkiaSharp shape helpers, a cubic Bézier path with constant-speed
/// markers, and tessellation: a convex hull and an ear-clipping triangulation.
/// </summary>
internal sealed class ShapesCurvesTessellationSample : ISample
{
    public string Name => "08-shapes-curves-tessellation";
    public string Title => "Shapes, curves and tessellation";
    public string Caption => "Left: Core shapes. Middle: a Bézier path with markers at equal arc length (constant speed). Right: a convex hull and an ear-clipping triangulation.";
    public Point2D WorldMin => new Point2D(-9.5f, -5.5f);
    public Point2D WorldMax => new Point2D(14f, 6.5f);

    public void Draw(SampleContext ctx)
    {
        DrawShapes(ctx);
        DrawPath(ctx);
        DrawTessellation(ctx);
    }

    private static void DrawShapes(SampleContext ctx)
    {
        ctx.Shape(new Rectangle2D(new Point2D(-9f, 2.5f), new Point2D(-6f, 5f)), Palette.Blue);
        ctx.Label("Rectangle2D", new Point2D(-7.5f, 5f), Palette.Blue, 0f, 8f, SKTextAlign.Center, small: true);

        ctx.Shape(OrientedRectangle2D.FromAngle(new Point2D(-3.5f, 3.7f), new Vector2D(1.6f, 0.8f), 0.5f), Palette.Purple);
        ctx.Label("OrientedRectangle2D", new Point2D(-3.5f, 5.3f), Palette.Purple, 0f, 4f, SKTextAlign.Center, small: true);

        ctx.Shape(new Circle2D(new Point2D(-7.5f, -0.5f), 1.4f), Palette.Teal);
        ctx.Label("Circle2D", new Point2D(-7.5f, 0.9f), Palette.Teal, 0f, 6f, SKTextAlign.Center, small: true);

        ctx.Shape(Ellipse2D.FromAngle(new Point2D(-3.5f, -0.5f), 2f, 0.9f, -0.4f), Palette.Orange);
        ctx.Label("Ellipse2D", new Point2D(-3.5f, 1f), Palette.Orange, 0f, 6f, SKTextAlign.Center, small: true);

        var triangle = new Triangle2D(new Point2D(-9f, -4.8f), new Point2D(-6f, -4.8f), new Point2D(-7.2f, -2.5f));
        ctx.WorldPath(b => SkiaPaths.AddTriangle(b, triangle), Palette.Red, Palette.Red);
        ctx.Label("Triangle2D", new Point2D(-7.5f, -4.8f), Palette.Red, 0f, -16f, SKTextAlign.Center, small: true);

        ctx.Shape(new Capsule2D(new Point2D(-4.8f, -3.9f), new Point2D(-2.2f, -3.1f), 0.6f), Palette.Green);
        ctx.Label("Capsule2D", new Point2D(-3.5f, -4.9f), Palette.Green, 0f, -6f, SKTextAlign.Center, small: true);
    }

    private static void DrawPath(SampleContext ctx)
    {
        // Two cubic segments sharing a joint: the 3n + 1 layout read by PathView2D.
        Point2D[] controls =
        [
            new(0f, -4f), new(-1f, 0f), new(3f, -1f), new(3f, 1.5f),
            new(3f, 4f), new(6f, 5f), new(5.5f, 0.5f),
        ];
        var path = new PathView2D(controls);

        // Control polygon, then the exact curve.
        ctx.Polyline(controls, closed: false, Palette.Muted, 1f);
        ctx.WorldPath(b => SkiaPaths.AddPath(b, new PathView2D(controls), close: false), null, Palette.Blue, 3f);

        // Markers at equal arc length, with the tangent direction at each.
        Span<Point2D> markers = stackalloc Point2D[13];
        Tessellation2D.TrySampleCurveByLength(path, markers.Length - 1, markers, out int written);
        float length = path.Length;
        for (int i = 0; i < written; i++)
        {
            float t = path.ParameterAtLength(length * i / (written - 1));
            ctx.Vector(markers[i], path.TangentAt(t) * 0.6f, Palette.Purple, width: 1.5f);
            ctx.Point(markers[i], Palette.Purple, radius: 3.5f);
        }

        ctx.Label("PathView2D: equal arc-length markers", new Point2D(2.8f, -4.6f), Palette.Blue, 0f, 0f, SKTextAlign.Center, small: true);
    }

    private static void DrawTessellation(SampleContext ctx)
    {
        // Convex hull of a deterministic point cloud.
        Span<Point2D> cloud = stackalloc Point2D[40];
        for (int i = 0; i < cloud.Length; i++)
        {
            float a = i * 2.39996f;   // golden angle
            float r = 0.4f + 1.8f * MathF.Sqrt((i + 0.5f) / cloud.Length) * (1f + 0.25f * MathF.Sin(3f * a));
            cloud[i] = new Point2D(10.5f + r * MathF.Cos(a), 3.3f + r * 0.9f * MathF.Sin(a));
        }

        Span<Point2D> hull = stackalloc Point2D[Tessellation2D.GetMaxConvexHullCount(cloud.Length)];
        Tessellation2D.TryComputeConvexHull(cloud, hull, out int hullCount);
        ctx.FillPolygon(Palette.Teal.WithAlpha(30), hull[..hullCount].ToArray());
        ctx.Polyline(hull[..hullCount], closed: true, Palette.Teal, 2.5f);
        foreach (Point2D p in cloud)
        {
            ctx.Point(p, Palette.Ink, radius: 2.5f);
        }

        ctx.Label("Convex hull (" + hullCount + " of " + cloud.Length + ")", new Point2D(10.5f, 6f), Palette.Teal, 0f, 0f, SKTextAlign.Center, small: true);

        // Ear-clipping triangulation of a concave polygon, drawn as a wireframe.
        Point2D[] polygon =
        [
            new(8f, -5f), new(13.5f, -5f), new(13.5f, -1f), new(12f, -2.5f),
            new(10.8f, -0.5f), new(9.5f, -2.8f), new(8f, -1f),
        ];
        int[] indices = new int[Tessellation2D.GetTriangulationIndexCount(polygon.Length)];
        Tessellation2D.TryTriangulate(polygon, indices, out int indexCount);
        ctx.WorldPath(b => SkiaPaths.AddTriangles(b, polygon, indices.AsSpan(0, indexCount)), Palette.Orange, Palette.Orange, 1.2f);
        ctx.Polyline(polygon, closed: true, Palette.Ink, 2.5f);
        ctx.Label("Ear clipping (" + indexCount / 3 + " triangles)", new Point2D(10.75f, -5f), Palette.Orange, 0f, -16f, SKTextAlign.Center, small: true);
    }
}
