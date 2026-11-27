using System.Globalization;
using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests;

public class SkiaViewportTests
{
    private const float Precision = 1e-4f;

    // 101 x 101 px at 10 px/unit centered on the origin: the visible world is ±5.05 on both axes
    // and the world origin sits at the pixel position (50.5, 50.5).
    private static SkiaViewport Standard() => new SkiaViewport(101f, 101f, 10f, Point2D.Origin);

    private static void AssertApprox(float expectedX, float expectedY, SKPoint actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresFields()
    {
        var viewport = new SkiaViewport(800f, 600f, 50f, new Point2D(1f, 2f));

        Assert.Equal(800f, viewport.CanvasWidth);
        Assert.Equal(600f, viewport.CanvasHeight);
        Assert.Equal(50f, viewport.PixelsPerUnit);
        Assert.Equal(new Point2D(1f, 2f), viewport.Center);
        Assert.Equal(0.02f, viewport.UnitsPerPixel, 1e-7f);
        Assert.True(viewport.IsValid);
    }

    [Fact]
    public void Constructor_NonPositiveValues_ThrowOutOfRange()
    {
        Assert.Equal("canvasWidth", Assert.Throws<ArgumentOutOfRangeException>(() => new SkiaViewport(0f, 1f, 1f, Point2D.Origin)).ParamName);
        Assert.Equal("canvasHeight", Assert.Throws<ArgumentOutOfRangeException>(() => new SkiaViewport(1f, -1f, 1f, Point2D.Origin)).ParamName);
        Assert.Equal("pixelsPerUnit", Assert.Throws<ArgumentOutOfRangeException>(() => new SkiaViewport(1f, 1f, 0f, Point2D.Origin)).ParamName);
    }

    [Fact]
    public void Constructor_NonFiniteValues_ThrowArgumentException()
    {
        Assert.Equal("canvasWidth", Assert.Throws<ArgumentException>(() => new SkiaViewport(float.NaN, 1f, 1f, Point2D.Origin)).ParamName);
        Assert.Equal("pixelsPerUnit", Assert.Throws<ArgumentException>(() => new SkiaViewport(1f, 1f, float.PositiveInfinity, Point2D.Origin)).ParamName);

        var infinite = new Point2D(float.MaxValue, 0f) + new Vector2D(float.MaxValue, 0f);
        Assert.Equal("center", Assert.Throws<ArgumentException>(() => new SkiaViewport(1f, 1f, 1f, infinite)).ParamName);
    }

    [Fact]
    public void Default_IsNotValid()
    {
        Assert.False(default(SkiaViewport).IsValid);
    }

    // ---- World <-> screen mapping ----

    [Fact]
    public void WorldToScreen_CenterMapsToCanvasCenter()
    {
        var viewport = new SkiaViewport(800f, 600f, 25f, new Point2D(3f, -2f));

        AssertApprox(400f, 300f, viewport.WorldToScreen(new Point2D(3f, -2f)));
    }

    [Fact]
    public void WorldToScreen_FlipsY()
    {
        var viewport = Standard();

        // +x world is +x screen; +y world (up) is −y screen (up on a y-down canvas).
        AssertApprox(60.5f, 50.5f, viewport.WorldToScreen(new Point2D(1f, 0f)));
        AssertApprox(50.5f, 40.5f, viewport.WorldToScreen(new Point2D(0f, 1f)));
    }

    [Fact]
    public void WorldToScreen_Vector_ScalesAndFlipsWithoutPan()
    {
        var viewport = new SkiaViewport(100f, 100f, 20f, new Point2D(7f, 7f));

        AssertApprox(20f, -40f, viewport.WorldToScreen(new Vector2D(1f, 2f)));

        Vector2D back = viewport.ScreenToWorldVector(new SKPoint(20f, -40f));
        Assert.Equal(1f, back.X, Precision);
        Assert.Equal(2f, back.Y, Precision);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1.25f, -3.5f)]
    [InlineData(-4f, 4.75f)]
    [InlineData(123.5f, -77f)]
    public void WorldToScreen_ScreenToWorld_RoundTrip(float x, float y)
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));
        var world = new Point2D(x, y);

        AssertApprox(x, y, viewport.ScreenToWorld(viewport.WorldToScreen(world)));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(640f, 480f)]
    [InlineData(13.5f, 400.25f)]
    public void ScreenToWorld_WorldToScreen_RoundTrip(float sx, float sy)
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));

        AssertApprox(sx, sy, viewport.WorldToScreen(viewport.ScreenToWorld(new SKPoint(sx, sy))), 1e-3f);
    }

    [Fact]
    public void ScreenToWorld_NonFinite_Throws()
    {
        Assert.Throws<ArgumentException>(() => Standard().ScreenToWorld(new SKPoint(float.NaN, 0f)));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1.25f, -3.5f)]
    [InlineData(-40f, 47.5f)]
    public void WorldToScreenMatrix_AgreesWithWorldToScreen(float x, float y)
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));
        SKMatrix m = viewport.WorldToScreenMatrix;
        SKPoint expected = viewport.WorldToScreen(new Point2D(x, y));

        AssertApprox(expected.X, expected.Y, m.MapPoint(x, y), 1e-3f);
        Assert.Equal(37.5f, m.ScaleX);
        Assert.Equal(-37.5f, m.ScaleY);
        Assert.Equal(0f, m.SkewX);
        Assert.Equal(0f, m.SkewY);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(640f, 480f)]
    [InlineData(13.5f, 400.25f)]
    public void ScreenToWorldMatrix_AgreesWithScreenToWorld(float sx, float sy)
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));
        Point2D expected = viewport.ScreenToWorld(new SKPoint(sx, sy));

        AssertApprox(expected.X, expected.Y, viewport.ScreenToWorldMatrix.MapPoint(sx, sy));
    }

    // ---- Visible bounds ----

    [Fact]
    public void VisibleBounds_MapToCanvasCorners()
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));

        // Min is bottom-left (0, height) on screen; max is top-right (width, 0).
        AssertApprox(0f, 480f, viewport.WorldToScreen(viewport.VisibleMin), 1e-3f);
        AssertApprox(640f, 0f, viewport.WorldToScreen(viewport.VisibleMax), 1e-3f);
    }

    [Fact]
    public void VisibleBounds_FollowPanAndZoom()
    {
        var viewport = Standard();
        AssertApprox(-5.05f, -5.05f, viewport.VisibleMin);
        AssertApprox(5.05f, 5.05f, viewport.VisibleMax);

        var zoomed = viewport.WithPixelsPerUnit(20f).WithCenter(new Point2D(10f, -1f));
        AssertApprox(10f - 2.525f, -1f - 2.525f, zoomed.VisibleMin);
        AssertApprox(10f + 2.525f, -1f + 2.525f, zoomed.VisibleMax);
    }

    [Fact]
    public void WithCanvasSize_KeepsZoomAndCenter()
    {
        var resized = Standard().WithCanvasSize(201f, 51f);

        Assert.Equal(10f, resized.PixelsPerUnit);
        Assert.Equal(Point2D.Origin, resized.Center);
        AssertApprox(-10.05f, -2.55f, resized.VisibleMin);
    }

    // ---- FromWorldBounds ----

    [Fact]
    public void FromWorldBounds_FitsTheTighterAxis()
    {
        var viewport = SkiaViewport.FromWorldBounds(300f, 100f, new Point2D(-1f, -1f), new Point2D(3f, 1f));

        // Width allows 300 / 4 = 75 px/unit, height allows 100 / 2 = 50; the tighter one wins.
        Assert.Equal(50f, viewport.PixelsPerUnit, Precision);
        Assert.Equal(new Point2D(1f, 0f), viewport.Center);

        var padded = SkiaViewport.FromWorldBounds(200f, 100f, new Point2D(-1f, -1f), new Point2D(3f, 1f), 10f);

        // Width allows 180 / 4 = 45, height allows 80 / 2 = 40. The top-left world corner
        // (−1, 1) lands 10 px below the top edge, centered horizontally: x = 100 − 2 · 40 = 20.
        Assert.Equal(40f, padded.PixelsPerUnit, Precision);
        AssertApprox(20f, 10f, padded.WorldToScreen(new Point2D(-1f, 1f)));
    }

    [Fact]
    public void FromWorldBounds_InvalidArguments_Throw()
    {
        Assert.Equal("max", Assert.Throws<ArgumentOutOfRangeException>(() =>
            SkiaViewport.FromWorldBounds(100f, 100f, new Point2D(0f, 0f), new Point2D(0f, 1f))).ParamName);
        Assert.Equal("paddingPixels", Assert.Throws<ArgumentOutOfRangeException>(() =>
            SkiaViewport.FromWorldBounds(100f, 100f, Point2D.Origin, new Point2D(1f, 1f), -1f)).ParamName);
        Assert.Equal("paddingPixels", Assert.Throws<ArgumentOutOfRangeException>(() =>
            SkiaViewport.FromWorldBounds(100f, 100f, Point2D.Origin, new Point2D(1f, 1f), 50f)).ParamName);
    }

    // ---- Clipping ----

    [Fact]
    public void TryClip_Line_SpansVisibleWidthInLineDirection()
    {
        var line = new Line2D(new Point2D(0f, 1f), Vector2D.UnitX);

        Assert.True(Standard().TryClipToVisible(line, 0f, out LineSegment2D clipped));
        AssertApprox(-5.05f, 1f, clipped.Start);
        AssertApprox(5.05f, 1f, clipped.End);

        Assert.True(Standard().TryClipToVisible(line.Reverse(), 0f, out clipped));
        AssertApprox(5.05f, 1f, clipped.Start);
    }

    [Fact]
    public void TryClip_Line_MarginExpandsByPixels()
    {
        var line = new Line2D(Point2D.Origin, Vector2D.UnitY);

        Assert.True(Standard().TryClipToVisible(line, 10f, out LineSegment2D clipped));

        // 10 px at 10 px/unit adds one world unit at each end.
        AssertApprox(0f, -6.05f, clipped.Start);
        AssertApprox(0f, 6.05f, clipped.End);
    }

    [Fact]
    public void TryClip_DiagonalLine_EndsOnCorners()
    {
        var line = Line2D.FromPoints(Point2D.Origin, new Point2D(1f, 1f));

        Assert.True(Standard().TryClipToVisible(line, 0f, out LineSegment2D clipped));
        AssertApprox(-5.05f, -5.05f, clipped.Start);
        AssertApprox(5.05f, 5.05f, clipped.End);
    }

    [Fact]
    public void TryClip_LineOutside_ReturnsFalse()
    {
        var line = new Line2D(new Point2D(0f, 100f), Vector2D.UnitX);

        Assert.False(Standard().TryClipToVisible(line, 0f, out LineSegment2D clipped));
        Assert.Equal(default(LineSegment2D), clipped);
    }

    [Fact]
    public void TryClip_LineOnEdge_IsKept()
    {
        // The visible area is closed, so a line along its top edge is visible.
        var line = new Line2D(new Point2D(0f, 5.05f), Vector2D.UnitX);

        Assert.True(Standard().TryClipToVisible(line, 0f, out _));
    }

    [Fact]
    public void TryClip_RayFromInside_StartsAtOrigin()
    {
        var ray = new Ray2D(new Point2D(1f, 2f), Vector2D.UnitX);

        Assert.True(Standard().TryClipToVisible(ray, 0f, out LineSegment2D clipped));
        Assert.Equal(new Point2D(1f, 2f), clipped.Start);
        AssertApprox(5.05f, 2f, clipped.End);
    }

    [Fact]
    public void TryClip_RayFromOutside()
    {
        var away = new Ray2D(new Point2D(10f, 0f), Vector2D.UnitX);
        Assert.False(Standard().TryClipToVisible(away, 0f, out _));

        var toward = new Ray2D(new Point2D(10f, 0f), -Vector2D.UnitX);
        Assert.True(Standard().TryClipToVisible(toward, 0f, out LineSegment2D clipped));
        AssertApprox(5.05f, 0f, clipped.Start);
        AssertApprox(-5.05f, 0f, clipped.End);
    }

    [Fact]
    public void TryClip_Segment()
    {
        var inside = new LineSegment2D(new Point2D(-1f, -1f), new Point2D(2f, 3f));
        Assert.True(Standard().TryClipToVisible(inside, 0f, out LineSegment2D clipped));
        Assert.True(clipped.ApproximatelyEquals(inside));

        var crossing = new LineSegment2D(new Point2D(0f, 0f), new Point2D(20f, 0f));
        Assert.True(Standard().TryClipToVisible(crossing, 0f, out clipped));
        Assert.Equal(Point2D.Origin, clipped.Start);
        AssertApprox(5.05f, 0f, clipped.End);

        var outside = new LineSegment2D(new Point2D(6f, 6f), new Point2D(9f, 7f));
        Assert.False(Standard().TryClipToVisible(outside, 0f, out _));
    }

    [Fact]
    public void TryClip_DegenerateSegment_KeptOnlyWhenInside()
    {
        var inside = new LineSegment2D(new Point2D(1f, 1f), new Point2D(1f, 1f));
        Assert.True(Standard().TryClipToVisible(inside, 0f, out LineSegment2D clipped));
        Assert.Equal(inside, clipped);

        var outside = new LineSegment2D(new Point2D(9f, 1f), new Point2D(9f, 1f));
        Assert.False(Standard().TryClipToVisible(outside, 0f, out _));
    }

    [Fact]
    public void TryClip_InvalidArguments_Throw()
    {
        var viewport = Standard();
        var line = new Line2D(Point2D.Origin, Vector2D.UnitX);

        Assert.Equal("marginPixels", Assert.Throws<ArgumentOutOfRangeException>(() => viewport.TryClipToVisible(line, -1f, out _)).ParamName);
        Assert.Equal("marginPixels", Assert.Throws<ArgumentException>(() => viewport.TryClipToVisible(line, float.NaN, out _)).ParamName);
        Assert.Equal("line", Assert.Throws<ArgumentException>(() => viewport.TryClipToVisible(default(Line2D), 0f, out _)).ParamName);
        Assert.Equal("ray", Assert.Throws<ArgumentException>(() => viewport.TryClipToVisible(default(Ray2D), 0f, out _)).ParamName);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact()
    {
        var a = new SkiaViewport(100f, 50f, 10f, new Point2D(1f, 2f));
        var b = new SkiaViewport(100f, 50f, 10f, new Point2D(1f, 2f));
        var c = new SkiaViewport(100f, 50f, 10.0001f, new Point2D(1f, 2f));

        Assert.True(a == b);
        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.True(a != c);
        Assert.False(a.Equals(c));
    }

    [Fact]
    public void Hash_TreatsNegativeZeroCenterAsZero()
    {
        var a = new SkiaViewport(100f, 50f, 10f, new Point2D(-0f, 0f));
        var b = new SkiaViewport(100f, 50f, 10f, Point2D.Origin);

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void ToString_UsesInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.Equal(
                "SkiaViewport(800 x 600 px, 12.5 px/unit, center (1.5, -2))",
                new SkiaViewport(800f, 600f, 12.5f, new Point2D(1.5f, -2f)).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // ---- Allocation ----

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        var viewport = new SkiaViewport(640f, 480f, 37.5f, new Point2D(-2f, 1.5f));
        var line = Line2D.FromPoints(Point2D.Origin, new Point2D(1f, 2f));
        var ray = new Ray2D(Point2D.Origin, Vector2D.UnitY);
        var segment = new LineSegment2D(new Point2D(-1f, 0f), new Point2D(30f, 1f));

        float sink = RunHotPath(viewport, line, ray, segment);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(viewport, line, ray, segment);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in SkiaViewport viewport, in Line2D line, in Ray2D ray, in LineSegment2D segment)
    {
        SKPoint s = viewport.WorldToScreen(new Point2D(1f, 2f));
        float total = s.X + viewport.ScreenToWorld(s).Y;
        total += viewport.WorldToScreenMatrix.TransX + viewport.ScreenToWorldMatrix.TransY;
        total += viewport.VisibleMin.X + viewport.VisibleMax.Y;
        viewport.TryClipToVisible(line, 2f, out LineSegment2D a);
        viewport.TryClipToVisible(ray, 2f, out LineSegment2D b);
        viewport.TryClipToVisible(segment, 2f, out LineSegment2D c);
        return total + a.End.X + b.End.Y + c.End.X;
    }

    // ---- Rectangle2D integration ----

    [Fact]
    public void VisibleBounds_MatchesVisibleCorners()
    {
        var viewport = new SkiaViewport(200f, 100f, 10f, new Point2D(3f, -1f));

        Rectangle2D bounds = viewport.VisibleBounds;

        Assert.Equal(viewport.VisibleMin, bounds.Min);
        Assert.Equal(viewport.VisibleMax, bounds.Max);
        Assert.Equal(20f, bounds.Width, 1e-4f);
        Assert.Equal(10f, bounds.Height, 1e-4f);
        Assert.Equal(new Point2D(3f, -1f), bounds.Center);
    }

    [Fact]
    public void IsVisible_TestsOverlapWithMargin()
    {
        var viewport = new SkiaViewport(100f, 100f, 10f, Point2D.Origin);   // visible ±5

        Assert.True(viewport.IsVisible(new Rectangle2D(-1f, -1f, 2f, 2f)));
        Assert.True(viewport.IsVisible(new Rectangle2D(4f, 4f, 10f, 10f)));     // partly visible
        Assert.True(viewport.IsVisible(new Rectangle2D(5f, 0f, 1f, 1f)));       // touching the edge
        Assert.False(viewport.IsVisible(new Rectangle2D(5.2f, 0f, 1f, 1f)));
        Assert.True(viewport.IsVisible(new Rectangle2D(5.2f, 0f, 1f, 1f), marginPixels: 3f)); // 0.3 world units
        Assert.True(viewport.IsVisible(new Rectangle2D(-20f, -20f, 40f, 40f)));  // contains the view

        Assert.Equal("marginPixels", Assert.Throws<ArgumentOutOfRangeException>(() => viewport.IsVisible(default, -1f)).ParamName);
        Assert.Equal("marginPixels", Assert.Throws<ArgumentException>(() => viewport.IsVisible(default, float.NaN)).ParamName);
    }

    [Fact]
    public void FromWorldBounds_Rectangle_FitsAndCenters()
    {
        var bounds = new Rectangle2D(new Point2D(-2f, 0f), new Point2D(6f, 2f));

        SkiaViewport viewport = SkiaViewport.FromWorldBounds(400f, 300f, bounds, paddingPixels: 20f);

        Assert.Equal(new Point2D(2f, 1f), viewport.Center);
        Assert.Equal(45f, viewport.PixelsPerUnit, 1e-4f);   // min(360 / 8, 260 / 2)
        Assert.True(viewport.VisibleBounds.Contains(bounds));
        Assert.Equal(SkiaViewport.FromWorldBounds(400f, 300f, bounds.Min, bounds.Max, 20f), viewport);

        Assert.Equal("bounds", Assert.Throws<ArgumentOutOfRangeException>(
            () => SkiaViewport.FromWorldBounds(400f, 300f, new Rectangle2D(0f, 0f, 0f, 1f))).ParamName);
    }
}
