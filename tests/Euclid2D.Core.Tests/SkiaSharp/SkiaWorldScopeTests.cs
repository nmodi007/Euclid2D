using System;
using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests
{
    public class SkiaWorldScopeTests
    {
        private const float Precision = 1e-3f;

        private static SkiaViewport Viewport() => new SkiaViewport(101f, 101f, 10f, new Point2D(1f, -2f));

        private static void AssertMatrixApprox(SKMatrix expected, SKMatrix actual)
        {
            Assert.Equal(expected.ScaleX, actual.ScaleX, Precision);
            Assert.Equal(expected.SkewX, actual.SkewX, Precision);
            Assert.Equal(expected.TransX, actual.TransX, Precision);
            Assert.Equal(expected.SkewY, actual.SkewY, Precision);
            Assert.Equal(expected.ScaleY, actual.ScaleY, Precision);
            Assert.Equal(expected.TransY, actual.TransY, Precision);
        }

        [Fact]
        public void Push_AppliesWorldToScreenMatrix_AndDisposeRestores()
        {
            var viewport = Viewport();
            using var bitmap = SkiaTestHelpers.NewBitmap(101, 101);
            using var canvas = new SKCanvas(bitmap);
            int saveCount = canvas.SaveCount;

            using (SkiaWorldScope.Push(canvas, viewport))
            {
                AssertMatrixApprox(viewport.WorldToScreenMatrix, canvas.TotalMatrix);
            }

            AssertMatrixApprox(SKMatrix.Identity, canvas.TotalMatrix);
            Assert.Equal(saveCount, canvas.SaveCount);
        }

        [Fact]
        public void Push_ComposesWithExistingCanvasTransform()
        {
            var viewport = Viewport();
            using var bitmap = SkiaTestHelpers.NewBitmap(300, 300);
            using var canvas = new SKCanvas(bitmap);

            // A device-pixel-ratio style transform already on the canvas stays underneath.
            canvas.Translate(5f, 7f);
            canvas.Scale(2f, 2f);

            using (SkiaWorldScope.Push(canvas, viewport))
            {
                var world = new Point2D(3f, 4f);
                SKPoint screen = viewport.WorldToScreen(world);
                SKPoint device = canvas.TotalMatrix.MapPoint(world.X, world.Y);

                Assert.Equal(5f + 2f * screen.X, device.X, Precision);
                Assert.Equal(7f + 2f * screen.Y, device.Y, Precision);
            }

            Assert.Equal(2f, canvas.TotalMatrix.ScaleX, Precision);
            Assert.Equal(5f, canvas.TotalMatrix.TransX, Precision);
        }

        [Fact]
        public void Dispose_RestoresUnbalancedSaves()
        {
            using var bitmap = SkiaTestHelpers.NewBitmap(10, 10);
            using var canvas = new SKCanvas(bitmap);
            int saveCount = canvas.SaveCount;

            using (SkiaWorldScope.Push(canvas, Viewport()))
            {
                canvas.Save();
                canvas.Save();
                canvas.Translate(100f, 100f);
            }

            Assert.Equal(saveCount, canvas.SaveCount);
            AssertMatrixApprox(SKMatrix.Identity, canvas.TotalMatrix);
        }

        [Fact]
        public void Push_YUpGeometry_DrawsUpOnScreen()
        {
            // A world rectangle above the x-axis must appear in the upper half of the canvas.
            var viewport = new SkiaViewport(100f, 100f, 10f, Point2D.Origin);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            using SKBitmap bitmap = SkiaTestHelpers.Render(100, 100, canvas =>
            {
                using (SkiaWorldScope.Push(canvas, viewport))
                {
                    canvas.DrawRect(new SKRect(-1f, 1f, 1f, 3f), fill);
                }
            });

            // World y in [1, 3] is screen y in [20, 40].
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 50, 30));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 50, 70));
        }

        [Fact]
        public void DefaultScope_DisposeDoesNothing()
        {
            var scope = default(SkiaWorldScope);
            scope.Dispose();
        }

        [Fact]
        public void Push_InvalidArguments_Throw()
        {
            using var bitmap = SkiaTestHelpers.NewBitmap(10, 10);
            using var canvas = new SKCanvas(bitmap);
            var viewport = Viewport();

            Assert.Equal("canvas", Assert.Throws<ArgumentNullException>(() =>
            {
                SkiaWorldScope.Push(null!, viewport).Dispose();
            }).ParamName);

            Assert.Equal("viewport", Assert.Throws<ArgumentException>(() =>
            {
                SkiaWorldScope.Push(canvas, default(SkiaViewport)).Dispose();
            }).ParamName);
        }
    }
}
