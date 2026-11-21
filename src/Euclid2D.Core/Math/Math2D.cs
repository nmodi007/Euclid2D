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
