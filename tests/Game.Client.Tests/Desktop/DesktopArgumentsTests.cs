using Game.Core.Balancing;
using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Desktop;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Desktop;

public sealed class DesktopArgumentsTests(ITestOutputHelper output)
{
    const int MaxAnySeconds = 100, MaxAnyDensity = 4;

    readonly AnyInput _any = new(output);

    static DesktopRun Parse(params string[] args) => DesktopArguments.Parse(args, _ => null);

    static GameOptions Options(params string[] args) => Parse(args).Options;

    // Breaks if a launch with no arguments starts differing from the defaults.
    [Fact]
    public void No_arguments_give_the_default_options_and_no_screenshots() => Assert.Equal(new DesktopRun(new GameOptions(), null, false), Parse());

    [Fact]
    public void Screenshot_prefix_and_debug_passes_go_to_the_run()
    {
        string prefix = _any.AnyUnknownName();
        var run = Parse(DesktopArguments.Screenshot, prefix, DesktopArguments.DebugPasses);
        Assert.Equal((prefix, true), (run.ShotPrefix, run.DebugPasses));
    }

    public static TheoryData<string, GameOptions> Flags => new()
    {
        { DesktopArguments.LegacyLook, new() { Render = new() { LegacyLook = true } } },
        { DesktopArguments.NoSubpixel, new() { Render = new() { NoSubpixel = true } } },
        { DesktopArguments.NoFlicker, new() { Render = new() { NoFlicker = true } } },
        { DesktopArguments.CamLog, new() { Diagnostics = new() { CamLog = true } } },
        { DesktopArguments.Fps, new() { Diagnostics = new() { ShowFps = true } } },
        { DesktopArguments.Tune, new() { Run = new() { TuneMode = true } } },
        { DesktopArguments.TuneFactory, new() { Run = new() { TuneFactory = true } } },
        { DesktopArguments.StrictMaps, new() { Run = new() { StrictMaps = true } } },
        { DesktopArguments.LoadAdditive, new() { Stress = new() { LoadAdditive = true } } },
    };

    // Breaks if a flag is dropped, or switches another option on: the whole of the options is compared.
    [Theory]
    [MemberData(nameof(Flags))]
    public void A_flag_switches_its_own_option_on_and_nothing_else(string flag, GameOptions expected) => Assert.Equal(expected, Options(flag));

    // Breaks if DC_LOG stops switching logging on.
    [Theory]
    [InlineData(DesktopArguments.LogOn, true)]
    [InlineData("0", false)]
    [InlineData(null, false)]
    public void The_log_variable_switches_command_logging_on_only_for_one_value(string? value, bool expected) =>
        Assert.Equal(expected, DesktopArguments.Parse([], name => name == DesktopArguments.LogVariable ? value : null).Options.Diagnostics.LogCommands);

    [Fact]
    public void Text_options_are_taken_as_typed()
    {
        string trace = _any.AnyUnknownName(), map = _any.AnyUnknownName(), script = _any.AnyUnknownName(), set = _any.AnyUnknownName(), values = _any.AnyUnknownName(), shot = _any.AnyUnknownName(), balance = _any.AnyUnknownName(), hero = _any.AnyUnknownName();
        var run = Options(DesktopArguments.BalancePath, balance, DesktopArguments.JitterTrace, trace, DesktopArguments.Map, map, DesktopArguments.PlayScript, script, DesktopArguments.TuneSet, set,
            DesktopArguments.TuneValues, values, DesktopArguments.TuneShot, shot, DesktopArguments.HeroStartState, hero).Run;
        Assert.Equal(new RunOptions { JitterTrace = trace, MapFile = map, PlayScript = script, TuneSet = set, TuneValues = values, TuneAutoShot = shot, BalanceFile = balance, HeroStartStateJson = hero }, run);
    }

    [Fact]
    public void Render_numbers_are_read_with_the_invariant_culture()
    {
        float camTau = _any.AnyFloat(), lean = _any.AnyFloat(), density = _any.AnyCount(MaxAnyDensity);
        int torchDir = _any.AnyTick();
        var render = Options(DesktopArguments.CamTau, AnyInput.Text(camTau), DesktopArguments.Lean, AnyInput.Text(lean), DesktopArguments.Density, AnyInput.Text(density),
            DesktopArguments.TorchDir, torchDir.ToString(CultureInfo.InvariantCulture)).Render;
        Assert.Equal((camTau, lean, density, torchDir), (render.CamTau, render.EnemyBias, render.Density, render.TorchDirOffset));
    }

    [Fact]
    public void Stress_times_and_the_tune_tick_are_read()
    {
        float measured = _any.AnyCount(MaxAnySeconds), warmup = _any.AnyCount(MaxAnySeconds);
        int tick = _any.AnyTick();
        var options = Options(DesktopArguments.StressSeconds, AnyInput.Text(measured), DesktopArguments.StressWarmup, AnyInput.Text(warmup),
            DesktopArguments.TuneTick, tick.ToString(CultureInfo.InvariantCulture));
        Assert.Equal((double.Parse(AnyInput.Text(measured), CultureInfo.InvariantCulture), double.Parse(AnyInput.Text(warmup), CultureInfo.InvariantCulture), tick),
            (options.Stress.MeasuredSeconds, options.Stress.WarmupSeconds, options.Run.TuneStartTick));
    }

    [Fact]
    public void Pair_and_list_options_split_on_the_comma()
    {
        var options = Options(DesktopArguments.Focus, "3.5,4.5", DesktopArguments.Window, "800,600", DesktopArguments.Ticks, "0,14,31");
        Assert.Equal((3.5f, 4.5f), options.Render.Focus);
        Assert.Equal(new Point(800, 600), options.Render.WindowSize);
        Assert.Equal(new[] { 0, 14, 31 }, options.Run.ShotTicks);
    }

    [Theory]
    [InlineData(1, RenderOptions.MinInternalHeightPx)]
    [InlineData(int.MaxValue, RenderOptions.MaxInternalHeightPx)]
    public void Internal_height_is_clamped_to_its_range(int typed, int expected) =>
        Assert.Equal(expected, Options(DesktopArguments.InternalHeight, typed.ToString(CultureInfo.InvariantCulture)).Render.InternalHeightPx);

    [Theory]
    [InlineData(0, StressOptions.MinLoad)]
    [InlineData(int.MaxValue, StressOptions.MaxLoad)]
    public void Stress_load_is_clamped_to_its_range(int typed, int expected) =>
        Assert.Equal(expected, Options(DesktopArguments.Load, typed.ToString(CultureInfo.InvariantCulture)).Stress.Load);

    [Fact]
    public void The_stress_option_is_read_into_a_spec()
    {
        var spec = new StressSpec(_any.AnyCount(StressSpec.MaxLights), _any.AnyCount(StressSpec.MaxEnemies));
        Assert.Equal(spec, Options(DesktopArguments.Stress, $"{spec.Lights}:{spec.Enemies}").Stress.Spec);
    }

    // Each breaks if a value that cannot be read is ignored or reported under another name.
    [Theory]
    [InlineData(DesktopArguments.Density, "wide")]
    [InlineData(DesktopArguments.CamTau, "")]
    [InlineData(DesktopArguments.Lean, "x")]
    [InlineData(DesktopArguments.TorchDir, "1.5")]
    [InlineData(DesktopArguments.TuneTick, "soon")]
    [InlineData(DesktopArguments.Ticks, "0,,1")]
    [InlineData(DesktopArguments.InternalHeight, "tall")]
    [InlineData(DesktopArguments.Load, "99999999999")]
    [InlineData(DesktopArguments.StressSeconds, "long")]
    [InlineData(DesktopArguments.StressWarmup, "short")]
    [InlineData(DesktopArguments.Stress, "not-a-spec")]
    [InlineData(DesktopArguments.Window, "800")]
    [InlineData(DesktopArguments.Window, "800,600,7")]
    [InlineData(DesktopArguments.Window, "800,high")]
    [InlineData(DesktopArguments.Focus, "3.5")]
    [InlineData(DesktopArguments.Focus, "a,b")]
    [InlineData(DesktopArguments.Density, "2,6")]
    [InlineData(DesktopArguments.Density, "0")]
    [InlineData(DesktopArguments.CamTau, "NaN")]
    [InlineData(DesktopArguments.Lean, "Infinity")]
    [InlineData(DesktopArguments.StressSeconds, "0")]
    [InlineData(DesktopArguments.StressSeconds, "NaN")]
    [InlineData(DesktopArguments.StressWarmup, "-1")]
    [InlineData(DesktopArguments.Window, "0,600")]
    [InlineData(DesktopArguments.Window, "800,-1")]
    public void A_value_that_cannot_be_read_is_rejected_by_the_option_name(string option, string value) =>
        Assert.Equal(option.TrimStart('-'), Assert.Throws<InputFormatException>(() => Parse(option, value)).Property);

    [Theory]
    [InlineData("easy", Difficulty.Easy)]
    [InlineData("medium", Difficulty.Medium)]
    [InlineData("hard", Difficulty.Hard)]
    public void The_difficulty_and_seed_options_are_read(string word, Difficulty difficulty)
    {
        ulong seed = _any.AnyWorldSeed();
        var run = Options(DesktopArguments.DifficultyOption, word, DesktopArguments.Seed, seed.ToString(CultureInfo.InvariantCulture)).Run;
        Assert.Equal(new RunOptions { Difficulty = difficulty, Seed = seed }, run);
    }

    [Theory]
    [InlineData(DesktopArguments.DifficultyOption, "brutal", "difficulty")]
    [InlineData(DesktopArguments.Seed, "-1", "seed")]
    [InlineData(DesktopArguments.Seed, "lucky", "seed")]
    public void A_bad_difficulty_or_seed_names_the_option_and_the_value(string option, string value, string property)
    {
        var error = Assert.Throws<InputFormatException>(() => Options(option, value));
        Assert.Equal(property, error.Property);
        Assert.Contains(value, error.Message);
    }
}
