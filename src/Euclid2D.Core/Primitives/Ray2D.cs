using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// An immutable half-line that starts at an origin point and extends forever along a
    /// unit-length direction.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Points on the ray are <c>Origin + t · Direction</c> for <c>t ≥ 0</c>; because
    /// <see cref="Direction"/> is unit length, <c>t</c> is the distance travelled from
    /// <see cref="Origin"/>. A ray stores the same fields as <see cref="Line2D"/>, with travel
    /// limited to <c>t ≥ 0</c>.
    /// </para>
    /// <para>
    /// Coordinates follow the Euclid2D conventions: right-handed, y-up, angles in radians measured
    /// counter-clockwise from +x.
    /// </para>
    /// <para>
    /// The public constructor validates and does not normalize: the direction must already be unit
    /// length. Use <see cref="FromPoints"/>, <see cref="FromPointAndDirection"/>, or
    /// <see cref="FromPointAndAngle"/> to build a ray from arbitrary input. <c>default(Ray2D)</c>
    /// has a zero direction and is not a usable ray; its <see cref="IsValid"/> is
    /// <see langword="false"/>.
    /// </para>
    /// <para>
    /// Equality (<c>==</c>, <see cref="Equals(Ray2D)"/>, <see cref="GetHashCode"/>) is exact.
    /// Use <see cref="ApproximatelyEquals(in Ray2D)"/> to compare computed values.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct Ray2D : IEquatable<Ray2D>
    {
        /// <summary>The point where the ray starts (distance 0).</summary>
        public Point2D Origin { get; }

        /// <summary>The unit-length direction in which the ray travels.</summary>
        public Vector2D Direction { get; }

        /// <summary>
        /// Creates a ray starting at <paramref name="origin"/> and travelling along the unit vector
        /// <paramref name="direction"/>.
        /// </summary>
        /// <param name="origin">The start point of the ray. Must be finite.</param>
        /// <param name="direction">
        /// The direction of travel. Must be finite and unit length (within
        /// <see cref="Math2D.DefaultTolerance"/>); it is not normalized. Use
        /// <see cref="FromPointAndDirection"/> for a direction of any non-zero length.
        /// </param>
        /// <exception cref="ArgumentException">
        /// <paramref name="origin"/> is not finite, or <paramref name="direction"/> is not finite or
        /// not unit length.
        /// </exception>
        public Ray2D(Point2D origin, Vector2D direction)
        {
            Math2D.ValidateFinite(origin, nameof(origin));
            Math2D.ValidateUnitLength(direction, nameof(direction));

            Origin = origin;
            Direction = direction;
        }

        // The unused parameter only distinguishes this overload from the public constructor.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Ray2D(Point2D origin, Vector2D direction, bool _)
        {
            Origin = origin;
            Direction = direction;
        }

        /// <summary>
        /// Creates a ray without validating its fields. Intended for internal code whose results
        /// are already known to be valid (finite origin, unit-length direction).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Ray2D CreateUnchecked(Point2D origin, Vector2D direction) =>
            new Ray2D(origin, direction, false);

        // ---- Factories ----

        /// <summary>
        /// Creates the ray starting at <paramref name="origin"/> and passing through
        /// <paramref name="through"/>.
        /// </summary>
        /// <param name="origin">The start point of the ray. Must be finite.</param>
        /// <param name="through">A point the ray passes through. Must be finite and distinct from <paramref name="origin"/>.</param>
        /// <returns>A ray with origin <paramref name="origin"/> and direction <c>normalize(through − origin)</c>.</returns>
        /// <exception cref="ArgumentException">
        /// Either point is not finite, or the points are closer than <see cref="Math2D.DefaultTolerance"/>
        /// (or so far apart that their difference overflows).
        /// </exception>
        public static Ray2D FromPoints(Point2D origin, Point2D through)
        {
            Math2D.ValidateFinite(origin, nameof(origin));
            Math2D.ValidateFinite(through, nameof(through));
            Math2D.ValidateDirection(through - origin, nameof(through));

            return CreateUnchecked(origin, (through - origin).Normalize());
        }

        /// <summary>
        /// Creates the ray starting at <paramref name="origin"/> and travelling along
        /// <paramref name="direction"/>, normalizing the direction.
        /// </summary>
        /// <param name="origin">The start point of the ray. Must be finite.</param>
        /// <param name="direction">The direction of travel. Need not be unit length, but must be finite and not nearly zero.</param>
        /// <returns>A ray with origin <paramref name="origin"/> and direction <c>normalize(direction)</c>.</returns>
        /// <exception cref="ArgumentException">
        /// <paramref name="origin"/> is not finite, or <paramref name="direction"/> is not finite or is
        /// nearly zero (see <see cref="Vector2D.IsNearlyZero"/>).
        /// </exception>
        public static Ray2D FromPointAndDirection(Point2D origin, Vector2D direction)
        {
            Math2D.ValidateFinite(origin, nameof(origin));
            Math2D.ValidateDirection(direction, nameof(direction));

            return CreateUnchecked(origin, direction.Normalize());
        }

        /// <summary>
        /// Creates the ray starting at <paramref name="origin"/> and travelling at the angle
        /// <paramref name="radians"/>, measured counter-clockwise from +x.
        /// </summary>
        /// <param name="origin">The start point of the ray. Must be finite.</param>
        /// <param name="radians">The direction angle in radians, counter-clockwise from +x. Must be finite.</param>
        /// <returns>A ray with origin <paramref name="origin"/> and direction (cos θ, sin θ).</returns>
        /// <exception cref="ArgumentException"><paramref name="origin"/> or <paramref name="radians"/> is not finite.</exception>
        public static Ray2D FromPointAndAngle(Point2D origin, float radians)
        {
            Math2D.ValidateFinite(origin, nameof(origin));

            return CreateUnchecked(origin, Vector2D.FromAngle(radians));
        }

        // ---- Properties ----

        /// <summary>
        /// <see langword="true"/> if <see cref="Origin"/> and <see cref="Direction"/> are finite and
        /// <see cref="Direction"/> is unit length; that is, if the public constructor would accept
        /// these fields.
        /// </summary>
        /// <remarks><c>default(Ray2D)</c> has a zero direction, so its <see cref="IsValid"/> is <see langword="false"/>.</remarks>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Origin.IsValid && Direction.IsValid && Direction.IsNormalized;
        }

        // ---- Points ----

        /// <summary>
        /// Returns the point reached after travelling <paramref name="distance"/> along the ray.
        /// </summary>
        /// <param name="distance">The distance from <see cref="Origin"/>, in length units. Must be finite and non-negative.</param>
        /// <returns>The point <c>Origin + distance · Direction</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="distance"/> is NaN or infinite.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> is negative; the ray does not extend behind its origin.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D GetPoint(float distance)
        {
            Math2D.ValidateFinite(distance, nameof(distance));
            if (distance < 0f)
            {
                ThrowNegativeDistance(distance);
            }

            return Origin + Direction * distance;
        }

        /// <summary>
        /// Returns the point on the ray closest to <paramref name="point"/>.
        /// </summary>
        /// <remarks>
        /// This is the orthogonal projection onto the ray's supporting line when that projection
        /// lies ahead of the origin, and <see cref="Origin"/> otherwise.
        /// </remarks>
        /// <param name="point">The point to project.</param>
        /// <returns>The closest point on the ray.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D ClosestPoint(Point2D point)
        {
            float t = Vector2D.Dot(point - Origin, Direction);
            return t > 0f ? Origin + Direction * t : Origin;
        }

        /// <summary>
        /// Returns the distance from <paramref name="point"/> to the closest point on the ray.
        /// </summary>
        /// <param name="point">The point to measure.</param>
        /// <returns>The non-negative distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(Point2D point) => point.DistanceTo(ClosestPoint(point));

        /// <summary>
        /// Returns the squared distance from <paramref name="point"/> to the closest point on the ray.
        /// </summary>
        /// <remarks>Cheaper than <see cref="DistanceTo"/> because it avoids a square root.</remarks>
        /// <param name="point">The point to measure.</param>
        /// <returns>The non-negative squared distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(Point2D point) => point.DistanceSquaredTo(ClosestPoint(point));

        // ---- Conversions ----

        /// <summary>
        /// Returns the infinite line containing this ray, with the same origin and orientation.
        /// </summary>
        /// <returns>A <see cref="Line2D"/> with this ray's <see cref="Origin"/> and <see cref="Direction"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Line2D ToLine() => Line2D.CreateUnchecked(Origin, Direction);

        // ---- Approximate equality ----

        /// <summary>
        /// Returns <see langword="true"/> if the origins and the directions of the two rays each
        /// differ by less than <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        /// <param name="other">The ray to compare with.</param>
        /// <returns><see langword="true"/> if both fields are approximately equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in Ray2D other) =>
            Origin.ApproximatelyEquals(other.Origin) && Direction.ApproximatelyEquals(other.Direction);

        /// <summary>
        /// Returns <see langword="true"/> if the origins and the directions of the two rays each
        /// differ by less than <paramref name="tolerance"/>.
        /// </summary>
        /// <param name="other">The ray to compare with.</param>
        /// <param name="tolerance">The maximum difference, in length units, for each field. Must be non-negative.</param>
        /// <returns><see langword="true"/> if both fields are approximately equal.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in Ray2D other, float tolerance) =>
            Origin.ApproximatelyEquals(other.Origin, tolerance) && Direction.ApproximatelyEquals(other.Direction, tolerance);

        // ---- Deconstruct, equality, formatting ----

        /// <summary>
        /// Deconstructs the ray into its origin and direction.
        /// </summary>
        /// <param name="origin">The origin.</param>
        /// <param name="direction">The unit direction.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out Point2D origin, out Vector2D direction)
        {
            origin = Origin;
            direction = Direction;
        }

        /// <summary>
        /// Returns <see langword="true"/> if the origins and directions are exactly equal.
        /// </summary>
        /// <remarks>
        /// Exact comparison following <see cref="float.Equals(float)"/> semantics (NaN equals NaN).
        /// Use <see cref="ApproximatelyEquals(in Ray2D)"/> for computed values.
        /// </remarks>
        /// <param name="other">The ray to compare with.</param>
        /// <returns><see langword="true"/> if the rays are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Ray2D other) => Origin.Equals(other.Origin) && Direction.Equals(other.Direction);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Ray2D"/> exactly
        /// equal to this ray.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an exactly equal <see cref="Ray2D"/>.</returns>
        public override bool Equals(object? obj) => obj is Ray2D other && Equals(other);

        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(Ray2D)"/>.
        /// </summary>
        /// <returns>A hash code for this ray.</returns>
        public override int GetHashCode() => HashCode.Combine(
            Math2D.NormalizeForHash(Origin.X), Math2D.NormalizeForHash(Origin.Y),
            Math2D.NormalizeForHash(Direction.X), Math2D.NormalizeForHash(Direction.Y));

        /// <summary>
        /// Returns the ray formatted as <c>Ray2D { Origin = (x, y), Direction = &lt;x, y&gt; }</c>
        /// using the invariant culture.
        /// </summary>
        /// <returns>A string representation of the ray.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "Ray2D {{ Origin = {0}, Direction = {1} }}", Origin, Direction);

        // ---- Operators ----

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in Ray2D)"/> for computed values.
        /// </summary>
        /// <remarks>Follows IEEE semantics: a NaN component never compares equal.</remarks>
        /// <param name="left">The first ray.</param>
        /// <param name="right">The second ray.</param>
        /// <returns><see langword="true"/> if the origins and directions are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(in Ray2D left, in Ray2D right) =>
            left.Origin == right.Origin && left.Direction == right.Direction;

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in Ray2D)"/> for computed values.
        /// </summary>
        /// <param name="left">The first ray.</param>
        /// <param name="right">The second ray.</param>
        /// <returns><see langword="true"/> if the origins or directions differ.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(in Ray2D left, in Ray2D right) => !(left == right);

        // ---- Throw helpers ----

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNegativeDistance(float distance) =>
            throw new ArgumentOutOfRangeException(nameof(distance), distance, "Distance along a ray must be non-negative.");
    }
}
