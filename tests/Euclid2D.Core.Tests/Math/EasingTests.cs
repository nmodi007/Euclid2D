using Xunit;

namespace Euclid2D.Core.Tests;

public class EasingTests
{
    private const float Precision = 1e-6f;

    // Delegates are created once here; the allocation test below calls the methods directly.
    private static readonly (string Name, Func<float, float> Function)[] Monotonic =
    [
        ("Linear", Easing.Linear),
        ("SmoothStep", Easing.SmoothStep),
        ("SmootherStep", Easing.SmootherStep),
        ("QuadIn", Easing.QuadIn),
        ("QuadOut", Easing.QuadOut),
        ("QuadInOut", Easing.QuadInOut),
        ("CubicIn", Easing.CubicIn),
        ("CubicOut", Easing.CubicOut),
        ("CubicInOut", Easing.CubicInOut),
        ("SineIn", Easing.SineIn),
        ("SineOut", Easing.SineOut),
        ("SineInOut", Easing.SineInOut),
        ("ExpoIn", Easing.ExpoIn),
        ("ExpoOut", Easing.ExpoOut),
        ("ExpoInOut", Easing.ExpoInOut),
    ];

    public static TheoryData<string> MonotonicNames()
    {
        var data = new TheoryData<string>();
        foreach (var (name, _) in Monotonic)
        {
            data.Add(name);
        }

        return data;
    }

    private static Func<float, float> Get(string name)
    {
        foreach (var (n, f) in Monotonic)
        {
            if (n == name)
            {
                return f;
            }
        }

        throw new ArgumentException(name);
    }

    [Theory]
    [MemberData(nameof(MonotonicNames))]
    public void Endpoints_AreExact(string name)
    {
        var f = Get(name);

        Assert.Equal(0f, f(0f));
        Assert.Equal(1f, f(1f));
    }

    [Theory]
    [MemberData(nameof(MonotonicNames))]
    public void InputOutsideUnitInterval_IsClamped(string name)
    {
        var f = Get(name);

        Assert.Equal(0f, f(-0.5f));
        Assert.Equal(0f, f(float.NegativeInfinity));
        Assert.Equal(1f, f(1.5f));
        Assert.Equal(1f, f(float.PositiveInfinity));
    }

    [Theory]
    [MemberData(nameof(MonotonicNames))]
    public void IsMonotonicNonDecreasing_AndStaysInUnitInterval(string name)
    {
        var f = Get(name);
        float previous = f(0f);

        for (int i = 1; i <= 200; i++)
        {
            float value = f(i / 200f);
            Assert.True(value >= previous - 1e-7f, $"{name} decreased at t = {i / 200f}");
            Assert.InRange(value, 0f, 1f);
            previous = value;
        }
    }

    [Theory]
    [MemberData(nameof(MonotonicNames))]
    public void NaN_Propagates(string name)
    {
        Assert.True(float.IsNaN(Get(name)(float.NaN)));
    }

    [Fact]
    public void InFunctionsAreSlowAtStart_OutFunctionsFast()
    {
        Assert.True(Easing.QuadIn(0.25f) < 0.25f);
        Assert.True(Easing.QuadOut(0.25f) > 0.25f);
        Assert.True(Easing.CubicIn(0.25f) < Easing.QuadIn(0.25f));
        Assert.True(Easing.SineIn(0.25f) < 0.25f);
        Assert.True(Easing.ExpoOut(0.25f) > 0.25f);
    }

    [Fact]
    public void InAndOutAreMirrorImages()
    {
        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            Assert.Equal(1f - Easing.QuadIn(1f - t), Easing.QuadOut(t), Precision);
            Assert.Equal(1f - Easing.CubicIn(1f - t), Easing.CubicOut(t), Precision);
            Assert.Equal(1f - Easing.SineIn(1f - t), Easing.SineOut(t), 1e-5f);
        }
    }

    [Fact]
    public void InOutFunctions_AreSymmetricAboutTheMidpoint()
    {
        Assert.Equal(0.5f, Easing.QuadInOut(0.5f), Precision);
        Assert.Equal(0.5f, Easing.CubicInOut(0.5f), Precision);
        Assert.Equal(0.5f, Easing.SineInOut(0.5f), Precision);
        Assert.Equal(0.5f, Easing.ExpoInOut(0.5f), Precision);
        Assert.Equal(0.5f, Easing.SmootherStep(0.5f), Precision);

        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            Assert.Equal(1f - Easing.QuadInOut(1f - t), Easing.QuadInOut(t), Precision);
            Assert.Equal(1f - Easing.CubicInOut(1f - t), Easing.CubicInOut(t), Precision);
            Assert.Equal(1f - Easing.SineInOut(1f - t), Easing.SineInOut(t), 1e-5f);
        }
    }

    [Fact]
    public void ThereAndBack_PeaksAtMidpoint_AndIsSymmetric()
    {
        Assert.Equal(0f, Easing.ThereAndBack(0f));
        Assert.Equal(1f, Easing.ThereAndBack(0.5f));
        Assert.Equal(0f, Easing.ThereAndBack(1f));
        Assert.Equal(0f, Easing.ThereAndBack(-1f));
        Assert.Equal(0f, Easing.ThereAndBack(2f));

        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            Assert.Equal(Easing.ThereAndBack(t), Easing.ThereAndBack(1f - t), Precision);
        }
    }

    [Fact]
    public void Calls_DoNotAllocate()
    {
        float sink = RunAll(0.3f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            sink += RunAll(i / 1000f);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.True(sink != 0f);
    }

    private static float RunAll(float t)
    {
        return Easing.Linear(t) + Easing.SmoothStep(t) + Easing.SmootherStep(t)
            + Easing.QuadIn(t) + Easing.QuadOut(t) + Easing.QuadInOut(t)
            + Easing.CubicIn(t) + Easing.CubicOut(t) + Easing.CubicInOut(t)
            + Easing.SineIn(t) + Easing.SineOut(t) + Easing.SineInOut(t)
            + Easing.ExpoIn(t) + Easing.ExpoOut(t) + Easing.ExpoInOut(t)
            + Easing.ThereAndBack(t);
    }
}
