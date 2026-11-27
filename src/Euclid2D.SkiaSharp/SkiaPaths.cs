using System.Runtime.CompilerServices;
using Euclid2D.Core;
using SkiaSharp;

namespace Euclid2D.SkiaSharp;

/// <summary>
/// Appends Euclid2D Core shapes, curves, and paths to a caller-owned <see cref="SKPathBuilder"/>,
/// in y-up world coordinates, for fills, clip paths, hit testing, and drawing with
/// <see cref="SkiaDraw.DrawWorldPath"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Coordinates.</b> Points are added unchanged (no y-flip), so the built path is in world
/// coordinates and is drawn inside a <see cref="SkiaWorldScope"/> (Option A in
/// <c>docs/UNITY7-AND-SKIASHARP-INTEGRATION.md</c>). Angles are converted from radians to
/// SkiaSharp's degrees without changing sign.
/// </para>
/// <para>
/// <b>Winding.</b> Closed outlines are added counter-clockwise in the y-up world (positive
/// signed area), the Euclid2D convention. SkiaSharp names directions for a y-down canvas, so this
/// is the direction it calls <see cref="SKPathDirection.Clockwise"/>. Direction matters only when
/// combining contours (for example, holes under the nonzero fill rule).
/// </para>
/// <para>
/// <b>Allocation.</b> SkiaSharp 4 builds paths with <see cref="SKPathBuilder"/> (the mutating
/// <see cref="SKPath"/> methods are obsolete). These methods only append to the builder and
/// allocate nothing; producing the <see cref="SKPath"/> (<c>Detach</c> or <c>Snapshot</c>) creates
/// a new path object, so build static geometry once and reuse the path every frame.
/// </para>
/// </remarks>
public static class SkiaPaths
{
    // Cubic Bézier handle length for a quarter circle of radius 1.
    private const float QuarterCircleHandle = 0.55228475f;

    /// <summary>Appends a line segment as an open contour.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="segment">The segment, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="segment"/> is not valid.</exception>
    public static void AddLineSegment(SKPathBuilder builder, in LineSegment2D segment)
    {
        ValidateBuilder(builder);
        if (!segment.IsValid)
        {
            ThrowInvalid(nameof(segment));
        }

        builder.MoveTo(segment.Start.ToSKPoint());
        builder.LineTo(segment.End.ToSKPoint());
    }

    /// <summary>
    /// Appends a polyline or polygon through <paramref name="points"/> (for example,
    /// <see cref="Tessellation2D"/> output) without copying the points.
    /// </summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="points">The vertices, in world coordinates. At least 2, all finite. The winding is kept as given.</param>
    /// <param name="close"><see langword="true"/> to close the contour (a polygon).</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="points"/> has fewer than 2 points or a non-finite point.</exception>
    public static void AddPolygon(SKPathBuilder builder, ReadOnlySpan<Point2D> points, bool close)
    {
        ValidateBuilder(builder);
        if (points.Length < 2)
        {
            ThrowTooFewPoints(points.Length);
        }

        foreach (Point2D p in points)
        {
            if (!p.IsValid)
            {
                ThrowInvalid(nameof(points));
            }
        }

        builder.AddPoly(points.AsSKPoints(), close);
    }

    /// <summary>Appends a polygon as a closed contour, keeping its vertex order.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="polygon">The polygon, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="polygon"/> is not valid.</exception>
    public static void AddPolygon(SKPathBuilder builder, PolygonView2D polygon)
    {
        ValidateBuilder(builder);
        if (!polygon.IsValid)
        {
            ThrowInvalid(nameof(polygon));
        }

        builder.AddPoly(polygon.Vertices.AsSKPoints(), true);
    }

    /// <summary>Appends a triangle as a closed contour, counter-clockwise (y-up) whatever its vertex order.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="triangle">The triangle, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="triangle"/> is not valid.</exception>
    public static void AddTriangle(SKPathBuilder builder, in Triangle2D triangle)
    {
        ValidateBuilder(builder);
        if (!triangle.IsValid)
        {
            ThrowInvalid(nameof(triangle));
        }

        Triangle2D t = triangle.ToCounterClockwise();
        builder.MoveTo(t.A.ToSKPoint());
        builder.LineTo(t.B.ToSKPoint());
        builder.LineTo(t.C.ToSKPoint());
        builder.Close();
    }

    /// <summary>
    /// Appends each triangle of an indexed triangle list (for example, the output of
    /// <see cref="Tessellation2D.TryTriangulate"/> or <see cref="Tessellation2D.TryWriteTriangleFan"/>)
    /// as its own closed contour, in index order.
    /// </summary>
    /// <remarks>Stroke the result to draw a wireframe of the triangulation.</remarks>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="vertices">The vertex buffer, in world coordinates. Every referenced vertex must be finite.</param>
    /// <param name="indices">Vertex indices, three per triangle. The length must be a multiple of 3.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The index count is not a multiple of 3, or a referenced vertex is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An index is outside <paramref name="vertices"/>.</exception>
    public static void AddTriangles(SKPathBuilder builder, ReadOnlySpan<Point2D> vertices, ReadOnlySpan<int> indices)
    {
        ValidateBuilder(builder);
        if (indices.Length % 3 != 0)
        {
            ThrowIndexCount(indices.Length);
        }

        foreach (int index in indices)
        {
            if ((uint)index >= (uint)vertices.Length)
            {
                ThrowIndex(index, vertices.Length);
            }

            if (!vertices[index].IsValid)
            {
                ThrowInvalid(nameof(vertices));
            }
        }

        for (int i = 0; i < indices.Length; i += 3)
        {
            builder.MoveTo(vertices[indices[i]].ToSKPoint());
            builder.LineTo(vertices[indices[i + 1]].ToSKPoint());
            builder.LineTo(vertices[indices[i + 2]].ToSKPoint());
            builder.Close();
        }
    }

    /// <summary>Appends an axis-aligned rectangle as a closed contour, counter-clockwise (y-up) from <see cref="Rectangle2D.Min"/>.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="rectangle">The rectangle, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rectangle"/> is not valid.</exception>
    public static void AddRectangle(SKPathBuilder builder, in Rectangle2D rectangle)
    {
        ValidateBuilder(builder);
        if (!rectangle.IsValid)
        {
            ThrowInvalid(nameof(rectangle));
        }

        Span<Point2D> corners = stackalloc Point2D[4];
        rectangle.GetCorners(corners);
        builder.AddPoly(((ReadOnlySpan<Point2D>)corners).AsSKPoints(), true);
    }

    /// <summary>Appends an oriented rectangle as a closed contour, counter-clockwise (y-up).</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="rectangle">The rectangle, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rectangle"/> is not valid.</exception>
    public static void AddOrientedRectangle(SKPathBuilder builder, in OrientedRectangle2D rectangle)
    {
        ValidateBuilder(builder);
        if (!rectangle.IsValid)
        {
            ThrowInvalid(nameof(rectangle));
        }

        Span<Point2D> corners = stackalloc Point2D[4];
        rectangle.GetCorners(corners);
        builder.AddPoly(((ReadOnlySpan<Point2D>)corners).AsSKPoints(), true);
    }

    /// <summary>Appends a circle as a closed contour, counter-clockwise (y-up).</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="circle">The circle, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="circle"/> is not valid.</exception>
    public static void AddCircle(SKPathBuilder builder, Circle2D circle)
    {
        ValidateBuilder(builder);
        if (!circle.IsValid)
        {
            ThrowInvalid(nameof(circle));
        }

        // SkiaSharp's "clockwise" assumes y-down; in the y-up world it runs counter-clockwise.
        builder.AddCircle(circle.Center.X, circle.Center.Y, circle.Radius, SKPathDirection.Clockwise);
    }

    /// <summary>
    /// Appends an ellipse as a closed contour of four cubic Béziers, counter-clockwise (y-up),
    /// starting at the end of its <see cref="Ellipse2D.AxisX"/>.
    /// </summary>
    /// <remarks>
    /// The standard quarter-circle cubic approximation, mapped through the ellipse's axes, so
    /// rotation is exact; the radial error is below 2.7e-4 of the larger radius.
    /// </remarks>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="ellipse">The ellipse, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="ellipse"/> is not valid.</exception>
    public static void AddEllipse(SKPathBuilder builder, in Ellipse2D ellipse)
    {
        ValidateBuilder(builder);
        if (!ellipse.IsValid)
        {
            ThrowInvalid(nameof(ellipse));
        }

        Point2D c = ellipse.Center;
        Vector2D u = ellipse.AxisX * ellipse.RadiusX;
        Vector2D v = ellipse.AxisY * ellipse.RadiusY;
        const float k = QuarterCircleHandle;

        builder.MoveTo(Map(c, u, v, 1f, 0f));
        builder.CubicTo(Map(c, u, v, 1f, k), Map(c, u, v, k, 1f), Map(c, u, v, 0f, 1f));
        builder.CubicTo(Map(c, u, v, -k, 1f), Map(c, u, v, -1f, k), Map(c, u, v, -1f, 0f));
        builder.CubicTo(Map(c, u, v, -1f, -k), Map(c, u, v, -k, -1f), Map(c, u, v, 0f, -1f));
        builder.CubicTo(Map(c, u, v, k, -1f), Map(c, u, v, 1f, -k), Map(c, u, v, 1f, 0f));
        builder.Close();
    }

    /// <summary>
    /// Appends a capsule outline as a closed contour, counter-clockwise (y-up): the half circle
    /// around <see cref="Capsule2D.PointB"/>, then the half circle around <see cref="Capsule2D.PointA"/>,
    /// joined by the straight sides.
    /// </summary>
    /// <remarks>A capsule with coincident end points is added as a circle; a zero radius adds its core segment as a closed (flat) contour.</remarks>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="capsule">The capsule, in world coordinates. Must be valid.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="capsule"/> is not valid.</exception>
    public static void AddCapsule(SKPathBuilder builder, in Capsule2D capsule)
    {
        ValidateBuilder(builder);
        if (!capsule.IsValid)
        {
            ThrowInvalid(nameof(capsule));
        }

        Vector2D axis = capsule.PointB - capsule.PointA;
        if (axis.IsNearlyZero)
        {
            builder.AddCircle(capsule.PointA.X, capsule.PointA.Y, capsule.Radius, SKPathDirection.Clockwise);
            return;
        }

        if (capsule.Radius == 0f)
        {
            builder.MoveTo(capsule.PointA.ToSKPoint());
            builder.LineTo(capsule.PointB.ToSKPoint());
            builder.Close();
            return;
        }

        float r = capsule.Radius;
        float angle = Math2D.RadiansToDegrees(axis.Angle);
        builder.ArcTo(new SKRect(capsule.PointB.X - r, capsule.PointB.Y - r, capsule.PointB.X + r, capsule.PointB.Y + r), angle - 90f, 180f, true);
        builder.ArcTo(new SKRect(capsule.PointA.X - r, capsule.PointA.Y - r, capsule.PointA.X + r, capsule.PointA.Y + r), angle + 90f, 180f, false);
        builder.Close();
    }

    /// <summary>
    /// Appends a circular arc as cubic Béziers (one per quarter turn), from its start angle through
    /// its signed sweep. Sweeps of more than a full turn are kept exactly.
    /// </summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="arc">The arc, in world coordinates. Must be valid.</param>
    /// <param name="startContour"><see langword="true"/> to start a new contour at the arc's start; <see langword="false"/> to connect from the builder's current point with a line.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="arc"/> is not valid.</exception>
    public static void AddArc(SKPathBuilder builder, in Arc2D arc, bool startContour = true)
    {
        ValidateBuilder(builder);
        if (!arc.IsValid)
        {
            ThrowInvalid(nameof(arc));
        }

        Point2D start = arc.StartPoint;
        if (startContour)
        {
            builder.MoveTo(start.ToSKPoint());
        }
        else
        {
            builder.LineTo(start.ToSKPoint());
        }

        int segments = arc.GetCubicBezierPointCount() / 3;
        float step = arc.SweepAngle / segments;
        float handle = 4f / 3f * MathF.Tan(step / 4f) * arc.Radius;
        for (int i = 0; i < segments; i++)
        {
            float a0 = arc.StartAngle + i * step;
            float a1 = a0 + step;
            (float sin0, float cos0) = MathF.SinCos(a0);
            (float sin1, float cos1) = MathF.SinCos(a1);
            var end = new SKPoint(arc.Center.X + arc.Radius * cos1, arc.Center.Y + arc.Radius * sin1);
            builder.CubicTo(
                new SKPoint(arc.Center.X + arc.Radius * cos0 - handle * sin0, arc.Center.Y + arc.Radius * sin0 + handle * cos0),
                new SKPoint(end.X + handle * sin1, end.Y - handle * cos1),
                end);
        }
    }

    /// <summary>Appends a quadratic Bézier curve.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="curve">The curve, in world coordinates. Must be valid.</param>
    /// <param name="startContour"><see langword="true"/> to start a new contour at <c>P0</c>; <see langword="false"/> to connect from the builder's current point with a line.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="curve"/> is not valid.</exception>
    public static void AddQuadraticBezier(SKPathBuilder builder, in QuadraticBezier2D curve, bool startContour = true)
    {
        ValidateBuilder(builder);
        if (!curve.IsValid)
        {
            ThrowInvalid(nameof(curve));
        }

        StartOrConnect(builder, curve.P0, startContour);
        builder.QuadTo(curve.P1.ToSKPoint(), curve.P2.ToSKPoint());
    }

    /// <summary>Appends a cubic Bézier curve.</summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="curve">The curve, in world coordinates. Must be valid.</param>
    /// <param name="startContour"><see langword="true"/> to start a new contour at <c>P0</c>; <see langword="false"/> to connect from the builder's current point with a line.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="curve"/> is not valid.</exception>
    public static void AddCubicBezier(SKPathBuilder builder, in CubicBezier2D curve, bool startContour = true)
    {
        ValidateBuilder(builder);
        if (!curve.IsValid)
        {
            ThrowInvalid(nameof(curve));
        }

        StartOrConnect(builder, curve.P0, startContour);
        builder.CubicTo(curve.P1.ToSKPoint(), curve.P2.ToSKPoint(), curve.P3.ToSKPoint());
    }

    /// <summary>
    /// Appends a piecewise cubic Bézier path exactly (one <c>CubicTo</c> per segment), as one contour.
    /// </summary>
    /// <param name="builder">The caller-owned path builder.</param>
    /// <param name="path">The path, in world coordinates. Must be valid.</param>
    /// <param name="close"><see langword="true"/> to close the contour (for fills, or when <see cref="PathView2D.IsClosed"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is not valid.</exception>
    public static void AddPath(SKPathBuilder builder, PathView2D path, bool close)
    {
        ValidateBuilder(builder);
        if (!path.IsValid)
        {
            ThrowInvalid(nameof(path));
        }

        ReadOnlySpan<Point2D> p = path.ControlPoints;
        builder.MoveTo(p[0].ToSKPoint());
        for (int i = 1; i + 2 < p.Length; i += 3)
        {
            builder.CubicTo(p[i].ToSKPoint(), p[i + 1].ToSKPoint(), p[i + 2].ToSKPoint());
        }

        if (close)
        {
            builder.Close();
        }
    }

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SKPoint Map(Point2D center, Vector2D u, Vector2D v, float a, float b) =>
        new(center.X + u.X * a + v.X * b, center.Y + u.Y * a + v.Y * b);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void StartOrConnect(SKPathBuilder builder, Point2D start, bool startContour)
    {
        if (startContour)
        {
            builder.MoveTo(start.ToSKPoint());
        }
        else
        {
            builder.LineTo(start.ToSKPoint());
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateBuilder(SKPathBuilder builder)
    {
        if (builder is null)
        {
            ThrowNull();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNull() => throw new ArgumentNullException("builder");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalid(string paramName) =>
        throw new ArgumentException("Value is not valid (see its IsValid property).", paramName);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowTooFewPoints(int count) =>
        throw new ArgumentException($"At least 2 points are required, but {count} were given.", "points");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowIndexCount(int count) =>
        throw new ArgumentException($"The index count must be a multiple of 3, but was {count}.", "indices");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowIndex(int index, int count) =>
        throw new ArgumentOutOfRangeException("indices", index, $"Index must be in [0, {count}).");
}
