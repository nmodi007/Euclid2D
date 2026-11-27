using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// Allocation-free conversion of shapes and curves into points and triangles for rendering:
/// curve and outline sampling, triangle fans, ear-clipping triangulation, and convex hulls.
/// </summary>
/// <remarks>
/// <para>
/// <b>Buffers.</b> Every variable-size output follows the span convention of
/// <c>docs/ARCHITECTURE.md</c> §5.3: a <c>Get…Count</c> method returns the number of items
/// (exact for sampling, an upper bound for the hull), and a <c>Try…</c> method writes into a
/// caller-supplied span, returning <see langword="false"/> with <c>written = 0</c> if the span is
/// too small. Allocate once with the count and reuse the buffer every frame.
/// </para>
/// <para>
/// <b>Accuracy.</b> Sampling by <c>maxError</c> chooses the fewest evenly spaced samples whose
/// polyline stays within <c>maxError</c> (in length units) of the true outline: arcs use the
/// sagitta bound <c>r · (1 − cos(θ/2)) ≤ maxError</c>, and Béziers the bound
/// <c>max|B″| / (8n²) ≤ maxError</c>. Counts are capped at <see cref="MaxSegmentCount"/> per curve.
/// </para>
/// <para>
/// <b>Conventions.</b> Closed outlines are written counter-clockwise (y-up) without repeating
/// the first point, ready for <see cref="PolygonView2D"/> and <see cref="TryWriteTriangleFan"/>.
/// Open curves include both end points. Triangles are emitted counter-clockwise.
/// </para>
/// </remarks>
public static class Tessellation2D
{
    /// <summary>The maximum number of segments any single curve or outline is sampled into (65,536).</summary>
    public const int MaxSegmentCount = 1 << 16;

    // ---- Segment counts ----

    /// <summary>
    /// Returns the number of equal chords needed to approximate a circular arc of the given radius
    /// and sweep within <paramref name="maxError"/>.
    /// </summary>
    /// <param name="radius">The arc radius. Must be finite and non-negative.</param>
    /// <param name="sweepAngle">The swept angle in radians; its sign is ignored. Must be finite.</param>
    /// <param name="maxError">The maximum distance between the chords and the arc (sagitta). Must be finite and positive.</param>
    /// <returns>At least 1, at most <see cref="MaxSegmentCount"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="radius"/> or <paramref name="sweepAngle"/> is not finite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> is negative, or <paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetSegmentCount(float radius, float sweepAngle, float maxError)
    {
        Math2D.ValidateFinite(radius, nameof(radius));
        if (radius < 0f)
        {
            ThrowNegative(radius, nameof(radius));
        }

        Math2D.ValidateFinite(sweepAngle, nameof(sweepAngle));
        ValidateMaxError(maxError);
        return SegmentCountUnchecked(radius, MathF.Abs(sweepAngle), maxError);
    }

    private static int SegmentCountUnchecked(float radius, float sweep, float maxError)
    {
        if (sweep == 0f)
        {
            return 1;
        }

        // Largest step whose sagitta is within maxError; at most a half turn per chord.
        float step = maxError >= radius ? Math2D.Pi : MathF.Min(Math2D.Pi, 2f * MathF.Acos(1f - maxError / radius));
        if (!(step > 0f))
        {
            return MaxSegmentCount;
        }

        return ClampCount(MathF.Ceiling(sweep / step - 1e-4f));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampCount(float count) =>
        !(count >= 1f) ? 1 : count >= MaxSegmentCount ? MaxSegmentCount : (int)count;

    // ---- Circles & ellipses ----

    /// <summary>Returns the number of points <see cref="TrySampleCircle(Circle2D, float, Span{Point2D}, out int)"/> writes: at least 3.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="maxError">The maximum distance between the polygon and the circle. Must be finite and positive.</param>
    /// <returns>The exact number of points.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetCirclePointCount(Circle2D circle, float maxError)
    {
        ValidateMaxError(maxError);
        return Math.Max(3, SegmentCountUnchecked(circle.Radius, Math2D.Tau, maxError));
    }

    /// <summary>
    /// Writes a regular polygon inscribed in <paramref name="circle"/>, counter-clockwise from
    /// angle 0 (+x), with as few vertices as keep it within <paramref name="maxError"/> of the circle.
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="maxError">The maximum distance between the polygon and the circle. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetCirclePointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleCircle(Circle2D circle, float maxError, Span<Point2D> destination, out int written) =>
        TrySampleCircle(circle, GetCirclePointCount(circle, maxError), destination, out written);

    /// <summary>
    /// Writes a regular polygon with <paramref name="pointCount"/> vertices inscribed in
    /// <paramref name="circle"/>, counter-clockwise from angle 0 (+x).
    /// </summary>
    /// <param name="circle">The circle.</param>
    /// <param name="pointCount">The number of vertices. Must be at least 3.</param>
    /// <param name="destination">The buffer; must hold <paramref name="pointCount"/> points.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pointCount"/> is less than 3.</exception>
    public static bool TrySampleCircle(Circle2D circle, int pointCount, Span<Point2D> destination, out int written)
    {
        ValidateClosedCount(pointCount);
        if (destination.Length < pointCount)
        {
            written = 0;
            return false;
        }

        float step = Math2D.Tau / pointCount;
        for (int i = 0; i < pointCount; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * step);
            destination[i] = Point2D.CreateUnchecked(circle.Center.X + circle.Radius * cos, circle.Center.Y + circle.Radius * sin);
        }

        written = pointCount;
        return true;
    }

    /// <summary>Returns the number of points <see cref="TrySampleEllipse(in Ellipse2D, float, Span{Point2D}, out int)"/> writes: at least 3.</summary>
    /// <remarks>Uses the larger radius, which bounds the chord error of evenly spaced parametric samples.</remarks>
    /// <param name="ellipse">The ellipse.</param>
    /// <param name="maxError">The maximum distance between the polygon and the ellipse. Must be finite and positive.</param>
    /// <returns>The exact number of points.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetEllipsePointCount(in Ellipse2D ellipse, float maxError)
    {
        ValidateMaxError(maxError);
        return Math.Max(3, SegmentCountUnchecked(MathF.Max(ellipse.RadiusX, ellipse.RadiusY), Math2D.Tau, maxError));
    }

    /// <summary>
    /// Writes a polygon inscribed in <paramref name="ellipse"/> at evenly spaced parametric angles,
    /// counter-clockwise from the end of <see cref="Ellipse2D.AxisX"/>, within
    /// <paramref name="maxError"/> of the ellipse.
    /// </summary>
    /// <param name="ellipse">The ellipse.</param>
    /// <param name="maxError">The maximum distance between the polygon and the ellipse. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetEllipsePointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleEllipse(in Ellipse2D ellipse, float maxError, Span<Point2D> destination, out int written) =>
        TrySampleEllipse(ellipse, GetEllipsePointCount(ellipse, maxError), destination, out written);

    /// <summary>
    /// Writes <paramref name="pointCount"/> points of <paramref name="ellipse"/> at evenly spaced
    /// parametric angles, counter-clockwise from the end of <see cref="Ellipse2D.AxisX"/>.
    /// </summary>
    /// <param name="ellipse">The ellipse.</param>
    /// <param name="pointCount">The number of vertices. Must be at least 3.</param>
    /// <param name="destination">The buffer; must hold <paramref name="pointCount"/> points.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pointCount"/> is less than 3.</exception>
    public static bool TrySampleEllipse(in Ellipse2D ellipse, int pointCount, Span<Point2D> destination, out int written)
    {
        ValidateClosedCount(pointCount);
        if (destination.Length < pointCount)
        {
            written = 0;
            return false;
        }

        Vector2D axisX = ellipse.AxisX * ellipse.RadiusX;
        Vector2D axisY = ellipse.AxisY * ellipse.RadiusY;
        float step = Math2D.Tau / pointCount;
        for (int i = 0; i < pointCount; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * step);
            destination[i] = ellipse.Center + axisX * cos + axisY * sin;
        }

        written = pointCount;
        return true;
    }

    // ---- Arcs & capsules ----

    /// <summary>Returns the number of points <see cref="TrySampleArc"/> writes: segments + 1 (both end points included).</summary>
    /// <param name="arc">The arc.</param>
    /// <param name="maxError">The maximum distance between the polyline and the arc. Must be finite and positive.</param>
    /// <returns>The exact number of points, at least 2.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetArcPointCount(in Arc2D arc, float maxError)
    {
        ValidateMaxError(maxError);
        return SegmentCountUnchecked(arc.Radius, MathF.Abs(arc.SweepAngle), maxError) + 1;
    }

    /// <summary>
    /// Writes an open polyline along <paramref name="arc"/>, from its start to its end, within
    /// <paramref name="maxError"/> of the arc.
    /// </summary>
    /// <param name="arc">The arc.</param>
    /// <param name="maxError">The maximum distance between the polyline and the arc. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetArcPointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleArc(in Arc2D arc, float maxError, Span<Point2D> destination, out int written)
    {
        int count = GetArcPointCount(arc, maxError);
        if (destination.Length < count)
        {
            written = 0;
            return false;
        }

        float step = arc.SweepAngle / (count - 1);
        for (int i = 0; i < count; i++)
        {
            (float sin, float cos) = MathF.SinCos(arc.StartAngle + i * step);
            destination[i] = Point2D.CreateUnchecked(arc.Center.X + arc.Radius * cos, arc.Center.Y + arc.Radius * sin);
        }

        written = count;
        return true;
    }

    /// <summary>Returns the number of points <see cref="TrySampleCapsule"/> writes: two half circles of equal resolution.</summary>
    /// <param name="capsule">The capsule.</param>
    /// <param name="maxError">The maximum distance between the outline and the capsule. Must be finite and positive.</param>
    /// <returns>The exact number of points, at least 4.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetCapsulePointCount(in Capsule2D capsule, float maxError)
    {
        ValidateMaxError(maxError);
        return 2 * (SegmentCountUnchecked(capsule.Radius, Math2D.Pi, maxError) + 1);
    }

    /// <summary>
    /// Writes the closed outline of <paramref name="capsule"/>, counter-clockwise: the half circle
    /// around <see cref="Capsule2D.PointB"/>, then the half circle around
    /// <see cref="Capsule2D.PointA"/>; the straight sides join them.
    /// </summary>
    /// <remarks>A capsule with coincident end points is outlined as a circle (along +x); a zero radius gives repeated end points.</remarks>
    /// <param name="capsule">The capsule.</param>
    /// <param name="maxError">The maximum distance between the outline and the capsule. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetCapsulePointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleCapsule(in Capsule2D capsule, float maxError, Span<Point2D> destination, out int written)
    {
        int count = GetCapsulePointCount(capsule, maxError);
        if (destination.Length < count)
        {
            written = 0;
            return false;
        }

        int half = count / 2;
        Vector2D axis = (capsule.PointB - capsule.PointA).NormalizeSafe();
        float angle = axis.IsNearlyZero ? 0f : axis.Angle;
        float step = Math2D.Pi / (half - 1);

        for (int i = 0; i < half; i++)
        {
            (float sin, float cos) = MathF.SinCos(angle - Math2D.HalfPi + i * step);
            destination[i] = Point2D.CreateUnchecked(capsule.PointB.X + capsule.Radius * cos, capsule.PointB.Y + capsule.Radius * sin);
            (sin, cos) = MathF.SinCos(angle + Math2D.HalfPi + i * step);
            destination[half + i] = Point2D.CreateUnchecked(capsule.PointA.X + capsule.Radius * cos, capsule.PointA.Y + capsule.Radius * sin);
        }

        written = count;
        return true;
    }

    // ---- Béziers & paths ----

    /// <summary>Returns the number of points <see cref="TrySampleBezier(in QuadraticBezier2D, float, Span{Point2D}, out int)"/> writes (segments + 1).</summary>
    /// <param name="curve">The curve.</param>
    /// <param name="maxError">The maximum distance between the polyline and the curve. Must be finite and positive.</param>
    /// <returns>The exact number of points, at least 2.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetBezierPointCount(in QuadraticBezier2D curve, float maxError)
    {
        ValidateMaxError(maxError);
        return BezierSegments(2f * (curve.P0 - curve.P1 + (curve.P2 - curve.P1)).Magnitude, maxError) + 1;
    }

    /// <summary>Returns the number of points <see cref="TrySampleBezier(in CubicBezier2D, float, Span{Point2D}, out int)"/> writes (segments + 1).</summary>
    /// <param name="curve">The curve.</param>
    /// <param name="maxError">The maximum distance between the polyline and the curve. Must be finite and positive.</param>
    /// <returns>The exact number of points, at least 2.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetBezierPointCount(in CubicBezier2D curve, float maxError)
    {
        ValidateMaxError(maxError);
        return CubicSegments(curve, maxError) + 1;
    }

    /// <summary>
    /// Writes an open polyline along <paramref name="curve"/> at evenly spaced parameters, within
    /// <paramref name="maxError"/> of the curve; both end points are included.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <param name="maxError">The maximum distance between the polyline and the curve. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetBezierPointCount(in QuadraticBezier2D, float)"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleBezier(in QuadraticBezier2D curve, float maxError, Span<Point2D> destination, out int written) =>
        TrySampleCurve(curve, GetBezierPointCount(curve, maxError) - 1, destination, out written);

    /// <summary>
    /// Writes an open polyline along <paramref name="curve"/> at evenly spaced parameters, within
    /// <paramref name="maxError"/> of the curve; both end points are included.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <param name="maxError">The maximum distance between the polyline and the curve. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetBezierPointCount(in CubicBezier2D, float)"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySampleBezier(in CubicBezier2D curve, float maxError, Span<Point2D> destination, out int written) =>
        TrySampleCurve(curve, GetBezierPointCount(curve, maxError) - 1, destination, out written);

    /// <summary>
    /// Returns the number of points <see cref="TrySamplePath"/> writes: each segment sampled to
    /// <paramref name="maxError"/>, with shared joints written once.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="maxError">The maximum distance between the polyline and the path. Must be finite and positive.</param>
    /// <returns>The exact number of points.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static int GetPathPointCount(PathView2D path, float maxError)
    {
        ValidateMaxError(maxError);
        long count = 1;
        for (int i = 0; i < path.SegmentCount; i++)
        {
            count += CubicSegments(path.GetSegment(i), maxError);
        }

        return (int)Math.Min(count, int.MaxValue);
    }

    /// <summary>
    /// Writes an open polyline along <paramref name="path"/>: every segment sampled within
    /// <paramref name="maxError"/>, joints written once. A closed path's last point repeats its first.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="maxError">The maximum distance between the polyline and the path. Must be finite and positive.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetPathPointCount"/>.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxError"/> is not positive and finite.</exception>
    public static bool TrySamplePath(PathView2D path, float maxError, Span<Point2D> destination, out int written)
    {
        int count = GetPathPointCount(path, maxError);
        if (destination.Length < count)
        {
            written = 0;
            return false;
        }

        int index = 0;
        destination[index++] = path.StartPoint;
        for (int s = 0; s < path.SegmentCount; s++)
        {
            CubicBezier2D segment = path.GetSegment(s);
            int n = CubicSegments(segment, maxError);
            for (int i = 1; i <= n; i++)
            {
                destination[index++] = i == n ? segment.P3 : segment.PointAt(i / (float)n);
            }
        }

        written = index;
        return true;
    }

    // ---- Generic curves ----

    /// <summary>
    /// Writes <paramref name="segmentCount"/> + 1 points of any curve at evenly spaced parameters
    /// <c>t = i / segmentCount</c>, including both end points.
    /// </summary>
    /// <typeparam name="T">The curve type; consumed without boxing.</typeparam>
    /// <param name="curve">The curve.</param>
    /// <param name="segmentCount">The number of segments. Must be at least 1.</param>
    /// <param name="destination">The buffer; must hold <paramref name="segmentCount"/> + 1 points.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="segmentCount"/> is less than 1.</exception>
    public static bool TrySampleCurve<T>(in T curve, int segmentCount, Span<Point2D> destination, out int written)
        where T : ICurve2D, allows ref struct
    {
        ValidateOpenCount(segmentCount);
        if (destination.Length <= segmentCount)
        {
            written = 0;
            return false;
        }

        destination[0] = curve.StartPoint;
        for (int i = 1; i < segmentCount; i++)
        {
            destination[i] = curve.PointAt(i / (float)segmentCount);
        }

        destination[segmentCount] = curve.EndPoint;
        written = segmentCount + 1;
        return true;
    }

    /// <summary>
    /// Writes <paramref name="segmentCount"/> + 1 points of any curve spaced at equal arc length,
    /// including both end points. Useful for dashes, markers, and evenly spaced particles.
    /// </summary>
    /// <remarks>Costs one arc-length inversion per point (see <see cref="ICurve2D.ParameterAtLength"/>).</remarks>
    /// <typeparam name="T">The curve type; consumed without boxing.</typeparam>
    /// <param name="curve">The curve.</param>
    /// <param name="segmentCount">The number of equal-length segments. Must be at least 1.</param>
    /// <param name="destination">The buffer; must hold <paramref name="segmentCount"/> + 1 points.</param>
    /// <param name="written">The number of points written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the points were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="segmentCount"/> is less than 1.</exception>
    public static bool TrySampleCurveByLength<T>(in T curve, int segmentCount, Span<Point2D> destination, out int written)
        where T : ICurve2D, allows ref struct
    {
        ValidateOpenCount(segmentCount);
        if (destination.Length <= segmentCount)
        {
            written = 0;
            return false;
        }

        float length = curve.Length;
        destination[0] = curve.StartPoint;
        for (int i = 1; i < segmentCount; i++)
        {
            destination[i] = curve.PointAtLength(length * i / segmentCount);
        }

        destination[segmentCount] = curve.EndPoint;
        written = segmentCount + 1;
        return true;
    }

    // ---- Triangles ----

    /// <summary>Returns the number of indices a triangle fan over <paramref name="vertexCount"/> vertices needs: <c>3 · (vertexCount − 2)</c>.</summary>
    /// <param name="vertexCount">The number of outline vertices. Must be at least 3.</param>
    /// <returns>The exact number of indices.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is less than 3.</exception>
    public static int GetTriangleFanIndexCount(int vertexCount)
    {
        ValidateClosedCount(vertexCount, nameof(vertexCount));
        return 3 * (vertexCount - 2);
    }

    /// <summary>
    /// Writes the triangle-fan indices <c>(0, i, i + 1)</c> for <c>i = 1 … vertexCount − 2</c>,
    /// which triangulate a convex outline. For a counter-clockwise outline the triangles are
    /// counter-clockwise.
    /// </summary>
    /// <param name="vertexCount">The number of outline vertices. Must be at least 3.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetTriangleFanIndexCount"/>.</param>
    /// <param name="written">The number of indices written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the indices were written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is less than 3.</exception>
    public static bool TryWriteTriangleFan(int vertexCount, Span<int> destination, out int written)
    {
        int count = GetTriangleFanIndexCount(vertexCount);
        if (destination.Length < count)
        {
            written = 0;
            return false;
        }

        for (int i = 1; i < vertexCount - 1; i++)
        {
            int k = 3 * (i - 1);
            destination[k] = 0;
            destination[k + 1] = i;
            destination[k + 2] = i + 1;
        }

        written = count;
        return true;
    }

    /// <summary>Returns the maximum number of indices <see cref="TryTriangulate"/> writes: <c>3 · (vertexCount − 2)</c>.</summary>
    /// <param name="vertexCount">The number of polygon vertices. Must be at least 3.</param>
    /// <returns>The buffer length to allocate.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is less than 3.</exception>
    public static int GetTriangulationIndexCount(int vertexCount) => GetTriangleFanIndexCount(vertexCount);

    /// <summary>
    /// Triangulates a simple polygon (convex or concave, either winding) by ear clipping, writing
    /// counter-clockwise triangles as vertex indices into <paramref name="indices"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A polygon with <c>n</c> vertices yields <c>n − 2</c> triangles; vertices that are collinear
    /// with their neighbors are dropped without a triangle, so <paramref name="written"/> can be
    /// smaller than <see cref="GetTriangulationIndexCount"/>. Runs in O(n²) for typical inputs.
    /// </para>
    /// <para>
    /// No extra memory is used: the remaining-vertex list lives in the unused tail of
    /// <paramref name="indices"/>, which therefore must hold the full
    /// <see cref="GetTriangulationIndexCount"/> entries. Entries after <paramref name="written"/>
    /// are unspecified.
    /// </para>
    /// </remarks>
    /// <param name="polygon">The polygon's vertices in order, without repeating the first. At least 3, all finite.</param>
    /// <param name="indices">The buffer; size it with <see cref="GetTriangulationIndexCount"/>.</param>
    /// <param name="written">The number of indices written (a multiple of 3), or 0 on failure.</param>
    /// <returns>
    /// <see langword="true"/> on success; <see langword="false"/> if <paramref name="indices"/> is too
    /// small, the polygon has zero area, or it is not simple (self-intersecting).
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="polygon"/> has fewer than 3 vertices or a non-finite vertex.</exception>
    public static bool TryTriangulate(ReadOnlySpan<Point2D> polygon, Span<int> indices, out int written)
    {
        int n = polygon.Length;
        if (n < 3)
        {
            ThrowTooFewVertices(n);
        }

        foreach (Point2D p in polygon)
        {
            Math2D.ValidateFinite(p, nameof(polygon));
        }

        written = 0;
        int total = 3 * (n - 2);
        if (indices.Length < total)
        {
            return false;
        }

        float signedArea = PolygonView2D.CreateUnchecked(polygon).SignedArea;
        if (signedArea == 0f || !float.IsFinite(signedArea))
        {
            return false;
        }

        float orientation = signedArea > 0f ? 1f : -1f;

        // The ring of remaining vertex indices occupies indices[total − m .. total).
        int m = n;
        for (int j = 0; j < n; j++)
        {
            indices[total - n + j] = j;
        }

        int position = 0;
        while (m > 3)
        {
            int ringStart = total - m;
            bool clipped = false;

            for (int attempt = 0; attempt < m && !clipped; attempt++)
            {
                int iPrev = indices[ringStart + (position + m - 1) % m];
                int iCurr = indices[ringStart + position];
                int iNext = indices[ringStart + (position + 1) % m];
                Point2D a = polygon[iPrev], b = polygon[iCurr], c = polygon[iNext];

                if (IsEar(polygon, indices.Slice(ringStart, m), a, b, c, iPrev, iCurr, iNext, orientation))
                {
                    RemoveFromRing(indices, ringStart, position);
                    m--;
                    WriteTriangle(indices, written, iPrev, iCurr, iNext, orientation);
                    written += 3;
                    position = position == 0 ? 0 : (position - 1) % m;
                    clipped = true;
                }
                else
                {
                    position = (position + 1) % m;
                }
            }

            if (clipped)
            {
                continue;
            }

            // No ear: drop a collinear vertex if there is one, otherwise the polygon is not simple.
            if (!RemoveCollinear(polygon, indices, ref m, total, ref position))
            {
                written = 0;
                return false;
            }
        }

        // The last three ring entries overlap the final triangle's slots, so read them first.
        int r0 = indices[total - 3], r1 = indices[total - 2], r2 = indices[total - 1];
        if (!IsCollinear(polygon[r0], polygon[r1], polygon[r2]))
        {
            WriteTriangle(indices, written, r0, r1, r2, orientation);
            written += 3;
        }

        return true;
    }

    private static bool IsEar(
        ReadOnlySpan<Point2D> polygon, ReadOnlySpan<int> ring, Point2D a, Point2D b, Point2D c,
        int iPrev, int iCurr, int iNext, float orientation)
    {
        float cross = Vector2D.Cross(b - a, c - b) * orientation;
        float scale = (b - a).Magnitude * (c - b).Magnitude;
        if (!(cross > Math2D.DefaultTolerance * scale))
        {
            return false;   // reflex or collinear
        }

        // No other remaining vertex may lie inside or on the candidate triangle.
        foreach (int k in ring)
        {
            if (k == iPrev || k == iCurr || k == iNext)
            {
                continue;
            }

            Point2D p = polygon[k];
            if (p.Equals(a) || p.Equals(b) || p.Equals(c))
            {
                continue;
            }

            if (Vector2D.Cross(b - a, p - a) * orientation >= 0f
                && Vector2D.Cross(c - b, p - b) * orientation >= 0f
                && Vector2D.Cross(a - c, p - c) * orientation >= 0f)
            {
                return false;
            }
        }

        return true;
    }

    // Removes ring entry 'position' by shifting the entries before it one slot toward the end, so
    // the ring stays packed against the end of the buffer (and away from the written triangles).
    private static void RemoveFromRing(Span<int> indices, int ringStart, int position)
    {
        for (int i = ringStart + position; i > ringStart; i--)
        {
            indices[i] = indices[i - 1];
        }
    }

    private static bool RemoveCollinear(ReadOnlySpan<Point2D> polygon, Span<int> indices, ref int m, int total, ref int position)
    {
        int ringStart = total - m;
        for (int p = 0; p < m; p++)
        {
            Point2D a = polygon[indices[ringStart + (p + m - 1) % m]];
            Point2D b = polygon[indices[ringStart + p]];
            Point2D c = polygon[indices[ringStart + (p + 1) % m]];
            if (IsCollinear(a, b, c))
            {
                RemoveFromRing(indices, ringStart, p);
                m--;
                position = p == 0 ? 0 : (p - 1) % m;
                return true;
            }
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsCollinear(Point2D a, Point2D b, Point2D c) =>
        MathF.Abs(Vector2D.Cross(b - a, c - b)) <= Math2D.DefaultTolerance * (b - a).Magnitude * (c - b).Magnitude;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteTriangle(Span<int> indices, int at, int i0, int i1, int i2, float orientation)
    {
        indices[at] = i0;
        indices[at + 1] = orientation > 0f ? i1 : i2;
        indices[at + 2] = orientation > 0f ? i2 : i1;
    }

    // ---- Convex hull ----

    /// <summary>Returns the maximum number of points <see cref="TryComputeConvexHull"/> writes: <paramref name="pointCount"/>.</summary>
    /// <param name="pointCount">The number of input points. Must be non-negative.</param>
    /// <returns>The buffer length to allocate.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pointCount"/> is negative.</exception>
    public static int GetMaxConvexHullCount(int pointCount)
    {
        if (pointCount < 0)
        {
            ThrowNegative(pointCount, nameof(pointCount));
        }

        return pointCount;
    }

    /// <summary>
    /// Computes the convex hull of <paramref name="points"/> with Andrew's monotone chain
    /// algorithm (O(n log n)), writing its vertices counter-clockwise starting from the
    /// lowest-leftmost point.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Collinear points on the hull's edges and duplicate points are excluded. Degenerate inputs
    /// give degenerate hulls: one distinct point gives 1 vertex, collinear points give the 2 end
    /// points.
    /// </para>
    /// <para>
    /// No extra memory is used: the input is copied into <paramref name="destination"/> and sorted
    /// there, and the hull is built in place, so the buffer must hold all
    /// <see cref="GetMaxConvexHullCount"/> points. Entries after <paramref name="written"/> are
    /// unspecified. The input is not modified.
    /// </para>
    /// </remarks>
    /// <param name="points">The input points, in any order. Every point must be finite.</param>
    /// <param name="destination">The buffer; size it with <see cref="GetMaxConvexHullCount"/>.</param>
    /// <param name="written">The number of hull vertices written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the hull was written.</returns>
    /// <exception cref="ArgumentException">A point is not finite.</exception>
    public static bool TryComputeConvexHull(ReadOnlySpan<Point2D> points, Span<Point2D> destination, out int written)
    {
        int n = points.Length;
        foreach (Point2D p in points)
        {
            Math2D.ValidateFinite(p, nameof(points));
        }

        written = 0;
        if (destination.Length < n)
        {
            return false;
        }

        if (n == 0)
        {
            return true;
        }

        Span<Point2D> d = destination[..n];
        points.CopyTo(d);
        HeapSort(d, ascending: true);

        // Lower chain. The array is kept as [hull stack | discarded | unprocessed]: a popped point
        // joins the discarded region, and a pushed point swaps places with the first discarded one,
        // so no point is lost.
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            Point2D p = d[i];
            while (k >= 2 && Turn(d[k - 2], d[k - 1], p) <= 0f)
            {
                k--;
            }

            d[i] = d[k];
            d[k++] = p;
        }

        // Upper chain, from the rightmost point back toward the leftmost, through the points not on
        // the lower chain (sorted in reverse so the scan runs right to left).
        int lowerCount = k;
        HeapSort(d[lowerCount..], ascending: false);
        for (int j = lowerCount; j < n; j++)
        {
            Point2D p = d[j];
            while (k > lowerCount && Turn(d[k - 2], d[k - 1], p) <= 0f)
            {
                k--;
            }

            d[j] = d[k];
            d[k++] = p;
        }

        // Close the loop at the leftmost point (d[0]), which is not pushed again.
        while (k > lowerCount && Turn(d[k - 2], d[k - 1], d[0]) <= 0f)
        {
            k--;
        }

        // Collapse coincident end points (all input points identical).
        if (k >= 2 && d[k - 1].Equals(d[0]))
        {
            k--;
        }

        written = k;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Turn(Point2D a, Point2D b, Point2D c) => Vector2D.Cross(b - a, c - a);

    // In-place heapsort by (x, y): O(n log n), no recursion, and no allocation (the BCL span sort
    // boxes a custom comparer).
    private static void HeapSort(Span<Point2D> items, bool ascending)
    {
        int sign = ascending ? 1 : -1;
        int n = items.Length;
        for (int i = n / 2 - 1; i >= 0; i--)
        {
            SiftDown(items, i, n, sign);
        }

        for (int end = n - 1; end > 0; end--)
        {
            (items[0], items[end]) = (items[end], items[0]);
            SiftDown(items, 0, end, sign);
        }
    }

    private static void SiftDown(Span<Point2D> items, int root, int count, int sign)
    {
        while (true)
        {
            int child = 2 * root + 1;
            if (child >= count)
            {
                return;
            }

            if (child + 1 < count && Compare(items[child], items[child + 1]) * sign < 0)
            {
                child++;
            }

            if (Compare(items[root], items[child]) * sign >= 0)
            {
                return;
            }

            (items[root], items[child]) = (items[child], items[root]);
            root = child;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Compare(Point2D a, Point2D b)
    {
        int c = a.X.CompareTo(b.X);
        return c != 0 ? c : a.Y.CompareTo(b.Y);
    }

    // ---- Validation ----

    private static int CubicSegments(in CubicBezier2D c, float maxError)
    {
        float a = (c.P0 - c.P1 + (c.P2 - c.P1)).Magnitude;
        float b = (c.P1 - c.P2 + (c.P3 - c.P2)).Magnitude;
        return BezierSegments(6f * MathF.Max(a, b), maxError);
    }

    // Uniform sampling with n segments deviates by at most max|B″| / (8n²).
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int BezierSegments(float maxSecondDerivative, float maxError) =>
        ClampCount(MathF.Ceiling(MathF.Sqrt(maxSecondDerivative / (8f * maxError))));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateMaxError(float maxError)
    {
        if (!(maxError > 0f) || !float.IsFinite(maxError))
        {
            ThrowMaxError(maxError);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateClosedCount(int count, string paramName = "pointCount")
    {
        if (count < 3)
        {
            ThrowCount(count, 3, paramName);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateOpenCount(int segmentCount)
    {
        if (segmentCount < 1)
        {
            ThrowCount(segmentCount, 1, nameof(segmentCount));
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowMaxError(float maxError) =>
        throw new ArgumentOutOfRangeException(nameof(maxError), maxError, "The maximum error must be positive and finite.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowCount(int count, int minimum, string paramName) =>
        throw new ArgumentOutOfRangeException(paramName, count, $"Must be at least {minimum}.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNegative(float value, string paramName) =>
        throw new ArgumentOutOfRangeException(paramName, value, "Value must be non-negative.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowTooFewVertices(int count) =>
        throw new ArgumentException($"A polygon needs at least 3 vertices, but {count} were given.", "polygon");
}
