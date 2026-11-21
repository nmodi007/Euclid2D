using System;
using System.Collections.Generic;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class Point2DTests
    {
        private const float Precision = 1e-6f;

        // ---- Construction & validation ----

        [Fact]
        public void Constructor_StoresCoordinates()
        {
            var p = new Point2D(3f, -4f);

            Assert.Equal(3f, p.X);
            Assert.Equal(-4f, p.Y);
        }

        [Theory]
        [InlineData(float.NaN, 0f, "x")]
        [InlineData(float.PositiveInfinity, 0f, "x")]
        [InlineData(float.NegativeInfinity, 0f, "x")]
        [InlineData(0f, float.NaN, "y")]
        [InlineData(0f, float.PositiveInfinity, "y")]
        [InlineData(0f, float.NegativeInfinity, "y")]
        public void Constructor_NonFiniteCoordinate_Throws(float x, float y, string expectedParam)
        {
            var ex = Assert.Throws<ArgumentException>(() => new Point2D(x, y));
            Assert.Equal(expectedParam, ex.ParamName);
        }

        [Fact]
        public void Constructor_AcceptsExtremeFiniteValues()
        {
            var p = new Point2D(float.MaxValue, float.MinValue);

            Assert.True(p.IsValid);
        }

        [Fact]
        public void Origin_IsZeroZero()
        {
            Assert.Equal(0f, Point2D.Origin.X);
            Assert.Equal(0f, Point2D.Origin.Y);
            Assert.Equal(default(Point2D), Point2D.Origin);
        }

        [Fact]
        public void IsValid_TrueForConstructedPoint()
        {
            Assert.True(new Point2D(1f, 2f).IsValid);
        }

        [Fact]
        public void IsValid_FalseWhenArithmeticOverflows()
        {
            // Lerp with a large t extrapolates far beyond float range.
            var p = Point2D.Lerp(new Point2D(0f, 0f), new Point2D(float.MaxValue, 0f), 4f);

            Assert.False(p.IsValid);
        }

        // ---- Distance ----

        [Fact]
        public void DistanceTo_ThreeFourFiveTriangle()
        {
            var a = new Point2D(1f, 1f);
            var b = new Point2D(4f, 5f);

            Assert.Equal(5f, a.DistanceTo(b), Precision);
            Assert.Equal(25f, a.DistanceSquaredTo(b), Precision);
        }

        [Fact]
        public void DistanceTo_IsSymmetric()
        {
            var a = new Point2D(-2.5f, 7f);
            var b = new Point2D(3f, -1.25f);

            Assert.Equal(a.DistanceTo(b), b.DistanceTo(a));
        }

        [Fact]
        public void DistanceTo_SamePoint_IsZero()
        {
            var a = new Point2D(2f, 3f);

            Assert.Equal(0f, a.DistanceTo(a));
            Assert.Equal(0f, a.DistanceSquaredTo(a));
        }

        // ---- Midpoint & Lerp ----

        [Fact]
        public void Midpoint_IsHalfway()
        {
            var m = Point2D.Midpoint(new Point2D(-2f, 4f), new Point2D(6f, 0f));

            Assert.Equal(new Point2D(2f, 2f), m);
        }

        [Fact]
        public void Midpoint_OfExtremeFinitePoints_DoesNotOverflow()
        {
            var a = new Point2D(float.MaxValue, -float.MaxValue);
            var m = Point2D.Midpoint(a, a);

            Assert.True(m.IsValid);
            Assert.Equal(a, m);
        }

        [Fact]
        public void Lerp_Endpoints_ReturnInputs()
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(5f, -6f);

            Assert.Equal(a, Point2D.Lerp(a, b, 0f));
            Assert.Equal(b, Point2D.Lerp(a, b, 1f));
        }

        [Fact]
        public void Lerp_Half_EqualsMidpoint()
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(5f, -6f);

            Assert.Equal(Point2D.Midpoint(a, b), Point2D.Lerp(a, b, 0.5f));
        }

        [Theory]
        [InlineData(2f, 9f, -14f)]
        [InlineData(-1f, -3f, 10f)]
        public void Lerp_OutsideZeroToOne_Extrapolates(float t, float expectedX, float expectedY)
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(5f, -6f);

            var p = Point2D.Lerp(a, b, t);

            Assert.Equal(expectedX, p.X, Precision);
            Assert.Equal(expectedY, p.Y, Precision);
        }

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void Lerp_NonFiniteT_Throws(float t)
        {
            var ex = Assert.Throws<ArgumentException>(() => Point2D.Lerp(Point2D.Origin, new Point2D(1f, 1f), t));
            Assert.Equal("t", ex.ParamName);
        }

        // ---- Operators with Vector2D ----

        [Fact]
        public void PointMinusPoint_IsDisplacementVector()
        {
            var from = new Point2D(1f, 2f);
            var to = new Point2D(4f, 6f);

            Vector2D d = to - from;

            Assert.Equal(new Vector2D(3f, 4f), d);
            Assert.Equal(5f, d.Magnitude, Precision);
        }

        [Fact]
        public void PointPlusVector_Translates()
        {
            Assert.Equal(new Point2D(4f, 6f), new Point2D(1f, 2f) + new Vector2D(3f, 4f));
        }

        [Fact]
        public void PointMinusVector_TranslatesBackward()
        {
            Assert.Equal(new Point2D(1f, 2f), new Point2D(4f, 6f) - new Vector2D(3f, 4f));
        }

        [Fact]
        public void PointPlusDisplacement_ReturnsTarget()
        {
            var a = new Point2D(-2.5f, 7f);
            var b = new Point2D(3f, -1.25f);

            Assert.True((a + (b - a)).ApproximatelyEquals(b));
        }

        // ---- Approximate equality ----

        [Fact]
        public void ApproximatelyEquals_WithinDefaultTolerance_IsTrue()
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(1f, 2f + 1e-6f);

            Assert.True(a.ApproximatelyEquals(b));
        }

        [Fact]
        public void ApproximatelyEquals_BeyondDefaultTolerance_IsFalse()
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(1f, 2.0001f);

            Assert.False(a.ApproximatelyEquals(b));
        }

        [Fact]
        public void ApproximatelyEquals_CustomTolerance()
        {
            var a = new Point2D(0f, 0f);
            var b = new Point2D(0.3f, 0.4f); // distance 0.5

            Assert.True(a.ApproximatelyEquals(b, 0.6f));
            Assert.False(a.ApproximatelyEquals(b, 0.4f));
        }

        [Fact]
        public void ApproximatelyEquals_ZeroTolerance_IsAlwaysFalse()
        {
            var a = new Point2D(1f, 1f);

            // Strict "less than" comparison: even identical points are not within 0.
            Assert.False(a.ApproximatelyEquals(a, 0f));
        }

        [Theory]
        [InlineData(-1e-5f)]
        [InlineData(float.NaN)]
        public void ApproximatelyEquals_InvalidTolerance_Throws(float tolerance)
        {
            var a = new Point2D(1f, 1f);

            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, tolerance));
            Assert.Equal("tolerance", ex.ParamName);
        }

        // ---- Exact equality & hashing ----

        [Fact]
        public void Equality_IsExact()
        {
            var a = new Point2D(1f, 2f);
            var b = new Point2D(1f, 2f + 1e-6f);

            Assert.False(a == b);
            Assert.True(a != b);
            Assert.False(a.Equals(b));
            Assert.True(a.ApproximatelyEquals(b));
        }

        [Fact]
        public void Equality_SameCoordinates_AreEqual()
        {
            var a = new Point2D(1.5f, -2.5f);
            var b = new Point2D(1.5f, -2.5f);

            Assert.True(a == b);
            Assert.False(a != b);
            Assert.True(a.Equals(b));
            Assert.True(a.Equals((object)b));
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void Equals_Object_OtherTypeOrNull_IsFalse()
        {
            var a = new Point2D(1f, 2f);

            Assert.False(a.Equals(null));
            Assert.False(a.Equals("(1, 2)"));
        }

        [Fact]
        public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
        {
            var a = new Point2D(0f, 0f);
            var b = new Point2D(-0f, -0f);

            Assert.True(a == b);
            Assert.True(a.Equals(b));
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void WorksAsDictionaryKey()
        {
            var map = new Dictionary<Point2D, string>
            {
                [new Point2D(1f, 2f)] = "a",
                [new Point2D(3f, 4f)] = "b",
            };

            Assert.Equal("a", map[new Point2D(1f, 2f)]);
            Assert.Equal("b", map[new Point2D(3f, 4f)]);
            Assert.False(map.ContainsKey(new Point2D(1f, 2f + 1e-6f)));
        }

        // ---- Deconstruct & ToString ----

        [Fact]
        public void Deconstruct_ReturnsCoordinates()
        {
            var (x, y) = new Point2D(7f, -8f);

            Assert.Equal(7f, x);
            Assert.Equal(-8f, y);
        }

        [Fact]
        public void ToString_UsesInvariantCulture()
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                // German uses a comma as the decimal separator.
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

                Assert.Equal("(1.5, -2.25)", new Point2D(1.5f, -2.25f).ToString());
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
            var a = new Point2D(1f, 2f);
            var b = new Point2D(4f, 6f);

            // Warm up so JIT compilation is not counted.
            float sink = RunHotPath(a, b);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                sink += RunHotPath(a, b);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
            Assert.True(sink > 0f);
        }

        private static float RunHotPath(Point2D a, Point2D b)
        {
            float total = a.DistanceTo(b) + a.DistanceSquaredTo(b);
            total += Point2D.Midpoint(a, b).X + Point2D.Lerp(a, b, 0.25f).Y;
            total += a.ApproximatelyEquals(b) ? 1f : 0f;
            total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
            total += a == b ? 1f : 0f;
            total += a.Equals(b) ? 1f : 0f;
            total += (b - a).X + (a + (b - a)).Y + (a - (b - a)).X;
            total += a.GetHashCode() & 1;
            return total;
        }
    }
}
