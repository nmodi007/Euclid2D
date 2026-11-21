using System;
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
    }
}
