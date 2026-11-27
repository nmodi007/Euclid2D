using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

// Raycasts against segments and closed shapes.
public static partial class Intersection2D
{
    /// <summary>Casts a ray against a segment.</summary>
    /// <remarks>
    /// The normal is the segment normal on the side the ray comes from. A ray running along a
    /// collinear segment hits its nearest shared point with normal <c>−ray.Direction</c>.
    /// </remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray to report a hit. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the segment within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, in LineSegment2D segment, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        return RaycastSegment(ray.Origin, ray.Direction, segment.Start, segment.End, maxDistance, out hit);
    }

    /// <summary>Casts a ray against a circle (disk).</summary>
    /// <remarks>If the origin is inside the circle, the hit is at the origin (distance 0) with normal <c>−ray.Direction</c>.</remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="circle">The circle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the outward normal; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the circle within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, Circle2D circle, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        hit = default;
        Vector2D m = ray.Origin - circle.Center;
        float b = Vector2D.Dot(m, ray.Direction);
        float c = m.MagnitudeSquared - circle.Radius * circle.Radius;

        if (c <= 0f)
        {
            hit = InsideHit(ray);
            return true;
        }

        if (b > 0f)
        {
            return false; // outside and pointing away
        }

        float discriminant = b * b - c;
        if (discriminant < 0f)
        {
            return false;
        }

        float t = -b - MathF.Sqrt(discriminant);
        if (t > maxDistance)
        {
            return false;
        }

        Point2D point = ray.Origin + ray.Direction * t;
        Vector2D normal = (point - circle.Center).NormalizeSafe();
        hit = RaycastHit2D.CreateUnchecked(point, normal.IsNearlyZero ? -ray.Direction : normal, t);
        return true;
    }

    /// <summary>Casts a ray against an axis-aligned rectangle (slab method).</summary>
    /// <remarks>If the origin is inside the rectangle, the hit is at the origin with normal <c>−ray.Direction</c>.</remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the normal of the face entered; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the rectangle within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, in Rectangle2D rectangle, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        if (rectangle.Contains(ray.Origin))
        {
            hit = InsideHit(ray);
            return true;
        }

        if (!RaycastBox(ray.Origin - Point2D.Origin, ray.Direction, rectangle.Min - Point2D.Origin, rectangle.Max - Point2D.Origin,
                maxDistance, out float t, out Vector2D normal))
        {
            hit = default;
            return false;
        }

        hit = RaycastHit2D.CreateUnchecked(ray.Origin + ray.Direction * t, normal, t);
        return true;
    }

    /// <summary>Casts a ray against an oriented rectangle (slab method in the rectangle's frame).</summary>
    /// <remarks>If the origin is inside the rectangle, the hit is at the origin with normal <c>−ray.Direction</c>.</remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="rectangle">The oriented rectangle.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the normal of the face entered; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the rectangle within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, in OrientedRectangle2D rectangle, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        if (rectangle.Contains(ray.Origin))
        {
            hit = InsideHit(ray);
            return true;
        }

        // The local frame is a rotation, so distances along the ray are unchanged.
        Vector2D axisY = rectangle.AxisY;
        Vector2D origin = rectangle.ToLocal(ray.Origin);
        var direction = Vector2D.CreateUnchecked(Vector2D.Dot(ray.Direction, rectangle.AxisX), Vector2D.Dot(ray.Direction, axisY));
        if (!RaycastBox(origin, direction, -rectangle.HalfExtents, rectangle.HalfExtents, maxDistance, out float t, out Vector2D localNormal))
        {
            hit = default;
            return false;
        }

        Vector2D normal = rectangle.AxisX * localNormal.X + axisY * localNormal.Y;
        hit = RaycastHit2D.CreateUnchecked(ray.Origin + ray.Direction * t, normal, t);
        return true;
    }

    /// <summary>Casts a ray against a triangle.</summary>
    /// <remarks>If the origin is inside the triangle, the hit is at the origin with normal <c>−ray.Direction</c>.</remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="triangle">The triangle (either winding; may be degenerate).</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the outward normal of the edge entered; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the triangle within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, in Triangle2D triangle, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        if (triangle.Contains(ray.Origin))
        {
            hit = InsideHit(ray);
            return true;
        }

        Span<Point2D> vertices = stackalloc Point2D[3];
        triangle.GetVertices(vertices);
        return RaycastEdges(ray, vertices, maxDistance, out hit);
    }

    /// <summary>Casts a ray against a polygon (convex or concave).</summary>
    /// <remarks>If the origin is inside the polygon, the hit is at the origin with normal <c>−ray.Direction</c>.</remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="polygon">The polygon.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the normal of the edge entered (facing the ray); otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the polygon within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, PolygonView2D polygon, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        if (polygon.Contains(ray.Origin))
        {
            hit = InsideHit(ray);
            return true;
        }

        return RaycastEdges(ray, polygon.Vertices, maxDistance, out hit);
    }

    /// <summary>Casts a ray against an ellipse.</summary>
    /// <remarks>
    /// Solved exactly by mapping the ellipse to a unit circle in its local frame. If the origin is
    /// inside, the hit is at the origin with normal <c>−ray.Direction</c>. A degenerate ellipse is
    /// cast against as its segment or point.
    /// </remarks>
    /// <param name="ray">The ray.</param>
    /// <param name="ellipse">The ellipse.</param>
    /// <param name="hit">When this method returns <see langword="true"/>, the first hit, with the outward normal; otherwise <c>default</c>.</param>
    /// <param name="maxDistance">The maximum distance along the ray. Must be non-negative; defaults to unlimited.</param>
    /// <returns><see langword="true"/> if the ray reaches the ellipse within <paramref name="maxDistance"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> is negative or NaN.</exception>
    public static bool Raycast(in Ray2D ray, in Ellipse2D ellipse, out RaycastHit2D hit, float maxDistance = float.PositiveInfinity)
    {
        ValidateMaxDistance(maxDistance);
        if (ellipse.Contains(ray.Origin))
        {
            hit = InsideHit(ray);
            return true;
        }

        float a = ellipse.RadiusX, b = ellipse.RadiusY;
        if (a == 0f || b == 0f)
        {
            Point2D start = ellipse.FromLocal(Vector2D.CreateUnchecked(-a, -b));
            Point2D end = ellipse.FromLocal(Vector2D.CreateUnchecked(a, b));
            return RaycastSegment(ray.Origin, ray.Direction, start, end, maxDistance, out hit);
        }

        // Scale the local frame so the ellipse becomes the unit circle; t is unchanged.
        Vector2D axisY = ellipse.AxisY;
        Vector2D local = ellipse.ToLocal(ray.Origin);
        float ox = local.X / a, oy = local.Y / b;
        float dx = Vector2D.Dot(ray.Direction, ellipse.AxisX) / a, dy = Vector2D.Dot(ray.Direction, axisY) / b;

        float qa = dx * dx + dy * dy;
        float qb = ox * dx + oy * dy;
        float qc = ox * ox + oy * oy - 1f;
        float discriminant = qb * qb - qa * qc;
        if (qb > 0f || discriminant < 0f)
        {
            hit = default;
            return false;
        }

        float t = (-qb - MathF.Sqrt(discriminant)) / qa;
        if (t < 0f || t > maxDistance)
        {
            hit = default;
            return false;
        }

        // The gradient of x²/a² + y²/b² gives the outward normal.
        float lx = local.X + Vector2D.Dot(ray.Direction, ellipse.AxisX) * t;
        float ly = local.Y + Vector2D.Dot(ray.Direction, axisY) * t;
        Vector2D normal = (ellipse.AxisX * (lx / (a * a)) + axisY * (ly / (b * b))).NormalizeSafe();
        hit = RaycastHit2D.CreateUnchecked(ray.Origin + ray.Direction * t, normal.IsNearlyZero ? -ray.Direction : normal, t);
        return true;
    }

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static RaycastHit2D InsideHit(in Ray2D ray) => RaycastHit2D.CreateUnchecked(ray.Origin, -ray.Direction, 0f);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateMaxDistance(float maxDistance)
    {
        // Written as !(x >= 0) so that NaN fails the check; +∞ is allowed.
        if (!(maxDistance >= 0f))
        {
            ThrowMaxDistance(maxDistance);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowMaxDistance(float maxDistance) =>
        throw new ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, "Maximum distance must be non-negative.");

    // Ray (unit direction) against segment [a, b].
    private static bool RaycastSegment(Point2D origin, Vector2D direction, Point2D a, Point2D b, float maxDistance, out RaycastHit2D hit)
    {
        hit = default;
        Vector2D s = b - a;
        Vector2D qp = a - origin;
        float denominator = Vector2D.Cross(direction, s);
        float sLength = s.Magnitude;

        if (MathF.Abs(denominator) <= Math2D.DefaultTolerance * MathF.Max(sLength, Math2D.DefaultTolerance))
        {
            // Parallel (or degenerate): only a collinear segment can be hit.
            if (MathF.Abs(Vector2D.Cross(qp, direction)) > Math2D.DefaultTolerance)
            {
                return false;
            }

            float t0 = Vector2D.Dot(qp, direction);
            float t1 = Vector2D.Dot(b - origin, direction);
            if (MathF.Max(t0, t1) < 0f)
            {
                return false;
            }

            float t = MathF.Max(0f, MathF.Min(t0, t1));
            if (t > maxDistance)
            {
                return false;
            }

            hit = RaycastHit2D.CreateUnchecked(origin + direction * t, -direction, t);
            return true;
        }

        float distance = Vector2D.Cross(qp, s) / denominator;
        float u = Vector2D.Cross(qp, direction) / denominator;
        float uTolerance = Math2D.DefaultTolerance / sLength;
        if (distance < 0f || distance > maxDistance || u < -uTolerance || u > 1f + uTolerance)
        {
            return false;
        }

        Vector2D normal = s.PerpendicularLeft() / sLength;
        if (Vector2D.Dot(normal, direction) > 0f)
        {
            normal = -normal;
        }

        hit = RaycastHit2D.CreateUnchecked(origin + direction * distance, normal, distance);
        return true;
    }

    // Nearest hit against the closed polyline of a polygon's edges (origin known to be outside).
    private static bool RaycastEdges(in Ray2D ray, ReadOnlySpan<Point2D> vertices, float maxDistance, out RaycastHit2D hit)
    {
        hit = default;
        bool found = false;
        float best = maxDistance;
        int n = vertices.Length;

        for (int i = 0; i < n; i++)
        {
            if (RaycastSegment(ray.Origin, ray.Direction, vertices[i], vertices[Next(i, n)], best, out RaycastHit2D candidate)
                && (!found || candidate.Distance < hit.Distance))
            {
                hit = candidate;
                best = candidate.Distance;
                found = true;
            }
        }

        return found;
    }

    // Slab test against the box [min, max]; the origin is known to be outside the box.
    private static bool RaycastBox(Vector2D origin, Vector2D direction, Vector2D min, Vector2D max, float maxDistance,
        out float distance, out Vector2D normal)
    {
        float tMin = float.NegativeInfinity, tMax = float.PositiveInfinity;
        normal = Vector2D.Zero;

        if (!Slab(origin.X, direction.X, min.X, max.X, ref tMin, ref tMax, out bool enteredX, out float signX)
            || !Slab(origin.Y, direction.Y, min.Y, max.Y, ref tMin, ref tMax, out bool enteredY, out float signY))
        {
            distance = 0f;
            return false;
        }

        // The face entered last (largest entry time) is the one hit.
        if (enteredY)
        {
            normal = Vector2D.CreateUnchecked(0f, signY);
        }
        else if (enteredX)
        {
            normal = Vector2D.CreateUnchecked(signX, 0f);
        }

        distance = tMin;
        return tMin >= 0f && tMin <= tMax && tMin <= maxDistance && !normal.IsNearlyZero;
    }

    // Narrows [tMin, tMax] by one slab. 'entered' is set if this slab's entry time became the new tMin.
    private static bool Slab(float origin, float direction, float min, float max, ref float tMin, ref float tMax,
        out bool entered, out float sign)
    {
        entered = false;
        sign = 0f;

        if (direction == 0f)
        {
            return origin >= min && origin <= max;
        }

        float inverse = 1f / direction;
        float t1 = (min - origin) * inverse;
        float t2 = (max - origin) * inverse;
        float entrySign = -1f; // entering through the min face, whose outward normal is −axis
        if (t1 > t2)
        {
            (t1, t2) = (t2, t1);
            entrySign = 1f;
        }

        if (t1 > tMin)
        {
            tMin = t1;
            entered = true;
            sign = entrySign;
        }

        tMax = MathF.Min(tMax, t2);
        return tMin <= tMax;
    }
}
