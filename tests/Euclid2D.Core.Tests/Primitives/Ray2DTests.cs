using System;
using System.Collections.Generic;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class Ray2DTests
    {
        private const float Precision = 1e-6f;
        private const float Pi = MathF.PI;

        // A point whose x-coordinate overflowed to infinity; the public constructor cannot make one.
        private static Point2D InfinitePoint() => new Point2D(float.MaxValue, 0f) + new Vector2D(float.MaxValue, 0f);

        private static void AssertApprox(float expectedX, float expectedY, Vector2D actual, float precision = Precision)
        {
            Assert.Equal(expectedX, actual.X, precision);
            Assert.Equal(expectedY, actual.Y, precision);
        }

        // ---- Construction & validation ----

        [Fact]
        public void Constructor_StoresFields()
        {
            var ray = new Ray2D(new Point2D(1f, 2f), Vector2D.UnitY);

            Assert.Equal(new Point2D(1f, 2f), ray.Origin);
            Assert.Equal(Vector2D.UnitY, ray.Direction);
            Assert.True(ray.IsValid);
        }

        [Fact]
        public void Constructor_NonUnitDirection_Throws()
        {
            Assert.Equal("direction", Assert.Throws<ArgumentException>(() => new Ray2D(Point2D.Origin, new Vector2D(0f, 3f))).ParamName);
            Assert.Equal("direction", Assert.Throws<ArgumentException>(() => new Ray2D(Point2D.Origin, Vector2D.Zero)).ParamName);
            Assert.Equal("direction", Assert.Throws<ArgumentException>(() => new Ray2D(Point2D.Origin, Vector2D.UnitX / 0f)).ParamName);
        }

        [Fact]
        public void Constructor_NonFiniteOrigin_Throws()
        {
            Assert.Equal("origin", Assert.Throws<ArgumentException>(() => new Ray2D(InfinitePoint(), Vector2D.UnitX)).ParamName);
        }

        [Fact]
        public void Default_IsNotValid()
        {
            Assert.False(default(Ray2D).IsValid);
        }

        // ---- Factories ----

        [Fact]
        public void FromPoints_DirectionTowardThroughPoint()
        {
            var ray = Ray2D.FromPoints(new Point2D(1f, 1f), new Point2D(4f, 5f));

            Assert.Equal(new Point2D(1f, 1f), ray.Origin);
            AssertApprox(0.6f, 0.8f, ray.Direction);
            Assert.True(ray.IsValid);
        }

        [Fact]
        public void FromPoints_CoincidentOrNonFinite_Throws()
        {
            var p = new Point2D(2f, 3f);

            Assert.Equal("through", Assert.Throws<ArgumentException>(() => Ray2D.FromPoints(p, p)).ParamName);
            Assert.Equal("origin", Assert.Throws<ArgumentException>(() => Ray2D.FromPoints(InfinitePoint(), p)).ParamName);
            Assert.Equal("through", Assert.Throws<ArgumentException>(() => Ray2D.FromPoints(p, InfinitePoint())).ParamName);
        }

        [Fact]
        public void FromPointAndDirection_NormalizesDirection()
        {
            var ray = Ray2D.FromPointAndDirection(new Point2D(1f, 2f), new Vector2D(-3f, 4f));

            AssertApprox(-0.6f, 0.8f, ray.Direction);
            Assert.True(ray.Direction.IsNormalized);
        }

        [Fact]
        public void FromPointAndDirection_NearlyZeroDirection_Throws()
        {
            Assert.Equal("direction", Assert.Throws<ArgumentException>(() => Ray2D.FromPointAndDirection(Point2D.Origin, Vector2D.Zero)).ParamName);
        }

        [Fact]
        public void FromPointAndAngle_IsCounterClockwiseFromX()
        {
            var ray = Ray2D.FromPointAndAngle(Point2D.Origin, Pi);

            AssertApprox(-1f, 0f, ray.Direction);
            Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Ray2D.FromPointAndAngle(Point2D.Origin, float.NaN)).ParamName);
        }

        // ---- Points ----

        [Fact]
        public void GetPoint_IsDistanceAlongDirection()
        {
            var ray = new Ray2D(new Point2D(1f, 1f), Vector2D.UnitX);

            Assert.Equal(new Point2D(1f, 1f), ray.GetPoint(0f));
            Assert.Equal(new Point2D(3.5f, 1f), ray.GetPoint(2.5f));
        }

        [Fact]
        public void GetPoint_NegativeDistance_ThrowsOutOfRange()
        {
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => ray.GetPoint(-0.1f));
            Assert.Equal("distance", ex.ParamName);
        }

        [Fact]
        public void GetPoint_NonFinite_Throws()
        {
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal("distance", Assert.Throws<ArgumentException>(() => ray.GetPoint(float.NaN)).ParamName);
            Assert.Equal("distance", Assert.Throws<ArgumentException>(() => ray.GetPoint(float.PositiveInfinity)).ParamName);
        }

        [Fact]
        public void ClosestPoint_AheadOfOrigin_IsProjection()
        {
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(new Point2D(3f, 0f), ray.ClosestPoint(new Point2D(3f, 4f)));
            Assert.Equal(4f, ray.DistanceTo(new Point2D(3f, 4f)));
            Assert.Equal(16f, ray.DistanceSquaredTo(new Point2D(3f, 4f)));
        }

        [Fact]
        public void ClosestPoint_BehindOrigin_IsOrigin()
        {
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            Assert.Equal(Point2D.Origin, ray.ClosestPoint(new Point2D(-3f, 4f)));
            Assert.Equal(5f, ray.DistanceTo(new Point2D(-3f, 4f)), Precision);
            Assert.Equal(25f, ray.DistanceSquaredTo(new Point2D(-3f, 4f)), Precision);
        }

        [Fact]
        public void ClosestPoint_PerpendicularToOrigin_IsOrigin()
        {
            var ray = new Ray2D(new Point2D(1f, 1f), Vector2D.UnitY);

            Assert.Equal(new Point2D(1f, 1f), ray.ClosestPoint(new Point2D(6f, 1f)));
        }

        [Fact]
        public void ToLine_KeepsOriginAndDirection()
        {
            var ray = Ray2D.FromPoints(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var line = ray.ToLine();

            Assert.Equal(ray.Origin, line.Origin);
            Assert.Equal(ray.Direction, line.Direction);
            Assert.True(line.IsValid);
        }

        // ---- Equality ----

        [Fact]
        public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
        {
            var a = new Ray2D(new Point2D(1f, 2f), Vector2D.UnitX);
            var b = new Ray2D(new Point2D(1f, 2f + 1e-6f), Vector2D.UnitX);

            Assert.False(a == b);
            Assert.True(a != b);
            Assert.False(a.Equals(b));
            Assert.True(a.ApproximatelyEquals(b));
            Assert.False(a.ApproximatelyEquals(new Ray2D(new Point2D(1f, 2.0001f), Vector2D.UnitX)));
            Assert.True(a.ApproximatelyEquals(new Ray2D(new Point2D(1f, 2.0001f), Vector2D.UnitX), 0.001f));
            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, -1f)).ParamName);
        }

        [Fact]
        public void EqualRays_HaveEqualHashCodes_IncludingNegativeZero()
        {
            var a = new Ray2D(new Point2D(0f, 0f), Vector2D.UnitX);
            var b = new Ray2D(new Point2D(-0f, -0f), Vector2D.UnitX);

            Assert.True(a == b);
            Assert.True(a.Equals(b));
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void WorksAsHashSetElement()
        {
            var set = new HashSet<Ray2D>
            {
                new Ray2D(Point2D.Origin, Vector2D.UnitX),
                new Ray2D(Point2D.Origin, Vector2D.UnitX),
                new Ray2D(Point2D.Origin, -Vector2D.UnitX),
            };

            Assert.Equal(2, set.Count);
        }

        [Fact]
        public void Equals_Object()
        {
            var a = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            Assert.True(a.Equals((object)new Ray2D(Point2D.Origin, Vector2D.UnitX)));
            Assert.False(a.Equals(null));
            Assert.False(a.Equals(new Line2D(Point2D.Origin, Vector2D.UnitX)));
        }

        // ---- Deconstruct & ToString ----

        [Fact]
        public void Deconstruct_ReturnsFields()
        {
            var (origin, direction) = new Ray2D(new Point2D(7f, -8f), Vector2D.UnitY);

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
                    "Ray2D { Origin = (1.5, -2), Direction = <0, 1> }",
                    new Ray2D(new Point2D(1.5f, -2f), Vector2D.UnitY).ToString());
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
            var a = Ray2D.FromPoints(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var b = new Ray2D(new Point2D(0f, 1f), Vector2D.UnitX);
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

        private static float RunHotPath(in Ray2D a, in Ray2D b, Point2D p)
        {
            var built = Ray2D.FromPointAndDirection(p, new Vector2D(2f, 1f));
            built = Ray2D.FromPointAndAngle(p, 0.5f);
            float total = built.Direction.X;
            total += a.GetPoint(1.5f).X + a.ClosestPoint(p).Y;
            total += a.DistanceTo(p) + a.DistanceSquaredTo(p);
            total += a.ToLine().Normal.X;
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
