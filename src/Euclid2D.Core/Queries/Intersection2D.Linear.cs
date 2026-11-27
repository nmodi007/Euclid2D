namespace Euclid2D.Core;

// Linear primitives: line–line and segment–segment intersection, and closest points between segments.
public static partial class Intersection2D
{
    // ---- Line–Line ----

    /// <summary>
    /// Computes the intersection point of two infinite lines.
    /// </summary>
    /// <remarks>
    /// Lines whose directions are parallel within tolerance (the sine of the angle between them is
    /// below <see cref="Math2D.DefaultTolerance"/>) have no single intersection point, whether
    /// they are distinct or coincident; use <see cref="Line2D.IsCoincident(in Line2D, bool)"/> to tell them apart.
    /// </remarks>
    /// <param name="a">The first line.</param>
    /// <param name="b">The second line.</param>
    /// <param name="point">When this method returns <see langword="true"/>, the intersection point; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the lines cross at exactly one point.</returns>
    public static bool TryIntersect(in Line2D a, in Line2D b, out Point2D point)
    {
        float denominator = Vector2D.Cross(a.Direction, b.Direction);
        if (MathF.Abs(denominator) < Math2D.DefaultTolerance)
        {
            point = default;
            return false;
        }

        float t = Vector2D.Cross(b.Origin - a.Origin, b.Direction) / denominator;
        point = a.Origin + a.Direction * t;
        return true;
    }

    // ---- Segment–Segment ----

    /// <summary>Returns <see langword="true"/> if two segments share at least one point (closed segments).</summary>
    /// <param name="a">The first segment.</param>
    /// <param name="b">The second segment.</param>
    /// <returns><see langword="true"/> if the segments cross, touch, or overlap.</returns>
    public static bool Intersects(in LineSegment2D a, in LineSegment2D b) => Intersect(a, b).Kind != SegmentIntersectionKind.None;

    /// <summary>
    /// Intersects two segments exactly, including the collinear case: the result is nothing, a
    /// single point, or a shared sub-segment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Tolerances are in length units (<see cref="Math2D.DefaultTolerance"/>): an end point within
    /// tolerance of the other segment counts as touching, and segments are treated as parallel when
    /// the sine of the angle between them is below the tolerance. Collinear segments that share
    /// only an end point (within tolerance) give a <see cref="SegmentIntersectionKind.Point"/>.
    /// </para>
    /// <para>Degenerate (zero-length) segments are treated as points.</para>
    /// </remarks>
    /// <param name="a">The first segment.</param>
    /// <param name="b">The second segment.</param>
    /// <returns>The intersection; for an overlap, ordered along <paramref name="a"/>.</returns>
    public static SegmentIntersection2D Intersect(in LineSegment2D a, in LineSegment2D b)
    {
        const float tolerance = Math2D.DefaultTolerance;
        Vector2D r = a.End - a.Start;
        Vector2D s = b.End - b.Start;
        float rLength = r.Magnitude;
        float sLength = s.Magnitude;

        // Degenerate segments behave as points.
        if (rLength < tolerance)
        {
            return b.DistanceTo(a.Start) <= tolerance ? SegmentIntersection2D.CreatePoint(a.Start) : SegmentIntersection2D.None;
        }

        if (sLength < tolerance)
        {
            return a.DistanceTo(b.Start) <= tolerance ? SegmentIntersection2D.CreatePoint(b.Start) : SegmentIntersection2D.None;
        }

        Vector2D qp = b.Start - a.Start;
        float denominator = Vector2D.Cross(r, s);

        if (MathF.Abs(denominator) <= tolerance * rLength * sLength)
        {
            // Parallel: intersect only if collinear (b.Start within tolerance of a's line).
            if (MathF.Abs(Vector2D.Cross(qp, r)) / rLength > tolerance)
            {
                return SegmentIntersection2D.None;
            }

            // Project b onto a's parameter range.
            float rr = rLength * rLength;
            float t0 = Vector2D.Dot(qp, r) / rr;
            float t1 = Vector2D.Dot(b.End - a.Start, r) / rr;
            float lo = MathF.Max(0f, MathF.Min(t0, t1));
            float hi = MathF.Min(1f, MathF.Max(t0, t1));
            float parameterTolerance = tolerance / rLength;

            if (lo > hi + parameterTolerance)
            {
                return SegmentIntersection2D.None;
            }

            if ((hi - lo) * rLength <= tolerance)
            {
                return SegmentIntersection2D.CreatePoint(a.Start + r * Math2D.Clamp01(0.5f * (lo + hi)));
            }

            return SegmentIntersection2D.CreateOverlap(a.Start + r * lo, a.Start + r * hi);
        }

        float t = Vector2D.Cross(qp, s) / denominator;
        float u = Vector2D.Cross(qp, r) / denominator;
        float tTolerance = tolerance / rLength;
        float uTolerance = tolerance / sLength;

        if (t < -tTolerance || t > 1f + tTolerance || u < -uTolerance || u > 1f + uTolerance)
        {
            return SegmentIntersection2D.None;
        }

        return SegmentIntersection2D.CreatePoint(a.Start + r * Math2D.Clamp01(t));
    }

    // ---- Closest features ----

    /// <summary>
    /// Returns the distance between two segments, with the closest pair of points.
    /// </summary>
    /// <remarks>
    /// For crossing segments the distance is 0 and both points are the crossing point. For
    /// parallel segments the closest pair is not unique; one valid pair is returned. Degenerate
    /// segments are treated as points.
    /// </remarks>
    /// <param name="a">The first segment.</param>
    /// <param name="b">The second segment.</param>
    /// <param name="onA">The closest point on <paramref name="a"/>.</param>
    /// <param name="onB">The closest point on <paramref name="b"/>.</param>
    /// <returns>The non-negative distance between the segments.</returns>
    public static float ClosestPoints(in LineSegment2D a, in LineSegment2D b, out Point2D onA, out Point2D onB)
    {
        // Ericson, Real-Time Collision Detection, §5.1.9.
        Vector2D d1 = a.End - a.Start;
        Vector2D d2 = b.End - b.Start;
        Vector2D r = a.Start - b.Start;
        float aa = d1.MagnitudeSquared;
        float ee = d2.MagnitudeSquared;
        float f = Vector2D.Dot(d2, r);
        const float epsilon = Math2D.DefaultTolerance * Math2D.DefaultTolerance;
        float s, t;

        if (aa <= epsilon && ee <= epsilon)
        {
            s = t = 0f;
        }
        else if (aa <= epsilon)
        {
            s = 0f;
            t = Math2D.Clamp01(f / ee);
        }
        else
        {
            float c = Vector2D.Dot(d1, r);
            if (ee <= epsilon)
            {
                t = 0f;
                s = Math2D.Clamp01(-c / aa);
            }
            else
            {
                float bb = Vector2D.Dot(d1, d2);
                float denominator = aa * ee - bb * bb;
                s = denominator > 0f ? Math2D.Clamp01((bb * f - c * ee) / denominator) : 0f;
                t = (bb * s + f) / ee;

                if (t < 0f)
                {
                    t = 0f;
                    s = Math2D.Clamp01(-c / aa);
                }
                else if (t > 1f)
                {
                    t = 1f;
                    s = Math2D.Clamp01((bb - c) / aa);
                }
            }
        }

        onA = a.Start + d1 * s;
        onB = b.Start + d2 * t;
        return onA.DistanceTo(onB);
    }
}
