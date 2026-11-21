using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// An immutable, finite, directed line segment from <see cref="Start"/> to <see cref="End"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Coordinates follow the Euclid2D conventions: right-handed, y-up, counter-clockwise positive.
    /// The segment is directed from <see cref="Start"/> to <see cref="End"/>; this fixes the sign
    /// of <see cref="Direction"/> and which side <see cref="Normal"/> points to. For an edge of a
    /// counter-clockwise polygon, <see cref="Normal"/> (the left normal) points inward.
    /// </para>
    /// <para>
    /// A segment whose endpoints coincide is allowed. It is <b>degenerate</b> (see
    /// <see cref="IsDegenerate"/>): it behaves as a single point in distance queries, and its
    /// <see cref="Direction"/> and <see cref="Normal"/> are <see cref="Vector2D.Zero"/>.
    /// </para>
    /// <para>
    /// Equality (<c>==</c>, <see cref="Equals(LineSegment2D)"/>, <see cref="GetHashCode"/>) is
    /// exact and order-sensitive: a segment and its <see cref="Reverse"/> are not equal. Use
    /// <see cref="ApproximatelyEquals(in LineSegment2D)"/> to compare computed values.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct LineSegment2D : IEquatable<LineSegment2D>
    {
        /// <summary>The start point of the segment.</summary>
        public Point2D Start { get; }

        /// <summary>The end point of the segment.</summary>
        public Point2D End { get; }

        /// <summary>
        /// Creates the segment from <paramref name="start"/> to <paramref name="end"/>.
        /// </summary>
        /// <param name="start">The start point. Must be finite.</param>
        /// <param name="end">The end point. Must be finite. May equal <paramref name="start"/> (a degenerate segment).</param>
        /// <exception cref="ArgumentException"><paramref name="start"/> or <paramref name="end"/> is not finite.</exception>
        public LineSegment2D(Point2D start, Point2D end)
        {
            Math2D.ValidateFinite(start, nameof(start));
            Math2D.ValidateFinite(end, nameof(end));

            Start = start;
            End = end;
        }

        // The unused parameter only distinguishes this overload from the public constructor.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private LineSegment2D(Point2D start, Point2D end, bool _)
        {
            Start = start;
            End = end;
        }

        /// <summary>
        /// Creates a segment without validating its endpoints. Intended for internal code whose
        /// results are already known to be valid.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static LineSegment2D CreateUnchecked(Point2D start, Point2D end) =>
            new LineSegment2D(start, end, false);

        // ---- Properties ----

        /// <summary>
        /// <see langword="true"/> if both endpoints are finite (no NaN or infinite coordinates).
        /// </summary>
        /// <remarks>
        /// Segments built with the public constructor are always valid. A degenerate (zero-length)
        /// segment is valid.
        /// </remarks>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Start.IsValid && End.IsValid;
        }

        /// <summary>The displacement from <see cref="Start"/> to <see cref="End"/>: <c>End − Start</c>. Not normalized.</summary>
        public Vector2D Displacement
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => End - Start;
        }

        /// <summary>The length of the segment.</summary>
        public float Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Start.DistanceTo(End);
        }

        /// <summary>The squared length of the segment.</summary>
        /// <remarks>Cheaper than <see cref="Length"/> because it avoids a square root.</remarks>
        public float LengthSquared
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Start.DistanceSquaredTo(End);
        }

        /// <summary>The point halfway between <see cref="Start"/> and <see cref="End"/>.</summary>
        public Point2D Midpoint
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Point2D.Midpoint(Start, End);
        }

        /// <summary>
        /// <see langword="true"/> if the segment is shorter than <see cref="Math2D.DefaultTolerance"/>
        /// (1e-5), so it has no reliable direction and behaves as a point.
        /// </summary>
        public bool IsDegenerate
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => LengthSquared < Math2D.DefaultTolerance * Math2D.DefaultTolerance;
        }

        /// <summary>
        /// The unit direction from <see cref="Start"/> toward <see cref="End"/>, or
        /// <see cref="Vector2D.Zero"/> if the segment is degenerate (see <see cref="IsDegenerate"/>).
        /// </summary>
        public Vector2D Direction
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Displacement.NormalizeSafe();
        }

        /// <summary>
        /// The unit normal pointing to the left of the segment (its <see cref="Direction"/> rotated
        /// +π/2, counter-clockwise), or <see cref="Vector2D.Zero"/> if the segment is degenerate.
        /// </summary>
        /// <remarks>
        /// For an edge of a counter-clockwise polygon this points inward; the outward normal is its
        /// negation.
        /// </remarks>
        public Vector2D Normal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Direction.PerpendicularLeft();
        }

        // ---- Points ----

        /// <summary>
        /// Returns the point at normalized parameter <paramref name="t"/> along the segment.
        /// </summary>
        /// <remarks>
        /// <paramref name="t"/> is not clamped, matching <see cref="Point2D.Lerp"/>: <c>t = 0</c>
        /// returns <see cref="Start"/>, <c>t = 1</c> returns <see cref="End"/>, and values outside
        /// [0, 1] extrapolate along the supporting line, beyond the segment.
        /// </remarks>
        /// <param name="t">The normalized parameter (0 at <see cref="Start"/>, 1 at <see cref="End"/>). Must be finite.</param>
        /// <returns>The point <c>Start + t · (End − Start)</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D GetPoint(float t) => Point2D.Lerp(Start, End, t);

        /// <summary>
        /// Returns the point on the segment closest to <paramref name="point"/>.
        /// </summary>
        /// <remarks>
        /// The orthogonal projection onto the supporting line, clamped to the segment. Projections
        /// beyond an end return that endpoint exactly. A degenerate segment returns
        /// <see cref="Start"/>.
        /// </remarks>
        /// <param name="point">The point to project.</param>
        /// <returns>The closest point on the segment.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D ClosestPoint(Point2D point)
        {
            Vector2D d = End - Start;
            float lengthSquared = d.MagnitudeSquared;
            if (lengthSquared < Math2D.DefaultTolerance * Math2D.DefaultTolerance)
            {
                return Start;
            }

            float t = Vector2D.Dot(point - Start, d) / lengthSquared;
            if (t <= 0f)
            {
                return Start;
            }

            if (t >= 1f)
            {
                return End;
            }

            return Start + d * t;
        }

        /// <summary>
        /// Returns the distance from <paramref name="point"/> to the closest point on the segment.
        /// </summary>
        /// <param name="point">The point to measure.</param>
        /// <returns>The non-negative distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(Point2D point) => point.DistanceTo(ClosestPoint(point));

        /// <summary>
        /// Returns the squared distance from <paramref name="point"/> to the closest point on the segment.
        /// </summary>
        /// <remarks>Cheaper than <see cref="DistanceTo"/> because it avoids a square root.</remarks>
        /// <param name="point">The point to measure.</param>
        /// <returns>The non-negative squared distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(Point2D point) => point.DistanceSquaredTo(ClosestPoint(point));

        // ---- Conversions ----

        /// <summary>
        /// Returns the same segment traversed in the opposite direction: from <see cref="End"/> to
        /// <see cref="Start"/>. <see cref="Direction"/> and <see cref="Normal"/> are negated.
        /// </summary>
        /// <returns>The reversed segment.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LineSegment2D Reverse() => CreateUnchecked(End, Start);

        /// <summary>
        /// Returns the infinite line containing this segment, with origin <see cref="Start"/> and
        /// oriented from <see cref="Start"/> toward <see cref="End"/>.
        /// </summary>
        /// <returns>The supporting line of the segment.</returns>
        /// <exception cref="InvalidOperationException">
        /// The segment is degenerate (see <see cref="IsDegenerate"/>), so it does not determine a line.
        /// </exception>
        public Line2D ToLine()
        {
            Vector2D d = End - Start;
            if (d.IsNearlyZero)
            {
                ThrowDegenerate();
            }

            return Line2D.CreateUnchecked(Start, d.Normalize());
        }

        // ---- Approximate equality ----

        /// <summary>
        /// Returns <see langword="true"/> if the start points and the end points of the two segments
        /// are each closer than <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        /// <remarks>Order-sensitive: a segment is not approximately equal to its <see cref="Reverse"/>.</remarks>
        /// <param name="other">The segment to compare with.</param>
        /// <returns><see langword="true"/> if both endpoints are approximately equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in LineSegment2D other) =>
            Start.ApproximatelyEquals(other.Start) && End.ApproximatelyEquals(other.End);

        /// <summary>
        /// Returns <see langword="true"/> if the start points and the end points of the two segments
        /// are each closer than <paramref name="tolerance"/>.
        /// </summary>
        /// <remarks>Order-sensitive: a segment is not approximately equal to its <see cref="Reverse"/>.</remarks>
        /// <param name="other">The segment to compare with.</param>
        /// <param name="tolerance">The maximum distance, in length units, between corresponding endpoints. Must be non-negative.</param>
        /// <returns><see langword="true"/> if both endpoints are approximately equal.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in LineSegment2D other, float tolerance) =>
            Start.ApproximatelyEquals(other.Start, tolerance) && End.ApproximatelyEquals(other.End, tolerance);

        // ---- Deconstruct, equality, formatting ----

        /// <summary>
        /// Deconstructs the segment into its endpoints.
        /// </summary>
        /// <param name="start">The start point.</param>
        /// <param name="end">The end point.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out Point2D start, out Point2D end)
        {
            start = Start;
            end = End;
        }

        /// <summary>
        /// Returns <see langword="true"/> if the start points and end points are exactly equal.
        /// </summary>
        /// <remarks>
        /// Exact, order-sensitive comparison following <see cref="float.Equals(float)"/> semantics
        /// (NaN equals NaN). Use <see cref="ApproximatelyEquals(in LineSegment2D)"/> for computed values.
        /// </remarks>
        /// <param name="other">The segment to compare with.</param>
        /// <returns><see langword="true"/> if the segments are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(LineSegment2D other) => Start.Equals(other.Start) && End.Equals(other.End);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="LineSegment2D"/>
        /// exactly equal to this segment.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an exactly equal <see cref="LineSegment2D"/>.</returns>
        public override bool Equals(object? obj) => obj is LineSegment2D other && Equals(other);

        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(LineSegment2D)"/>.
        /// </summary>
        /// <returns>A hash code for this segment.</returns>
        public override int GetHashCode() => HashCode.Combine(
            Math2D.NormalizeForHash(Start.X), Math2D.NormalizeForHash(Start.Y),
            Math2D.NormalizeForHash(End.X), Math2D.NormalizeForHash(End.Y));

        /// <summary>
        /// Returns the segment formatted as <c>LineSegment2D { Start = (x, y), End = (x, y) }</c>
        /// using the invariant culture.
        /// </summary>
        /// <returns>A string representation of the segment.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "LineSegment2D {{ Start = {0}, End = {1} }}", Start, End);

        // ---- Operators ----

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in LineSegment2D)"/> for computed values.
        /// </summary>
        /// <remarks>Order-sensitive. Follows IEEE semantics: a NaN coordinate never compares equal.</remarks>
        /// <param name="left">The first segment.</param>
        /// <param name="right">The second segment.</param>
        /// <returns><see langword="true"/> if the start points and end points are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(in LineSegment2D left, in LineSegment2D right) =>
            left.Start == right.Start && left.End == right.End;

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in LineSegment2D)"/> for computed values.
        /// </summary>
        /// <param name="left">The first segment.</param>
        /// <param name="right">The second segment.</param>
        /// <returns><see langword="true"/> if either endpoint differs.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(in LineSegment2D left, in LineSegment2D right) => !(left == right);

        // ---- Throw helpers ----

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowDegenerate() =>
            throw new InvalidOperationException("A degenerate (zero-length) segment does not determine a line.");
    }
}
