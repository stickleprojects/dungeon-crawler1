using System;
using Xunit;

namespace Game.Core.Tests;

public class DeterministicMathTests
{
    /// <summary>How far a result may be from the runtime's double function rounded to float, in steps between floats.</summary>
    const int MaxUlpsFromReference = 1;

    const ulong SweepSeed = 2026;
    const int SweepSize = 100_000;
    /// <summary>The sweep's arguments are multiples of 1/1024, so they are the same floats everywhere.</summary>
    const int StepsPerUnit = 1024;
    const int FarthestAngle = 1000, FarthestPoint = 50;

    static float Within(Rng rng, int farthest) => rng.NextInt(-farthest * StepsPerUnit, farthest * StepsPerUnit) / (float)StepsPerUnit;

    static void AssertClose(double reference, float actual, string of)
    {
        int ulps = Math.Abs(BitConverter.SingleToInt32Bits((float)reference) - BitConverter.SingleToInt32Bits(actual));
        Assert.True(ulps <= MaxUlpsFromReference, $"{of}: {actual} is {ulps} ulps from {reference} (seed {SweepSeed})");
    }

    // Breaks if a series, the reduction or a quadrant is wrong: play would no longer feel the same.
    [Fact]
    public void Sine_cosine_and_arc_tangent_are_close_to_the_reference_functions()
    {
        var rng = new Rng(SweepSeed);
        for (int i = 0; i < SweepSize; i++)
        {
            float angle = Within(rng, FarthestAngle), y = Within(rng, FarthestPoint), x = Within(rng, FarthestPoint);
            AssertClose(Math.Sin(angle), DeterministicMath.Sin(angle), $"sin {angle}");
            AssertClose(Math.Cos(angle), DeterministicMath.Cos(angle), $"cos {angle}");
            AssertClose(Math.Atan2(y, x), DeterministicMath.Atan2(y, x), $"atan2 {y} {x}");
        }
    }

    // Breaks if any result changes by a bit, on this platform or from this code: replays made before would diverge.
    [Theory]
    [InlineData(0.5f, 0u)]
    [InlineData(2.3999631f, 1u)]
    [InlineData(-7.25f, 2u)]
    [InlineData(1234.5f, 3u)]
    public void Sine_and_cosine_have_their_pinned_bits(float angle, uint row)
    {
        var (sine, cosine) = PinnedSineAndCosine[row];
        Assert.Equal((sine, cosine), (Bits(DeterministicMath.Sin(angle)), Bits(DeterministicMath.Cos(angle))));
    }

    static readonly (uint Sine, uint Cosine)[] PinnedSineAndCosine = 
        [(0x3EF57744, 0x3F60A940), (0x3F2CECF0, 0xBF3CC434), (0xBF52B56E, 0x3F11637B), (0x3E14E299, 0xBF7D4796)];

    // As above, one direction in each quadrant and one on either side of the diagonal.
    [Theory]
    [InlineData(1f, 3f, 0x3EA4BC7Du)]
    [InlineData(3f, -1f, 0x3FF23EFAu)]
    [InlineData(-0.1f, -7.3f, 0xC0482F6Eu)]
    [InlineData(-5.5f, 0.25f, 0xBFC33F6Du)]
    public void Arc_tangent_has_its_pinned_bits(float y, float x, uint bits) => Assert.Equal(bits, Bits(DeterministicMath.Atan2(y, x)));

    // Breaks if any of many results changes by a bit; CI and a desktop run different C libraries and must both give this.
    [Fact]
    public void A_sweep_of_all_three_functions_has_its_pinned_fingerprint()
    {
        var rng = new Rng(SweepSeed);
        var hash = new Fnv1a();
        for (int i = 0; i < SweepSize; i++)
        {
            float angle = Within(rng, FarthestAngle), y = Within(rng, FarthestPoint), x = Within(rng, FarthestPoint);
            hash.Mix(DeterministicMath.Sin(angle));
            hash.Mix(DeterministicMath.Cos(angle));
            hash.Mix(DeterministicMath.Atan2(y, x));
        }
        Assert.Equal(PinnedSweep, hash.Value);
    }

    const ulong PinnedSweep = 447691904695336418UL;

    // Breaks if an axis or a signed zero turns the other way: an entity facing straight back would flip.
    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, -1f, MathF.PI)]
    [InlineData(-0f, -1f, -MathF.PI)]
    [InlineData(1f, 0f, MathF.PI / 2)]
    [InlineData(-1f, 0f, -MathF.PI / 2)]
    [InlineData(0f, 0f, 0f)]
    [InlineData(0f, -0f, MathF.PI)]
    public void Arc_tangent_on_an_axis_is_exact(float y, float x, float expected) =>
        Assert.Equal(Bits(expected), Bits(DeterministicMath.Atan2(y, x)));

    // Breaks if the sign of a zero is lost. A fact of its own: xunit takes a row with -0 for a copy of the row with 0.
    [Fact]
    public void Arc_tangent_keeps_the_sign_of_a_zero() => Assert.Equal(Bits(-0f), Bits(DeterministicMath.Atan2(-0f, 1f)));

    // Breaks if a value that is no number gets into the state instead of stopping the run.
    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void A_value_that_is_not_finite_is_named(float bad)
    {
        Assert.Equal("radians", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Sin(bad)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Cos(bad)).ParamName);
        Assert.Equal("y", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Atan2(bad, 1f)).ParamName);
        Assert.Equal("x", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Atan2(1f, bad)).ParamName);
    }

    // Breaks if an angle too large for an exact reduction gives a wrong answer quietly.
    [Fact]
    public void An_angle_beyond_the_largest_is_named()
    {
        float beyond = MathF.BitIncrement(DeterministicMath.MaxAngle);
        Assert.Equal("radians", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Sin(beyond)).ParamName);
        Assert.Equal("radians", Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.Cos(-beyond)).ParamName);
    }

    static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
}
