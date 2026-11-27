using Euclid2D.SkiaSharp;
using SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests;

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

    // ---- Rectangle2D <-> SKRect ----

    [Fact]
    public void Rectangle_ToSKRect_CopiesEdgesWithoutFlip()
    {
        SKRect rect = new Rectangle2D(new Point2D(-1f, 2f), new Point2D(3f, 5f)).ToSKRect();

        Assert.Equal(-1f, rect.Left);
        Assert.Equal(2f, rect.Top);
        Assert.Equal(3f, rect.Right);
        Assert.Equal(5f, rect.Bottom);
    }

    [Fact]
    public void Rectangle_RoundTrips_AndUnsortedSKRectIsOrdered()
    {
        var r = new Rectangle2D(new Point2D(-1.5f, 2f), new Point2D(3f, 5.25f));

        Assert.Equal(r, r.ToSKRect().ToRectangle2D());
        Assert.Equal(r, new SKRect(3f, 5.25f, -1.5f, 2f).ToRectangle2D());
    }

    [Fact]
    public void SKRect_NonFinite_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SKRect(0f, float.NaN, 1f, 1f).ToRectangle2D());
    }

    // ---- Matrix2D <-> SKMatrix ----

    [Fact]
    public void Matrix_ToSKMatrix_CopiesElementsDirectly()
    {
        SKMatrix m = new Matrix2D(1f, 2f, 3f, 4f, 5f, 6f).ToSKMatrix();

        Assert.Equal(1f, m.ScaleX);
        Assert.Equal(2f, m.SkewX);
        Assert.Equal(3f, m.TransX);
        Assert.Equal(4f, m.SkewY);
        Assert.Equal(5f, m.ScaleY);
        Assert.Equal(6f, m.TransY);
        Assert.Equal(0f, m.Persp0);
        Assert.Equal(0f, m.Persp1);
        Assert.Equal(1f, m.Persp2);
    }

    [Fact]
    public void Matrix_RoundTrips()
    {
        var m = Matrix2D.CreateTRS(new Vector2D(3f, -2f), 0.6f, new Vector2D(1.5f, 0.5f));

        Assert.Equal(m, m.ToSKMatrix().ToMatrix2D());
        Assert.Equal(Matrix2D.Identity, SKMatrix.Identity.ToMatrix2D());
    }

    [Fact]
    public void Matrix_TransformsPointsLikeSkiaSharp()
    {
        var m = Matrix2D.CreateRotation(0.8f, new Point2D(1f, 2f)) * Matrix2D.CreateScale(2f, -0.5f);
        var p = new Point2D(3f, -4f);

        SKPoint expected = m.ToSKMatrix().MapPoint(p.ToSKPoint());
        Point2D actual = m.TransformPoint(p);

        Assert.Equal(expected.X, actual.X, 1e-4f);
        Assert.Equal(expected.Y, actual.Y, 1e-4f);
    }

    [Fact]
    public void SKMatrix_WithPerspective_Throws()
    {
        var perspective = new SKMatrix(1f, 0f, 0f, 0f, 1f, 0f, 0.001f, 0f, 1f);

        Assert.Equal("matrix", Assert.Throws<ArgumentException>(() => perspective.ToMatrix2D()).ParamName);
    }

    // ---- Point spans ----

    [Fact]
    public void AsSKPoints_IsAZeroCopyViewWithoutFlip()
    {
        Assert.Equal(System.Runtime.CompilerServices.Unsafe.SizeOf<Point2D>(), System.Runtime.CompilerServices.Unsafe.SizeOf<SKPoint>());

        Point2D[] points = [new(1.5f, -2f), new(0f, 3.25f), new(-7f, 8f)];
        ReadOnlySpan<SKPoint> view = ((ReadOnlySpan<Point2D>)points).AsSKPoints();

        Assert.Equal(3, view.Length);
        Assert.Equal(new SKPoint(1.5f, -2f), view[0]);
        Assert.Equal(new SKPoint(-7f, 8f), view[2]);

        // It aliases the same memory.
        points[1] = new Point2D(4f, 5f);
        Assert.Equal(new SKPoint(4f, 5f), view[1]);
        Assert.True(((ReadOnlySpan<Point2D>)[]).AsSKPoints().IsEmpty);
    }
}
