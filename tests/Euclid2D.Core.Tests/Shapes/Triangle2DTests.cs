using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Triangle2DTests
{
    private const float Precision = 1e-5f;

    private static void AssertApprox(float expectedX, float expectedY, Point2D actual, float precision = Precision)
    {
        Assert.Equal(expectedX, actual.X, precision);
        Assert.Equal(expectedY, actual.Y, precision);
    }

    // Right triangle with legs 4 (along x) and 3 (along y), counter-clockwise.
    private static readonly Triangle2D Right = new(Point2D.Origin, new Point2D(4f, 0f), new Point2D(0f, 3f));
    private static readonly Triangle2D Collinear = new(Point2D.Origin, new Point2D(1f, 1f), new Point2D(3f, 3f));

    // ---- Construction & validation ----

    [Fact]
    public void Constructor_StoresVertices_AndValidates()
    {
        Assert.Equal(new Point2D(4f, 0f), Right.B);
        Assert.True(Right.IsValid);
        Assert.True(Collinear.IsValid);

        Point2D bad = Point2D.Origin + Vector2D.Zero / 0f;
        Assert.Equal("a", Assert.Throws<ArgumentException>(() => new Triangle2D(bad, Point2D.Origin, Point2D.Origin)).ParamName);
        Assert.Equal("c", Assert.Throws<ArgumentException>(() => new Triangle2D(Point2D.Origin, Point2D.Origin, bad)).ParamName);
    }

    // ---- Area & winding ----

    [Fact]
    public void SignedArea_AndWindingOrder()
    {
        Assert.Equal(6f, Right.SignedArea);
        Assert.Equal(6f, Right.Area);
        Assert.Equal(WindingOrder.CounterClockwise, Right.WindingOrder);

        var clockwise = new Triangle2D(Right.A, Right.C, Right.B);
        Assert.Equal(-6f, clockwise.SignedArea);
        Assert.Equal(6f, clockwise.Area);
        Assert.Equal(WindingOrder.Clockwise, clockwise.WindingOrder);
        Assert.Equal(-1, (int)clockwise.WindingOrder);

        Assert.Equal(Right, clockwise.ToCounterClockwise());
        Assert.Equal(Right, Right.ToCounterClockwise());
    }

    [Fact]
    public void Degenerate_Triangles()
    {
        Assert.Equal(WindingOrder.Collinear, Collinear.WindingOrder);
        Assert.True(Collinear.IsDegenerate);
        Assert.Equal(Collinear, Collinear.ToCounterClockwise());

        var point = new Triangle2D(new Point2D(1f, 1f), new Point2D(1f, 1f), new Point2D(1f, 1f));
        Assert.True(point.IsDegenerate);
        Assert.Equal(new Point2D(1f, 1f), point.Incenter);

        // Collinearity is scale-independent: a tiny but well-shaped triangle is not degenerate.
        var tiny = new Triangle2D(Point2D.Origin, new Point2D(1e-4f, 0f), new Point2D(0f, 1e-4f));
        Assert.False(tiny.IsDegenerate);

        // ...but a large, very flat one is.
        var flat = new Triangle2D(Point2D.Origin, new Point2D(1000f, 0f), new Point2D(500f, 1e-4f));
        Assert.True(flat.IsDegenerate);
    }

    // ---- Measures ----

    [Fact]
    public void Measures()
    {
        Assert.Equal(12f, Right.Perimeter, Precision);
        AssertApprox(4f / 3f, 1f, Right.Centroid);
        Assert.Equal(new Rectangle2D(Point2D.Origin, new Point2D(4f, 3f)), Right.Bounds);

        // The 3-4-5 triangle's inradius is 1, so its incenter is (1, 1).
        AssertApprox(1f, 1f, Right.Incenter);
        Assert.Equal(new LineSegment2D(new Point2D(4f, 0f), new Point2D(0f, 3f)), Right.EdgeBC);
        Assert.Equal(Right.C, Right.EdgeCA.Start);
        Assert.Equal(Right.B, Right.EdgeAB.End);
    }

    // ---- Circumcircle ----

    [Fact]
    public void Circumcircle_PassesThroughAllVertices()
    {
        Circle2D c = Right.Circumcircle;

        // For a right triangle the circumcenter is the midpoint of the hypotenuse.
        AssertApprox(2f, 1.5f, c.Center);
        Assert.Equal(2.5f, c.Radius, Precision);

        var t = new Triangle2D(new Point2D(-3f, 1f), new Point2D(5f, -2f), new Point2D(1f, 6f));
        Assert.True(t.TryGetCircumcircle(out Circle2D circle));
        Assert.Equal(circle.Radius, circle.Center.DistanceTo(t.A), 1e-4f);
        Assert.Equal(circle.Radius, circle.Center.DistanceTo(t.B), 1e-4f);
        Assert.Equal(circle.Radius, circle.Center.DistanceTo(t.C), 1e-4f);
    }

    [Fact]
    public void Circumcircle_Degenerate_FailsOrThrows()
    {
        Assert.False(Collinear.TryGetCircumcircle(out Circle2D circle));
        Assert.Equal(default, circle);
        Assert.Throws<InvalidOperationException>(() => Collinear.Circumcircle);
    }

    // ---- Barycentric coordinates ----

    [Fact]
    public void Barycentric_VerticesCentroidAndOutside()
    {
        Assert.True(Right.TryGetBarycentricCoordinates(Right.A, out float a, out float b, out float c));
        Assert.Equal((1f, 0f, 0f), (a, b, c));

        Right.TryGetBarycentricCoordinates(Right.Centroid, out a, out b, out c);
        Assert.Equal(1f / 3f, a, Precision);
        Assert.Equal(1f / 3f, b, Precision);
        Assert.Equal(1f / 3f, c, Precision);

        Right.TryGetBarycentricCoordinates(new Point2D(5f, 0f), out a, out b, out c);
        Assert.True(a < 0f);
        Assert.Equal(1f, a + b + c, Precision);

        // Reconstruction, and independence from winding.
        var p = new Point2D(1f, 0.5f);
        var clockwise = new Triangle2D(Right.A, Right.C, Right.B);
        clockwise.TryGetBarycentricCoordinates(p, out a, out b, out c);
        AssertApprox(p.X, p.Y, new Point2D(
            a * clockwise.A.X + b * clockwise.B.X + c * clockwise.C.X,
            a * clockwise.A.Y + b * clockwise.B.Y + c * clockwise.C.Y));
    }

    [Fact]
    public void Barycentric_Degenerate_ReturnsFalse()
    {
        Assert.False(Collinear.TryGetBarycentricCoordinates(Point2D.Origin, out float a, out float b, out float c));
        Assert.Equal((0f, 0f, 0f), (a, b, c));
    }

    // ---- Point queries ----

    [Theory]
    [InlineData(1f, 1f, true)]
    [InlineData(0f, 0f, true)]       // vertex
    [InlineData(2f, 0f, true)]       // edge
    [InlineData(2f, 1.5f, true)]     // hypotenuse midpoint
    [InlineData(2f, 1.6f, false)]
    [InlineData(-0.1f, 1f, false)]
    public void Contains_IncludesBoundary_EitherWinding(float x, float y, bool expected)
    {
        var p = new Point2D(x, y);

        Assert.Equal(expected, Right.Contains(p));
        Assert.Equal(expected, new Triangle2D(Right.A, Right.C, Right.B).Contains(p));
    }

    [Fact]
    public void Contains_Degenerate_OnlyPointsOnTheSegment()
    {
        Assert.True(Collinear.Contains(new Point2D(2f, 2f)));
        Assert.False(Collinear.Contains(new Point2D(5f, 5f)));   // on the line, beyond the vertices
        Assert.False(Collinear.Contains(new Point2D(2f, 2.1f)));
    }

    [Fact]
    public void ClosestPoint_InsideAndOutside()
    {
        var inside = new Point2D(1f, 1f);
        Assert.Equal(inside, Right.ClosestPoint(inside));
        Assert.Equal(new Point2D(2f, 0f), Right.ClosestPoint(new Point2D(2f, -5f)));
        Assert.Equal(Right.B, Right.ClosestPoint(new Point2D(9f, -1f)));
        AssertApprox(2f, 1.5f, Right.ClosestPoint(new Point2D(2f + 3f, 1.5f + 4f)));
    }

    // ---- Vertices & transformations ----

    [Fact]
    public void GetVertices_WritesThree_AndThrowsWhenShort()
    {
        Span<Point2D> buffer = stackalloc Point2D[3];
        Right.GetVertices(buffer);

        Assert.Equal(Right.A, buffer[0]);
        Assert.Equal(Right.B, buffer[1]);
        Assert.Equal(Right.C, buffer[2]);
        Assert.Equal("destination", Assert.Throws<ArgumentException>(() => Right.GetVertices(new Point2D[2])).ParamName);
    }

    [Fact]
    public void Translate_And_Transform()
    {
        Assert.Equal(new Point2D(1f, 1f), Right.Translate(new Vector2D(1f, 1f)).A);

        Triangle2D scaled = Right.Transform(Matrix2D.CreateScale(2f));
        Assert.Equal(24f, scaled.Area, Precision);

        Triangle2D mirrored = Right.Transform(Matrix2D.CreateScale(-1f, 1f));
        Assert.Equal(WindingOrder.Clockwise, mirrored.WindingOrder);
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExactAndOrderSensitive()
    {
        var shifted = new Triangle2D(Right.A, Right.B, new Point2D(0f, 3f + 1e-6f));

        Assert.False(Right == shifted);
        Assert.True(Right.ApproximatelyEquals(shifted));
        Assert.False(Right.ApproximatelyEquals(new Triangle2D(Right.B, Right.C, Right.A)));
        Assert.True(Right.ApproximatelyEquals(new Triangle2D(Right.A, Right.B, new Point2D(0f, 3.001f)), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Right.ApproximatelyEquals(Right, -1f)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var b = new Triangle2D(new Point2D(-0f, -0f), new Point2D(4f, -0f), new Point2D(-0f, 3f));

        Assert.True(Right == b);
        Assert.Equal(Right.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Deconstruct_And_ToString()
    {
        var (a, b, c) = Right;
        Assert.Equal((Right.A, Right.B, Right.C), (a, b, c));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal(
                "Triangle2D { A = (0, 0), B = (1.5, 0), C = (0, -2.5) }",
                new Triangle2D(Point2D.Origin, new Point2D(1.5f, 0f), new Point2D(0f, -2.5f)).ToString());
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
        var p = new Point2D(5f, 5f);
        float sink = RunHotPath(Right, Collinear, p);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(Right, Collinear, p);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Triangle2D a, in Triangle2D b, Point2D p)
    {
        Span<Point2D> vertices = stackalloc Point2D[3];
        a.GetVertices(vertices);
        float total = vertices[1].X + a.SignedArea + a.Area + a.Perimeter + a.Centroid.X + a.Incenter.Y;
        total += (int)a.WindingOrder + (b.IsDegenerate ? 1f : 0f) + a.Bounds.Max.X;
        total += a.EdgeAB.Length + a.EdgeBC.Length + a.EdgeCA.Length;
        total += a.TryGetCircumcircle(out Circle2D circle) ? circle.Radius : 0f;
        total += a.Circumcircle.Radius;
        total += a.TryGetBarycentricCoordinates(p, out float wa, out float wb, out float wc) ? wa + wb + wc : 0f;
        total += a.Contains(p) ? 1f : 0f;
        total += b.Contains(p) ? 1f : 0f;
        total += a.ClosestPoint(p).X + b.ClosestPoint(p).Y;
        total += a.ToCounterClockwise().B.X + a.Translate(Vector2D.UnitX).A.X;
        total += a.Transform(Matrix2D.CreateRotation(0.3f)).C.Y;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
