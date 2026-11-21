using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Euclid2D.Core
{
    /// <summary>
    /// Scalar constants and helpers shared by all Euclid2D types.
    /// </summary>
    /// <remarks>
    /// All values are single-precision (<see cref="float"/>). See
    /// <c>docs/COORDINATE-AND-WINDING-CONVENTIONS.md</c> for how the tolerance is applied
    /// to different kinds of comparisons.
    /// </remarks>
    public static class Math2D
    {
        /// <summary>
        /// The default tolerance (1e-5) used by approximate comparisons in length units.
        /// </summary>
        /// <remarks>
        /// Matches the threshold Unity uses for <c>Vector2</c> equality, so values that are
        /// "the same" in Euclid2D are also "the same" in Unity. Comparisons of squared lengths
        /// use the square of this value.
        /// </remarks>
        public const float DefaultTolerance = 1e-5f;

        /// <summary>
        /// Returns <see langword="true"/> if <paramref name="value"/> is neither NaN nor infinite.
        /// </summary>
        /// <param name="value">The value to test.</param>
        /// <returns><see langword="true"/> if the value is finite; otherwise <see langword="false"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsFinite(float value) => float.IsFinite(value);

        /// <summary>
        /// Throws <see cref="ArgumentOutOfRangeException"/> if <paramref name="tolerance"/> is
        /// negative or NaN.
        /// </summary>
        /// <param name="tolerance">The tolerance to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentOutOfRangeException">The tolerance is negative or NaN.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateTolerance(float tolerance, string paramName)
        {
            // Written as !(x >= 0) so that NaN fails the check.
            if (!(tolerance >= 0f))
            {
                ThrowNegativeTolerance(tolerance, paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNegativeTolerance(float tolerance, string paramName) =>
            throw new ArgumentOutOfRangeException(paramName, tolerance, "Tolerance must be a non-negative number.");

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if <paramref name="value"/> is NaN or infinite.
        /// </summary>
        /// <param name="value">The value to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentException">The value is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateFinite(float value, string paramName)
        {
            if (!float.IsFinite(value))
            {
                ThrowNotFinite(value, paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotFinite(float value, string paramName) =>
            throw new ArgumentException(
                $"Value must be finite, but was {value.ToString(CultureInfo.InvariantCulture)}.", paramName);

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if either coordinate of <paramref name="value"/>
        /// is NaN or infinite.
        /// </summary>
        /// <param name="value">The point to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentException">A coordinate is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateFinite(Point2D value, string paramName)
        {
            if (!value.IsValid)
            {
                ThrowNotFinite(value, paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotFinite(Point2D value, string paramName) =>
            throw new ArgumentException($"Point must have finite coordinates, but was {value}.", paramName);

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if either component of <paramref name="value"/>
        /// is NaN or infinite.
        /// </summary>
        /// <param name="value">The vector to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentException">A component is NaN or infinite.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateFinite(Vector2D value, string paramName)
        {
            if (!value.IsValid)
            {
                ThrowNotFinite(value, paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotFinite(Vector2D value, string paramName) =>
            throw new ArgumentException($"Vector must have finite components, but was {value}.", paramName);

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if <paramref name="value"/> is not finite or not
        /// unit length (see <see cref="Vector2D.IsNormalized"/>).
        /// </summary>
        /// <param name="value">The vector to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentException">The vector is not finite or not unit length.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateUnitLength(Vector2D value, string paramName)
        {
            ValidateFinite(value, paramName);
            if (!value.IsNormalized)
            {
                ThrowNotUnitLength(value, paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNotUnitLength(Vector2D value, string paramName) =>
            throw new ArgumentException(
                $"Vector must be unit length (within {DefaultTolerance.ToString(CultureInfo.InvariantCulture)}), but was {value}. " +
                "Use a factory such as FromPointAndDirection to normalize it.",
                paramName);

        /// <summary>
        /// Throws <see cref="ArgumentException"/> if <paramref name="value"/> is not finite or is
        /// nearly zero (see <see cref="Vector2D.IsNearlyZero"/>), so it cannot be used as a direction.
        /// </summary>
        /// <param name="value">The vector to validate.</param>
        /// <param name="paramName">The parameter name reported in the exception.</param>
        /// <exception cref="ArgumentException">The vector is not finite or is nearly zero.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void ValidateDirection(Vector2D value, string paramName)
        {
            ValidateFinite(value, paramName);
            if (value.IsNearlyZero)
            {
                ThrowNearlyZeroDirection(paramName);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowNearlyZeroDirection(string paramName) =>
            throw new ArgumentException("Direction must not be nearly zero; it has no reliable direction.", paramName);

        /// <summary>
        /// Returns +0 if <paramref name="value"/> is either zero, otherwise the value unchanged.
        /// </summary>
        /// <remarks>
        /// Used before <see cref="MathF.Atan2(float, float)"/>, which distinguishes -0 from +0:
        /// <c>Atan2(-0, -1)</c> is −π and <c>Atan2(0, -0)</c> is π. Canonicalizing keeps angle
        /// results in the documented range (−π, π] and makes the zero vector's angle 0.
        /// Written as a comparison rather than <c>value + 0f</c> so that fast-math compilers
        /// cannot fold it away.
        /// </remarks>
        /// <param name="value">The value to canonicalize.</param>
        /// <returns>+0 for either zero, otherwise <paramref name="value"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float PositiveZero(float value) => value == 0f ? 0f : value;

        /// <summary>
        /// Maps values that <see cref="float.Equals(float)"/> treats as equal to a single
        /// representative, so that equal values always produce equal hash codes.
        /// </summary>
        /// <remarks>
        /// <see cref="float.Equals(float)"/> treats -0 and +0 as equal and all NaNs as equal.
        /// Normalizing before hashing keeps hashing consistent on every runtime, including Unity's.
        /// </remarks>
        /// <param name="value">The value to normalize.</param>
        /// <returns>+0 for either zero, the canonical NaN for any NaN, otherwise the value unchanged.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float NormalizeForHash(float value) =>
            value == 0f ? 0f : float.IsNaN(value) ? float.NaN : value;
    }
}
