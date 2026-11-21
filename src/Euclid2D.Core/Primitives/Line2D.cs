using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// An immutable, infinite, oriented line, stored as an origin point and a unit-length direction.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Points on the line are <c>Origin + t · Direction</c> for every real <c>t</c>; because
    /// <see cref="Direction"/> is unit length, <c>t</c> is a signed distance along the line from
    /// <see cref="Origin"/>.
    /// </para>
    /// <para>
    /// Coordinates follow the Euclid2D conventions: right-handed, y-up, counter-clockwise positive.
    /// The line is <b>oriented</b>: <see cref="Direction"/> defines which side is left. The left
    /// side is the side <see cref="Normal"/> (the direction rotated +π/2) points toward, and
    /// <see cref="SignedDistance(Point2D)"/> is positive there. <see cref="Reverse"/> swaps left
    /// and right.
    /// </para>
    /// <para>
    /// The public constructor validates and does not normalize: the direction must already be
    /// unit length. Use <see cref="FromPoints"/>, <see cref="FromPointAndDirection"/>,
    /// <see cref="FromPointAndAngle"/>, or <see cref="FromImplicit"/> to build a line from
    /// arbitrary input. <c>default(Line2D)</c> has a zero direction and is not a usable line; its
    /// <see cref="IsValid"/> is <see langword="false"/>.
    /// </para>
    /// <para>
    /// Equality (<c>==</c>, <see cref="Equals(Line2D)"/>, <see cref="GetHashCode"/>) is exact and
    /// compares the stored fields, so two descriptions of the same geometric line with different
    /// origins are not equal. Use <see cref="IsCoincident(in Line2D, bool)"/> to test whether two
    /// lines are the same geometric line, and <see cref="ApproximatelyEquals(in Line2D)"/> to
    /// compare computed values.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct Line2D : IEquatable<Line2D>
    {
        /// <summary>A point on the line; the point where the parameter <c>t</c> is 0.</summary>
        public Point2D Origin { get; }

        /// <summary>
        /// The unit-length direction of the line. It defines the line's orientation: the left side
        /// is counter-clockwise from it.
        /// </summary>
        public Vector2D Direction { get; }

        /// <summary>
        /// Creates a line through <paramref name="origin"/> along the unit vector
        /// <paramref name="direction"/>.
        /// </summary>
        /// <param name="origin">A point on the line. Must be finite.</param>
        /// <param name="direction">
        /// The direction of the line. Must be finite and unit length (within
        /// <see cref="Math2D.DefaultTolerance"/>); it is not normalized. Use
        /// <see cref="FromPointAndDirection"/> for a direction of any non-zero length.
        /// </param>
        /// <exception cref="ArgumentException">
        /// <paramref name="origin"/> is not finite, or <paramref name="direction"/> is not finite or
        /// not unit length.
        /// </exception>
        public Line2D(Point2D origin, Vector2D direction)
        {
            Math2D.ValidateFinite(origin, nameof(origin));
            Math2D.ValidateUnitLength(direction, nameof(direction));

            Origin = origin;
            Direction = direction;
        }

        // The unused parameter only distinguishes this overload from the public constructor.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Line2D(Point2D origin, Vector2D direction, bool _)
        {
            Origin = origin;
            Direction = direction;
        }

        /// <summary>
        /// Creates a line without validating its fields. Intended for internal code whose results
        /// are already known to be valid (finite origin, unit-length direction).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Line2D CreateUnchecked(Point2D origin, Vector2D direction) =>
            new Line2D(origin, direction, false);

        // ---- Factories ----

        /// <summary>
        /// Creates the line through <paramref name="a"/> and <paramref name="b"/>, oriented from
        /// <paramref name="a"/> toward <paramref name="b"/>.
        /// </summary>
        /// <param name="a">The first point, which becomes <see cref="Origin"/>. Must be finite.</param>
        /// <param name="b">A second point on the line. Must be finite and distinct from <paramref name="a"/>.</param>
        /// <returns>A line with origin <paramref name="a"/> and direction <c>normalize(b − a)</c>.</returns>
        /// <exception cref="ArgumentException">
        /// Either point is not finite, or the points are closer than <see cref="Math2D.DefaultTolerance"/>
        /// (or so far apart that their difference overflows).
        /// </exception>
        public static Line2D FromPoints(Point2D a, Point2D b)
        {
            Math2D.ValidateFinite(a, nameof(a));
            Math2D.ValidateFinite(b, nameof(b));
            Math2D.ValidateDirection(b - a, nameof(b));

            return CreateUnchecked(a, (b - a).Normalize());
        }

        /// <summary>
        /// Creates the line through <paramref name="point"/> along <paramref name="direction"/>,
        /// normalizing the direction.
        /// </summary>
        /// <param name="point">A point on the line, which becomes <see cref="Origin"/>. Must be finite.</param>
        /// <param name="direction">The direction of the line. Need not be unit length, but must be finite and not nearly zero.</param>
        /// <returns>A line with origin <paramref name="point"/> and direction <c>normalize(direction)</c>.</returns>
        /// <exception cref="ArgumentException">
        /// <paramref name="point"/> is not finite, or <paramref name="direction"/> is not finite or is
        /// nearly zero (see <see cref="Vector2D.IsNearlyZero"/>).
        /// </exception>
        public static Line2D FromPointAndDirection(Point2D point, Vector2D direction)
        {
            Math2D.ValidateFinite(point, nameof(point));
            Math2D.ValidateDirection(direction, nameof(direction));

            return CreateUnchecked(point, direction.Normalize());
        }

        /// <summary>
        /// Creates the line through <paramref name="point"/> whose direction makes the angle
        /// <paramref name="radians"/> with +x, measured counter-clockwise.
        /// </summary>
        /// <param name="point">A point on the line, which becomes <see cref="Origin"/>. Must be finite.</param>
        /// <param name="radians">The direction angle in radians, counter-clockwise from +x. Must be finite.</param>
        /// <returns>A line with origin <paramref name="point"/> and direction (cos θ, sin θ).</returns>
        /// <exception cref="ArgumentException"><paramref name="point"/> or <paramref name="radians"/> is not finite.</exception>
        public static Line2D FromPointAndAngle(Point2D point, float radians)
        {
            Math2D.ValidateFinite(point, nameof(point));

            return CreateUnchecked(point, Vector2D.FromAngle(radians));
        }

        /// <summary>
        /// Creates the line satisfying the implicit equation <c>a·x + b·y + c = 0</c>.
        /// </summary>
        /// <remarks>
        /// The resulting line is oriented so that <see cref="Normal"/> points along (a, b): points
        /// where <c>a·x + b·y + c &gt; 0</c> are on the left. <see cref="Origin"/> is the point of
        /// the line closest to the coordinate origin. This is the inverse of
        /// <see cref="ToImplicit"/>, up to a positive scale factor on the coefficients.
        /// </remarks>
        /// <param name="a">The x coefficient. Must be finite.</param>
        /// <param name="b">The y coefficient. Must be finite; (a, b) must not be nearly zero.</param>
        /// <param name="c">The constant term. Must be finite.</param>
        /// <returns>The line <c>a·x + b·y + c = 0</c>.</returns>
        /// <exception cref="ArgumentException">
        /// A coefficient is not finite, (a, b) is nearly zero so the equation does not describe a
        /// line, or the line is too far from the coordinate origin to represent.
        /// </exception>
        public static Line2D FromImplicit(float a, float b, float c)
        {
            Math2D.ValidateFinite(a, nameof(a));
            Math2D.ValidateFinite(b, nameof(b));
            Math2D.ValidateFinite(c, nameof(c));

            var coefficients = Vector2D.CreateUnchecked(a, b);
            if (coefficients.IsNearlyZero)
            {
                ThrowDegenerateImplicit();
            }

            Vector2D normal = coefficients.Normalize();
            float distance = c / coefficients.Magnitude;
            Point2D origin = Point2D.Origin - normal * distance;
            if (!origin.IsValid)
            {
                ThrowImplicitTooFar();
            }

            // The direction is the right perpendicular of the normal, so that the normal is the
            // direction's left perpendicular.
            return CreateUnchecked(origin, normal.PerpendicularRight());
        }

        // ---- Properties ----

        /// <summary>
        /// <see langword="true"/> if <see cref="Origin"/> and <see cref="Direction"/> are finite and
        /// <see cref="Direction"/> is unit length; that is, if the public constructor would accept
        /// these fields.
        /// </summary>
        /// <remarks><c>default(Line2D)</c> has a zero direction, so its <see cref="IsValid"/> is <see langword="false"/>.</remarks>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Origin.IsValid && Direction.IsValid && Direction.IsNormalized;
        }

        /// <summary>
        /// The unit normal pointing to the left of the line: <see cref="Direction"/> rotated +π/2
        /// (counter-clockwise).
        /// </summary>
        public Vector2D Normal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Direction.PerpendicularLeft();
        }

        // ---- Points and parameters ----

        /// <summary>
        /// Returns the point at signed distance <paramref name="t"/> along the line from
        /// <see cref="Origin"/>.
        /// </summary>
        /// <param name="t">
        /// The signed distance from <see cref="Origin"/>, in length units; positive values lie in the
        /// direction of <see cref="Direction"/>. Must be finite.
        /// </param>
        /// <returns>The point <c>Origin + t · Direction</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D GetPoint(float t)
        {
            Math2D.ValidateFinite(t, nameof(t));
            return Origin + Direction * t;
        }

        /// <summary>
        /// Returns the signed perpendicular distance from the line to <paramref name="point"/>.
        /// </summary>
        /// <remarks>
        /// Computed as <c>cross(Direction, point − Origin)</c>. Positive when the point is to the
        /// left of the line (counter-clockwise from <see cref="Direction"/>), negative when it is to
        /// the right, and zero on the line. Because <see cref="Direction"/> is unit length, the
        /// result is in length units.
        /// </remarks>
        /// <param name="point">The point to measure.</param>
        /// <returns>The signed distance; positive on the left.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float SignedDistance(Point2D point) => Vector2D.Cross(Direction, point - Origin);

        /// <summary>
        /// Returns the (unsigned) perpendicular distance from the line to <paramref name="point"/>.
        /// </summary>
        /// <param name="point">The point to measure.</param>
        /// <returns>The non-negative distance from <paramref name="point"/> to the closest point on the line.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(Point2D point) => MathF.Abs(SignedDistance(point));

        /// <summary>
        /// Returns the point on the line closest to <paramref name="point"/>: its orthogonal
        /// projection onto the line.
        /// </summary>
        /// <param name="point">The point to project.</param>
        /// <returns>The closest point on the line.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Point2D ClosestPoint(Point2D point) =>
            Origin + Direction * Vector2D.Dot(point - Origin, Direction);

        /// <summary>
        /// Classifies which side of the line <paramref name="point"/> lies on, treating points
        /// within <see cref="Math2D.DefaultTolerance"/> (1e-5) of the line as on it.
        /// </summary>
        /// <param name="point">The point to classify.</param>
        /// <returns>
        /// <see cref="LineSide.Left"/> if the point is counter-clockwise from <see cref="Direction"/>,
        /// <see cref="LineSide.Right"/> if clockwise, or <see cref="LineSide.On"/> if its distance
        /// from the line is at most the default tolerance.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LineSide SideOf(Point2D point) => Classify(SignedDistance(point), Math2D.DefaultTolerance);

        /// <summary>
        /// Classifies which side of the line <paramref name="point"/> lies on, treating points
        /// within <paramref name="tolerance"/> of the line as on it.
        /// </summary>
        /// <param name="point">The point to classify.</param>
        /// <param name="tolerance">
        /// The maximum distance from the line, in length units, at which a point counts as on it.
        /// Must be non-negative. A tolerance of 0 classifies by the exact sign of
        /// <see cref="SignedDistance(Point2D)"/>.
        /// </param>
        /// <returns>
        /// <see cref="LineSide.Left"/>, <see cref="LineSide.Right"/>, or <see cref="LineSide.On"/>
        /// if the point's distance from the line is at most <paramref name="tolerance"/>.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LineSide SideOf(Point2D point, float tolerance)
        {
            Math2D.ValidateTolerance(tolerance, nameof(tolerance));
            return Classify(SignedDistance(point), tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static LineSide Classify(float signedDistance, float tolerance) =>
            signedDistance > tolerance ? LineSide.Left
            : signedDistance < -tolerance ? LineSide.Right
            : LineSide.On;

        // ---- Conversions ----

        /// <summary>
        /// Returns the coefficients (a, b, c) of the implicit equation <c>a·x + b·y + c = 0</c>
        /// describing this line.
        /// </summary>
        /// <remarks>
        /// (a, b) equals <see cref="Normal"/>, so it is unit length and <c>a·x + b·y + c</c> evaluated
        /// at a point equals <see cref="SignedDistance(Point2D)"/>: positive on the left.
        /// </remarks>
        /// <returns>The coefficients, with <c>(A, B) = Normal</c> and <c>C = −Normal · Origin</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (float A, float B, float C) ToImplicit()
        {
            Vector2D normal = Normal;
            return (normal.X, normal.Y, -(normal.X * Origin.X + normal.Y * Origin.Y));
        }

        /// <summary>
        /// Returns the same geometric line with the opposite orientation: the same
        /// <see cref="Origin"/> and the negated <see cref="Direction"/>. Left and right are swapped.
        /// </summary>
        /// <returns>The reversed line.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Line2D Reverse() => CreateUnchecked(Origin, -Direction);

        // ---- Geometric comparison ----

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="other"/> describes the same geometric
        /// line as this one, regardless of origin, within <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        /// <param name="other">The line to compare with.</param>
        /// <param name="ignoreDirection">
        /// <see langword="false"/> (the default) to also require the same orientation;
        /// <see langword="true"/> to treat oppositely oriented lines as coincident.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the lines are parallel (the sine of the angle between them is less
        /// than the tolerance), <paramref name="other"/>'s origin lies within the tolerance of this
        /// line, and, unless <paramref name="ignoreDirection"/> is set, the directions agree.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsCoincident(in Line2D other, bool ignoreDirection = false) =>
            IsCoincidentCore(other, Math2D.DefaultTolerance, ignoreDirection);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="other"/> describes the same geometric
        /// line as this one, regardless of origin, within <paramref name="tolerance"/>.
        /// </summary>
        /// <param name="other">The line to compare with.</param>
        /// <param name="tolerance">
        /// Must be non-negative. Used both as the maximum distance (in length units) of
        /// <paramref name="other"/>'s origin from this line and as the maximum sine of the angle
        /// between the directions.
        /// </param>
        /// <param name="ignoreDirection">
        /// <see langword="false"/> (the default) to also require the same orientation;
        /// <see langword="true"/> to treat oppositely oriented lines as coincident.
        /// </param>
        /// <returns><see langword="true"/> if the lines coincide within <paramref name="tolerance"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsCoincident(in Line2D other, float tolerance, bool ignoreDirection = false)
        {
            Math2D.ValidateTolerance(tolerance, nameof(tolerance));
            return IsCoincidentCore(other, tolerance, ignoreDirection);
        }

        private bool IsCoincidentCore(in Line2D other, float tolerance, bool ignoreDirection)
        {
            // Both directions are unit length, so |cross| is the sine of the angle between them
            // (the scaled collinearity rule reduces to a plain comparison with the tolerance).
            if (!(MathF.Abs(Vector2D.Cross(Direction, other.Direction)) < tolerance))
            {
                return false;
            }

            if (!ignoreDirection && Vector2D.Dot(Direction, other.Direction) < 0f)
            {
                return false;
            }

            return MathF.Abs(SignedDistance(other.Origin)) < tolerance;
        }

        // ---- Approximate equality ----

        /// <summary>
        /// Returns <see langword="true"/> if the origins and the directions of the two lines each
        /// differ by less than <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        /// <remarks>
        /// Compares the stored fields. Use <see cref="IsCoincident(in Line2D, bool)"/> to test whether
        /// two lines are the same geometric line regardless of origin.
        /// </remarks>
        /// <param name="other">The line to compare with.</param>
        /// <returns><see langword="true"/> if both fields are approximately equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in Line2D other) =>
            Origin.ApproximatelyEquals(other.Origin) && Direction.ApproximatelyEquals(other.Direction);

        /// <summary>
        /// Returns <see langword="true"/> if the origins and the directions of the two lines each
        /// differ by less than <paramref name="tolerance"/>.
        /// </summary>
        /// <param name="other">The line to compare with.</param>
        /// <param name="tolerance">The maximum difference, in length units, for each field. Must be non-negative.</param>
        /// <returns><see langword="true"/> if both fields are approximately equal.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(in Line2D other, float tolerance) =>
            Origin.ApproximatelyEquals(other.Origin, tolerance) && Direction.ApproximatelyEquals(other.Direction, tolerance);

        // ---- Deconstruct, equality, formatting ----

        /// <summary>
        /// Deconstructs the line into its origin and direction.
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
        /// Exact comparison of the stored fields, following <see cref="float.Equals(float)"/>
        /// semantics (NaN equals NaN). Lines with different origins are not equal even if they are
        /// the same geometric line; see <see cref="IsCoincident(in Line2D, bool)"/>.
        /// </remarks>
        /// <param name="other">The line to compare with.</param>
        /// <returns><see langword="true"/> if the lines are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Line2D other) => Origin.Equals(other.Origin) && Direction.Equals(other.Direction);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Line2D"/> exactly
        /// equal to this line.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an exactly equal <see cref="Line2D"/>.</returns>
        public override bool Equals(object? obj) => obj is Line2D other && Equals(other);

        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(Line2D)"/>.
        /// </summary>
        /// <returns>A hash code for this line.</returns>
        public override int GetHashCode() => HashCode.Combine(
            Math2D.NormalizeForHash(Origin.X), Math2D.NormalizeForHash(Origin.Y),
            Math2D.NormalizeForHash(Direction.X), Math2D.NormalizeForHash(Direction.Y));

        /// <summary>
        /// Returns the line formatted as <c>Line2D { Origin = (x, y), Direction = &lt;x, y&gt; }</c>
        /// using the invariant culture.
        /// </summary>
        /// <returns>A string representation of the line.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "Line2D {{ Origin = {0}, Direction = {1} }}", Origin, Direction);

        // ---- Operators ----

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in Line2D)"/> for computed values.
        /// </summary>
        /// <remarks>Follows IEEE semantics: a NaN component never compares equal.</remarks>
        /// <param name="left">The first line.</param>
        /// <param name="right">The second line.</param>
        /// <returns><see langword="true"/> if the origins and directions are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(in Line2D left, in Line2D right) =>
            left.Origin == right.Origin && left.Direction == right.Direction;

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(in Line2D)"/> for computed values.
        /// </summary>
        /// <param name="left">The first line.</param>
        /// <param name="right">The second line.</param>
        /// <returns><see langword="true"/> if the origins or directions differ.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(in Line2D left, in Line2D right) => !(left == right);

        // ---- Throw helpers ----

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowDegenerateImplicit() =>
            throw new ArgumentException(
                "Coefficients a and b must not both be nearly zero; the equation does not describe a line.", "b");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowImplicitTooFar() =>
            throw new ArgumentException("The line is too far from the coordinate origin to represent.", "c");
    }
}
