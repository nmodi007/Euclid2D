using Euclid2D.Core;
using Euclid2D.Samples.Desktop.Animations;
using SkiaSharp;

namespace Euclid2D.Samples.Desktop.Demos;

/// <summary>
/// A drifting point cloud with its live convex hull (monotone chain) and an ear-clipping
/// triangulation of the star-shaped polygon through all points, recomputed every frame into
/// buffers allocated once.
/// </summary>
internal sealed class HullDemo : AnimatedScene
{
    private const int Count = 28;

    private static readonly string[] Labels = CreateLabels();
    private static readonly Rectangle2D Wide = new(new Point2D(-6.5f, -4.6f), new Point2D(6.5f, 4.6f));
    private static readonly Rectangle2D Near = new(new Point2D(-5f, -3.6f), new Point2D(5f, 3.6f));
    private static readonly Clip ZoomIn = new(1f, 2.5f);
    private static readonly Clip ZoomOut = new(5.5f, 2f);

    private readonly Point2D[] _points = new Point2D[Count];
    private readonly Point2D[] _hull = new Point2D[Tessellation2D.GetMaxConvexHullCount(Count)];
    private readonly Point2D[] _polygon = new Point2D[Count];
    private readonly float[] _angles = new float[Count];
    private readonly int[] _order = new int[Count];
    private readonly int[] _indices = new int[Tessellation2D.GetTriangulationIndexCount(Count)];

    public override string Id => "hull";
    public override string Title => "Convex hull and ear-clipping triangulation, live";
    public override string Caption => "28 drifting points. Teal: monotone-chain convex hull. Orange: the star polygon through every point (sorted by angle), ear-clipped into triangles each frame.";
    public override float Duration => 8f;

    public override Rectangle2D CameraBounds(float t) =>
        Interpolate.Rectangle(Wide, Near, ZoomIn.Progress(t) - ZoomOut.Progress(t));

    private void Update(float t)
    {
        for (int i = 0; i < Count; i++)
        {
            float a = i * 2.39996f + (0.12f + 0.05f * (i % 5)) * t * (i % 2 == 0 ? 1f : -1f);
            float r = 0.9f + 2.6f * MathF.Sqrt((i + 0.5f) / Count);
            _points[i] = new Point2D(
                1.35f * r * MathF.Cos(a) + 0.45f * MathF.Sin(1.3f * t + i),
                r * MathF.Sin(a) + 0.35f * MathF.Cos(0.9f * t + 2f * i));
        }
    }

    public override void Draw(SampleContext ctx, float t)
    {
        Update(t);

        // Convex hull.
        Tessellation2D.TryComputeConvexHull(_points, _hull, out int hullCount);
        Euclid2D.SkiaSharp.SkiaPaths.AddPolygon(ctx.BeginPath(), _hull.AsSpan(0, hullCount), close: true);
        ctx.DrawBuiltPath(Palette.Teal, Palette.Teal, 3f);

        // Star-shaped polygon: every point, sorted by angle around the centroid.
        float cx = 0f, cy = 0f;
        foreach (Point2D p in _points)
        {
            cx += p.X;
            cy += p.Y;
        }

        var centroid = new Point2D(cx / Count, cy / Count);
        for (int i = 0; i < Count; i++)
        {
            _order[i] = i;
            _angles[i] = (_points[i] - centroid).Angle;
        }

        Array.Sort(_angles, _order);
        for (int i = 0; i < Count; i++)
        {
            _polygon[i] = _points[_order[i]];
        }

        int triangles = 0;
        if (Tessellation2D.TryTriangulate(_polygon, _indices, out int written))
        {
            triangles = written / 3;
            Euclid2D.SkiaSharp.SkiaPaths.AddTriangles(ctx.BeginPath(), _polygon, _indices.AsSpan(0, written));
            ctx.DrawBuiltPath(Palette.Orange, Palette.Orange, 1f);
        }

        ctx.Polyline(_polygon, closed: true, Palette.Ink, 1.8f);
        ctx.Point(centroid, Palette.Purple, "centroid", 8f, -14f, radius: 4f);

        // Points: hull vertices larger, every point labeled with its index.
        for (int i = 0; i < hullCount; i++)
        {
            ctx.Point(_hull[i], Palette.Teal, radius: 7f);
        }

        for (int i = 0; i < Count; i++)
        {
            ctx.Point(_points[i], Palette.Ink, Labels[i], 6f, 5f, radius: 3f);
        }

        Point2D corner = ctx.Viewport.VisibleMin;
        ctx.Label(
            "hull: " + hullCount + " of " + Count + " points    mesh: " + triangles + " triangles",
            corner, Palette.Ink, 16f, 16f);
    }

    private static string[] CreateLabels()
    {
        var labels = new string[Count];
        for (int i = 0; i < Count; i++)
        {
            labels[i] = i.ToString(Format.Culture);
        }

        return labels;
    }
}
