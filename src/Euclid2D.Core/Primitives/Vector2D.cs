using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// An immutable displacement or direction (x, y) in the 2D Euclidean plane.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Components follow the Euclid2D conventions: a right-handed, y-up system with +x to the
    /// right and +y up. Angles are in radians, measured counter-clockwise from +x.
    /// </para>
    /// <para>
    /// A vector has magnitude and direction but no position. Positions are represented by
    /// <see cref="Point2D"/>: point − point yields a vector, and point ± vector yields a point.
    /// </para>
    /// <para>
    /// Arithmetic operators are not validated, matching ordinary <see cref="float"/> arithmetic:
    /// dividing by zero or overflowing produces a vector whose <see cref="IsValid"/> is
    /// <see langword="false"/>. Named methods validate their arguments.
    /// </para>
    /// <para>
    /// Equality (<c>==</c>, <see cref="Equals(Vector2D)"/>, <see cref="GetHashCode"/>) is exact.
    /// Use <see cref="ApproximatelyEquals(Vector2D)"/> to compare computed values.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct Vector2D : IEquatable<Vector2D>
    {
        /// <summary>The x-component (positive to the right).</summary>
        public float X { get; }

        /// <summary>The y-component (positive upward).</summary>
        public float Y { get; }

        /// <summary>
        /// Creates a vector with components (<paramref name="x"/>, <paramref name="y"/>).
        /// </summary>
        /// <param name="x">The x-component (positive to the right). Must be finite.</param>
        /// <param name="y">The y-component (positive upward). Must be finite.</param>
        /// <exception cref="ArgumentException"><paramref name="x"/> or <paramref name="y"/> is NaN or infinite.</exception>
        public Vector2D(float x, float y)
        {
            Math2D.ValidateFinite(x, nameof(x));
            Math2D.ValidateFinite(y, nameof(y));

            X = x;
            Y = y;
        }

        // The unused parameter only distinguishes this overload from the public constructor.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Vector2D(float x, float y, bool _)
        {
            X = x;
            Y = y;
        }

        /// <summary>
        /// Creates a vector without validating its components. Intended for internal code whose
        /// results are already known to be valid.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector2D CreateUnchecked(float x, float y) => new Vector2D(x, y, false);

        /// <summary>
        /// Creates a unit vector pointing at <paramref name="radians"/>, measured
        /// counter-clockwise from +x.
        /// </summary>
        /// <param name="radians">The direction angle in radians, counter-clockwise from +x. Must be finite.</param>
        /// <returns>The unit vector (cos θ, sin θ).</returns>
        /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
        public static Vector2D FromAngle(float radians)
        {
            Math2D.ValidateFinite(radians, nameof(radians));
            return CreateUnchecked(MathF.Cos(radians), MathF.Sin(radians));
        }

        // ---- Constants ----

        /// <summary>The zero vector, (0, 0).</summary>
        public static Vector2D Zero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        /// <summary>The unit vector along +x, (1, 0). Its angle is 0.</summary>
        public static Vector2D UnitX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => CreateUnchecked(1f, 0f);
        }

        /// <summary>The unit vector along +y, (0, 1). Its angle is π/2 (counter-clockwise from +x).</summary>
        public static Vector2D UnitY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => CreateUnchecked(0f, 1f);
        }

        // ---- Properties ----

        /// <summary>
        /// <see langword="true"/> if both components are finite (neither NaN nor infinite).
        /// </summary>
        /// <remarks>
        /// Vectors built with the public constructor are always valid. This property detects
        /// invalid values that arise from arithmetic (for example, division by zero or overflow).
        /// </remarks>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => float.IsFinite(X) && float.IsFinite(Y);
        }

        /// <summary>The length of the vector.</summary>
        public float Magnitude
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MathF.Sqrt(X * X + Y * Y);
        }

        /// <summary>
        /// The squared length of the vector.
        /// </summary>
        /// <remarks>
        /// Cheaper than <see cref="Magnitude"/> because it avoids a square root. Prefer it when
        /// comparing lengths; compare against a squared threshold.
        /// </remarks>
        public float MagnitudeSquared
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => X * X + Y * Y;
        }

        /// <summary>
        /// The direction of the vector in radians, measured counter-clockwise from +x, in the
        /// range (−π, π]. Returns 0 for the zero vector.
        /// </summary>
        /// <remarks>
        /// Negative zero components are treated as +0, so (−1, −0) has angle π rather than −π.
        /// </remarks>
        public float Angle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MathF.Atan2(Math2D.PositiveZero(Y), Math2D.PositiveZero(X));
        }

        /// <summary>
        /// <see langword="true"/> if the vector has unit length, within
        /// <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        public bool IsNormalized
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MathF.Abs(Magnitude - 1f) < Math2D.DefaultTolerance;
        }

        /// <summary>
        /// <see langword="true"/> if the vector's length is less than
        /// <see cref="Math2D.DefaultTolerance"/> (1e-5), so it has no reliable direction.
        /// </summary>
        public bool IsNearlyZero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MagnitudeSquared < Math2D.DefaultTolerance * Math2D.DefaultTolerance;
        }

        // ---- Products ----

        /// <summary>
        /// Returns the dot product of <paramref name="a"/> and <paramref name="b"/>.
        /// </summary>
        /// <remarks>
        /// Positive when the vectors point in broadly the same direction, zero when they are
        /// perpendicular, and negative when they point in broadly opposite directions.
        /// </remarks>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns><c>a.X · b.X + a.Y · b.Y</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(Vector2D a, Vector2D b) => a.X * b.X + a.Y * b.Y;

        /// <summary>
        /// Returns the 2D cross product (perp-dot product) of <paramref name="a"/> and
        /// <paramref name="b"/>.
        /// </summary>
        /// <remarks>
        /// Positive when <paramref name="b"/> is counter-clockwise from <paramref name="a"/>
        /// (a left turn), negative when it is clockwise (a right turn), and zero when the vectors
        /// are parallel or anti-parallel. Its magnitude equals the area of the parallelogram the
        /// vectors span.
        /// </remarks>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns><c>a.X · b.Y − a.Y · b.X</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Cross(Vector2D a, Vector2D b) => a.X * b.Y - a.Y * b.X;

        // ---- Direction ----

        /// <summary>
        /// Returns a unit vector with the same direction as this vector.
        /// </summary>
        /// <returns>The normalized vector.</returns>
        /// <exception cref="InvalidOperationException">
        /// The vector is nearly zero (see <see cref="IsNearlyZero"/>), so it has no reliable direction.
        /// Use <see cref="NormalizeSafe"/> to get <see cref="Zero"/> instead.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D Normalize()
        {
            if (IsNearlyZero)
            {
                ThrowCannotNormalize();
            }

            float inverseLength = 1f / Magnitude;
            return CreateUnchecked(X * inverseLength, Y * inverseLength);
        }

        /// <summary>
        /// Returns a unit vector with the same direction as this vector, or <see cref="Zero"/> if
        /// the vector is nearly zero (see <see cref="IsNearlyZero"/>).
        /// </summary>
        /// <returns>The normalized vector, or <see cref="Zero"/>. Never contains NaN.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D NormalizeSafe()
        {
            if (IsNearlyZero)
            {
                return Zero;
            }

            float inverseLength = 1f / Magnitude;
            return CreateUnchecked(X * inverseLength, Y * inverseLength);
        }

        /// <summary>
        /// Returns this vector rotated by +π/2 (90° counter-clockwise): (−y, x).
        /// </summary>
        /// <remarks>
        /// For a direction along a line or edge, this points to its left. For a
        /// counter-clockwise polygon, the left perpendicular of an edge points inward.
        /// </remarks>
        /// <returns>The left perpendicular, with the same length as this vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D PerpendicularLeft() => CreateUnchecked(-Y, X);

        /// <summary>
        /// Returns this vector rotated by −π/2 (90° clockwise): (y, −x).
        /// </summary>
        /// <remarks>
        /// For a direction along a line or edge, this points to its right. For a
        /// counter-clockwise polygon, the right perpendicular of an edge points outward.
        /// </remarks>
        /// <returns>The right perpendicular, with the same length as this vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D PerpendicularRight() => CreateUnchecked(Y, -X);

        /// <summary>
        /// Returns this vector rotated by <paramref name="radians"/>; positive angles rotate
        /// counter-clockwise.
        /// </summary>
        /// <param name="radians">The rotation angle in radians (positive = counter-clockwise). Must be finite.</param>
        /// <returns>The rotated vector, with the same length as this vector.</returns>
        /// <exception cref="ArgumentException"><paramref name="radians"/> is NaN or infinite.</exception>
        public Vector2D Rotate(float radians)
        {
            Math2D.ValidateFinite(radians, nameof(radians));

            float cos = MathF.Cos(radians);
            float sin = MathF.Sin(radians);
            return CreateUnchecked(X * cos - Y * sin, X * sin + Y * cos);
        }

        /// <summary>
        /// Returns the unsigned angle between this vector and <paramref name="other"/>, in
        /// radians, in the range [0, π].
        /// </summary>
        /// <remarks>Returns 0 if either vector is zero.</remarks>
        /// <param name="other">The other vector.</param>
        /// <returns>The smallest angle between the two directions, in radians.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float AngleTo(Vector2D other) =>
            MathF.Atan2(MathF.Abs(Cross(this, other)), Math2D.PositiveZero(Dot(this, other)));

        /// <summary>
        /// Returns the signed angle from this vector to <paramref name="other"/>, in radians, in
        /// the range (−π, π].
        /// </summary>
        /// <remarks>
        /// Positive when <paramref name="other"/> is counter-clockwise from this vector, negative
        /// when it is clockwise. Rotating this vector's direction by the result gives
        /// <paramref name="other"/>'s direction. Returns 0 if either vector is zero.
        /// </remarks>
        /// <param name="other">The other vector.</param>
        /// <returns>The signed angle from this vector to <paramref name="other"/>, in radians.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float SignedAngleTo(Vector2D other) =>
            MathF.Atan2(Math2D.PositiveZero(Cross(this, other)), Math2D.PositiveZero(Dot(this, other)));

        // ---- Projection & reflection ----

        /// <summary>
        /// Returns the projection of this vector onto <paramref name="onto"/>: the component of
        /// this vector that lies along <paramref name="onto"/>.
        /// </summary>
        /// <param name="onto">The vector to project onto. Need not be unit length, but must not be nearly zero.</param>
        /// <returns>A vector parallel (or anti-parallel) to <paramref name="onto"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="onto"/> is nearly zero (see <see cref="IsNearlyZero"/>).</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D ProjectOnto(Vector2D onto)
        {
            if (onto.IsNearlyZero)
            {
                ThrowNearlyZeroArgument(nameof(onto));
            }

            float scale = Dot(this, onto) / onto.MagnitudeSquared;
            return CreateUnchecked(onto.X * scale, onto.Y * scale);
        }

        /// <summary>
        /// Returns this vector reflected off a surface with unit normal <paramref name="normal"/>.
        /// </summary>
        /// <remarks>
        /// Computes <c>v − 2 (v · n) n</c>. The component along the normal is reversed and the
        /// component along the surface is kept, like a ball bouncing off a wall. Either side's
        /// normal gives the same result.
        /// </remarks>
        /// <param name="normal">The surface normal. Must be unit length (see <see cref="IsNormalized"/>).</param>
        /// <returns>The reflected vector, with the same length as this vector.</returns>
        /// <exception cref="ArgumentException"><paramref name="normal"/> is not unit length.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2D Reflect(Vector2D normal)
        {
            if (!normal.IsNormalized)
            {
                ThrowNotNormalized(nameof(normal));
            }

            float twiceDot = 2f * Dot(this, normal);
            return CreateUnchecked(X - twiceDot * normal.X, Y - twiceDot * normal.Y);
        }

        // ---- Interpolation ----

        /// <summary>
        /// Linearly interpolates between <paramref name="a"/> and <paramref name="b"/>.
        /// </summary>
        /// <remarks>
        /// <paramref name="t"/> is not clamped: <c>t = 0</c> returns <paramref name="a"/>,
        /// <c>t = 1</c> returns <paramref name="b"/>, and values outside [0, 1] extrapolate.
        /// </remarks>
        /// <param name="a">The start vector, returned when <paramref name="t"/> is 0.</param>
        /// <param name="b">The end vector, returned when <paramref name="t"/> is 1.</param>
        /// <param name="t">The interpolation parameter. Must be finite.</param>
        /// <returns>The interpolated vector <c>a + t · (b − a)</c>.</returns>
        /// <exception cref="ArgumentException"><paramref name="t"/> is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D Lerp(Vector2D a, Vector2D b, float t)
        {
            Math2D.ValidateFinite(t, nameof(t));
            return CreateUnchecked(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        // ---- Approximate equality ----

        /// <summary>
        /// Returns <see langword="true"/> if this vector differs from <paramref name="other"/> by
        /// less than <see cref="Math2D.DefaultTolerance"/> (1e-5).
        /// </summary>
        /// <param name="other">The vector to compare with.</param>
        /// <returns><see langword="true"/> if the length of the difference is less than the default tolerance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(Vector2D other) =>
            DifferenceSquared(other) < Math2D.DefaultTolerance * Math2D.DefaultTolerance;

        /// <summary>
        /// Returns <see langword="true"/> if this vector differs from <paramref name="other"/> by
        /// less than <paramref name="tolerance"/>.
        /// </summary>
        /// <param name="other">The vector to compare with.</param>
        /// <param name="tolerance">The maximum length of the difference at which the vectors are considered equal. Must be non-negative.</param>
        /// <returns><see langword="true"/> if the length of the difference is less than <paramref name="tolerance"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ApproximatelyEquals(Vector2D other, float tolerance)
        {
            Math2D.ValidateTolerance(tolerance, nameof(tolerance));
            return DifferenceSquared(other) < tolerance * tolerance;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private float DifferenceSquared(Vector2D other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            return dx * dx + dy * dy;
        }

        // ---- Deconstruct, equality, formatting ----

        /// <summary>
        /// Deconstructs the vector into its components.
        /// </summary>
        /// <param name="x">The x-component.</param>
        /// <param name="y">The y-component.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out float x, out float y)
        {
            x = X;
            y = Y;
        }

        /// <summary>
        /// Returns <see langword="true"/> if both components are exactly equal.
        /// </summary>
        /// <remarks>
        /// Exact comparison following <see cref="float.Equals(float)"/> semantics (NaN equals NaN).
        /// Use <see cref="ApproximatelyEquals(Vector2D)"/> for computed values.
        /// </remarks>
        /// <param name="other">The vector to compare with.</param>
        /// <returns><see langword="true"/> if the vectors are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector2D other) => X.Equals(other.X) && Y.Equals(other.Y);

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="obj"/> is a <see cref="Vector2D"/>
        /// exactly equal to this vector.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an exactly equal <see cref="Vector2D"/>.</returns>
        public override bool Equals(object? obj) => obj is Vector2D other && Equals(other);

        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(Vector2D)"/>.
        /// </summary>
        /// <returns>A hash code for this vector.</returns>
        public override int GetHashCode() => HashCode.Combine(Math2D.NormalizeForHash(X), Math2D.NormalizeForHash(Y));

        /// <summary>
        /// Returns the vector formatted as <c>&lt;x, y&gt;</c> using the invariant culture.
        /// </summary>
        /// <remarks>Angle brackets distinguish vectors from points, which format as <c>(x, y)</c>.</remarks>
        /// <returns>A string representation of the vector.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "<{0}, {1}>", X, Y);

        // ---- Operators ----

        /// <summary>Adds two vectors component-wise.</summary>
        /// <param name="left">The first vector.</param>
        /// <param name="right">The second vector.</param>
        /// <returns>The sum.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator +(Vector2D left, Vector2D right) =>
            CreateUnchecked(left.X + right.X, left.Y + right.Y);

        /// <summary>Subtracts two vectors component-wise.</summary>
        /// <param name="left">The vector to subtract from.</param>
        /// <param name="right">The vector to subtract.</param>
        /// <returns>The difference.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator -(Vector2D left, Vector2D right) =>
            CreateUnchecked(left.X - right.X, left.Y - right.Y);

        /// <summary>Negates a vector, reversing its direction.</summary>
        /// <param name="value">The vector to negate.</param>
        /// <returns>The vector with the same length and the opposite direction.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator -(Vector2D value) => CreateUnchecked(-value.X, -value.Y);

        /// <summary>Scales a vector by a scalar.</summary>
        /// <param name="vector">The vector to scale.</param>
        /// <param name="scalar">The scale factor.</param>
        /// <returns>The scaled vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator *(Vector2D vector, float scalar) =>
            CreateUnchecked(vector.X * scalar, vector.Y * scalar);

        /// <summary>Scales a vector by a scalar.</summary>
        /// <param name="scalar">The scale factor.</param>
        /// <param name="vector">The vector to scale.</param>
        /// <returns>The scaled vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator *(float scalar, Vector2D vector) =>
            CreateUnchecked(vector.X * scalar, vector.Y * scalar);

        /// <summary>Divides a vector by a scalar.</summary>
        /// <remarks>Not validated: dividing by zero produces a vector whose <see cref="IsValid"/> is <see langword="false"/>.</remarks>
        /// <param name="vector">The vector to divide.</param>
        /// <param name="scalar">The divisor.</param>
        /// <returns>The divided vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2D operator /(Vector2D vector, float scalar) =>
            CreateUnchecked(vector.X / scalar, vector.Y / scalar);

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(Vector2D)"/> for computed values.
        /// </summary>
        /// <remarks>Follows IEEE semantics: a NaN component never compares equal.</remarks>
        /// <param name="left">The first vector.</param>
        /// <param name="right">The second vector.</param>
        /// <returns><see langword="true"/> if both components are exactly equal.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Vector2D left, Vector2D right) => left.X == right.X && left.Y == right.Y;

        /// <summary>
        /// Exact comparison; use <see cref="ApproximatelyEquals(Vector2D)"/> for computed values.
        /// </summary>
        /// <param name="left">The first vector.</param>
        /// <param name="right">The second vector.</param>
        /// <returns><see langword="true"/> if either component differs.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Vector2D left, Vector2D right) => !(left == right);

        // ---- Throw helpers ----

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowCannotNormalize() =>
            throw new InvalidOperationException("Cannot normalize a nearly zero vector; it has no reliable direction.");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNearlyZeroArgument(string paramName) =>
            throw new ArgumentException("Vector must not be nearly zero.", paramName);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotNormalized(string paramName) =>
            throw new ArgumentException("Vector must be unit length.", paramName);
    }
}
