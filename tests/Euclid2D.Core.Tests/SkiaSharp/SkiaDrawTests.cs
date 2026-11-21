using System;
using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests
{
    /// <summary>
    /// Small bitmap render checks for <see cref="SkiaDraw"/>. Antialiasing is off so pixel
    /// coverage is exact: a pixel is inked when its center is inside the shape.
    /// </summary>
    public class SkiaDrawTests
    {
        private const int Size = 101;

        // 101 x 101 px at the given zoom, centered on the origin: the world origin sits at the pixel
        // position (50.5, 50.5), the center of pixel (50, 50).
        private static SkiaViewport Viewport(float pixelsPerUnit = 10f) =>
            new SkiaViewport(Size, Size, pixelsPerUnit, Point2D.Origin);

        private static SKBitmap RenderWorld(SkiaViewport viewport, Action<SKCanvas> draw) =>
            SkiaTestHelpers.Render(Size, Size, canvas =>
            {
                using (SkiaWorldScope.Push(canvas, viewport))
                {
                    draw(canvas);
                }
            });

        // ---- Segments, lines, rays ----

        [Fact]
        public void DrawSegment_InksBetweenEndpointsOnly()
        {
            var viewport = Viewport();
            var segment = new LineSegment2D(new Point2D(-2f, 0f), new Point2D(2f, 0f));
            using SKPaint paint = SkiaTestHelpers.StrokePaint(3f);

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawSegment(c, viewport, segment, paint));

            // Screen x from 30.5 to 70.5 on row 50 (butt caps).
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 50, 50));
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 35, 50));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 80, 50));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 20, 50));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 50, 60));
        }

        [Fact]
        public void DrawLine_StrokeWidthIsInPixelsAtAnyZoom()
        {
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);
            using SKPaint paint = SkiaTestHelpers.StrokePaint(3f);

            int Thickness(float zoom)
            {
                var viewport = Viewport(zoom);
                using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawLine(c, viewport, line, paint));
                return SkiaTestHelpers.CountInkedInColumn(bitmap, 20);
            }

            int atTen = Thickness(10f);
            int atForty = Thickness(40f);
            int atQuarter = Thickness(0.25f);

            Assert.InRange(atTen, 3, 4);
            Assert.Equal(atTen, atForty);
            Assert.Equal(atTen, atQuarter);
            Assert.Equal(3f, paint.StrokeWidth);
        }

        [Fact]
        public void DrawLine_SpansWholeCanvas()
        {
            var viewport = Viewport();
            var line = Line2D.FromPoints(Point2D.Origin, new Point2D(1f, 1f));
            using SKPaint paint = SkiaTestHelpers.StrokePaint(3f);

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawLine(c, viewport, line, paint));

            // The world diagonal y = x runs from the bottom-left to the top-right of the canvas.
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 2, 98));
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 98, 2));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 2, 2));
        }

        [Fact]
        public void DrawLine_Hairline_DrawsOnePixel()
        {
            var viewport = Viewport(37f);
            var line = new Line2D(Point2D.Origin, Vector2D.UnitX);
            using SKPaint paint = SkiaTestHelpers.StrokePaint(0f);

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawLine(c, viewport, line, paint));

            Assert.Equal(1, SkiaTestHelpers.CountInkedInColumn(bitmap, 10));
        }

        [Fact]
        public void DrawRay_InksOnlyAheadOfOrigin()
        {
            var viewport = Viewport();
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);
            using SKPaint paint = SkiaTestHelpers.StrokePaint(3f);

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawRay(c, viewport, ray, paint));

            Assert.True(SkiaTestHelpers.IsInked(bitmap, 99, 50));
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 60, 50));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 40, 50));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 1, 50));
        }

        [Fact]
        public void DrawRay_PointingAwayFromView_DrawsNothing()
        {
            var viewport = Viewport();
            var ray = new Ray2D(new Point2D(20f, 0f), Vector2D.UnitX);
            using SKPaint paint = SkiaTestHelpers.StrokePaint(3f);

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawRay(c, viewport, ray, paint));

            Assert.Equal(0, SkiaTestHelpers.CountInkedInRows(bitmap, 0, Size));
        }

        // ---- Point markers ----

        [Fact]
        public void DrawPoint_RadiusIsInPixelsAtAnyZoom()
        {
            using SKPaint fill = SkiaTestHelpers.FillPaint();

            int Diameter(float zoom)
            {
                var viewport = Viewport(zoom);
                using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawPoint(c, viewport, Point2D.Origin, 5f, fill));
                return SkiaTestHelpers.CountInkedInRow(bitmap, 50);
            }

            int atTen = Diameter(10f);

            Assert.InRange(atTen, 9, 11);
            Assert.Equal(atTen, Diameter(80f));
            Assert.Equal(atTen, Diameter(0.5f));
        }

        [Fact]
        public void DrawPoint_IsPlacedAtWorldPosition()
        {
            var viewport = Viewport();
            using SKPaint fill = SkiaTestHelpers.FillPaint();

            using SKBitmap bitmap = RenderWorld(viewport, c => SkiaDraw.DrawPoint(c, viewport, new Point2D(2f, 3f), 3f, fill));

            // World (2, 3) is the pixel position (70.5, 20.5).
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 70, 20));
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 70, 80));
        }

        // ---- Vector arrows ----

        [Fact]
        public void DrawVector_HorizontalArrow_TipAndHeadInPixels()
        {
            var viewport = Viewport();
            using SKPaint shaft = SkiaTestHelpers.StrokePaint(1f);
            using SKPaint head = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawVector(c, viewport, Point2D.Origin, new Vector2D(3f, 0f), shaft, head, arrowHead, 12f, 9f));

            // The tip is at pixel x 80.5 and the head's base at 68.5, 9 px wide.
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 55, 50));   // shaft
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 78, 50));   // head near the tip
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 70, 53));   // head is wider than the 1 px shaft
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 55, 53));  // shaft is 1 px
            Assert.False(SkiaTestHelpers.IsInked(bitmap, 82, 50));  // nothing beyond the tip
        }

        [Fact]
        public void DrawVector_PointsUpForPositiveY()
        {
            var viewport = Viewport();
            using SKPaint shaft = SkiaTestHelpers.StrokePaint(1f);
            using SKPaint head = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawVector(c, viewport, Point2D.Origin, new Vector2D(0f, 3f), shaft, head, arrowHead));

            // The tip is at pixel y 20.5, above the origin on screen.
            Assert.True(SkiaTestHelpers.IsInked(bitmap, 50, 23));
            Assert.True(SkiaTestHelpers.CountInkedInRow(bitmap, 30) >= 3);
            Assert.Equal(0, SkiaTestHelpers.CountInkedInRows(bitmap, 52, Size));
        }

        [Fact]
        public void DrawVector_HeadSizeIndependentOfZoom()
        {
            using SKPaint shaft = SkiaTestHelpers.StrokePaint(1f);
            using SKPaint head = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            int HeadWidthAtBase(float zoom)
            {
                var viewport = Viewport(zoom);

                // Choose the vector so the tip always lands at pixel x 90.5.
                var vector = new Vector2D(40f / zoom, 0f);
                using SKBitmap bitmap = RenderWorld(viewport, c =>
                    SkiaDraw.DrawVector(c, viewport, Point2D.Origin, vector, shaft, head, arrowHead, 20f, 10f));
                return SkiaTestHelpers.CountInkedInColumn(bitmap, 72);
            }

            int atTen = HeadWidthAtBase(10f);

            Assert.True(atTen >= 7);
            Assert.Equal(atTen, HeadWidthAtBase(40f));
        }

        [Fact]
        public void DrawVector_ZeroVector_DrawsNothing()
        {
            var viewport = Viewport();
            using SKPaint shaft = SkiaTestHelpers.StrokePaint(3f);
            using SKPaint head = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();

            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawVector(c, viewport, Point2D.Origin, Vector2D.Zero, shaft, head, arrowHead));

            Assert.Equal(0, SkiaTestHelpers.CountInkedInRows(bitmap, 0, Size));
        }

        // ---- Upright text ----

        [Fact]
        public void DrawTextUpright_GlyphsSitAboveBaseline()
        {
            var viewport = Viewport();
            using var font = new SKFont(SKTypeface.Default, 24f);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            if (font.MeasureText("H") <= 0f)
            {
                // No usable system font on this machine; nothing to check.
                return;
            }

            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawTextUpright(c, viewport, "HHH", Point2D.Origin, font, fill, SKTextAlign.Center));

            // The baseline is pixel y 50.5. Upright capitals ink above it; mirrored ones would ink below.
            int above = SkiaTestHelpers.CountInkedInRows(bitmap, 0, 51);
            int below = SkiaTestHelpers.CountInkedInRows(bitmap, 52, Size);

            Assert.True(above > 20, $"expected ink above the baseline, found {above} pixels");
            Assert.True(below <= above / 10, $"expected little ink below the baseline, found {below} vs {above}");
        }

        [Fact]
        public void DrawTextUpright_OffsetIsInPixelsUpward()
        {
            var viewport = Viewport(3f);
            using var font = new SKFont(SKTypeface.Default, 12f);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            if (font.MeasureText("H") <= 0f)
            {
                return;
            }

            // Raise the baseline 30 px: all ink lands above pixel y 21.
            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawTextUpright(c, viewport, "HH", Point2D.Origin, font, fill, SKTextAlign.Left, 2f, 30f));

            Assert.True(SkiaTestHelpers.CountInkedInRows(bitmap, 0, 22) > 0);
            Assert.Equal(0, SkiaTestHelpers.CountInkedInRows(bitmap, 23, Size));
        }

        [Fact]
        public void DrawTextUpright_TextBlob_GlyphsSitAboveBaseline()
        {
            var viewport = Viewport();
            using var font = new SKFont(SKTypeface.Default, 24f);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            using SKTextBlob? blob = SKTextBlob.Create("HHH", font);
            if (blob is null || font.MeasureText("H") <= 0f)
            {
                return;
            }

            using SKBitmap bitmap = RenderWorld(viewport, c =>
                SkiaDraw.DrawTextUpright(c, viewport, blob, new Point2D(-2f, 0f), fill));

            int above = SkiaTestHelpers.CountInkedInRows(bitmap, 0, 51);
            int below = SkiaTestHelpers.CountInkedInRows(bitmap, 52, Size);

            Assert.True(above > 20);
            Assert.True(below <= above / 10);
        }

        // ---- Canvas state, validation, allocation ----

        [Fact]
        public void Helpers_LeaveCanvasStateUnchanged()
        {
            var viewport = Viewport();
            using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();
            using var font = new SKFont(SKTypeface.Default, 12f);
            using var bitmap = SkiaTestHelpers.NewBitmap(Size, Size);
            using var canvas = new SKCanvas(bitmap);

            using (SkiaWorldScope.Push(canvas, viewport))
            {
                SKMatrix matrix = canvas.TotalMatrix;
                int saveCount = canvas.SaveCount;

                SkiaDraw.DrawSegment(canvas, viewport, new LineSegment2D(Point2D.Origin, new Point2D(1f, 1f)), stroke);
                SkiaDraw.DrawLine(canvas, viewport, new Line2D(Point2D.Origin, Vector2D.UnitY), stroke);
                SkiaDraw.DrawRay(canvas, viewport, new Ray2D(Point2D.Origin, Vector2D.UnitX), stroke);
                SkiaDraw.DrawPoint(canvas, viewport, Point2D.Origin, 4f, fill);
                SkiaDraw.DrawVector(canvas, viewport, Point2D.Origin, new Vector2D(1f, 2f), stroke, fill, arrowHead);
                SkiaDraw.DrawTextUpright(canvas, viewport, "A", Point2D.Origin, font, fill);

                Assert.Equal(saveCount, canvas.SaveCount);
                Assert.Equal(matrix, canvas.TotalMatrix);
            }
        }

        [Fact]
        public void Helpers_InvalidArguments_Throw()
        {
            var viewport = Viewport();
            using SKPaint paint = SkiaTestHelpers.StrokePaint(1f);
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();
            using var font = new SKFont(SKTypeface.Default, 12f);
            using var bitmap = SkiaTestHelpers.NewBitmap(10, 10);
            using var canvas = new SKCanvas(bitmap);
            var segment = new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f));

            Assert.Equal("canvas", Assert.Throws<ArgumentNullException>(() => SkiaDraw.DrawSegment(null!, viewport, segment, paint)).ParamName);
            Assert.Equal("paint", Assert.Throws<ArgumentNullException>(() => SkiaDraw.DrawSegment(canvas, viewport, segment, null!)).ParamName);
            Assert.Equal("viewport", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawSegment(canvas, default(SkiaViewport), segment, paint)).ParamName);
            Assert.Equal("line", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawLine(canvas, viewport, default(Line2D), paint)).ParamName);
            Assert.Equal("ray", Assert.Throws<ArgumentException>(() => SkiaDraw.DrawRay(canvas, viewport, default(Ray2D), paint)).ParamName);
            Assert.Equal("radiusPixels", Assert.Throws<ArgumentOutOfRangeException>(() => SkiaDraw.DrawPoint(canvas, viewport, Point2D.Origin, -1f, paint)).ParamName);
            Assert.Equal("arrowHeadPath", Assert.Throws<ArgumentNullException>(() =>
                SkiaDraw.DrawVector(canvas, viewport, Point2D.Origin, Vector2D.UnitX, paint, paint, null!)).ParamName);
            Assert.Equal("headWidthPixels", Assert.Throws<ArgumentException>(() =>
                SkiaDraw.DrawVector(canvas, viewport, Point2D.Origin, Vector2D.UnitX, paint, paint, arrowHead, 10f, float.NaN)).ParamName);
            Assert.Equal("text", Assert.Throws<ArgumentNullException>(() =>
                SkiaDraw.DrawTextUpright(canvas, viewport, (string)null!, Point2D.Origin, font, paint)).ParamName);
            Assert.Equal("offsetYPixels", Assert.Throws<ArgumentException>(() =>
                SkiaDraw.DrawTextUpright(canvas, viewport, "A", Point2D.Origin, font, paint, SKTextAlign.Left, 0f, float.PositiveInfinity)).ParamName);
        }

        [Fact]
        public void Helpers_DoNotAllocate()
        {
            var viewport = Viewport();
            using SKPaint stroke = SkiaTestHelpers.StrokePaint(2f);
            using SKPaint fill = SkiaTestHelpers.FillPaint();
            using SKPath arrowHead = SkiaDraw.CreateUnitArrowHeadPath();
            using var font = new SKFont(SKTypeface.Default, 12f);
            using SKTextBlob? blob = SKTextBlob.Create("A", font);
            using var bitmap = SkiaTestHelpers.NewBitmap(Size, Size);
            using var canvas = new SKCanvas(bitmap);

            var segment = new LineSegment2D(new Point2D(-1f, -1f), new Point2D(2f, 1f));
            var line = new Line2D(Point2D.Origin, Vector2D.UnitY);
            var ray = new Ray2D(Point2D.Origin, Vector2D.UnitX);

            DrawAll(canvas, viewport, segment, line, ray, stroke, fill, arrowHead, blob);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                DrawAll(canvas, viewport, segment, line, ray, stroke, fill, arrowHead, blob);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
        }

        private static void DrawAll(
            SKCanvas canvas,
            in SkiaViewport viewport,
            in LineSegment2D segment,
            in Line2D line,
            in Ray2D ray,
            SKPaint stroke,
            SKPaint fill,
            SKPath arrowHead,
            SKTextBlob? blob)
        {
            using (SkiaWorldScope.Push(canvas, viewport))
            {
                SkiaDraw.DrawSegment(canvas, viewport, segment, stroke);
                SkiaDraw.DrawLine(canvas, viewport, line, stroke);
                SkiaDraw.DrawRay(canvas, viewport, ray, stroke);
                SkiaDraw.DrawPoint(canvas, viewport, Point2D.Origin, 3f, fill);
                SkiaDraw.DrawVector(canvas, viewport, Point2D.Origin, new Vector2D(1f, 2f), stroke, fill, arrowHead);
                if (blob is not null)
                {
                    SkiaDraw.DrawTextUpright(canvas, viewport, blob, Point2D.Origin, fill, 2f, 2f);
                }
            }
        }
    }
}
