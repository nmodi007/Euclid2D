using System.Globalization;
using Xunit;

namespace Euclid2D.Core.Tests;

public class Matrix2DTests
{
    private const float Precision = 1e-5f;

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
    public void Constructor_StoresElementsInRowMajorOrder()
    {
        var m = new Matrix2D(1f, 2f, 3f, 4f, 5f, 6f);

        Assert.Equal(1f, m.M11);
        Assert.Equal(2f, m.M12);
        Assert.Equal(3f, m.M13);
        Assert.Equal(4f, m.M21);
        Assert.Equal(5f, m.M22);
        Assert.Equal(6f, m.M23);
        Assert.True(m.IsValid);
    }

    [Theory]
    [InlineData(0, "m11")]
    [InlineData(1, "m12")]
    [InlineData(2, "m13")]
    [InlineData(3, "m21")]
    [InlineData(4, "m22")]
    [InlineData(5, "m23")]
    public void Constructor_NonFiniteElement_Throws(int index, string paramName)
    {
        float[] e = [1f, 0f, 0f, 0f, 1f, 0f];
        e[index] = index % 2 == 0 ? float.NaN : float.PositiveInfinity;

        var ex = Assert.Throws<ArgumentException>(() => new Matrix2D(e[0], e[1], e[2], e[3], e[4], e[5]));
        Assert.Equal(paramName, ex.ParamName);
    }

    [Fact]
    public void Factories_RejectNonFiniteArguments()
    {
        Assert.Equal("offset", Assert.Throws<ArgumentException>(() => Matrix2D.CreateTranslation(Vector2D.Zero / 0f)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Matrix2D.CreateRotation(float.NaN)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentException>(() => Matrix2D.CreateRotation(float.PositiveInfinity, Point2D.Origin)).ParamName);
        Assert.Equal("scale", Assert.Throws<ArgumentException>(() => Matrix2D.CreateScale(float.NaN)).ParamName);
        Assert.Equal("scaleY", Assert.Throws<ArgumentException>(() => Matrix2D.CreateScale(1f, float.NaN)).ParamName);
        Assert.Equal("shearX", Assert.Throws<ArgumentException>(() => Matrix2D.CreateShear(float.NaN, 0f)).ParamName);
        Assert.Equal("scale", Assert.Throws<ArgumentException>(() => Matrix2D.CreateTRS(Vector2D.Zero, 0f, Vector2D.Zero / 0f)).ParamName);
    }

    [Fact]
    public void Default_IsZeroMatrix_NotIdentity()
    {
        Assert.False(default(Matrix2D).IsIdentity);
        Assert.Equal(0f, default(Matrix2D).Determinant);
        Assert.False(default(Matrix2D).TryInvert(out _));
    }

    // ---- Factories ----

    [Fact]
    public void Identity_LeavesPointsAndVectorsUnchanged()
    {
        Matrix2D m = Matrix2D.Identity;

        Assert.True(m.IsIdentity);
        Assert.Equal(1f, m.Determinant);
        Assert.Equal(new Point2D(3f, -4f), m.TransformPoint(new Point2D(3f, -4f)));
        Assert.Equal(new Vector2D(3f, -4f), m.TransformVector(new Vector2D(3f, -4f)));
    }

    [Fact]
    public void Translation_MovesPoints_ButNotVectors()
    {
        var m = Matrix2D.CreateTranslation(new Vector2D(2f, -1f));

        Assert.Equal(new Point2D(3f, 0f), m.TransformPoint(new Point2D(1f, 1f)));
        Assert.Equal(new Vector2D(1f, 1f), m.TransformVector(new Vector2D(1f, 1f)));
        Assert.Equal(new Vector2D(2f, -1f), m.Translation);
        Assert.Equal(1f, m.Determinant);
    }

    [Fact]
    public void Rotation_IsCounterClockwise()
    {
        var quarter = Matrix2D.CreateRotation(Math2D.HalfPi);

        AssertApprox(0f, 1f, quarter.TransformPoint(new Point2D(1f, 0f)));
        AssertApprox(-1f, 0f, quarter.TransformVector(Vector2D.UnitY));
        Assert.Equal(1f, quarter.Determinant, Precision);
    }

    [Fact]
    public void Rotation_MatchesVectorRotate()
    {
        var v = new Vector2D(3f, -2f);

        for (float angle = -4f; angle <= 4f; angle += 0.5f)
        {
            Vector2D expected = v.Rotate(angle);
            AssertApprox(expected.X, expected.Y, Matrix2D.CreateRotation(angle).TransformVector(v));
        }
    }

    [Fact]
    public void RotationAboutPivot_KeepsPivotFixed()
    {
        var pivot = new Point2D(2f, 3f);
        var m = Matrix2D.CreateRotation(Math2D.HalfPi, pivot);

        AssertApprox(2f, 3f, m.TransformPoint(pivot));
        AssertApprox(2f, 4f, m.TransformPoint(new Point2D(3f, 3f)));
        Assert.True(m.ApproximatelyEquals(
            Matrix2D.CreateTranslation(pivot - Point2D.Origin)
            * Matrix2D.CreateRotation(Math2D.HalfPi)
            * Matrix2D.CreateTranslation(Point2D.Origin - pivot)));
    }

    [Fact]
    public void Scale_UniformNonUniformAndPivot()
    {
        Assert.Equal(new Point2D(2f, 4f), Matrix2D.CreateScale(2f).TransformPoint(new Point2D(1f, 2f)));
        Assert.Equal(new Point2D(3f, -2f), Matrix2D.CreateScale(3f, -1f).TransformPoint(new Point2D(1f, 2f)));
        Assert.Equal(-3f, Matrix2D.CreateScale(3f, -1f).Determinant);

        var pivot = new Point2D(1f, 1f);
        var m = Matrix2D.CreateScale(2f, 3f, pivot);
        Assert.Equal(pivot, m.TransformPoint(pivot));
        Assert.Equal(new Point2D(3f, 4f), m.TransformPoint(new Point2D(2f, 2f)));
    }

    [Fact]
    public void Shear_ShiftsAlongAxes_AndPreservesArea()
    {
        var m = Matrix2D.CreateShear(2f, 0f);

        Assert.Equal(new Point2D(7f, 3f), m.TransformPoint(new Point2D(1f, 3f)));
        Assert.Equal(1f, m.Determinant);
        Assert.Equal(new Point2D(1f, 5f), Matrix2D.CreateShear(0f, 2f).TransformPoint(new Point2D(1f, 3f)));
    }

    [Fact]
    public void TRS_ScalesThenRotatesThenTranslates()
    {
        var t = new Vector2D(10f, 5f);
        float angle = Math2D.HalfPi;
        var s = new Vector2D(2f, 3f);

        var trs = Matrix2D.CreateTRS(t, angle, s);
        var composed = Matrix2D.CreateTranslation(t) * Matrix2D.CreateRotation(angle) * Matrix2D.CreateScale(s.X, s.Y);

        Assert.True(trs.ApproximatelyEquals(composed));
        // (1, 0) → scale (2, 0) → rotate (0, 2) → translate (10, 7)
        AssertApprox(10f, 7f, trs.TransformPoint(new Point2D(1f, 0f)));
        Assert.Equal(6f, trs.Determinant, Precision);
    }

    // ---- Composition ----

    [Fact]
    public void Multiply_AppliesRightOperandFirst()
    {
        var translate = Matrix2D.CreateTranslation(new Vector2D(1f, 0f));
        var rotate = Matrix2D.CreateRotation(Math2D.HalfPi);
        var p = new Point2D(1f, 0f);

        // rotate then translate: (1,0) → (0,1) → (1,1)
        AssertApprox(1f, 1f, (translate * rotate).TransformPoint(p));
        // translate then rotate: (1,0) → (2,0) → (0,2)
        AssertApprox(0f, 2f, (rotate * translate).TransformPoint(p));
        Assert.Equal(Matrix2D.Multiply(translate, rotate), translate * rotate);
    }

    [Fact]
    public void Multiply_MatchesSequentialApplication_AndIdentityIsNeutral()
    {
        var a = new Matrix2D(1.5f, -0.5f, 2f, 0.25f, 2f, -3f);
        var b = new Matrix2D(0.5f, 1f, -1f, -2f, 0.75f, 4f);
        var p = new Point2D(-1.25f, 3.5f);

        Point2D expected = a.TransformPoint(b.TransformPoint(p));
        Point2D actual = (a * b).TransformPoint(p);
        AssertApprox(expected.X, expected.Y, actual);

        Assert.Equal(a, a * Matrix2D.Identity);
        Assert.Equal(a, Matrix2D.Identity * a);
        Assert.Equal(a.Determinant * b.Determinant, (a * b).Determinant, 1e-4f);
    }

    // ---- Inversion ----

    [Fact]
    public void Invert_RoundTripsToIdentity()
    {
        var m = Matrix2D.CreateTRS(new Vector2D(3f, -7f), 0.7f, new Vector2D(2f, 0.5f)) * Matrix2D.CreateShear(0.3f, 0f);

        Matrix2D inverse = m.Invert();

        Assert.True((inverse * m).ApproximatelyEquals(Matrix2D.Identity));
        Assert.True((m * inverse).ApproximatelyEquals(Matrix2D.Identity));
        var p = new Point2D(4f, 5f);
        AssertApprox(p.X, p.Y, inverse.TransformPoint(m.TransformPoint(p)));
    }

    [Fact]
    public void TryInvert_SmallUniformScale_IsStillInvertible()
    {
        var m = Matrix2D.CreateScale(1e-3f);

        Assert.True(m.TryInvert(out Matrix2D inverse));
        Assert.Equal(1000f, inverse.M11, 1e-2f);
    }

    [Theory]
    [InlineData(0f, 0f, 0f, 0f)]          // all zero
    [InlineData(1f, 2f, 2f, 4f)]          // parallel columns
    [InlineData(1f, 1f, 1f, 1.000001f)]   // nearly parallel columns
    [InlineData(1f, 0f, 0f, 1e-7f)]       // collapsed y axis
    public void TryInvert_Singular_ReturnsFalse_AndInvertThrows(float m11, float m12, float m21, float m22)
    {
        var m = new Matrix2D(m11, m12, 5f, m21, m22, -5f);

        Assert.False(m.TryInvert(out Matrix2D inverse));
        Assert.Equal(default, inverse);
        Assert.Throws<InvalidOperationException>(() => m.Invert());
    }

    // ---- Bounds ----

    [Fact]
    public void TransformBounds_RotationGrowsTheBox()
    {
        var r = new Rectangle2D(new Point2D(-1f, -1f), new Point2D(1f, 1f));

        Rectangle2D rotated = Matrix2D.CreateRotation(MathF.PI / 4f).TransformBounds(r);

        float h = MathF.Sqrt(2f);
        Assert.True(rotated.ApproximatelyEquals(new Rectangle2D(new Point2D(-h, -h), new Point2D(h, h))));
    }

    [Fact]
    public void TransformBounds_ContainsEveryTransformedCorner()
    {
        var r = new Rectangle2D(1f, 2f, 3f, 1.5f);
        var m = Matrix2D.CreateTRS(new Vector2D(-4f, 2f), 2.1f, new Vector2D(-1.5f, 0.75f)) * Matrix2D.CreateShear(0.4f, -0.2f);
        Span<Point2D> corners = stackalloc Point2D[4];
        r.GetCorners(corners);

        Rectangle2D bounds = m.TransformBounds(r);

        Rectangle2D expected = Rectangle2D.FromPoints([
            m.TransformPoint(corners[0]), m.TransformPoint(corners[1]),
            m.TransformPoint(corners[2]), m.TransformPoint(corners[3])]);
        Assert.True(bounds.ApproximatelyEquals(expected, 1e-4f));
    }

    // ---- Equality, hashing, formatting ----

    [Fact]
    public void Equality_IsExact_ApproximatelyEqualsUsesTolerance()
    {
        var a = new Matrix2D(1f, 2f, 3f, 4f, 5f, 6f);
        var b = new Matrix2D(1f, 2f, 3f, 4f, 5f, 6f + 1e-6f);

        Assert.False(a == b);
        Assert.True(a.ApproximatelyEquals(b));
        Assert.False(a.ApproximatelyEquals(new Matrix2D(1f, 2f, 3f, 4f, 5.001f, 6f)));
        Assert.True(a.ApproximatelyEquals(new Matrix2D(1f, 2f, 3f, 4f, 5.001f, 6f), 0.01f));
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => a.ApproximatelyEquals(a, -1f)).ParamName);
    }

    [Fact]
    public void NegativeZero_EqualsPositiveZero_AndHashesTheSame()
    {
        var a = new Matrix2D(1f, 0f, 0f, 0f, 1f, 0f);
        var b = new Matrix2D(1f, -0f, -0f, -0f, 1f, -0f);

        Assert.True(a == b);
        Assert.True(b.IsIdentity);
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
                "Matrix2D { M11 = 1.5, M12 = 0, M13 = -2, M21 = 0, M22 = 1, M23 = 3.25 }",
                new Matrix2D(1.5f, 0f, -2f, 0f, 1f, 3.25f).ToString());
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
        var a = Matrix2D.CreateTRS(new Vector2D(1f, 2f), 0.5f, new Vector2D(2f, 2f));
        var b = Matrix2D.CreateRotation(0.25f, new Point2D(1f, 1f));
        var r = new Rectangle2D(0f, 0f, 2f, 1f);

        float sink = RunHotPath(a, b, r);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(a, b, r);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(in Matrix2D a, in Matrix2D b, in Rectangle2D r)
    {
        Matrix2D product = a * b;
        float total = product.M13 + Matrix2D.Multiply(b, a).M23 + product.Determinant;
        total += a.TransformPoint(new Point2D(1f, 2f)).X + a.TransformVector(Vector2D.UnitX).Y;
        total += a.TryInvert(out Matrix2D inverse) ? inverse.M11 : 0f;
        total += a.Invert().M22 + a.TransformBounds(r).Max.X + a.Translation.X;
        total += Matrix2D.Identity.M11 + Matrix2D.CreateTranslation(Vector2D.UnitY).M23;
        total += Matrix2D.CreateRotation(0.3f).M21 + Matrix2D.CreateScale(2f, 3f).M22;
        total += Matrix2D.CreateShear(0.1f, 0.2f).M12 + Matrix2D.CreateScale(2f, 2f, Point2D.Origin).M11;
        total += a.ApproximatelyEquals(b) ? 1f : 0f;
        total += a.ApproximatelyEquals(b, 0.5f) ? 1f : 0f;
        total += a == b ? 1f : 0f;
        total += a.IsIdentity || a.IsValid ? 1f : 0f;
        total += a.GetHashCode() & 1;
        return total;
    }
}
