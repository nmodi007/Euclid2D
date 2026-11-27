using System.Runtime.CompilerServices;
using Euclid2D.SkiaSharp;
using Xunit;

namespace Euclid2D.Core.Tests;

/// <summary>
/// Pins the behavior that comes from declaring the value types as <c>readonly record struct</c>:
/// the compiler-generated <c>==</c>, <c>!=</c>, and <c>Equals(object)</c> delegate to each type's
/// user-defined <c>Equals(T)</c>, and the record adds no fields to the memory layout.
/// </summary>
public class RecordStructSemanticsTests
{
    // Unchecked arithmetic is the only public way to produce non-finite components.
    private static Vector2D NaNVector => Vector2D.Zero / 0f;

    [Fact]
    public void Point2D_NaNCoordinates_AreEqualUnderAllEqualityForms()
    {
        Point2D a = Point2D.Origin + NaNVector;
        Point2D b = Point2D.Origin + NaNVector;

        Assert.False(a.IsValid);
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.False(a == Point2D.Origin);
    }

    [Fact]
    public void Vector2D_NaNComponents_AreEqualUnderAllEqualityForms()
    {
        Vector2D a = NaNVector;
        Vector2D b = NaNVector;

        Assert.False(a.IsValid);
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.False(a == Vector2D.Zero);
    }

    [Fact]
    public void GeneratedEqualsObject_RejectsNullAndOtherTypes()
    {
        var point = new Point2D(1f, 2f);
        var vector = new Vector2D(1f, 2f);
        var line = new Line2D(point, Vector2D.UnitX);
        var ray = new Ray2D(point, Vector2D.UnitY);
        var segment = new LineSegment2D(point, new Point2D(3f, 4f));
        var viewport = new SkiaViewport(100f, 50f, 10f, point);

        Assert.False(point.Equals(null));
        Assert.False(point.Equals((object)vector));
        Assert.False(vector.Equals(null));
        Assert.False(vector.Equals((object)point));
        Assert.False(line.Equals(null));
        Assert.False(line.Equals((object)ray));
        Assert.False(ray.Equals(null));
        Assert.False(ray.Equals((object)line));
        Assert.False(segment.Equals(null));
        Assert.False(segment.Equals((object)point));
        Assert.False(viewport.Equals(null));
        Assert.False(viewport.Equals((object)point));
        Assert.False(new Matrix2D(1f, 0f, 0f, 0f, 1f, 0f).Equals(null));
        Assert.False(Matrix2D.Identity.Equals((object)point));
        Assert.False(new Rectangle2D(0f, 0f, 1f, 1f).Equals(null));
        Assert.False(new Rectangle2D(0f, 0f, 1f, 1f).Equals((object)segment));
        Assert.False(new Circle2D(point, 1f).Equals(null));
        Assert.False(new Circle2D(point, 1f).Equals((object)point));
        Assert.False(OrientedRectangle2D.FromAngle(point, vector, 0f).Equals(null));
        Assert.False(Ellipse2D.FromAngle(point, 1f, 1f, 0f).Equals((object)new Circle2D(point, 1f)));
        Assert.False(new Triangle2D(point, point, point).Equals(null));
        Assert.False(new Capsule2D(point, point, 1f).Equals((object)new Circle2D(point, 1f)));
    }

    [Fact]
    public void RecordStructs_AddNoFieldsToTheLayout()
    {
        Assert.Equal(8, Unsafe.SizeOf<Point2D>());
        Assert.Equal(8, Unsafe.SizeOf<Vector2D>());
        Assert.Equal(16, Unsafe.SizeOf<Line2D>());
        Assert.Equal(16, Unsafe.SizeOf<Ray2D>());
        Assert.Equal(16, Unsafe.SizeOf<LineSegment2D>());
        Assert.Equal(20, Unsafe.SizeOf<SkiaViewport>());
        Assert.Equal(24, Unsafe.SizeOf<Matrix2D>());
        Assert.Equal(16, Unsafe.SizeOf<Rectangle2D>());
        Assert.Equal(12, Unsafe.SizeOf<Circle2D>());
        Assert.Equal(24, Unsafe.SizeOf<OrientedRectangle2D>());
        Assert.Equal(24, Unsafe.SizeOf<Ellipse2D>());
        Assert.Equal(24, Unsafe.SizeOf<Triangle2D>());
        Assert.Equal(20, Unsafe.SizeOf<Capsule2D>());
        Assert.Equal(20, Unsafe.SizeOf<Arc2D>());
        Assert.Equal(24, Unsafe.SizeOf<QuadraticBezier2D>());
        Assert.Equal(32, Unsafe.SizeOf<CubicBezier2D>());
        Assert.Equal(20, Unsafe.SizeOf<RaycastHit2D>());
        Assert.Equal(32, Unsafe.SizeOf<Manifold2D>());
        Assert.Equal(20, Unsafe.SizeOf<SegmentIntersection2D>());
        Assert.Equal(20, Unsafe.SizeOf<SweepHit2D>());
    }

    [Fact]
    public void CustomToString_IsKept_NotTheRecordDefault()
    {
        Assert.Equal("(1, 2)", new Point2D(1f, 2f).ToString());
        Assert.Equal("<1, 2>", new Vector2D(1f, 2f).ToString());
        Assert.Equal("Line2D { Origin = (0, 0), Direction = <1, 0> }", new Line2D(Point2D.Origin, Vector2D.UnitX).ToString());
        Assert.Equal("Ray2D { Origin = (0, 0), Direction = <1, 0> }", new Ray2D(Point2D.Origin, Vector2D.UnitX).ToString());
        Assert.Equal("LineSegment2D { Start = (0, 0), End = (1, 0) }", new LineSegment2D(Point2D.Origin, new Point2D(1f, 0f)).ToString());
        Assert.StartsWith("SkiaViewport(", new SkiaViewport(100f, 50f, 10f, Point2D.Origin).ToString());
    }

    [Fact]
    public void GeneratedEqualityOperators_DoNotAllocate()
    {
        var a = new Line2D(new Point2D(1f, 2f), Vector2D.UnitX);
        var b = new Line2D(new Point2D(1f, 2f), Vector2D.UnitX);
        var s = new LineSegment2D(Point2D.Origin, new Point2D(1f, 1f));
        int count = Run(a, b, s); // warm up / JIT

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            count += Run(a, b, s);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(count > 0);
    }

    private static int Run(Line2D a, Line2D b, LineSegment2D s)
    {
        int count = 0;
        count += a == b ? 1 : 0;
        count += a != b ? 1 : 0;
        count += s == s.Reverse() ? 1 : 0;
        count += a.GetHashCode() & 1;
        count += NaNVector == NaNVector ? 1 : 0;
        return count;
    }
}
