using System;
using System.Collections.Generic;
using Game.Client.Diagnostics;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class IntentOptionsTests : IDisposable
{
    const float AnyDensity = 2.625f;
    readonly OptionsSnapshot _options = new();

    public void Dispose() => _options.Dispose();

    static void Apply(params (string Name, string Value)[] extras)
    {
        var map = new Dictionary<string, string>();
        foreach (var (name, value) in extras) map[name] = value;
        IntentOptions.Apply(name => map.GetValueOrDefault(name), AnyDensity);
    }

    [Fact]
    public void Density_is_taken_from_the_activity_not_the_extras()
    {
        Apply();
        Assert.Equal(AnyDensity, Options.Density);
    }

    [Fact]
    public void Flag_extras_switch_their_option_on_whatever_their_value()
    {
        Apply((IntentOptions.Log, "1"), (IntentOptions.CamLog, ""), (IntentOptions.Fps, "x"), (IntentOptions.NoSubpixel, "0"));
        Assert.True(Options.LogCommands);
        Assert.True(Options.CamLog);
        Assert.True(Options.ShowFps);
        Assert.True(Options.NoSubpixel);
    }

    [Fact]
    public void Missing_extras_leave_the_options_alone()
    {
        Options.CamTau = 0.75f;
        Options.StressSeconds = 33;
        Apply();
        Assert.Equal(0.75f, Options.CamTau);
        Assert.Equal(33, Options.StressSeconds);
        Assert.Null(Options.Stress);
    }

    [Fact]
    public void Number_extras_are_read_with_the_invariant_culture()
    {
        Apply((IntentOptions.CamTau, "0.18"), (IntentOptions.Lean, "0.2"), (IntentOptions.StressDuration, "30.5"), (IntentOptions.StressWarmup, "2.5"));
        Assert.Equal(0.18f, Options.CamTau);
        Assert.Equal(0.2f, Options.EnemyBias);
        Assert.Equal(30.5, Options.StressSeconds);
        Assert.Equal(2.5, Options.StressWarmup);
    }

    [Theory]
    [InlineData(1, Options.MinInternalHeight)]
    [InlineData(int.MaxValue, Options.MaxInternalHeight)]
    public void Height_is_clamped_to_its_range(int typed, int expected)
    {
        Apply((IntentOptions.Height, typed.ToString()));
        Assert.Equal(expected, Options.InternalHeight);
    }

    [Theory]
    [InlineData(0, Options.MinStressLoad)]
    [InlineData(int.MaxValue, Options.MaxStressLoad)]
    public void Load_is_clamped_to_its_range(int typed, int expected)
    {
        Apply((IntentOptions.Load, typed.ToString()));
        Assert.Equal(expected, Options.StressLoad);
    }

    [Fact]
    public void Stress_duration_is_never_below_the_minimum_and_warmup_never_negative()
    {
        Apply((IntentOptions.StressDuration, "0"), (IntentOptions.StressWarmup, "-4"));
        Assert.Equal(IntentOptions.MinStressSeconds, Options.StressSeconds);
        Assert.Equal(0, Options.StressWarmup);
    }

    [Fact]
    public void Stress_extra_is_parsed_into_a_spec()
    {
        Apply((IntentOptions.Stress, "8:30"));
        Assert.Equal(new StressSpec(8, 30), Options.Stress);
    }

    [Fact]
    public void Load_additive_is_on_only_for_the_one_value()
    {
        Apply((IntentOptions.LoadAdditive, IntentOptions.LoadAdditiveOn));
        Assert.True(Options.LoadAdditive);
        Apply((IntentOptions.LoadAdditive, "yes"));
        Assert.False(Options.LoadAdditive);
    }

    [Theory]
    [InlineData(2340, 1080)]
    [InlineData(1080, 2340)]
    public void Screen_size_is_stored_landscape_whichever_way_it_was_measured(int measuredWidth, int measuredHeight)
    {
        IntentOptions.ApplyScreenSize(measuredWidth, measuredHeight);
        Assert.Equal(new Point(2340, 1080), Options.WindowSize);
    }

    [Theory]
    [InlineData(0, 1080)]
    [InlineData(2340, 0)]
    public void An_unmeasured_screen_size_leaves_the_window_size_alone(int width, int height)
    {
        Options.WindowSize = null;
        IntentOptions.ApplyScreenSize(width, height);
        Assert.Null(Options.WindowSize);
    }

    [Fact]
    public void Safe_insets_set_all_four_sides()
    {
        IntentOptions.ApplySafeInsets(1, 2, 3, 4);
        Assert.Equal((1, 2, 3, 4), (Options.SafeLeft, Options.SafeTop, Options.SafeRight, Options.SafeBottom));
    }
}
