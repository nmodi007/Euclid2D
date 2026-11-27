using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

// Swept collision (continuous collision detection) for a moving circle or axis-aligned rectangle
// against static shapes.
//
// Semantics shared by every Sweep method:
// - The moving shape travels by 'displacement' (velocity · dt) over the time fraction [0, 1].
// - The result is the first time the shapes come into contact while moving into each other.
// - Shapes that already penetrate by more than the tolerance report Time = 0.
// - Shapes that only touch at the start and slide along or move apart do not report a hit, so
//   resting contact does not block motion.
public static partial class Intersection2D
{
    // ---- Moving circle ----

    /// <summary>
    /// Sweeps a moving circle against a static circle and reports the first contact.
    /// </summary>
    /// <remarks>
    /// Exact: the problem reduces to a ray against a circle whose radius is the sum of the radii.
    /// See <see cref="SweepHit2D"/> for the result conventions. Circles that already penetrate
    /// report <c>Time = 0</c>; circles that only touch and move apart report no hit.
    /// </remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static circle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, Circle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        return SweepCircleAgainstCapsule(moving, displacement, target.Center, target.Center, target.Radius, out hit);
    }

    /// <summary>Sweeps a moving circle against a static capsule and reports the first contact.</summary>
    /// <remarks>Exact: the capsule's core segment is inflated by the sum of the radii.</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static capsule.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, in Capsule2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        return SweepCircleAgainstCapsule(moving, displacement, target.PointA, target.PointB, target.Radius, out hit);
    }

    /// <summary>Sweeps a moving circle against a static segment and reports the first contact.</summary>
    /// <remarks>Exact: the segment is inflated by the circle's radius into a capsule.</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static segment.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, in LineSegment2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        return SweepCircleAgainstCapsule(moving, displacement, target.Start, target.End, 0f, out hit);
    }

    /// <summary>Sweeps a moving circle against a static axis-aligned rectangle and reports the first contact.</summary>
    /// <remarks>Exact: each edge is inflated by the circle's radius (straight faces plus rounded corners).</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, in Rectangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> corners = stackalloc Point2D[4];
        target.GetCorners(corners);
        return SweepCircleAgainstPolygon(moving, displacement, corners, target.ClosestPoint(moving.Center), out hit);
    }

    /// <summary>Sweeps a moving circle against a static oriented rectangle and reports the first contact.</summary>
    /// <remarks>Exact: each edge is inflated by the circle's radius (straight faces plus rounded corners).</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static oriented rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, in OrientedRectangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> corners = stackalloc Point2D[4];
        target.GetCorners(corners);
        return SweepCircleAgainstPolygon(moving, displacement, corners, target.ClosestPoint(moving.Center), out hit);
    }

    /// <summary>Sweeps a moving circle against a static triangle and reports the first contact.</summary>
    /// <remarks>Exact: each edge is inflated by the circle's radius (straight faces plus rounded corners).</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static triangle (either winding; may be degenerate).</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, in Triangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> vertices = stackalloc Point2D[3];
        target.GetVertices(vertices);
        return SweepCircleAgainstPolygon(moving, displacement, vertices, target.ClosestPoint(moving.Center), out hit);
    }

    /// <summary>Sweeps a moving circle against a static polygon (convex or concave) and reports the first contact.</summary>
    /// <remarks>Exact: each edge is inflated by the circle's radius (straight faces plus rounded corners).</remarks>
    /// <param name="moving">The moving circle, at its start position.</param>
    /// <param name="displacement">The circle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static polygon.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the circle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(Circle2D moving, Vector2D displacement, PolygonView2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        return SweepCircleAgainstPolygon(moving, displacement, target.Vertices, target.ClosestPoint(moving.Center), out hit);
    }

    // ---- Moving rectangle ----

    /// <summary>
    /// Sweeps a moving axis-aligned rectangle against a static one and reports the first contact.
    /// </summary>
    /// <remarks>
    /// Exact (swept Separating Axis Theorem). The normal is the face normal of the axis on which
    /// contact begins; the contact point is the middle of the touching region.
    /// </remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, in Rectangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> a = stackalloc Point2D[4];
        Span<Point2D> b = stackalloc Point2D[4];
        moving.GetCorners(a);
        target.GetCorners(b);
        return SweepConvex(a, displacement, b, out hit);
    }

    /// <summary>Sweeps a moving axis-aligned rectangle against a static oriented rectangle and reports the first contact.</summary>
    /// <remarks>Exact (swept Separating Axis Theorem).</remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static oriented rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, in OrientedRectangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> a = stackalloc Point2D[4];
        Span<Point2D> b = stackalloc Point2D[4];
        moving.GetCorners(a);
        target.GetCorners(b);
        return SweepConvex(a, displacement, b, out hit);
    }

    /// <summary>Sweeps a moving axis-aligned rectangle against a static triangle and reports the first contact.</summary>
    /// <remarks>Exact (swept Separating Axis Theorem).</remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static triangle (either winding; may be degenerate).</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, in Triangle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> a = stackalloc Point2D[4];
        Span<Point2D> b = stackalloc Point2D[3];
        moving.GetCorners(a);
        target.ToCounterClockwise().GetVertices(b);
        return SweepConvex(a, displacement, b, out hit);
    }

    /// <summary>Sweeps a moving axis-aligned rectangle against a static segment and reports the first contact.</summary>
    /// <remarks>Exact (swept Separating Axis Theorem, with the segment as a two-vertex polygon).</remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static segment.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, in LineSegment2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> a = stackalloc Point2D[4];
        moving.GetCorners(a);
        Span<Point2D> b = [target.Start, target.End];
        return SweepConvex(a, displacement, b, out hit);
    }

    /// <summary>Sweeps a moving axis-aligned rectangle against a static convex polygon and reports the first contact.</summary>
    /// <remarks>Exact (swept Separating Axis Theorem). Concave targets must be decomposed into convex parts first.</remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static polygon. Must be convex (see <see cref="PolygonView2D.IsConvex"/>), in either winding.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite, or <paramref name="target"/> is not convex.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, PolygonView2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        if (!target.IsConvex)
        {
            ThrowNotConvex();
        }

        Span<Point2D> a = stackalloc Point2D[4];
        moving.GetCorners(a);
        return SweepConvex(a, displacement, target.Vertices, out hit);
    }

    /// <summary>Sweeps a moving axis-aligned rectangle against a static circle and reports the first contact.</summary>
    /// <remarks>Exact: solved as the circle sweeping against the rectangle in the opposite direction.</remarks>
    /// <param name="moving">The moving rectangle, at its start position.</param>
    /// <param name="displacement">The rectangle's motion over the step (<c>velocity · dt</c>). Must be finite.</param>
    /// <param name="target">The static circle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first contact; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if the rectangle reaches the target during the motion.</returns>
    /// <exception cref="ArgumentException"><paramref name="displacement"/> is not finite.</exception>
    public static bool Sweep(in Rectangle2D moving, Vector2D displacement, Circle2D target, out SweepHit2D hit)
    {
        Math2D.ValidateFinite(displacement, nameof(displacement));
        Span<Point2D> corners = stackalloc Point2D[4];
        moving.GetCorners(corners);
        if (!SweepCircleAgainstPolygon(target, -displacement, corners, moving.ClosestPoint(target.Center), out SweepHit2D reversed))
        {
            hit = default;
            return false;
        }

        // In the reversed frame the rectangle is still and the circle moves by −displacement;
        // shift the contact by the rectangle's real motion and point the normal at the rectangle.
        hit = SweepHit2D.CreateUnchecked(reversed.Point + displacement * reversed.Time, -reversed.Normal, reversed.Time);
        return true;
    }

    // ---- Circle sweeps ----

    // A moving circle against a polygon's edges, each inflated by the circle's radius.
    // 'closestOnTarget' is the target's closest point to the circle's start center (for the
    // initial-penetration check).
    private static bool SweepCircleAgainstPolygon(
        Circle2D moving, Vector2D displacement, ReadOnlySpan<Point2D> vertices, Point2D closestOnTarget, out SweepHit2D hit)
    {
        float radius = moving.Radius;
        if (Penetrates(moving.Center, closestOnTarget, radius, displacement, out hit))
        {
            return true;
        }

        bool found = false;
        float bestTime = float.PositiveInfinity;
        Vector2D bestNormal = Vector2D.Zero;
        int n = vertices.Length;

        for (int i = 0; i < n; i++)
        {
            if (SweepPointAgainstCapsule(moving.Center, displacement, vertices[i], vertices[Next(i, n)], radius, bestTime,
                    out float time, out Vector2D normal))
            {
                found = true;
                bestTime = time;
                bestNormal = normal;
            }
        }

        if (!found)
        {
            hit = default;
            return false;
        }

        Point2D centerAtImpact = moving.Center + displacement * bestTime;
        hit = SweepHit2D.CreateUnchecked(centerAtImpact - bestNormal * radius, bestNormal, bestTime);
        return true;
    }

    // A moving circle against the capsule (a, b, capsuleRadius); a == b gives a circle and
    // capsuleRadius == 0 gives a segment.
    private static bool SweepCircleAgainstCapsule(
        Circle2D moving, Vector2D displacement, Point2D a, Point2D b, float capsuleRadius, out SweepHit2D hit)
    {
        float radius = moving.Radius + capsuleRadius;
        Point2D closestCore = LineSegment2D.CreateUnchecked(a, b).ClosestPoint(moving.Center);
        if (Penetrates(moving.Center, closestCore, radius, displacement, out hit))
        {
            // Report the contact on the target's surface, not its core.
            if (capsuleRadius > 0f)
            {
                hit = SweepHit2D.CreateUnchecked(closestCore + hit.Normal * capsuleRadius, hit.Normal, 0f);
            }

            return true;
        }

        if (!SweepPointAgainstCapsule(moving.Center, displacement, a, b, radius, float.PositiveInfinity, out float time, out Vector2D normal))
        {
            hit = default;
            return false;
        }

        Point2D centerAtImpact = moving.Center + displacement * time;
        hit = SweepHit2D.CreateUnchecked(centerAtImpact - normal * moving.Radius, normal, time);
        return true;
    }

    // Reports Time = 0 if the circle (center, radius) already penetrates the target, whose
    // closest point to the center is 'closest', by more than the tolerance.
    private static bool Penetrates(Point2D center, Point2D closest, float radius, Vector2D displacement, out SweepHit2D hit)
    {
        Vector2D offset = center - closest;
        float distance = offset.Magnitude;
        float tolerance = Math2D.DefaultTolerance * MathF.Max(1f, radius);
        if (distance >= radius - tolerance)
        {
            hit = default;
            return false;
        }

        Vector2D normal = distance > 0f ? offset / distance : FallbackNormal(displacement);
        hit = SweepHit2D.CreateUnchecked(closest, normal, 0f);
        return true;
    }

    // The earliest time in [0, maxTime] at which a point moving by 'displacement' comes within
    // 'radius' of the segment [a, b] while approaching it. The normal points from the segment
    // toward the point.
    private static bool SweepPointAgainstCapsule(
        Point2D origin, Vector2D displacement, Point2D a, Point2D b, float radius, float maxTime,
        out float time, out Vector2D normal)
    {
        time = MathF.Min(maxTime, 1f);
        normal = Vector2D.Zero;
        bool found = false;
        float tolerance = Math2D.DefaultTolerance * MathF.Max(1f, radius);

        Vector2D edge = b - a;
        float lengthSquared = edge.MagnitudeSquared;

        // The two straight sides, offset from the segment by ±radius.
        if (lengthSquared > Math2D.DefaultTolerance * Math2D.DefaultTolerance)
        {
            float length = MathF.Sqrt(lengthSquared);
            Vector2D left = edge.PerpendicularLeft() / length;
            for (int side = 0; side < 2; side++)
            {
                Vector2D n = side == 0 ? left : -left;
                float distance = Vector2D.Dot(origin - a, n) - radius;   // positive outside the side
                float approach = Vector2D.Dot(displacement, n);
                if (approach >= 0f || distance < -tolerance)
                {
                    continue;   // moving away or parallel, or behind this side
                }

                float t = MathF.Max(0f, distance / -approach);
                if (t > time)
                {
                    continue;
                }

                float u = Vector2D.Dot(origin + displacement * t - a, edge) / lengthSquared;
                if (u >= 0f && u <= 1f)
                {
                    time = t;
                    normal = n;
                    found = true;
                }
            }
        }

        // The rounded ends.
        float aa = displacement.MagnitudeSquared;
        if (aa > 0f)
        {
            for (int end = 0; end < 2; end++)
            {
                Point2D c = end == 0 ? a : b;
                if (end == 1 && lengthSquared <= Math2D.DefaultTolerance * Math2D.DefaultTolerance)
                {
                    break;
                }

                Vector2D m = origin - c;
                float bq = Vector2D.Dot(m, displacement);
                if (bq >= 0f)
                {
                    continue;   // not approaching this end
                }

                float cq = m.MagnitudeSquared - radius * radius;
                float discriminant = bq * bq - aa * cq;
                if (discriminant < 0f)
                {
                    continue;
                }

                float t = MathF.Max(0f, (-bq - MathF.Sqrt(discriminant)) / aa);
                if (t > time || (found && t == time))
                {
                    continue;
                }

                Vector2D toPoint = origin + displacement * t - c;
                float magnitude = toPoint.Magnitude;
                time = t;
                normal = magnitude > 0f ? toPoint / magnitude : FallbackNormal(displacement);
                found = true;
            }
        }

        return found;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector2D FallbackNormal(Vector2D displacement)
    {
        Vector2D direction = displacement.NormalizeSafe();
        return direction.IsNearlyZero ? Vector2D.UnitX : -direction;
    }

    // ---- Convex sweeps (swept SAT) ----

    // Sweeps convex polygon 'moving' (counter-clockwise; two vertices form a segment) by
    // 'displacement' against static convex polygon 'target'.
    private static bool SweepConvex(ReadOnlySpan<Point2D> moving, Vector2D displacement, ReadOnlySpan<Point2D> target, out SweepHit2D hit)
    {
        hit = default;
        float enter = float.NegativeInfinity;
        float exit = float.PositiveInfinity;
        Vector2D enterNormal = Vector2D.Zero;
        float speed = displacement.Magnitude;
        float tolerance = Math2D.DefaultTolerance;

        for (int pass = 0; pass < 2; pass++)
        {
            ReadOnlySpan<Point2D> source = pass == 0 ? moving : target;
            int n = source.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2D edge = source[Next(i, n)] - source[i];
                if (edge.IsNearlyZero)
                {
                    continue;
                }

                Vector2D axis = edge.Normalize().PerpendicularRight();
                Project(moving, axis, out float minA, out float maxA);
                Project(target, axis, out float minB, out float maxB);
                float velocity = Vector2D.Dot(displacement, axis);

                if (MathF.Abs(velocity) <= tolerance * tolerance)
                {
                    // No motion along this axis: separated or merely touching means no contact.
                    if (maxA - minB <= tolerance || maxB - minA <= tolerance)
                    {
                        return false;
                    }

                    continue;
                }

                float t0 = (minB - maxA) / velocity;
                float t1 = (maxB - minA) / velocity;
                if (t0 > t1)
                {
                    (t0, t1) = (t1, t0);
                }

                if (t0 > enter)
                {
                    enter = t0;
                    // Moving along +axis means approaching the target's −axis face.
                    enterNormal = velocity > 0f ? -axis : axis;
                }

                exit = MathF.Min(exit, t1);
                if (enter > exit)
                {
                    return false;
                }
            }
        }

        // Separating immediately (touching and moving apart) or contact only after the step.
        if (exit * speed <= tolerance || enter > 1f)
        {
            return false;
        }

        if (enter * speed < -tolerance)
        {
            // Already penetrating: report the contact at the start with the manifold normal.
            if (CollideConvex(target, moving, true, out Manifold2D manifold))
            {
                hit = SweepHit2D.CreateUnchecked(ManifoldCenter(manifold), manifold.Normal, 0f);
                return true;
            }

            return false;
        }

        float time = Math2D.Clamp01(enter);
        hit = SweepHit2D.CreateUnchecked(ContactPoint(moving, displacement * time, target, enterNormal), enterNormal, time);
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Point2D ManifoldCenter(in Manifold2D manifold) =>
        manifold.ContactCount == 2 ? Point2D.Midpoint(manifold.Contact1, manifold.Contact2) : manifold.Contact1;

    private static void Project(ReadOnlySpan<Point2D> polygon, Vector2D axis, out float min, out float max)
    {
        min = float.PositiveInfinity;
        max = float.NegativeInfinity;
        foreach (Point2D p in polygon)
        {
            float d = Vector2D.Dot(axis, p - Point2D.Origin);
            min = MathF.Min(min, d);
            max = MathF.Max(max, d);
        }
    }

    // The middle of the touching region at the time of impact: the overlap, along the contact
    // tangent, of the moving shape's leading feature and the target's facing feature, placed on
    // the target's contact plane.
    private static Point2D ContactPoint(ReadOnlySpan<Point2D> moving, Vector2D offset, ReadOnlySpan<Point2D> target, Vector2D normal)
    {
        Vector2D tangent = normal.PerpendicularLeft();
        float tolerance = Math2D.DefaultTolerance * 10f;

        // The target's facing feature is extreme along +normal; the mover's leading feature along −normal.
        float targetPlane = float.NegativeInfinity;
        foreach (Point2D p in target)
        {
            targetPlane = MathF.Max(targetPlane, Vector2D.Dot(normal, p - Point2D.Origin));
        }

        float moverPlane = float.PositiveInfinity;
        foreach (Point2D p in moving)
        {
            moverPlane = MathF.Min(moverPlane, Vector2D.Dot(normal, p + offset - Point2D.Origin));
        }

        float targetLo = float.PositiveInfinity, targetHi = float.NegativeInfinity;
        foreach (Point2D p in target)
        {
            if (Vector2D.Dot(normal, p - Point2D.Origin) >= targetPlane - tolerance)
            {
                float s = Vector2D.Dot(tangent, p - Point2D.Origin);
                targetLo = MathF.Min(targetLo, s);
                targetHi = MathF.Max(targetHi, s);
            }
        }

        float moverLo = float.PositiveInfinity, moverHi = float.NegativeInfinity;
        foreach (Point2D p in moving)
        {
            Point2D q = p + offset;
            if (Vector2D.Dot(normal, q - Point2D.Origin) <= moverPlane + tolerance)
            {
                float s = Vector2D.Dot(tangent, q - Point2D.Origin);
                moverLo = MathF.Min(moverLo, s);
                moverHi = MathF.Max(moverHi, s);
            }
        }

        float lo = MathF.Max(targetLo, moverLo);
        float hi = MathF.Min(targetHi, moverHi);
        float along = lo <= hi ? 0.5f * (lo + hi) : 0.5f * (MathF.Min(targetHi, moverHi) + MathF.Max(targetLo, moverLo));
        return Point2D.Origin + normal * targetPlane + tangent * along;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNotConvex() =>
        throw new ArgumentException("The polygon must be convex; decompose concave polygons first.", "target");
}
