using System;
using System.Collections.Generic;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class Vector2DTests
    {
        private const float Precision = 1e-6f;
        private const float Pi = MathF.PI;

        private static void AssertApprox(float expectedX, float expectedY, Vector2D actual, float precision = Precision)
        {
            Assert.Equal(expectedX, actual.X, precision);
            Assert.Equal(expectedY, actual.Y, precision);
        }

        // ---- Construction & constants ----

        [Fact]
        public void Constructor_StoresComponents()
        {
            var v = new Vector2D(3f, -4f);

            Assert.Equal(3f, v.X);
            Assert.Equal(-4f, v.Y);
        }

        [Theory]
        [InlineData(float.NaN, 0f, "x")]
        [InlineData(float.PositiveInfinity, 0f, "x")]
        [InlineData(0f, float.NaN, "y")]
        [InlineData(0f, float.NegativeInfinity, "y")]
        public void Constructor_NonFiniteComponent_Throws(float x, float y, string expectedParam)
        {
            var ex = Assert.Throws<ArgumentException>(() => new Vector2D(x, y));
            Assert.Equal(expectedParam, ex.ParamName);
        }

        [Fact]
        public void Constants_HaveExpectedValues()
        {
            Assert.Equal(new Vector2D(0f, 0f), Vector2D.Zero);
            Assert.Equal(default(Vector2D), Vector2D.Zero);
            Assert.Equal(new Vector2D(1f, 0f), Vector2D.UnitX);
            Assert.Equal(new Vector2D(0f, 1f), Vector2D.UnitY);
        }

        [Theory]
        [InlineData(0f, 1f, 0f)]
        [InlineData(Pi / 2f, 0f, 1f)]
        [InlineData(Pi, -1f, 0f)]
        [InlineData(-Pi / 2f, 0f, -1f)]
        public void FromAngle_IsUnitVectorCounterClockwiseFromX(float radians, float expectedX, float expectedY)
        {
            var v = Vector2D.FromAngle(radians);

            AssertApprox(expectedX, expectedY, v);
            Assert.True(v.IsNormalized);
        }

        [Fact]
        public void FromAngle_NonFinite_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Vector2D.FromAngle(float.NaN));
            Assert.Equal("radians", ex.ParamName);
        }

        // ---- Properties ----

        [Fact]
        public void Magnitude_ThreeFourFive()
        {
            var v = new Vector2D(3f, 4f);

            Assert.Equal(5f, v.Magnitude, Precision);
            Assert.Equal(25f, v.MagnitudeSquared, Precision);
        }

        [Theory]
        [InlineData(1f, 0f, 0f)]
        [InlineData(0f, 1f, Pi / 2f)]
        [InlineData(-1f, 0f, Pi)]
        [InlineData(0f, -1f, -Pi / 2f)]
        [InlineData(1f, 1f, Pi / 4f)]
        public void Angle_IsCounterClockwiseFromX(float x, float y, float expected)
        {
            Assert.Equal(expected, new Vector2D(x, y).Angle, Precision);
        }

        [Fact]
        public void Angle_OfZeroVector_IsZero()
        {
            Assert.Equal(0f, Vector2D.Zero.Angle);
        }

        [Fact]
        public void Angle_NegativeZeroComponents_StayInRange()
        {
            // Negating UnitX gives (-1, -0); Atan2(-0, -1) alone would return -π.
            Assert.Equal(Pi, (-Vector2D.UnitX).Angle);
            Assert.Equal(Pi, new Vector2D(-1f, -0f).Angle);

            // The zero vector's angle is 0 whatever the signs of its zeros.
            Assert.Equal(0f, (-Vector2D.Zero).Angle);
            Assert.Equal(0f, new Vector2D(-0f, 0f).Angle);
        }

        [Fact]
        public void IsNormalized_DetectsUnitLength()
        {
            Assert.True(Vector2D.UnitX.IsNormalized);
            Assert.True(new Vector2D(0.6f, 0.8f).IsNormalized);
            Assert.False(new Vector2D(3f, 4f).IsNormalized);
            Assert.False(Vector2D.Zero.IsNormalized);
        }

        [Fact]
        public void IsNearlyZero_UsesDefaultTolerance()
        {
            Assert.True(Vector2D.Zero.IsNearlyZero);
            Assert.True(new Vector2D(1e-6f, 0f).IsNearlyZero);
            Assert.False(new Vector2D(1e-4f, 0f).IsNearlyZero);
        }

        [Fact]
        public void IsValid_FalseAfterDivisionByZero()
        {
            var v = new Vector2D(1f, 2f) / 0f;

            Assert.False(v.IsValid);
        }

        // ---- Products ----

        [Fact]
        public void Dot_KnownValues()
        {
            Assert.Equal(11f, Vector2D.Dot(new Vector2D(1f, 2f), new Vector2D(3f, 4f)));
            Assert.Equal(0f, Vector2D.Dot(Vector2D.UnitX, Vector2D.UnitY));
            Assert.Equal(-1f, Vector2D.Dot(Vector2D.UnitX, -Vector2D.UnitX));
        }

        [Fact]
        public void Cross_PositiveForCounterClockwiseTurn()
        {
            Assert.Equal(1f, Vector2D.Cross(Vector2D.UnitX, Vector2D.UnitY));
            Assert.Equal(-1f, Vector2D.Cross(Vector2D.UnitY, Vector2D.UnitX));
        }

        [Fact]
        public void Cross_ZeroForParallelVectors()
        {
            Assert.Equal(0f, Vector2D.Cross(new Vector2D(2f, 3f), new Vector2D(4f, 6f)));
            Assert.Equal(0f, Vector2D.Cross(new Vector2D(2f, 3f), new Vector2D(-2f, -3f)));
        }

        [Fact]
        public void Cross_MagnitudeIsParallelogramArea()
        {
            // 3 × 2 rectangle.
            Assert.Equal(6f, Vector2D.Cross(new Vector2D(3f, 0f), new Vector2D(0f, 2f)));
        }

        // ---- Normalize ----

        [Fact]
        public void Normalize_ReturnsUnitVectorSameDirection()
        {
            var n = new Vector2D(3f, 4f).Normalize();

            AssertApprox(0.6f, 0.8f, n);
            Assert.True(n.IsNormalized);
        }

        [Fact]
        public void Normalize_NearlyZero_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Vector2D.Zero.Normalize());
            Assert.Throws<InvalidOperationException>(() => new Vector2D(1e-6f, 0f).Normalize());
        }

        [Fact]
        public void NormalizeSafe_NearlyZero_ReturnsZero()
        {
            Assert.Equal(Vector2D.Zero, Vector2D.Zero.NormalizeSafe());
            Assert.Equal(Vector2D.Zero, new Vector2D(1e-6f, -1e-6f).NormalizeSafe());
        }

        [Fact]
        public void NormalizeSafe_NonZero_MatchesNormalize()
        {
            var v = new Vector2D(-5f, 12f);

            Assert.Equal(v.Normalize(), v.NormalizeSafe());
        }

        // ---- Perpendiculars & rotation ----

        [Fact]
        public void PerpendicularLeft_RotatesCounterClockwise()
        {
            Assert.Equal(Vector2D.UnitY, Vector2D.UnitX.PerpendicularLeft());
            Assert.Equal(new Vector2D(-4f, 3f), new Vector2D(3f, 4f).PerpendicularLeft());
        }

        [Fact]
        public void PerpendicularRight_RotatesClockwise()
        {
            Assert.Equal(-Vector2D.UnitY, Vector2D.UnitX.PerpendicularRight());
            Assert.Equal(new Vector2D(4f, -3f), new Vector2D(3f, 4f).PerpendicularRight());
        }

        [Fact]
        public void Perpendiculars_ArePerpendicularAndSameLength()
        {
            var v = new Vector2D(2f, -7f);

            Assert.Equal(0f, Vector2D.Dot(v, v.PerpendicularLeft()));
            Assert.Equal(0f, Vector2D.Dot(v, v.PerpendicularRight()));
            Assert.Equal(v.MagnitudeSquared, v.PerpendicularLeft().MagnitudeSquared);
            Assert.True(Vector2D.Cross(v, v.PerpendicularLeft()) > 0f);
        }

        [Fact]
        public void Rotate_PositiveAngleIsCounterClockwise()
        {
            AssertApprox(0f, 1f, Vector2D.UnitX.Rotate(Pi / 2f));
            AssertApprox(-1f, 0f, Vector2D.UnitX.Rotate(Pi));
            AssertApprox(0f, -1f, Vector2D.UnitX.Rotate(-Pi / 2f));
        }

        [Fact]
        public void Rotate_PreservesLength()
        {
            var v = new Vector2D(3f, 4f).Rotate(1.234f);

            Assert.Equal(5f, v.Magnitude, 1e-5f);
        }

        [Fact]
        public void Rotate_NonFinite_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Vector2D.UnitX.Rotate(float.PositiveInfinity));
            Assert.Equal("radians", ex.ParamName);
        }

        // ---- Angles between vectors ----

        [Fact]
        public void AngleTo_IsUnsigned()
        {
            Assert.Equal(Pi / 2f, Vector2D.UnitX.AngleTo(Vector2D.UnitY), Precision);
            Assert.Equal(Pi / 2f, Vector2D.UnitY.AngleTo(Vector2D.UnitX), Precision);
            Assert.Equal(Pi, Vector2D.UnitX.AngleTo(-Vector2D.UnitX), Precision);
            Assert.Equal(0f, Vector2D.UnitX.AngleTo(new Vector2D(5f, 0f)), Precision);
        }

        [Fact]
        public void SignedAngleTo_PositiveCounterClockwise_NegativeClockwise()
        {
            Assert.Equal(Pi / 2f, Vector2D.UnitX.SignedAngleTo(Vector2D.UnitY), Precision);
            Assert.Equal(-Pi / 2f, Vector2D.UnitY.SignedAngleTo(Vector2D.UnitX), Precision);
        }

        [Fact]
        public void SignedAngleTo_RotatingByResultGivesOtherDirection()
        {
            var a = new Vector2D(2f, 1f);
            var b = new Vector2D(-1f, 3f);

            var rotated = a.Rotate(a.SignedAngleTo(b)).Normalize();

            AssertApprox(b.Normalize().X, b.Normalize().Y, rotated, 1e-5f);
        }

        [Fact]
        public void AnglesWithZeroVector_AreZero()
        {
            Assert.Equal(0f, Vector2D.Zero.AngleTo(Vector2D.UnitX));
            Assert.Equal(0f, Vector2D.UnitX.SignedAngleTo(Vector2D.Zero));
            Assert.Equal(0f, (-Vector2D.Zero).AngleTo(-Vector2D.Zero));
            Assert.Equal(0f, (-Vector2D.Zero).SignedAngleTo(-Vector2D.Zero));
        }

        [Fact]
        public void SignedAngleTo_OppositeDirections_IsPositivePi()
        {
            // Cross((-1, 0), (1, 0)) evaluates to -0; the result must still be π, not -π.
            Assert.Equal(Pi, new Vector2D(-1f, 0f).SignedAngleTo(Vector2D.UnitX));
            Assert.Equal(Pi, Vector2D.UnitX.SignedAngleTo(new Vector2D(-1f, 0f)));
        }

        // ---- Projection & reflection ----

        [Fact]
        public void ProjectOnto_KeepsComponentAlongTarget()
        {
            var p = new Vector2D(3f, 4f).ProjectOnto(new Vector2D(10f, 0f));

            AssertApprox(3f, 0f, p);
        }

        [Fact]
        public void ProjectOnto_OppositeDirection_IsAntiParallel()
        {
            var p = new Vector2D(-3f, 4f).ProjectOnto(Vector2D.UnitX);

            AssertApprox(-3f, 0f, p);
        }

        [Fact]
        public void ProjectOnto_NearlyZeroTarget_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Vector2D.UnitX.ProjectOnto(Vector2D.Zero));
            Assert.Equal("onto", ex.ParamName);
        }

        [Fact]
        public void Reflect_BouncesOffSurface()
        {
            // Moving down-right, hitting a floor whose normal points up.
            var r = new Vector2D(1f, -1f).Reflect(Vector2D.UnitY);

            AssertApprox(1f, 1f, r);
        }

        [Fact]
        public void Reflect_EitherSideNormal_GivesSameResult()
        {
            var v = new Vector2D(2f, -3f);

            Assert.Equal(v.Reflect(Vector2D.UnitY), v.Reflect(-Vector2D.UnitY));
        }

        [Fact]
        public void Reflect_NonUnitNormal_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Vector2D.UnitX.Reflect(new Vector2D(0f, 2f)));
            Assert.Equal("normal", ex.ParamName);
        }

        // ---- Lerp ----

        [Fact]
        public void Lerp_EndpointsMidpointAndExtrapolation()
        {
            var a = new Vector2D(0f, 0f);
            var b = new Vector2D(10f, -4f);

            Assert.Equal(a, Vector2D.Lerp(a, b, 0f));
            Assert.Equal(b, Vector2D.Lerp(a, b, 1f));
            AssertApprox(5f, -2f, Vector2D.Lerp(a, b, 0.5f));
            AssertApprox(15f, -6f, Vector2D.Lerp(a, b, 1.5f));
        }

        [Fact]
        public void Lerp_NonFiniteT_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Vector2D.Lerp(Vector2D.Zero, Vector2D.UnitX, float.NaN));
            Assert.Equal("t", ex.ParamName);
        }

        // ---- Operators ----

        [Fact]
        public void ArithmeticOperators()
        {
            var a = new Vector2D(1f, 2f);
            var b = new Vector2D(3f, -5f);

            Assert.Equal(new Vector2D(4f, -3f), a + b);
            Assert.Equal(new Vector2D(-2f, 7f), a - b);
            Assert.Equal(new Vector2D(-1f, -2f), -a);
            Assert.Equal(new Vector2D(2f, 4f), a * 2f);
            Assert.Equal(new Vector2D(2f, 4f), 2f * a);
            Assert.Equal(new Vector2D(0.5f, 1f), a / 2f);
        }

        // ---- Equality ----

        [Fact]
        public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
        {
            var a = new Vector2D(1f, 2f);
            var b = new Vector2D(1f, 2f + 1e-6f);

            Assert.False(a == b);
            Assert.True(a != b);
            Assert.False(a.Equals(b));
            Assert.True(a.ApproximatelyEquals(b));
            Assert.False(a.ApproximatelyEquals(new Vector2D(1f, 2.0001f)));
        }

        [Fact]
        public void ApproximatelyEquals_CustomAndInvalidTolerance()
        {
            var a = Vector2D.Zero;
            var b = new Vector2D(0.3f, 0.4f);

            Assert.True(a.ApproximatelyEquals(b, 0.6f));
            Assert.False(a.ApproximatelyEquals(b, 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(b, -1f));
        }

        [Fact]
        public void EqualVectors_HaveEqualHashCodes_IncludingNegativeZero()
        {
            Assert.Equal(new Vector2D(1.5f, -2f).GetHashCode(), new Vector2D(1.5f, -2f).GetHashCode());

            var zero = new Vector2D(0f, 0f);
            var negativeZero = new Vector2D(-0f, -0f);
            Assert.True(zero.Equals(negativeZero));
            Assert.Equal(zero.GetHashCode(), negativeZero.GetHashCode());
        }

        [Fact]
        public void WorksAsHashSetElement()
        {
            var set = new HashSet<Vector2D> { new Vector2D(1f, 2f), new Vector2D(1f, 2f), new Vector2D(3f, 4f) };

            Assert.Equal(2, set.Count);
        }

        [Fact]
        public void Equals_Object()
        {
            var a = new Vector2D(1f, 2f);

            Assert.True(a.Equals((object)new Vector2D(1f, 2f)));
            Assert.False(a.Equals(null));
            Assert.False(a.Equals(new Point2D(1f, 2f)));
        }

        // ---- Deconstruct & ToString ----

        [Fact]
        public void Deconstruct_ReturnsComponents()
        {
            var (x, y) = new Vector2D(7f, -8f);

            Assert.Equal(7f, x);
            Assert.Equal(-8f, y);
        }

        [Fact]
        public void ToString_UsesAngleBracketsAndInvariantCulture()
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

                Assert.Equal("<1.5, -2.25>", new Vector2D(1.5f, -2.25f).ToString());
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = previous;
            }
        }

        // ---- Allocation ----

        [Fact]
        public void HotPathOperations_DoNotAllocate()
        {
            var a = new Vector2D(3f, 4f);
            var b = new Vector2D(-1f, 2f);

            float sink = RunHotPath(a, b);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                sink += RunHotPath(a, b);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
            Assert.True(sink != 0f);
        }

        private static float RunHotPath(Vector2D a, Vector2D b)
        {
            var sum = a + b - (-a) * 2f / 3f;
            float total = sum.X + Vector2D.Dot(a, b) + Vector2D.Cross(a, b);
            total += a.Magnitude + a.MagnitudeSquared + a.Angle;
            total += a.Normalize().X + Vector2D.Zero.NormalizeSafe().Y;
            total += a.PerpendicularLeft().X + a.PerpendicularRight().Y;
            total += a.Rotate(0.5f).X + a.AngleTo(b) + a.SignedAngleTo(b);
            total += a.ProjectOnto(b).X + a.Reflect(Vector2D.UnitY).Y;
            total += Vector2D.Lerp(a, b, 0.25f).X;
            total += a.ApproximatelyEquals(b) ? 1f : 0f;
            total += a == b ? 1f : 0f;
            total += a.GetHashCode() & 1;
            return total;
        }
    }
}
