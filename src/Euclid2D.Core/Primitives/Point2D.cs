using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// An immutable absolute position (x, y) in the 2D Euclidean plane.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Coordinates follow the Euclid2D conventions: a right-handed, y-up system with +x to the
    /// right and +y up. Coordinates are unitless.
    /// </para>
    /// <para>
    /// A point is a location, not a displacement. Displacements and directions are represented
    /// by <see cref="Vector2D"/>, so that point − point yields a vector and point ± vector yields
    /// a point, while point + point is not defined.
    /// </para>
    /// <para>
    /// Equality (<c>==</c>, <see cref="Equals(Point2D)"/>, <see cref="GetHashCode"/>) is exact.
    /// Use <see cref="ApproximatelyEquals(Point2D)"/> to compare computed values.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct Point2D : IEquatable<Point2D>
    {
        /// <summary>The x-coordinate (positive to the right).</summary>
        public float X { get; }

        /// <summary>The y-coordinate (positive upward).</summary>
        public float Y { get; }

        /// <summary>
        /// Creates a point at (<paramref name="x"/>, <paramref name="y"/>).
        /// </summary>
        /// <param name="x">The x-coordinate (positive to the right). Must be finite.</param>
        /// <param name="y">The y-coordinate (positive upward). Must be finite.</param>
        /// <exception cref="ArgumentException"><paramref name="x"/> or <paramref name="y"/> is NaN or infinite.</exception>
        public Point2D(float x, float y)
        {
            Math2D.ValidateFinite(x, nameof(x));
            Math2D.ValidateFinite(y, nameof(y));

            X = x;
            Y = y;
        }

        /// <summary>
        /// Creates a point without validation. For internal use where the coordinates are
        /// already known to be valid.
        /// </summary>
        // The unused parameter only distinguishes this overload from the public constructor.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Point2D(float x, float y, bool _)
        {
            X = x;
            Y = y;
        }

        /// <summary>
        /// Creates a point without validating its coordinates. Intended for internal code whose
        /// results are already known to be valid.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Point2D CreateUnchecked(float x, float y) => new Point2D(x, y, false);

        /// <summary>The origin, (0, 0).</summary>
        public static Point2D Origin
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        /// <summary>
        /// <see langword="true"/> if both coordinates are finite (neither NaN nor infinite).
        /// </summary>
        /// <remarks>
        /// Points built with the public constructor are always valid. This property detects
        /// invalid values that arise from arithmetic (for example, overflow to infinity).
        /// </remarks>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => float.IsFinite(X) && float.IsFinite(Y);
        }

        /// <summary>
        /// Returns the Euclidean distance from this point to <paramref name="other"/>.
        /// </summary>
        /// <param name="other">The other point.</param>
        /// <returns>The non-negative distance between the two points.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(Point2D other) => MathF.Sqrt(DistanceSquaredTo(other));

        /// <summary>
        /// Returns the squared Euclidean distance from this point to <paramref name="other"/>.
        /// </summary>
        /// <remarks>
        /// Cheaper than <see cref="DistanceTo"/> because it avoids a square root. Prefer it when
        /// comparing distances; compare against a squared threshold.
        /// </remarks>
        /// <param name="other">The other point.</param>
        /// <returns>The non-negative squared distance between the two points.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(Point2D other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Returns the point halfway between <paramref name="a"/> and <paramref name="b"/>.
        /// </summary>
        /// <param name="a">The first point.</param>
        /// <param name="b">The second point.</param>
        /// <returns>The midpoint of the segment from <paramref name="a"/> to <paramref name="b"/>.</returns>
        // Halving before adding keeps the result finite for any two finite points; (a + b) * 0.5
        // overflows to infinity when both coordinates are near float.MaxValue.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Point2D Midpoint(Point2D a, Point2D b) =>
            CreateUnchecked(a.X * 0.5f + b.X * 0.5f, a.Y * 0.5f + b.Y * 0.5f);

        /// <summary>
        /// Linearly interpolates between <paramref name="a"/> and <paramref name="b"/>.
        /// </summary>
        /// <remarks>
        /// <paramref name="t"/> is not clamped: <c>t = 0</c> returns <paramref name="a"/>,
        /// <c>t = 1</c> returns <paramref name="b"/>, and values outside [0, 1] extrapolate
        /// along the line through the two points.
        /// </remarks>
        /// <param name="a">The start point, returned when <paramref name="t"/> is 0.</param>
        /// <param name="b">The end point, returned when <paramref name="t"/> is 1.</param>
        /// <param name="t">The interpolation parameter. Must be finite.</param>
        /// <returns>The interpolated point <c>a + t · (b − a)</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Point2D Lerp(Point2D a, Point2D b, float t)
        {
            Math2D.ValidateFinite(t, nameof(t));

            return CreateUnchecked(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        /// <summary>
        /// Returns <see langword="true"/> if this point is closer than
        /// <see cref="Math2D.DefaultTolerance"/> (1e-5) to <paramref name="other"/>.
        /// </summary>
        /// <param name="other">The point to compare with.</param>
        /// <returns><see langword="true"/> if the distance between the points is less than the default tolerance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(Point2D other) =>
            DistanceSquaredTo(other) < Math2D.DefaultTolerance * Math2D.DefaultTolerance;

        /// <summary>
        /// Returns <see langword="true"/> if this point is closer than
        /// <paramref name="tolerance"/> to <paramref name="other"/>.
        /// </summary>
        /// <param name="other">The point to compare with.</param>
        /// <param name="tolerance">The maximum distance, in length units, at which the points are considered equal. Must be non-negative.</param>
        /// <returns><see langword="true"/> if the distance between the points is less than <paramref name="tolerance"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(Point2D other, float tolerance)
        {
            Math2D.ValidateTolerance(tolerance, nameof(tolerance));
            return DistanceSquaredTo(other) < tolerance * tolerance;
        }

        /// <summary>
        /// Deconstructs the point into its coordinates.
        /// </summary>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out float x, out float y)
        {
            x = X;
            y = Y;
        }

        /// <summary>
        /// Returns <see langword="true"/> if both coordinates are exactly equal.
        /// </summary>
        /// <remarks>
        /// Exact comparison following <see cref="float.Equals(float)"/> semantics (NaN equals NaN).
        /// Use <see cref="ApproximatelyEquals(Point2D)"/> for computed values.
        /// </remarks>
        /// <param name="other">The point to compare with.</param>
        /// <returns><see langword="true"/> if the points are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Point2D other) => X.Equals(other.X) && Y.Equals(other.Y);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Point2D"/>
        /// exactly equal to this point.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an exactly equal <see cref="Point2D"/>.</returns>
        public override bool Equals(object? obj) => obj is Point2D other && Equals(other);

        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(Point2D)"/>.
        /// </summary>
        /// <returns>A hash code for this point.</returns>
        public override int GetHashCode() => HashCode.Combine(Math2D.NormalizeForHash(X), Math2D.NormalizeForHash(Y));

        /// <summary>
        /// Returns the point formatted as <c>(x, y)</c> using the invariant culture.
        /// </summary>
        /// <returns>A string representation of the point.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "({0}, {1})", X, Y);

        /// <summary>
        /// Returns the displacement from <paramref name="from"/> to <paramref name="to"/>.
        /// </summary>
        /// <param name="to">The end point.</param>
        /// <param name="from">The start point.</param>
        /// <returns>The vector <c>to − from</c>, pointing from <paramref name="from"/> to <paramref name="to"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator -(Point2D to, Point2D from) =>
            Vector2D.CreateUnchecked(to.X - from.X, to.Y - from.Y);

        /// <summary>
        /// Translates <paramref name="point"/> by <paramref name="offset"/>.
        /// </summary>
        /// <remarks>Not validated: an overflow produces a point whose <see cref="IsValid"/> is <see langword="false"/>.</remarks>
        /// <param name="point">The point to translate.</param>
        /// <param name="offset">The displacement to apply.</param>
        /// <returns>The translated point.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Point2D operator +(Point2D point, Vector2D offset) =>
            CreateUnchecked(point.X + offset.X, point.Y + offset.Y);

        /// <summary>
        /// Translates <paramref name="point"/> by the opposite of <paramref name="offset"/>.
        /// </summary>
        /// <remarks>Not validated: an overflow produces a point whose <see cref="IsValid"/> is <see langword="false"/>.</remarks>
        /// <param name="point">The point to translate.</param>
        /// <param name="offset">The displacement to subtract.</param>
        /// <returns>The translated point.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Point2D operator -(Point2D point, Vector2D offset) =>
            CreateUnchecked(point.X - offset.X, point.Y - offset.Y);

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(Point2D)"/> for computed values.
        /// </summary>
        /// <remarks>Follows IEEE semantics: a NaN coordinate never compares equal.</remarks>
        /// <param name="left">The first point.</param>
        /// <param name="right">The second point.</param>
        /// <returns><see langword="true"/> if both coordinates are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Point2D left, Point2D right) => left.X == right.X && left.Y == right.Y;

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(Point2D)"/> for computed values.
        /// </summary>
        /// <param name="left">The first point.</param>
        /// <param name="right">The second point.</param>
        /// <returns><see langword="true"/> if either coordinate differs.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Point2D left, Point2D right) => !(left == right);
    }
}
