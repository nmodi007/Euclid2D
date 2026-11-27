using Xunit;

namespace Euclid2D.Core.Tests;

public class Math2DTests
{
    private const float Precision = 1e-6f;

    // ---- Constants ----

    [Fact]
    public void Constants_HaveExpectedValues()
    {
        Assert.Equal(MathF.PI, Math2D.Pi);
        Assert.Equal(2f * MathF.PI, Math2D.Tau);
        Assert.Equal(MathF.PI / 2f, Math2D.HalfPi);
        Assert.Equal(180f, Math2D.Pi * Math2D.RadiansToDegreesFactor, 1e-4f);
        Assert.Equal(Math2D.Pi, 180f * Math2D.DegreesToRadiansFactor, Precision);
    }

    // ---- Clamp ----

    [Theory]
    [InlineData(-1f, 0f, 10f, 0f)]
    [InlineData(5f, 0f, 10f, 5f)]
    [InlineData(11f, 0f, 10f, 10f)]
    [InlineData(0f, 0f, 10f, 0f)]
    [InlineData(10f, 0f, 10f, 10f)]
    [InlineData(3f, 2f, 2f, 2f)]
    public void Clamp_RestrictsToClosedRange(float value, float min, float max, float expected)
    {
        Assert.Equal(expected, Math2D.Clamp(value, min, max));
    }

    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(float.NaN, 1f)]
    [InlineData(0f, float.NaN)]
    public void Clamp_InvalidRange_Throws(float min, float max)
    {
        Assert.Throws<ArgumentException>(() => Math2D.Clamp(0.5f, min, max));
    }

    [Fact]
    public void Clamp_NaNValue_Propagates()
    {
        Assert.True(float.IsNaN(Math2D.Clamp(float.NaN, 0f, 1f)));
        Assert.True(float.IsNaN(Math2D.Clamp01(float.NaN)));
    }

    [Theory]
    [InlineData(-0.5f, 0f)]
    [InlineData(0.25f, 0.25f)]
    [InlineData(1.5f, 1f)]
    [InlineData(float.NegativeInfinity, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    public void Clamp01_RestrictsToUnitInterval(float value, float expected)
    {
        Assert.Equal(expected, Math2D.Clamp01(value));
    }

    // ---- Lerp, InverseLerp, Remap ----

    [Theory]
    [InlineData(2f, 6f, 0f, 2f)]
    [InlineData(2f, 6f, 1f, 6f)]
    [InlineData(2f, 6f, 0.5f, 4f)]
    [InlineData(2f, 6f, 1.5f, 8f)]
    [InlineData(2f, 6f, -0.5f, 0f)]
    [InlineData(6f, 2f, 0.25f, 5f)]
    public void Lerp_InterpolatesAndExtrapolates(float a, float b, float t, float expected)
    {
        Assert.Equal(expected, Math2D.Lerp(a, b, t), Precision);
    }

    [Theory]
    [InlineData(2f, 6f, 2f, 0f)]
    [InlineData(2f, 6f, 6f, 1f)]
    [InlineData(2f, 6f, 5f, 0.75f)]
    [InlineData(2f, 6f, 10f, 2f)]
    [InlineData(6f, 2f, 5f, 0.25f)]
    public void InverseLerp_IsInverseOfLerp(float a, float b, float value, float expected)
    {
        Assert.Equal(expected, Math2D.InverseLerp(a, b, value), Precision);
        Assert.Equal(value, Math2D.Lerp(a, b, Math2D.InverseLerp(a, b, value)), Precision);
    }

    [Fact]
    public void InverseLerp_EmptyRange_ReturnsZero()
    {
        Assert.Equal(0f, Math2D.InverseLerp(3f, 3f, 3f));
        Assert.Equal(0f, Math2D.InverseLerp(3f, 3f, 100f));
    }

    [Fact]
    public void Remap_MapsBetweenRanges()
    {
        Assert.Equal(50f, Math2D.Remap(0.5f, 0f, 1f, 0f, 100f), Precision);
        Assert.Equal(-1f, Math2D.Remap(10f, 10f, 20f, -1f, 1f), Precision);
        Assert.Equal(1f, Math2D.Remap(20f, 10f, 20f, -1f, 1f), Precision);
        Assert.Equal(3f, Math2D.Remap(30f, 10f, 20f, -1f, 1f), Precision);
        Assert.Equal(5f, Math2D.Remap(7f, 4f, 4f, 5f, 9f));
    }

    // ---- SmoothStep, SmootherStep ----

    [Fact]
    public void SmoothStep_EndpointsMidpointAndClamping()
    {
        Assert.Equal(0f, Math2D.SmoothStep(1f, 3f, 1f));
        Assert.Equal(1f, Math2D.SmoothStep(1f, 3f, 3f));
        Assert.Equal(0.5f, Math2D.SmoothStep(1f, 3f, 2f), Precision);
        Assert.Equal(0f, Math2D.SmoothStep(1f, 3f, -5f));
        Assert.Equal(1f, Math2D.SmoothStep(1f, 3f, 5f));
        Assert.Equal(0.15625f, Math2D.SmoothStep(0f, 1f, 0.25f), Precision);
    }

    [Fact]
    public void SmootherStep_EndpointsMidpointAndShape()
    {
        Assert.Equal(0f, Math2D.SmootherStep(0f, 1f, 0f));
        Assert.Equal(1f, Math2D.SmootherStep(0f, 1f, 1f));
        Assert.Equal(0.5f, Math2D.SmootherStep(0f, 1f, 0.5f), Precision);
        Assert.Equal(0.103515625f, Math2D.SmootherStep(0f, 1f, 0.25f), Precision);
    }

    [Fact]
    public void SmoothSteps_ReversedEdges_MirrorTheCurve()
    {
        Assert.Equal(1f, Math2D.SmoothStep(1f, 0f, 0f));
        Assert.Equal(0f, Math2D.SmoothStep(1f, 0f, 1f));
        Assert.Equal(1f - Math2D.SmootherStep(0f, 1f, 0.3f), Math2D.SmootherStep(1f, 0f, 0.3f), Precision);
    }

    [Fact]
    public void SmoothSteps_EqualEdges_AreAStep()
    {
        Assert.Equal(0f, Math2D.SmoothStep(2f, 2f, 1.999f));
        Assert.Equal(1f, Math2D.SmoothStep(2f, 2f, 2f));
        Assert.Equal(0f, Math2D.SmootherStep(2f, 2f, 1f));
        Assert.Equal(1f, Math2D.SmootherStep(2f, 2f, 3f));
    }

    // ---- Approximate comparison ----

    [Fact]
    public void ApproximatelyEquals_UsesStrictTolerance()
    {
        Assert.True(Math2D.ApproximatelyEquals(1f, 1f + 5e-6f));
        Assert.False(Math2D.ApproximatelyEquals(1f, 1.0001f));
        Assert.True(Math2D.ApproximatelyEquals(1f, 1.0001f, 0.001f));
        Assert.False(Math2D.ApproximatelyEquals(1f, 1f, 0f));
        Assert.False(Math2D.ApproximatelyEquals(float.NaN, float.NaN));
    }

    [Fact]
    public void IsNearlyZero_UsesStrictTolerance()
    {
        Assert.True(Math2D.IsNearlyZero(0f));
        Assert.True(Math2D.IsNearlyZero(-0f));
        Assert.True(Math2D.IsNearlyZero(-9e-6f));
        Assert.False(Math2D.IsNearlyZero(1e-4f));
        Assert.True(Math2D.IsNearlyZero(1e-4f, 1e-3f));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ToleranceOverloads_InvalidTolerance_Throw(float tolerance)
    {
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Math2D.ApproximatelyEquals(0f, 0f, tolerance)).ParamName);
        Assert.Equal("tolerance", Assert.Throws<ArgumentOutOfRangeException>(() => Math2D.IsNearlyZero(0f, tolerance)).ParamName);
    }

    // ---- Angles ----

    [Fact]
    public void DegreesRadians_RoundTrip()
    {
        Assert.Equal(Math2D.HalfPi, Math2D.DegreesToRadians(90f), Precision);
        Assert.Equal(-Math2D.Pi, Math2D.DegreesToRadians(-180f), Precision);
        Assert.Equal(45f, Math2D.RadiansToDegrees(MathF.PI / 4f), 1e-4f);
        Assert.Equal(123.5f, Math2D.RadiansToDegrees(Math2D.DegreesToRadians(123.5f)), 1e-4f);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 1f)]
    [InlineData(MathF.PI, MathF.PI)]
    [InlineData(-MathF.PI, MathF.PI)]
    [InlineData(2f * MathF.PI, 0f)]
    [InlineData(3f * MathF.PI / 2f, -MathF.PI / 2f)]
    [InlineData(-3f * MathF.PI / 2f, MathF.PI / 2f)]
    [InlineData(7f, 7f - 2f * MathF.PI)]
    [InlineData(-7f, -7f + 2f * MathF.PI)]
    public void WrapAngle_MapsIntoHalfOpenRange(float radians, float expected)
    {
        float wrapped = Math2D.WrapAngle(radians);

        Assert.Equal(expected, wrapped, 1e-5f);
        Assert.True(wrapped > -MathF.PI && wrapped <= MathF.PI);
    }

    [Fact]
    public void WrapAngle_NegativeZero_IsPositiveZero_AndNonFiniteIsNaN()
    {
        Assert.True(float.IsPositive(Math2D.WrapAngle(-0f)) || Math2D.WrapAngle(-0f) == 0f);
        Assert.False(float.IsNegative(Math2D.WrapAngle(-0f)));
        Assert.True(float.IsNaN(Math2D.WrapAngle(float.NaN)));
        Assert.True(float.IsNaN(Math2D.WrapAngle(float.PositiveInfinity)));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(-MathF.PI / 2f, 3f * MathF.PI / 2f)]
    [InlineData(2f * MathF.PI, 0f)]
    [InlineData(-2f * MathF.PI, 0f)]
    [InlineData(5f * MathF.PI, MathF.PI)]
    [InlineData(-1e-9f, 0f)]
    public void WrapAnglePositive_MapsIntoZeroToTau(float radians, float expected)
    {
        float wrapped = Math2D.WrapAnglePositive(radians);

        Assert.Equal(expected, wrapped, 1e-5f);
        Assert.True(wrapped >= 0f && wrapped < Math2D.Tau);
        Assert.False(float.IsNegative(wrapped));
    }

    [Fact]
    public void WrapAnglePositive_NegativeZeroAndNaN()
    {
        Assert.False(float.IsNegative(Math2D.WrapAnglePositive(-0f)));
        Assert.True(float.IsNaN(Math2D.WrapAnglePositive(float.NaN)));
    }

    [Theory]
    [InlineData(0f, 1f, 1f)]
    [InlineData(1f, 0f, -1f)]
    [InlineData(3f, -3f, 2f * MathF.PI - 6f)]
    [InlineData(-3f, 3f, -(2f * MathF.PI - 6f))]
    [InlineData(0f, 2f * MathF.PI, 0f)]
    public void DeltaAngle_IsShortestSignedRotation(float from, float to, float expected)
    {
        Assert.Equal(expected, Math2D.DeltaAngle(from, to), 1e-5f);
    }

    [Fact]
    public void LerpAngle_CrossesThePiSeamTheShortWay()
    {
        float a = 3f;
        float b = -3f; // 0.283 radians counter-clockwise from a, across ±π

        float mid = Math2D.LerpAngle(a, b, 0.5f);

        Assert.Equal(MathF.PI, Math2D.WrapAngle(mid), 1e-5f);
        Assert.Equal(a, Math2D.LerpAngle(a, b, 0f));
        Assert.Equal(Math2D.WrapAngle(b), Math2D.WrapAngle(Math2D.LerpAngle(a, b, 1f)), 1e-5f);
    }

    // ---- Allocation ----

    [Fact]
    public void HotPathOperations_DoNotAllocate()
    {
        float sink = RunHotPath(0.3f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunHotPath(i * 0.001f);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunHotPath(float x)
    {
        float total = Math2D.Clamp(x, 0f, 1f) + Math2D.Clamp01(x) + Math2D.Lerp(1f, 2f, x);
        total += Math2D.InverseLerp(0f, 2f, x) + Math2D.Remap(x, 0f, 1f, 5f, 10f);
        total += Math2D.SmoothStep(0f, 1f, x) + Math2D.SmootherStep(0f, 1f, x);
        total += Math2D.ApproximatelyEquals(x, 0.3f) ? 1f : 0f;
        total += Math2D.ApproximatelyEquals(x, 0.3f, 0.1f) ? 1f : 0f;
        total += Math2D.IsNearlyZero(x) ? 1f : 0f;
        total += Math2D.IsNearlyZero(x, 0.1f) ? 1f : 0f;
        total += Math2D.WrapAngle(x * 10f) + Math2D.WrapAnglePositive(-x * 10f);
        total += Math2D.DeltaAngle(x, -x) + Math2D.LerpAngle(x, 3f, 0.5f);
        total += Math2D.DegreesToRadians(x) + Math2D.RadiansToDegrees(x);
        return total;
    }
}
