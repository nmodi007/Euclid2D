using System;
using System.Collections.Generic;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class LineSegment2DTests
    {
        private const float Precision = 1e-6f;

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
        public void Constructor_StoresEndpoints()
        {
            var s = new LineSegment2D(new Point2D(1f, 2f), new Point2D(3f, -4f));

            Assert.Equal(new Point2D(1f, 2f), s.Start);
            Assert.Equal(new Point2D(3f, -4f), s.End);
            Assert.True(s.IsValid);
        }

        [Fact]
        public void Constructor_NonFiniteEndpoint_Throws()
        {
            Assert.Equal("start", Assert.Throws<ArgumentException>(() => new LineSegment2D(InfinitePoint(), Point2D.Origin)).ParamName);
            Assert.Equal("end", Assert.Throws<ArgumentException>(() => new LineSegment2D(Point2D.Origin, InfinitePoint())).ParamName);
        }

        [Fact]
        public void Constructor_AllowsDegenerateSegment()
        {
            var p = new Point2D(2f, 3f);
            var s = new LineSegment2D(p, p);

            Assert.True(s.IsValid);
            Assert.True(s.IsDegenerate);
        }

        [Fact]
        public void Default_IsValidDegenerateSegmentAtOrigin()
        {
            var s = default(LineSegment2D);

            Assert.True(s.IsValid);
            Assert.True(s.IsDegenerate);
            Assert.Equal(Point2D.Origin, s.Start);
        }

        // ---- Properties ----

        [Fact]
        public void Measurements_ThreeFourFive()
        {
            var s = new LineSegment2D(new Point2D(0f, 0f), new Point2D(3f, 4f));

            Assert.Equal(5f, s.Length, Precision);
            Assert.Equal(25f, s.LengthSquared);
            Assert.Equal(new Point2D(1.5f, 2f), s.Midpoint);
            Assert.Equal(new Vector2D(3f, 4f), s.Displacement);
            Assert.False(s.IsDegenerate);
        }

        [Fact]
        public void Direction_IsUnitFromStartToEnd()
        {
            var s = new LineSegment2D(new Point2D(1f, 1f), new Point2D(4f, 5f));

            AssertApprox(0.6f, 0.8f, s.Direction);
            Assert.True(s.Direction.IsNormalized);
        }

        [Fact]
        public void Normal_IsUnitLeftPerpendicular()
        {
            var s = new LineSegment2D(new Point2D(1f, 1f), new Point2D(4f, 5f));

            AssertApprox(-0.8f, 0.6f, s.Normal);
            Assert.True(Vector2D.Cross(s.Direction, s.Normal) > 0f);
        }

        [Fact]
        public void Normal_OfCounterClockwiseEdge_PointsInward()
        {
            // Bottom edge of a counter-clockwise unit square, traversed left to right.
            var bottom = new LineSegment2D(new Point2D(0f, 0f), new Point2D(1f, 0f));

            AssertApprox(0f, 1f, bottom.Normal);
        }

        [Fact]
        public void IsDegenerate_UsesDefaultTolerance()
        {
            Assert.True(new LineSegment2D(Point2D.Origin, new Point2D(5e-6f, 0f)).IsDegenerate);
            Assert.False(new LineSegment2D(Point2D.Origin, new Point2D(1e-4f, 0f)).IsDegenerate);
        }

        [Fact]
        public void Degenerate_DirectionAndNormalAreZero()
        {
            var p = new Point2D(2f, 3f);
            var s = new LineSegment2D(p, p);

            Assert.Equal(Vector2D.Zero, s.Direction);
            Assert.Equal(Vector2D.Zero, s.Normal);
            Assert.Equal(0f, s.Length);
            Assert.Equal(p, s.Midpoint);
        }

        // ---- Points ----

        [Fact]
        public void GetPoint_InterpolatesWithoutClamping()
        {
            var s = new LineSegment2D(new Point2D(1f, 2f), new Point2D(5f, -6f));

            Assert.Equal(s.Start, s.GetPoint(0f));
            Assert.Equal(s.End, s.GetPoint(1f));
            Assert.Equal(new Point2D(3f, -2f), s.GetPoint(0.5f));
            AssertApprox(9f, -14f, s.GetPoint(2f));
        }

        [Fact]
        public void GetPoint_NonFinite_Throws()
        {
            var s = new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f));

            Assert.Equal("t", Assert.Throws<ArgumentException>(() => s.GetPoint(float.NaN)).ParamName);
        }

        [Fact]
        public void ClosestPoint_Interior_IsProjection()
        {
            var s = new LineSegment2D(new Point2D(0f, 0f), new Point2D(10f, 0f));

            Assert.Equal(new Point2D(4f, 0f), s.ClosestPoint(new Point2D(4f, 3f)));
            Assert.Equal(3f, s.DistanceTo(new Point2D(4f, 3f)));
            Assert.Equal(9f, s.DistanceSquaredTo(new Point2D(4f, -3f)));
        }

        [Fact]
        public void ClosestPoint_BeyondEnds_ReturnsEndpointsExactly()
        {
            var s = new LineSegment2D(new Point2D(1.1f, 1.3f), new Point2D(4.7f, 5.9f));

            Assert.Equal(s.Start, s.ClosestPoint(new Point2D(-100f, -100f)));
            Assert.Equal(s.End, s.ClosestPoint(new Point2D(100f, 100f)));
        }

        [Fact]
        public void DistanceTo_BeyondEnd_IsDistanceToEndpoint()
        {
            var s = new LineSegment2D(new Point2D(0f, 0f), new Point2D(10f, 0f));

            Assert.Equal(5f, s.DistanceTo(new Point2D(13f, 4f)), Precision);
            Assert.Equal(5f, s.DistanceTo(new Point2D(-3f, -4f)), Precision);
        }

        [Fact]
        public void ClosestPoint_OnSegment_IsThePointItself()
        {
            var s = new LineSegment2D(new Point2D(0f, 0f), new Point2D(10f, 0f));

            Assert.Equal(new Point2D(7f, 0f), s.ClosestPoint(new Point2D(7f, 0f)));
            Assert.Equal(0f, s.DistanceTo(new Point2D(7f, 0f)));
        }

        [Fact]
        public void Degenerate_ClosestPointIsStart()
        {
            var p = new Point2D(2f, 3f);
            var s = new LineSegment2D(p, p);

            Assert.Equal(p, s.ClosestPoint(new Point2D(5f, 7f)));
            Assert.Equal(5f, s.DistanceTo(new Point2D(5f, 7f)), Precision);
        }

        // ---- Conversions ----

        [Fact]
        public void Reverse_SwapsEndpoints_NegatesDirection()
        {
            var s = new LineSegment2D(new Point2D(1f, 1f), new Point2D(4f, 5f));
            var r = s.Reverse();

            Assert.Equal(s.End, r.Start);
            Assert.Equal(s.Start, r.End);
            AssertApprox(-0.6f, -0.8f, r.Direction);
            Assert.Equal(s.Length, r.Length);
        }

        [Fact]
        public void ToLine_OriginIsStart_DirectionTowardEnd()
        {
            var s = new LineSegment2D(new Point2D(1f, 1f), new Point2D(4f, 5f));
            var line = s.ToLine();

            Assert.Equal(s.Start, line.Origin);
            AssertApprox(0.6f, 0.8f, line.Direction);
            Assert.True(line.IsValid);
            Assert.Equal(LineSide.On, line.SideOf(s.End));
        }

        [Fact]
        public void ToLine_Degenerate_Throws()
        {
            var p = new Point2D(2f, 3f);

            Assert.Throws<InvalidOperationException>(() => new LineSegment2D(p, p).ToLine());
        }

        // ---- Equality ----

        [Fact]
        public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
        {
            var a = new LineSegment2D(new Point2D(1f, 2f), new Point2D(3f, 4f));
            var b = new LineSegment2D(new Point2D(1f, 2f + 1e-6f), new Point2D(3f, 4f));

            Assert.False(a == b);
            Assert.True(a != b);
            Assert.False(a.Equals(b));
            Assert.True(a.ApproximatelyEquals(b));
            Assert.False(a.ApproximatelyEquals(new LineSegment2D(new Point2D(1f, 2.0001f), new Point2D(3f, 4f))));
            Assert.True(a.ApproximatelyEquals(new LineSegment2D(new Point2D(1f, 2.0001f), new Point2D(3f, 4f)), 0.001f));
            Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, float.NaN)).ParamName);
        }

        [Fact]
        public void Equality_IsOrderSensitive()
        {
            var s = new LineSegment2D(new Point2D(1f, 2f), new Point2D(3f, 4f));

            Assert.False(s == s.Reverse());
            Assert.False(s.ApproximatelyEquals(s.Reverse()));
            Assert.True(s == s.Reverse().Reverse());
        }

        [Fact]
        public void EqualSegments_HaveEqualHashCodes_IncludingNegativeZero()
        {
            var a = new LineSegment2D(new Point2D(0f, 0f), new Point2D(1f, 0f));
            var b = new LineSegment2D(new Point2D(-0f, -0f), new Point2D(1f, -0f));

            Assert.True(a == b);
            Assert.True(a.Equals(b));
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void WorksAsDictionaryKey()
        {
            var map = new Dictionary<LineSegment2D, string>
            {
                [new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f))] = "a",
                [new LineSegment2D(new Point2D(1f, 0f), Point2D.Origin)] = "b",
            };

            Assert.Equal("a", map[new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f))]);
            Assert.Equal("b", map[new LineSegment2D(new Point2D(1f, 0f), Point2D.Origin)]);
        }

        [Fact]
        public void Equals_Object()
        {
            var a = new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f));

            Assert.True(a.Equals((object)new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f))));
            Assert.False(a.Equals(null));
            Assert.False(a.Equals("segment"));
        }

        // ---- Deconstruct & ToString ----

        [Fact]
        public void Deconstruct_ReturnsEndpoints()
        {
            var (start, end) = new LineSegment2D(new Point2D(7f, -8f), new Point2D(1f, 2f));

            Assert.Equal(new Point2D(7f, -8f), start);
            Assert.Equal(new Point2D(1f, 2f), end);
        }

        [Fact]
        public void ToString_UsesInvariantCulture()
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

                Assert.Equal(
                    "LineSegment2D { Start = (1.5, -2), End = (0, 3.25) }",
                    new LineSegment2D(new Point2D(1.5f, -2f), new Point2D(0f, 3.25f)).ToString());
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
            var a = new LineSegment2D(new Point2D(1f, 2f), new Point2D(4f, 6f));
            var b = new LineSegment2D(new Point2D(0f, 1f), new Point2D(5f, 1f));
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

        private static float RunHotPath(in LineSegment2D a, in LineSegment2D b, Point2D p)
        {
            float total = a.Length + a.LengthSquared + a.Midpoint.X + a.Displacement.Y;
            total += a.Direction.X + a.Normal.Y + (a.IsDegenerate ? 1f : 0f);
            total += a.GetPoint(0.25f).X + a.ClosestPoint(p).Y;
            total += a.DistanceTo(p) + a.DistanceSquaredTo(p);
            total += a.Reverse().Start.X + a.ToLine().Direction.X;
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
