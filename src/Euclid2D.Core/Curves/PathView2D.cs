using System.Globalization;
using System.Runtime.CompilerServices;

namespace Euclid2D.Core;

/// <summary>
/// A zero-allocation, read-only view of a piecewise cubic Bézier path over a caller-owned
/// <see cref="ReadOnlySpan{T}"/> of control points.
/// </summary>
/// <remarks>
/// <para>
/// <b>Layout.</b> A path of <c>n</c> segments has <c>3n + 1</c> control points. Segment
/// <c>i</c> uses points <c>3i</c> through <c>3i + 3</c>, so consecutive segments share their
/// joining end point:
/// <c>[P0, C1, C2, P1, C3, C4, P2, …]</c>. This is the representation Manim uses for animated
/// paths. Build it from <see cref="CubicBezier2D"/> segments,
/// <see cref="CubicBezier2D.FromLineSegment"/>, <see cref="QuadraticBezier2D.ToCubic"/>, or
/// <see cref="Arc2D.TryWriteCubicBeziers"/>.
/// </para>
/// <para>
/// <b>Parameterization.</b> The global parameter <c>t</c> in [0, 1] is divided evenly across
/// segments: segment <c>i</c> covers [<c>i/n</c>, <c>(i + 1)/n</c>]. Segments of different
/// lengths therefore move at different speeds in <c>t</c>; use <see cref="PointAtLength"/> for
/// constant-speed motion. Values of <c>t</c> outside [0, 1] extrapolate the first or last segment.
/// </para>
/// <para>
/// <b>Arc-length table.</b> <see cref="ParameterAtLength(float)"/> sums segment lengths on every
/// call (O(n)). For repeated queries, build a cumulative table once with
/// <see cref="TryBuildArcLengthTable"/> and call
/// <see cref="ParameterAtLength(float, ReadOnlySpan{float})"/>, which finds the segment by
/// binary search (O(log n)).
/// </para>
/// <para>
/// Coordinates follow the Euclid2D conventions: right-handed and y-up. As a
/// <see langword="ref struct"/>, the view never escapes to the heap and has no value equality.
/// </para>
/// </remarks>
public readonly ref struct PathView2D : ICurve2D
{
    private readonly ReadOnlySpan<Point2D> _points;

    /// <summary>Creates a path view over <paramref name="controlPoints"/>.</summary>
    /// <remarks>Validation reads every point once (O(n)) and does not allocate.</remarks>
    /// <param name="controlPoints">The control points in the <c>3n + 1</c> layout (at least 4). All must be finite.</param>
    /// <exception cref="ArgumentException">The count is not <c>3n + 1</c> with <c>n ≥ 1</c>, or a point is not finite.</exception>
    public PathView2D(ReadOnlySpan<Point2D> controlPoints)
    {
        if (controlPoints.Length < 4 || (controlPoints.Length - 1) % 3 != 0)
        {
            ThrowBadCount(controlPoints.Length);
        }

        for (int i = 0; i < controlPoints.Length; i++)
        {
            Math2D.ValidateFinite(controlPoints[i], nameof(controlPoints));
        }

        _points = controlPoints;
    }

    // ---- Structure ----

    /// <summary>The control points, in the <c>3n + 1</c> layout.</summary>
    public ReadOnlySpan<Point2D> ControlPoints
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _points;
    }

    /// <summary>The number of cubic segments, <c>(ControlPoints.Length − 1) / 3</c>.</summary>
    public int SegmentCount
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _points.Length < 4 ? 0 : (_points.Length - 1) / 3;
    }

    /// <summary>
    /// <see langword="true"/> if the layout is valid (<c>3n + 1</c> points, <c>n ≥ 1</c>) and all
    /// points are finite.
    /// </summary>
    /// <remarks>Views built with the public constructor are always valid; <c>default(PathView2D)</c> is not.</remarks>
    public bool IsValid
    {
        get
        {
            if (_points.Length < 4 || (_points.Length - 1) % 3 != 0)
            {
                return false;
            }

            foreach (Point2D point in _points)
            {
                if (!point.IsValid)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// <see langword="true"/> if the end point is within <see cref="Math2D.DefaultTolerance"/> of
    /// the start point, so the path forms a closed loop.
    /// </summary>
    public bool IsClosed
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _points.Length >= 4 && _points[0].ApproximatelyEquals(_points[^1]);
    }

    /// <summary>Returns segment <paramref name="index"/> as a <see cref="CubicBezier2D"/>.</summary>
    /// <param name="index">The zero-based segment index, in [0, <see cref="SegmentCount"/>).</param>
    /// <returns>The segment's cubic curve.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside [0, <see cref="SegmentCount"/>).</exception>
    public CubicBezier2D GetSegment(int index)
    {
        if ((uint)index >= (uint)SegmentCount)
        {
            ThrowSegmentIndex(index, SegmentCount);
        }

        return Segment(index);
    }

    /// <summary>The first control point (<c>t = 0</c>).</summary>
    public Point2D StartPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _points[0];
    }

    /// <summary>The last control point (<c>t = 1</c>).</summary>
    public Point2D EndPoint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _points[^1];
    }

    /// <summary>The total arc length: the sum of the segment lengths.</summary>
    public float Length
    {
        get
        {
            float length = 0f;
            int n = SegmentCount;
            for (int i = 0; i < n; i++)
            {
                length += Segment(i).Length;
            }

            return length;
        }
    }

    /// <summary>The tight axis-aligned bounds: the union of the segments' tight bounds.</summary>
    public Rectangle2D Bounds
    {
        get
        {
            int n = SegmentCount;
            Rectangle2D bounds = Segment(0).Bounds;
            for (int i = 1; i < n; i++)
            {
                bounds = bounds.Union(Segment(i).Bounds);
            }

            return bounds;
        }
    }

    // ---- Evaluation ----

    /// <summary>Returns the point at global parameter <paramref name="t"/>.</summary>
    /// <param name="t">The global parameter: 0 at the start, 1 at the end, divided evenly across segments. Must be finite.</param>
    /// <returns>The point on the path.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Point2D PointAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        int index = Locate(t, out float local);
        return Segment(index).PointAt(local);
    }

    /// <summary>
    /// Returns the derivative with respect to the global parameter at <paramref name="t"/>: the
    /// segment's derivative times <see cref="SegmentCount"/> (chain rule).
    /// </summary>
    /// <remarks>At a joint between segments, the derivative of the later segment is returned.</remarks>
    /// <param name="t">The global parameter. Must be finite.</param>
    /// <returns>The derivative <c>dP/dt</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Vector2D DerivativeAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        int index = Locate(t, out float local);
        return Segment(index).DerivativeAt(local) * SegmentCount;
    }

    /// <summary>Returns the unit direction of travel at <paramref name="t"/>.</summary>
    /// <param name="t">The global parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> if the segment there does not move.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Vector2D TangentAt(float t)
    {
        Math2D.ValidateFinite(t, nameof(t));
        int index = Locate(t, out float local);
        return Segment(index).TangentAt(local);
    }

    /// <summary>Returns the left unit normal at <paramref name="t"/>: the tangent rotated +π/2.</summary>
    /// <param name="t">The global parameter. Must be finite.</param>
    /// <returns>A unit vector, or <see cref="Vector2D.Zero"/> where the tangent is zero.</returns>
    /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
    public Vector2D NormalAt(float t) => TangentAt(t).PerpendicularLeft();

    // ---- Arc length ----

    /// <summary>
    /// Returns the global parameter at arc length <paramref name="distance"/> from the start.
    /// Sums segment lengths on each call (O(n)); for repeated queries use
    /// <see cref="ParameterAtLength(float, ReadOnlySpan{float})"/> with a table.
    /// </summary>
    /// <param name="distance">The distance along the path. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>A global parameter in [0, 1].</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    public float ParameterAtLength(float distance)
    {
        Math2D.ValidateFinite(distance, nameof(distance));
        int n = SegmentCount;
        if (distance <= 0f)
        {
            return 0f;
        }

        float before = 0f;
        for (int i = 0; i < n; i++)
        {
            CubicBezier2D segment = Segment(i);
            float length = segment.Length;
            if (distance <= before + length || i == n - 1)
            {
                return (i + segment.ParameterAtLength(distance - before)) / n;
            }

            before += length;
        }

        return 1f;
    }

    /// <summary>
    /// Returns the global parameter at arc length <paramref name="distance"/>, using a cumulative
    /// table built by <see cref="TryBuildArcLengthTable"/> to find the segment in O(log n).
    /// </summary>
    /// <param name="distance">The distance along the path. Must be finite; clamped to [0, total length].</param>
    /// <param name="arcLengthTable">The table for this path: <see cref="SegmentCount"/> + 1 cumulative lengths starting at 0.</param>
    /// <returns>A global parameter in [0, 1].</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is not finite, or <paramref name="arcLengthTable"/> does not have <see cref="SegmentCount"/> + 1 entries.</exception>
    public float ParameterAtLength(float distance, ReadOnlySpan<float> arcLengthTable)
    {
        Math2D.ValidateFinite(distance, nameof(distance));
        int n = SegmentCount;
        if (arcLengthTable.Length != n + 1)
        {
            ThrowBadTable(arcLengthTable.Length, n + 1);
        }

        if (distance <= 0f)
        {
            return 0f;
        }

        if (distance >= arcLengthTable[n])
        {
            return 1f;
        }

        // Find the last segment whose start length is ≤ distance.
        int lo = 0, hi = n - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) >> 1;
            if (arcLengthTable[mid] <= distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        float local = Segment(lo).ParameterAtLength(distance - arcLengthTable[lo]);
        return (lo + local) / n;
    }

    /// <summary>Returns the point at arc length <paramref name="distance"/> from the start (constant-speed motion).</summary>
    /// <param name="distance">The distance along the path. Must be finite; clamped to [0, <see cref="Length"/>].</param>
    /// <returns>The point on the path.</returns>
    /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
    public Point2D PointAtLength(float distance) => PointAt(ParameterAtLength(distance));

    /// <summary>Returns the number of entries <see cref="TryBuildArcLengthTable"/> writes: <see cref="SegmentCount"/> + 1.</summary>
    /// <returns>The table length.</returns>
    public int GetArcLengthTableLength() => SegmentCount + 1;

    /// <summary>
    /// Writes the cumulative arc length at each segment boundary into
    /// <paramref name="destination"/>: entry <c>i</c> is the length from the start to the start of
    /// segment <c>i</c>, so entry 0 is 0 and the last entry is the total length.
    /// </summary>
    /// <param name="destination">The buffer to write to; size it with <see cref="GetArcLengthTableLength"/>.</param>
    /// <param name="written">The number of entries written, or 0 if the buffer is too small.</param>
    /// <returns><see langword="true"/> if the table was written; <see langword="false"/> if <paramref name="destination"/> is too small.</returns>
    public bool TryBuildArcLengthTable(Span<float> destination, out int written)
    {
        int n = SegmentCount;
        if (destination.Length < n + 1)
        {
            written = 0;
            return false;
        }

        float total = 0f;
        destination[0] = 0f;
        for (int i = 0; i < n; i++)
        {
            total += Segment(i).Length;
            destination[i + 1] = total;
        }

        written = n + 1;
        return true;
    }

    // ---- Formatting ----

    /// <summary>
    /// Returns the view formatted as <c>PathView2D { SegmentCount = n }</c> using the invariant
    /// culture. The control points are not listed.
    /// </summary>
    /// <returns>A string representation of the view.</returns>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "PathView2D {{ SegmentCount = {0} }}", SegmentCount);

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CubicBezier2D Segment(int index)
    {
        int i = 3 * index;
        return CubicBezier2D.CreateUnchecked(_points[i], _points[i + 1], _points[i + 2], _points[i + 3]);
    }

    // Maps a global parameter to a segment index and that segment's local parameter.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int Locate(float t, out float local)
    {
        int n = SegmentCount;
        float scaled = t * n;
        int index = (int)MathF.Floor(scaled);
        if (index < 0)
        {
            index = 0;
        }
        else if (index >= n)
        {
            index = n - 1;
        }

        local = scaled - index;
        return index;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowBadCount(int count) =>
        throw new ArgumentException(
            $"A cubic Bézier path needs 3n + 1 control points with n ≥ 1, but {count} were given.", "controlPoints");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowSegmentIndex(int index, int count) =>
        throw new ArgumentOutOfRangeException(nameof(index), index, $"Segment index must be in [0, {count}).");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowBadTable(int length, int expected) =>
        throw new ArgumentException(
            $"The arc-length table must have {expected} entries (SegmentCount + 1), but has {length}.", "arcLengthTable");
}
