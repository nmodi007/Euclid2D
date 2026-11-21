using System;
using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class SkiaConversionsTests
    {
        [Fact]
        public void Point_ToSKPoint_CopiesCoordinatesWithoutFlip()
        {
            SKPoint p = new Point2D(1.5f, -2.25f).ToSKPoint();

            Assert.Equal(1.5f, p.X);
            Assert.Equal(-2.25f, p.Y);
        }

        [Fact]
        public void Vector_ToSKPoint_CopiesComponentsWithoutFlip()
        {
            SKPoint p = new Vector2D(-3f, 4f).ToSKPoint();

            Assert.Equal(-3f, p.X);
            Assert.Equal(4f, p.Y);
        }

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(1.5f, -2.25f)]
        [InlineData(-1000f, 1e-7f)]
        [InlineData(float.MaxValue, float.MinValue)]
        public void Point_RoundTrip_IsExact(float x, float y)
        {
            var original = new Point2D(x, y);

            Assert.Equal(original, original.ToSKPoint().ToPoint2D());
            Assert.Equal(new SKPoint(x, y), new SKPoint(x, y).ToPoint2D().ToSKPoint());
        }

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(3f, -4f)]
        [InlineData(1e-7f, -1000f)]
        public void Vector_RoundTrip_IsExact(float x, float y)
        {
            var original = new Vector2D(x, y);

            Assert.Equal(original, original.ToSKPoint().ToVector2D());
        }

        [Fact]
        public void NonFiniteSKPoint_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SKPoint(float.NaN, 0f).ToPoint2D());
            Assert.Throws<ArgumentException>(() => new SKPoint(0f, float.PositiveInfinity).ToVector2D());
        }

        [Fact]
        public void Conversions_DoNotAllocate()
        {
            var p = new Point2D(1f, 2f);
            var v = new Vector2D(3f, 4f);
            float sink = p.ToSKPoint().ToPoint2D().X + v.ToSKPoint().ToVector2D().Y;

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                sink += p.ToSKPoint().ToPoint2D().X + v.ToSKPoint().ToVector2D().Y;
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
            Assert.True(sink != 0f);
        }
    }
}
