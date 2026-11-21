using System;
using System.Collections.Generic;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class Line2DTests
    {
        private const float Precision = 1e-6f;
        private const float Pi = MathF.PI;

        // A point whose x-coordinate overflowed to infinity; the public constructor cannot make one.
        private static Point2D InfinitePoint() => new Point2D(float.MaxValue, 0f) + new Vector2D(float.MaxValue, 0f);

        private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
        {
            Assert.Equal(expectedX, actual.X, precision);
            Assert.Equal(expectedY, actual.Y, precision);
        }

        private static void AssertApprox(float expectedX, float expectedY, Vector2D actual, float precision = Precision)
        {
            Assert.Equal(expectedX, actual.X, precision);
            Assert.Equal(expectedY, actual.Y, precision);
        }

        // ---- Construction & validation ----

        [Fact]
        public void Constructor_StoresFields()
        {
            var line = new Line2D(new Point2D(1f, 2f), Vector2D.UnitY);

            Assert.Equal(new Point2D(1f, 2f), line.Origin);
            Assert.Equal(Vector2D.UnitY, line.Direction);
            Assert.True(line.IsValid);
        }

        [Fact]
        public void Constructor_AcceptsDirectionWithinTolerance()
        {
            var line = new Line2D(Point2D.Origin, new Vector2D(1f + 5e-6f, 0f));

            Assert.True(line.IsValid);
        }

        [Fact]
        public void Constructor_DoesNotNormalize_NonUnitDirectionThrows()
        {
            var ex = Assert.Throws<ArgumentException>(() => new Line2D(Point2D.Origin, new Vector2D(2f, 0f)));
            Assert.Equal("direction", ex.ParamName);

            ex = Assert.Throws<ArgumentException>(() => new Line2D(Point2D.Origin, Vector2D.Zero));
            Assert.Equal("direction", ex.ParamName);
        }

        [Fact]
        public void Constructor_NonFiniteDirection_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => new Line2D(Point2D.Origin, Vector2D.UnitX / 0f));
            Assert.Equal("direction", ex.ParamName);
        }

        [Fact]
        public void Constructor_NonFiniteOrigin_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => new Line2D(InfinitePoint(), Vector2D.UnitX));
            Assert.Equal("origin", ex.ParamName);
        }

        [Fact]
        public void Default_IsNotValid()
        {
            Assert.False(default(Line2D).IsValid);
        }

        // ---- Factories ----

        [Fact]
        public void FromPoints_OriginIsFirstPoint_DirectionTowardSecond()
        {
            var line = Line2D.FromPoints(new Point2D(1f, 1f), new Point2D(4f, 5f));

            Assert.Equal(new Point2D(1f, 1f), line.Origin);
            AssertApprox(0.6f, 0.8f, line.Direction);
            Assert.True(line.IsValid);
        }

        [Fact]
        public void FromPoints_CoincidentPoints_Throws()
        {
            var p = new Point2D(2f, 3f);

            var ex = Assert.Throws<ArgumentException>(() => Line2D.FromPoints(p, p));
            Assert.Equal("b", ex.ParamName);

            ex = Assert.Throws<ArgumentException>(() => Line2D.FromPoints(p, new Point2D(2f + 1e-6f, 3f)));
            Assert.Equal("b", ex.ParamName);
        }

        [Fact]
        public void FromPoints_DifferenceOverflows_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(
                () => Line2D.FromPoints(new Point2D(-float.MaxValue, 0f), new Point2D(float.MaxValue, 0f)));
            Assert.Equal("b", ex.ParamName);
        }

        [Fact]
        public void FromPoints_NonFinitePoint_Throws()
        {
            Assert.Equal("a", Assert.Throws<ArgumentException>(() => Line2D.FromPoints(InfinitePoint(), Point2D.Origin)).ParamName);
            Assert.Equal("b", Assert.Throws<ArgumentException>(() => Line2D.FromPoints(Point2D.Origin, InfinitePoint())).ParamName);
        }

        [Fact]
        public void FromPointAndDirection_NormalizesDirection()
        {
            var line = Line2D.FromPointAndDirection(new Point2D(1f, 2f), new Vector2D(0f, 5f));

            Assert.Equal(new Point2D(1f, 2f), line.Origin);
            AssertApprox(0f, 1f, line.Direction);
            Assert.True(line.Direction.IsNormalized);
        }

        [Fact]
        public void FromPointAndDirection_NearlyZeroDirection_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Line2D.FromPointAndDirection(Point2D.Origin, new Vector2D(1e-6f, 0f)));
            Assert.Equal("direction", ex.ParamName);
        }

        [Fact]
        public void FromPointAndDirection_NonFiniteArguments_Throw()
        {
            Assert.Equal("point", Assert.Throws<ArgumentException>(() => Line2D.FromPointAndDirection(InfinitePoint(), Vector2D.UnitX)).ParamName);
            Assert.Equal("direction", Assert.Throws<ArgumentException>(() => Line2D.FromPointAndDirection(Point2D.Origin, Vector2D.UnitX / 0f)).ParamName);
        }

        [Fact]
        public void FromPointAndAngle_IsCounterClockwiseFromX()
        {
            var line = Line2D.FromPointAndAngle(new Point2D(1f, 1f), Pi / 2f);

            Assert.Equal(new Point2D(1f, 1f), line.Origin);
            AssertApprox(0f, 1f, line.Direction);
            Assert.True(line.IsValid);
        }

        [Fact]
        public void FromPointAndAngle_NonFinite_Throws()
        {
            Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Line2D.FromPointAndAngle(Point2D.Origin, float.NaN)).ParamName);
            Assert.Equal("point", Assert.Throws<ArgumentException>(() => Line2D.FromPointAndAngle(InfinitePoint(), 0f)).ParamName);
        }

        [Fact]
        public void FromImplicit_VerticalLine()
        {
            // x − 2 = 0: the vertical line x = 2, with its normal (1, 0) pointing to the left side.
            var line = Line2D.FromImplicit(1f, 0f, -2f);

            AssertApprox(2f, 0f, line.Origin);
            AssertApprox(0f, -1f, line.Direction);
            AssertApprox(1f, 0f, line.Normal);
            Assert.Equal(1f, line.SignedDistance(new Point2D(3f, 7f)), Precision);
            Assert.Equal(LineSide.Left, line.SideOf(new Point2D(3f, 7f)));
        }

        [Fact]
        public void FromImplicit_OriginIsClosestPointToCoordinateOrigin()
        {
            // x + y − 2 = 0: closest point to (0, 0) is (1, 1).
            var line = Line2D.FromImplicit(1f, 1f, -2f);

            AssertApprox(1f, 1f, line.Origin);
            Assert.True(line.IsValid);
        }

        [Fact]
        public void FromImplicit_ScaledCoefficients_GiveSameLine()
        {
            var a = Line2D.FromImplicit(1f, 0f, -2f);
            var b = Line2D.FromImplicit(4f, 0f, -8f);

            Assert.True(a.ApproximatelyEquals(b));
        }

        [Fact]
        public void FromImplicit_DegenerateCoefficients_Throw()
        {
            Assert.Equal("b", Assert.Throws<ArgumentException>(() => Line2D.FromImplicit(0f, 0f, 1f)).ParamName);
            Assert.Equal("b", Assert.Throws<ArgumentException>(() => Line2D.FromImplicit(1e-6f, 0f, 1f)).ParamName);
        }

        [Fact]
        public void FromImplicit_TooFarFromOrigin_Throws()
        {
            Assert.Equal("c", Assert.Throws<ArgumentException>(() => Line2D.FromImplicit(1e-4f, 0f, float.MaxValue)).ParamName);
        }

        [Theory]
        [InlineData(float.NaN, 1f, 0f, "a")]
        [InlineData(1f, float.PositiveInfinity, 0f, "b")]
        [InlineData(1f, 0f, float.NegativeInfinity, "c")]
        public void FromImplicit_NonFiniteCoefficient_Throws(float a, float b, float c, string expectedParam)
        {
            Assert.Equal(expectedParam, Assert.Throws<ArgumentException>(() => Line2D.FromImplicit(a, b, c)).ParamName);
        }

        [Fact]
        public void ToImplicit_CoefficientsAreNormalAndSignedDistance()
        {
            var line = Line2D.FromPoints(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var (a, b, c) = line.ToImplicit();

            AssertApprox(a, b, line.Normal);
            foreach (var p in new[] { new Point2D(0f, 0f), new Point2D(5f, -3f), new Point2D(-2f, 9f) })
            {
                Assert.Equal(line.SignedDistance(p), a * p.X + b * p.Y + c, 1e-5f);
            }
        }

        [Fact]
        public void ToImplicit_ThenFromImplicit_RoundTrips()
        {
            var line = Line2D.FromPoints(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var (a, b, c) = line.ToImplicit();

            var back = Line2D.FromImplicit(a, b, c);

            Assert.True(back.IsCoincident(line));
        }

        [Fact]
        public void ToImplicit_HorizontalLine()
        {
            // y = 1, heading +x: normal (0, 1), so 0·x + 1·y − 1 = 0.
            var (a, b, c) = new Line2D(new Point2D(0f, 1f), Vector2D.UnitX).ToImplicit();

            Assert.Equal(0f, a, Precision);
            Assert.Equal(1f, b, Precision);
            Assert.Equal(-1f, c, Precision);
        }

        // ---- Points and distances ----

        [Fact]
        public void GetPoint_IsSignedDistanceAlongDirection()
        {
            var line = new Line2D(new Point2D(1f, 1f), Vector2D.UnitX);

            Assert.Equal(new Point2D(1f, 1f), line.GetPoint(0f));
            Assert.Equal(new Point2D(4f, 1f), line.GetPoint(3f));
            Assert.Equal(new Point2D(-1f, 1f), line.GetPoint(-2f));
        }

        [Fact]
        public void GetPoint_NonFinite_Throws()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal("t", Assert.Throws<ArgumentException>(() => line.GetPoint(float.NaN)).ParamName);
        }

        [Fact]
        public void Normal_IsLeftPerpendicular()
        {
            Assert.Equal(Vector2D.UnitY, new Line2D(Point2D.Origin, Vector2D.UnitX).Normal);
            Assert.Equal(-Vector2D.UnitX, new Line2D(Point2D.Origin, Vector2D.UnitY).Normal);
        }

        [Fact]
        public void SignedDistance_PositiveOnLeft_NegativeOnRight()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(3f, line.SignedDistance(new Point2D(5f, 3f)));
            Assert.Equal(-2f, line.SignedDistance(new Point2D(5f, -2f)));
            Assert.Equal(0f, line.SignedDistance(new Point2D(-7f, 0f)));
        }

        [Fact]
        public void DistanceTo_IsAbsoluteSignedDistance()
        {
            var line = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(1f, 1f));

            Assert.Equal(MathF.Sqrt(2f), line.DistanceTo(new Point2D(2f, 0f)), 1e-5f);
            Assert.Equal(MathF.Sqrt(2f), line.DistanceTo(new Point2D(0f, 2f)), 1e-5f);
        }

        [Fact]
        public void ClosestPoint_IsOrthogonalProjection()
        {
            var line = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(1f, 1f));

            AssertApprox(1f, 1f, line.ClosestPoint(new Point2D(2f, 0f)), 1e-5f);
            AssertApprox(-3f, -3f, line.ClosestPoint(new Point2D(-3f, -3f)), 1e-5f);
        }

        [Fact]
        public void ClosestPoint_ExtendsBehindOrigin()
        {
            var line = new Line2D(new Point2D(1f, 1f), Vector2D.UnitX);

            Assert.Equal(new Point2D(-5f, 1f), line.ClosestPoint(new Point2D(-5f, 4f)));
        }

        // ---- Side classification ----

        [Fact]
        public void SideOf_ClassifiesLeftRightOn()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(LineSide.Left, line.SideOf(new Point2D(0f, 1f)));
            Assert.Equal(LineSide.Right, line.SideOf(new Point2D(0f, -1f)));
            Assert.Equal(LineSide.On, line.SideOf(new Point2D(100f, 0f)));
        }

        [Fact]
        public void SideOf_UsesDefaultTolerance()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(LineSide.On, line.SideOf(new Point2D(3f, 5e-6f)));
            Assert.Equal(LineSide.On, line.SideOf(new Point2D(3f, -5e-6f)));
            Assert.Equal(LineSide.Left, line.SideOf(new Point2D(3f, 1e-4f)));
        }

        [Fact]
        public void SideOf_CustomTolerance()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(LineSide.On, line.SideOf(new Point2D(3f, 0.5f), 1f));
            Assert.Equal(LineSide.Right, line.SideOf(new Point2D(3f, -1.5f), 1f));

            // Zero tolerance classifies by exact sign; an exact zero is still on the line.
            Assert.Equal(LineSide.Left, line.SideOf(new Point2D(3f, 1e-30f), 0f));
            Assert.Equal(LineSide.On, line.SideOf(new Point2D(3f, 0f), 0f));
        }

        [Fact]
        public void SideOf_InvalidTolerance_Throws()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => line.SideOf(Point2D.Origin, -1f)).ParamName);
            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => line.SideOf(Point2D.Origin, float.NaN)).ParamName);
        }

        [Fact]
        public void LineSide_ValuesAreSigns()
        {
            Assert.Equal(1, (int)LineSide.Left);
            Assert.Equal(0, (int)LineSide.On);
            Assert.Equal(-1, (int)LineSide.Right);
        }

        // ---- Reverse ----

        [Fact]
        public void Reverse_NegatesDirection_SwapsSides()
        {
            var line = new Line2D(new Point2D(1f, 2f), Vector2D.UnitX);
            var reversed = line.Reverse();
            var p = new Point2D(0f, 5f);

            Assert.Equal(line.Origin, reversed.Origin);
            Assert.Equal(-Vector2D.UnitX, reversed.Direction);
            Assert.Equal(LineSide.Left, line.SideOf(p));
            Assert.Equal(LineSide.Right, reversed.SideOf(p));
            Assert.Equal(-line.SignedDistance(p), reversed.SignedDistance(p));
            Assert.True(reversed.IsValid);
        }

        // ---- Coincidence ----

        [Fact]
        public void IsCoincident_SameLineDifferentOrigin_IsTrue()
        {
            var a = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(1f, 1f));
            var b = Line2D.FromPoints(new Point2D(5f, 5f), new Point2D(9f, 9f));

            Assert.True(a.IsCoincident(b));
            Assert.True(b.IsCoincident(a));
            Assert.False(a == b);
        }

        [Fact]
        public void IsCoincident_OppositeDirection_RequiresIgnoreDirection()
        {
            var a = Line2D.FromPoints(new Point2D(0f, 0f), new Point2D(1f, 1f));
            var b = Line2D.FromPoints(new Point2D(5f, 5f), new Point2D(2f, 2f));

            Assert.False(a.IsCoincident(b));
            Assert.True(a.IsCoincident(b, ignoreDirection: true));
            Assert.True(a.IsCoincident(a.Reverse(), true));
        }

        [Fact]
        public void IsCoincident_ParallelOffsetOrCrossing_IsFalse()
        {
            var a = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.False(a.IsCoincident(new Line2D(new Point2D(0f, 1f), Vector2D.UnitX)));
            Assert.False(a.IsCoincident(new Line2D(Point2D.Origin, Vector2D.UnitY), ignoreDirection: true));
        }

        [Fact]
        public void IsCoincident_CustomTolerance()
        {
            var a = new Line2D(Point2D.Origin, Vector2D.UnitX);
            var b = new Line2D(new Point2D(4f, 0.01f), Vector2D.UnitX);

            Assert.False(a.IsCoincident(b));
            Assert.True(a.IsCoincident(b, 0.1f));
            Assert.True(a.IsCoincident(b.Reverse(), 0.1f, ignoreDirection: true));
            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.IsCoincident(b, -0.1f)).ParamName);
        }

        // ---- Equality ----

        [Fact]
        public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
        {
            var a = new Line2D(new Point2D(1f, 2f), Vector2D.UnitX);
            var b = new Line2D(new Point2D(1f, 2f + 1e-6f), Vector2D.UnitX);

            Assert.False(a == b);
            Assert.True(a != b);
            Assert.False(a.Equals(b));
            Assert.True(a.ApproximatelyEquals(b));
            Assert.False(a.ApproximatelyEquals(new Line2D(new Point2D(1f, 2.0001f), Vector2D.UnitX)));
        }

        [Fact]
        public void ApproximatelyEquals_ComparesDirectionToo()
        {
            var a = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.False(a.ApproximatelyEquals(a.Reverse()));
            Assert.True(a.ApproximatelyEquals(a.Reverse(), 2.5f));
        }

        [Fact]
        public void ApproximatelyEquals_InvalidTolerance_Throws()
        {
            var a = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, -1f)).ParamName);
        }

        [Fact]
        public void EqualLines_HaveEqualHashCodes_IncludingNegativeZero()
        {
            var a = new Line2D(new Point2D(0f, 0f), Vector2D.UnitX);
            var b = new Line2D(new Point2D(-0f, -0f), Vector2D.UnitX);

            Assert.True(a == b);
            Assert.True(a.Equals(b));
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void WorksAsHashSetElement()
        {
            var set = new HashSet<Line2D>
            {
                new Line2D(Point2D.Origin, Vector2D.UnitX),
                new Line2D(Point2D.Origin, Vector2D.UnitX),
                new Line2D(Point2D.Origin, Vector2D.UnitY),
            };

            Assert.Equal(2, set.Count);
        }

        [Fact]
        public void Equals_Object()
        {
            var a = new Line2D(Point2D.Origin, Vector2D.UnitX);

            Assert.True(a.Equals((object)new Line2D(Point2D.Origin, Vector2D.UnitX)));
            Assert.False(a.Equals(null));
            Assert.False(a.Equals(new Ray2D(Point2D.Origin, Vector2D.UnitX)));
        }

        // ---- Deconstruct & ToString ----

        [Fact]
        public void Deconstruct_ReturnsFields()
        {
            var (origin, direction) = new Line2D(new Point2D(7f, -8f), Vector2D.UnitY);

            Assert.Equal(new Point2D(7f, -8f), origin);
            Assert.Equal(Vector2D.UnitY, direction);
        }

        [Fact]
        public void ToString_UsesInvariantCulture()
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

                Assert.Equal(
                    "Line2D { Origin = (1.5, -2), Direction = <1, 0> }",
                    new Line2D(new Point2D(1.5f, -2f), Vector2D.UnitX).ToString());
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
            var a = Line2D.FromPoints(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var b = new Line2D(new Point2D(0f, 1f), Vector2D.UnitX);
            var p = new Point2D(3f, -1f);

            float sink = RunHotPath(a, b, p);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                sink += RunHotPath(a, b, p);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
            Assert.True(sink != 0f);
        }

        private static float RunHotPath(in Line2D a, in Line2D b, Point2D p)
        {
            var built = Line2D.FromPointAndDirection(p, new Vector2D(2f, 1f));
            built = Line2D.FromPointAndAngle(p, 0.5f);
            built = Line2D.FromImplicit(1f, 2f, 3f);
            float total = built.Origin.X;
            total += a.GetPoint(1.5f).X + a.Normal.Y;
            total += a.SignedDistance(p) + a.DistanceTo(p) + a.ClosestPoint(p).X;
            total += (int)a.SideOf(p) + (int)a.SideOf(p, 0.1f);
            var (ia, ib, ic) = a.ToImplicit();
            total += ia + ib + ic;
            total += a.Reverse().Direction.X;
            total += a.IsCoincident(b) ? 1f : 0f;
            total += a.IsCoincident(b, 0.1f, ignoreDirection: true) ? 1f : 0f;
            total += a.ApproximatelyEquals(b) ? 1f : 0f;
            total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
            total += a == b ? 1f : 0f;
            total += a.Equals(b) ? 1f : 0f;
            total += a.IsValid ? 1f : 0f;
            total += a.GetHashCode() & 1;
            return total;
        }
    }
}
