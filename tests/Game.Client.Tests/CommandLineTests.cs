using System;
using Game.Client.Diagnostics;
using Game.Client.Tuning;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class CommandLineTests : IDisposable
{
    readonly OptionsSnapshot _options = new();

    public void Dispose() => _options.Dispose();

    [Fact]
    public void Screenshot_prefix_and_debug_passes_go_to_the_game_constructor_arguments()
    {
        var run = CommandLine.Parse(new[] { CommandLine.Screenshot, "out/prefix", CommandLine.DebugPasses });
        Assert.Equal(new DesktopRun("out/prefix", true), run);
    }

    [Fact]
    public void No_arguments_leave_the_options_and_the_run_at_their_defaults()
    {
        Options.CamTau = 0.5f; // anything the parser must not touch
        var run = CommandLine.Parse(Array.Empty<string>());
        Assert.Equal(new DesktopRun(null, false), run);
        Assert.Equal(0.5f, Options.CamTau);
    }

    [Fact]
    public void Flags_without_a_value_switch_their_option_on()
    {
        CommandLine.Parse(new[] { CommandLine.LegacyLook, CommandLine.NoSubpixel, CommandLine.CamLog, CommandLine.Fps, CommandLine.NoFlicker, CommandLine.LoadAdditive, CommandLine.Tune });
        Assert.True(Options.LegacyLook);
        Assert.True(Options.NoSubpixel);
        Assert.True(Options.CamLog);
        Assert.True(Options.ShowFps);
        Assert.True(Options.NoFlicker);
        Assert.True(Options.LoadAdditive);
        Assert.True(Options.TuneMode);
    }

    [Fact]
    public void Tune_factory_flag_sets_the_tune_factory_switch()
    {
        bool before = Tune.Factory;
        try
        {
            Tune.Factory = false;
            CommandLine.Parse(new[] { CommandLine.TuneFactory });
            Assert.True(Tune.Factory);
        }
        finally { Tune.Factory = before; }
    }

    [Fact]
    public void Text_options_are_taken_as_typed()
    {
        CommandLine.Parse(new[] { CommandLine.JitterTrace, "t.csv", CommandLine.Map, "m.tmj", CommandLine.PlayScript, "0,tap,banshee", CommandLine.TuneSet, "a=1", CommandLine.TuneValues, "v.txt", CommandLine.TuneShot, "s.png" });
        Assert.Equal("t.csv", Options.JitterTrace);
        Assert.Equal("m.tmj", Options.MapFile);
        Assert.Equal("0,tap,banshee", Options.PlayScript);
        Assert.Equal("a=1", Options.TuneSet);
        Assert.Equal("v.txt", Options.TuneValues);
        Assert.Equal("s.png", Options.TuneAutoShot);
    }

    [Fact]
    public void Number_options_parse_with_the_invariant_culture()
    {
        CommandLine.Parse(new[] { CommandLine.CamTau, "0.25", CommandLine.Lean, "0.5", CommandLine.Density, "2.6", CommandLine.StressSeconds, "12.5", CommandLine.StressWarmup, "1.5",
            CommandLine.TuneTick, "40", CommandLine.TorchDir, "3" });
        Assert.Equal(0.25f, Options.CamTau);
        Assert.Equal(0.5f, Options.EnemyBias);
        Assert.Equal(2.6f, Options.Density);
        Assert.Equal(12.5, Options.StressSeconds);
        Assert.Equal(1.5, Options.StressWarmup);
        Assert.Equal(40, Options.TuneStartTick);
        Assert.Equal(3, Options.TorchDirOffset);
    }

    [Fact]
    public void Pair_options_split_on_the_comma()
    {
        CommandLine.Parse(new[] { CommandLine.Focus, "3.5,4.5", CommandLine.Window, "800,600", CommandLine.Ticks, "0,14,31" });
        Assert.Equal(new Vector2(3.5f, 4.5f), Options.FocusOverride);
        Assert.Equal(new Point(800, 600), Options.WindowSize);
        Assert.Equal(new[] { 0, 14, 31 }, Options.ShotTickOverride);
    }

    [Theory]
    [InlineData(CommandLine.InternalHeight, 1, Options.MinInternalHeight)]
    [InlineData(CommandLine.InternalHeight, int.MaxValue, Options.MaxInternalHeight)]
    public void Internal_height_is_clamped_to_its_range(string option, int typed, int expected)
    {
        CommandLine.Parse(new[] { option, typed.ToString() });
        Assert.Equal(expected, Options.InternalHeight);
    }

    [Theory]
    [InlineData(0, Options.MinStressLoad)]
    [InlineData(int.MaxValue, Options.MaxStressLoad)]
    public void Stress_load_is_clamped_to_its_range(int typed, int expected)
    {
        CommandLine.Parse(new[] { CommandLine.Load, typed.ToString() });
        Assert.Equal(expected, Options.StressLoad);
    }

    [Fact]
    public void Stress_spec_is_read_and_a_malformed_one_is_ignored()
    {
        CommandLine.Parse(new[] { CommandLine.Stress, "4:20" });
        Assert.Equal(new StressSpec(4, 20), Options.Stress);
        Options.Stress = null;
        CommandLine.Parse(new[] { CommandLine.Stress, "not-a-spec" });
        Assert.Null(Options.Stress);
    }

    [Fact]
    public void A_value_option_at_the_end_with_no_value_is_ignored()
    {
        CommandLine.Parse(new[] { CommandLine.Map });
        Assert.Null(Options.MapFile);
    }

    [Fact]
    public void A_bad_number_throws_a_FormatException()
    {
        Assert.Throws<FormatException>(() => CommandLine.Parse(new[] { CommandLine.Density, "wide" }));
    }

    [Fact]
    public void A_pair_with_one_number_throws_instead_of_reading_past_the_end()
    {
        Assert.Throws<IndexOutOfRangeException>(() => CommandLine.Parse(new[] { CommandLine.Window, "800" }));
    }
}
