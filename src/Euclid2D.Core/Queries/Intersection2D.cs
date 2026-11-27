using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// Allocation-free queries between two shapes: overlap tests (<c>Intersects</c>), contact
/// manifolds (<c>TryIntersect</c>), raycasts (<c>Raycast</c>), segment and line intersection,
/// and closest features (<c>ClosestPoints</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>Organization.</b> Each pair of shape types is implemented once and exposed in both argument
/// orders; the swapped overload forwards and, for manifolds, flips the normal (see
/// <see cref="Manifold2D.Flip"/>). Single-shape queries (area, containment, closest point to a
/// point) are instance members of the shapes instead (see <c>docs/ARCHITECTURE.md</c> §5.4).
/// </para>
/// <para>
/// <b>Algorithms.</b> Polygon pairs (rectangles, oriented rectangles, triangles, and segments
/// treated as two-vertex polygons) share one Separating Axis Theorem implementation with
/// reference-edge clipping for contact points. Circles against polygons share one
/// closest-feature implementation. Everything runs on stack memory and allocates nothing.
/// </para>
/// <para>
/// <b>Conventions.</b> Shapes are closed: shapes that only touch intersect, with depth 0.
/// Manifold normals point from the first argument to the second. Coordinates follow the
/// Euclid2D conventions (y-up, counter-clockwise positive).
/// </para>
/// </remarks>
public static partial class Intersection2D
{
    // ---- Convex polygons: SAT + clipping ----

    /// <summary>
    /// Tests two convex polygons (either winding; two-vertex polygons are segments) for
    /// overlap and, if <paramref name="computeManifold"/> is set, computes the manifold with the
    /// normal pointing from <paramref name="a"/> to <paramref name="b"/>.
    /// </summary>
    private static bool CollideConvex(
        ReadOnlySpan<Point2D> a, ReadOnlySpan<Point2D> b, bool computeManifold, out Manifold2D manifold)
    {
        manifold = default;

        float signA = OutwardSign(a);
        float signB = OutwardSign(b);

        float separationA = MaxSeparation(a, signA, b, out int edgeA);
        if (separationA > 0f)
        {
            return false;
        }

        float separationB = MaxSeparation(b, signB, a, out int edgeB);
        if (separationB > 0f)
        {
            return false;
        }

        if (edgeA < 0 && edgeB < 0)
        {
            // Both are single points (all edges degenerate).
            if (!a[0].ApproximatelyEquals(b[0]))
            {
                return false;
            }

            if (computeManifold)
            {
                manifold = Manifold2D.CreateUnchecked(Vector2D.UnitX, 0f, a[0]);
            }

            return true;
        }

        if (!computeManifold)
        {
            return true;
        }

        // Prefer A as the reference unless B's axis separates clearly better.
        bool flip = edgeA < 0 || (edgeB >= 0 && separationB > separationA + Math2D.DefaultTolerance);
        ReadOnlySpan<Point2D> reference = flip ? b : a;
        ReadOnlySpan<Point2D> incident = flip ? a : b;
        int referenceEdge = flip ? edgeB : edgeA;
        float referenceSign = flip ? signB : signA;
        float incidentSign = flip ? signA : signB;
        float separation = flip ? separationB : separationA;

        Point2D v1 = reference[referenceEdge];
        Point2D v2 = reference[Next(referenceEdge, reference.Length)];
        Vector2D tangent = (v2 - v1).Normalize();
        Vector2D normal = tangent.PerpendicularRight() * referenceSign; // outward for either winding
        float depth = MathF.Max(0f, -separation);
        Vector2D manifoldNormal = flip ? -normal : normal;

        int incidentEdge = IncidentEdge(incident, incidentSign, normal);
        if (incidentEdge < 0)
        {
            // The incident polygon is a single point.
            manifold = Manifold2D.CreateUnchecked(manifoldNormal, depth, incident[0]);
            return true;
        }

        Point2D c1 = incident[incidentEdge];
        Point2D c2 = incident[Next(incidentEdge, incident.Length)];

        // Clip the incident edge to the reference edge's side planes.
        int count = ClipSegment(ref c1, ref c2, -tangent, -Vector2D.Dot(tangent, v1 - Point2D.Origin));
        if (count == 2)
        {
            count = ClipSegment(ref c1, ref c2, tangent, Vector2D.Dot(tangent, v2 - Point2D.Origin));
        }

        // Keep the clipped points that touch or penetrate the reference face.
        float tolerance = Math2D.DefaultTolerance * MathF.Max(1f, (v2 - v1).Magnitude);
        bool keep1 = count == 2 && Vector2D.Dot(normal, c1 - v1) <= tolerance;
        bool keep2 = count == 2 && Vector2D.Dot(normal, c2 - v1) <= tolerance;

        if (keep1 && keep2)
        {
            manifold = Manifold2D.CreateUnchecked(manifoldNormal, depth, c1, c2);
        }
        else if (keep1 || keep2)
        {
            manifold = Manifold2D.CreateUnchecked(manifoldNormal, depth, keep1 ? c1 : c2);
        }
        else
        {
            // Numerical fallback: the incident vertex deepest along the reference normal.
            manifold = Manifold2D.CreateUnchecked(manifoldNormal, depth, DeepestVertex(incident, normal));
        }

        return true;
    }

    // The largest separation of polygon b from the edges of polygon a (most positive = best
    // separating axis). Edge index −1 means a has no non-degenerate edges.
    private static float MaxSeparation(ReadOnlySpan<Point2D> a, float sign, ReadOnlySpan<Point2D> b, out int edge)
    {
        edge = -1;
        float best = float.NegativeInfinity;
        int n = a.Length;

        for (int i = 0; i < n; i++)
        {
            Point2D v = a[i];
            Vector2D e = a[Next(i, n)] - v;
            if (e.IsNearlyZero)
            {
                continue;
            }

            Vector2D normal = e.Normalize().PerpendicularRight() * sign;
            float min = float.PositiveInfinity;
            foreach (Point2D w in b)
            {
                min = MathF.Min(min, Vector2D.Dot(normal, w - v));
            }

            if (min > best)
            {
                best = min;
                edge = i;
            }
        }

        return best;
    }

    // The edge of the polygon whose outward normal is most anti-parallel to referenceNormal.
    private static int IncidentEdge(ReadOnlySpan<Point2D> polygon, float sign, Vector2D referenceNormal)
    {
        int edge = -1;
        float best = float.PositiveInfinity;
        int n = polygon.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2D e = polygon[Next(i, n)] - polygon[i];
            if (e.IsNearlyZero)
            {
                continue;
            }

            float dot = Vector2D.Dot(e.Normalize().PerpendicularRight() * sign, referenceNormal);
            if (dot < best)
            {
                best = dot;
                edge = i;
            }
        }

        return edge;
    }

    private static Point2D DeepestVertex(ReadOnlySpan<Point2D> polygon, Vector2D normal)
    {
        Point2D best = polygon[0];
        float min = Vector2D.Dot(normal, best - Point2D.Origin);
        for (int i = 1; i < polygon.Length; i++)
        {
            float d = Vector2D.Dot(normal, polygon[i] - Point2D.Origin);
            if (d < min)
            {
                min = d;
                best = polygon[i];
            }
        }

        return best;
    }

    // Clips the segment [p1, p2] to the half-plane dot(axis, p) ≤ offset. Returns the number of
    // points that remain (0 or 2); the segment is updated in place.
    private static int ClipSegment(ref Point2D p1, ref Point2D p2, Vector2D axis, float offset)
    {
        float d1 = Vector2D.Dot(axis, p1 - Point2D.Origin) - offset;
        float d2 = Vector2D.Dot(axis, p2 - Point2D.Origin) - offset;

        if (d1 > 0f && d2 > 0f)
        {
            return 0;
        }

        if (d1 > 0f)
        {
            p1 = Point2D.Lerp(p1, p2, d1 / (d1 - d2));
        }
        else if (d2 > 0f)
        {
            p2 = Point2D.Lerp(p1, p2, d1 / (d1 - d2));
        }

        return 2;
    }

    // +1 if the polygon is counter-clockwise (or has no area), −1 if clockwise: the factor that
    // turns each edge's right perpendicular into its outward normal.
    private static float OutwardSign(ReadOnlySpan<Point2D> polygon)
    {
        float twiceArea = 0f;
        Point2D origin = polygon[0];
        for (int i = 1; i + 1 < polygon.Length; i++)
        {
            twiceArea += Vector2D.Cross(polygon[i] - origin, polygon[i + 1] - origin);
        }

        return twiceArea < 0f ? -1f : 1f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Next(int i, int n) => i + 1 == n ? 0 : i + 1;

    // ---- Circle against a convex polygon ----

    /// <summary>
    /// Tests a circle against a convex polygon (counter-clockwise; two vertices form a segment,
    /// one a point). The manifold normal points from the polygon toward the circle.
    /// </summary>
    private static bool CollideCircleConvex(
        Point2D center, float radius, ReadOnlySpan<Point2D> polygon, bool computeManifold, out Manifold2D manifold)
    {
        manifold = default;
        int n = polygon.Length;
        int bestEdge = -1;
        float separation = float.NegativeInfinity;
        Vector2D bestNormal = Vector2D.Zero;

        for (int i = 0; i < n; i++)
        {
            Vector2D e = polygon[Next(i, n)] - polygon[i];
            if (e.IsNearlyZero)
            {
                continue;
            }

            Vector2D normal = e.Normalize().PerpendicularRight();
            float s = Vector2D.Dot(normal, center - polygon[i]);
            if (s > separation)
            {
                separation = s;
                bestEdge = i;
                bestNormal = normal;
            }
        }

        if (bestEdge < 0)
        {
            return CircleAgainstPoint(center, radius, polygon[0], computeManifold, out manifold);
        }

        if (separation > radius)
        {
            return false;
        }

        Point2D v1 = polygon[bestEdge];
        Point2D v2 = polygon[Next(bestEdge, n)];

        if (separation <= 0f)
        {
            // The center is inside (or on the boundary): push out through the nearest face.
            if (computeManifold)
            {
                manifold = Manifold2D.CreateUnchecked(bestNormal, radius - separation, center - bestNormal * separation);
            }

            return true;
        }

        // The center is outside: find the closest feature (vertex or face).
        Point2D closest;
        if (Vector2D.Dot(center - v1, v2 - v1) <= 0f)
        {
            closest = v1;
        }
        else if (Vector2D.Dot(center - v2, v1 - v2) <= 0f)
        {
            closest = v2;
        }
        else
        {
            closest = center - bestNormal * separation;
        }

        Vector2D offset = center - closest;
        float distanceSquared = offset.MagnitudeSquared;
        if (distanceSquared > radius * radius)
        {
            return false;
        }

        if (computeManifold)
        {
            float distance = MathF.Sqrt(distanceSquared);
            Vector2D normal = distance > 0f ? offset / distance : bestNormal;
            manifold = Manifold2D.CreateUnchecked(normal, radius - distance, closest);
        }

        return true;
    }

    // Circle against a point; the normal points from the point toward the circle.
    private static bool CircleAgainstPoint(Point2D center, float radius, Point2D point, bool computeManifold, out Manifold2D manifold)
    {
        manifold = default;
        Vector2D offset = center - point;
        float distanceSquared = offset.MagnitudeSquared;
        if (distanceSquared > radius * radius)
        {
            return false;
        }

        if (computeManifold)
        {
            float distance = MathF.Sqrt(distanceSquared);
            Vector2D normal = distance > 0f ? offset / distance : Vector2D.UnitX;
            manifold = Manifold2D.CreateUnchecked(normal, radius - distance, point);
        }

        return true;
    }

    // Two disks; the normal points from a to b and the contact is the middle of the overlap.
    private static bool CollideCircles(
        Point2D centerA, float radiusA, Point2D centerB, float radiusB, bool computeManifold, out Manifold2D manifold)
    {
        manifold = default;
        Vector2D offset = centerB - centerA;
        float radiusSum = radiusA + radiusB;
        float distanceSquared = offset.MagnitudeSquared;
        if (distanceSquared > radiusSum * radiusSum)
        {
            return false;
        }

        if (computeManifold)
        {
            float distance = MathF.Sqrt(distanceSquared);
            Vector2D normal = distance > 0f ? offset / distance : Vector2D.UnitX;
            float depth = radiusSum - distance;
            manifold = Manifold2D.CreateUnchecked(normal, depth, centerA + normal * (radiusA - 0.5f * depth));
        }

        return true;
    }
}
