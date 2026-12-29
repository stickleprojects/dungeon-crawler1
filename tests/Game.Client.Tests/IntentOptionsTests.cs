using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Game.Core.Balancing;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Client.Tests.Support;

namespace Game.Client.Tests;

public sealed class IntentOptionsTests(ITestOutputHelper output)
{
    const int MaxAnyScreenSidePx = 4000;

    readonly AnyInput _any = new(output);

    static GameOptions Read(params (string Name, string Value)[] extras) => Read(1f, 0, 0, extras);

    static GameOptions Read(float density, int width, int height, params (string Name, string Value)[] extras)
    {
        var map = new Dictionary<string, string>();
        foreach (var (name, value) in extras) map[name] = value;
        return IntentOptions.Read(name => map.GetValueOrDefault(name), density, width, height);
    }

    // Breaks if an intent with no extras starts differing from the defaults.
    [Fact]
    public void No_extras_and_no_screen_give_the_default_options() => Assert.Equal(new GameOptions(), Read());

    [Fact]
    public void Density_is_taken_from_the_activity()
    {
        float density = _any.AnyFloat();
        Assert.Equal(density, Read(density, 0, 0).Render.Density);
    }

    public static TheoryData<string, GameOptions> Flags => new()
    {
        { IntentOptions.Log, new() { Diagnostics = new() { LogCommands = true } } },
        { IntentOptions.CamLog, new() { Diagnostics = new() { CamLog = true } } },
        { IntentOptions.Fps, new() { Diagnostics = new() { ShowFps = true } } },
        { IntentOptions.NoSubpixel, new() { Render = new() { NoSubpixel = true } } },
        { IntentOptions.StrictMaps, new() { Run = new() { StrictMaps = true } } },
    };

    // Breaks if a flag extra switches another option on, or if a value such as "0" (phone-route.sh passes any) stops switching it on.
    [Theory]
    [MemberData(nameof(Flags))]
    public void A_flag_extra_switches_its_own_option_on_whatever_its_value(string name, GameOptions expected) => Assert.Equal(expected, Read((name, "0")));

    // Breaks if Android can no longer start on a chosen map.
    [Fact]
    public void The_map_extra_names_the_map_to_play() => Assert.Equal("dungeon-20.tmj", Read((IntentOptions.Map, "dungeon-20.tmj")).Run.MapFile);

    // Breaks if the extra does not reach the run, so a logged level cannot be played again on the phone.
    [Fact]
    public void The_hero_extra_gives_the_state_the_hero_starts_with()
    {
        const string heroJson = """{"version":1,"hp":3}""";
        Assert.Equal(heroJson, Read((IntentOptions.HeroStartState, heroJson)).Run.HeroStartStateJson);
    }

    [Fact]
    public void Number_extras_are_read_with_the_invariant_culture()
    {
        var options = Read((IntentOptions.CamTau, "0.18"), (IntentOptions.Lean, "0.2"), (IntentOptions.StressDuration, "30.5"), (IntentOptions.StressWarmup, "2.5"));
        Assert.Equal((0.18f, 0.2f, 30.5, 2.5), (options.Render.CamTau, options.Render.EnemyBias, options.Stress.MeasuredSeconds, options.Stress.WarmupSeconds));
    }

    [Theory]
    [InlineData(1, RenderOptions.MinInternalHeightPx)]
    [InlineData(int.MaxValue, RenderOptions.MaxInternalHeightPx)]
    public void Height_is_clamped_to_its_range(int typed, int expected) =>
        Assert.Equal(expected, Read((IntentOptions.Height, typed.ToString(CultureInfo.InvariantCulture))).Render.InternalHeightPx);

    [Theory]
    [InlineData(0, StressOptions.MinLoad)]
    [InlineData(int.MaxValue, StressOptions.MaxLoad)]
    public void Load_is_clamped_to_its_range(int typed, int expected) =>
        Assert.Equal(expected, Read((IntentOptions.Load, typed.ToString(CultureInfo.InvariantCulture))).Stress.Load);

    [Fact]
    public void Stress_duration_is_never_below_the_minimum_and_warmup_never_negative()
    {
        var stress = Read((IntentOptions.StressDuration, "0"), (IntentOptions.StressWarmup, "-4")).Stress;
        Assert.Equal((IntentOptions.MinStressSeconds, 0d), (stress.MeasuredSeconds, stress.WarmupSeconds));
    }

    [Fact]
    public void Stress_extra_is_parsed_into_a_spec()
    {
        var spec = new StressSpec(_any.AnyCount(StressSpec.MaxLights), _any.AnyCount(StressSpec.MaxEnemies));
        Assert.Equal(spec, Read((IntentOptions.Stress, $"{spec.Lights}:{spec.Enemies}")).Stress.Spec);
    }

    [Theory]
    [InlineData(IntentOptions.LoadAdditiveOn, true)]
    [InlineData(IntentOptions.LoadAdditiveOff, false)]
    public void Load_additive_is_switched_by_its_two_values(string value, bool expected) =>
        Assert.Equal(expected, Read((IntentOptions.LoadAdditive, value)).Stress.LoadAdditive);

    // Each breaks if a mistyped extra is ignored, so a timing run measures something else than asked, or is reported under another name.
    [Theory]
    [InlineData(IntentOptions.Height, "tall")]
    [InlineData(IntentOptions.CamTau, "x")]
    [InlineData(IntentOptions.Lean, "")]
    [InlineData(IntentOptions.CamTau, "NaN")]
    [InlineData(IntentOptions.StressDuration, "NaN")]
    [InlineData(IntentOptions.StressWarmup, "Infinity")]
    [InlineData(IntentOptions.Stress, "8")]
    [InlineData(IntentOptions.Load, "99999999999")]
    [InlineData(IntentOptions.LoadAdditive, "yes")]
    [InlineData(IntentOptions.StressDuration, "long")]
    [InlineData(IntentOptions.StressWarmup, "short")]
    public void A_value_that_cannot_be_read_is_rejected_by_the_extra_name(string name, string value) =>
        Assert.Equal(name, Assert.Throws<InputFormatException>(() => Read((name, value))).Property);

    [Theory]
    [InlineData(2340, 1080)]
    [InlineData(1080, 2340)]
    public void Screen_size_is_stored_landscape_whichever_way_it_was_measured(int measuredWidth, int measuredHeight) =>
        Assert.Equal(new Point(2340, 1080), Read(1f, measuredWidth, measuredHeight).Render.WindowSize);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_half_measured_screen_leaves_the_window_size_unset(bool widthMissing)
    {
        int side = _any.AnyCount(MaxAnyScreenSidePx);
        Assert.Null(Read(1f, widthMissing ? 0 : side, widthMissing ? side : 0).Render.WindowSize);
    }

    // Breaks if a run on the phone cannot be played again.
    [Fact]
    public void The_seed_extra_gives_the_seed_to_play_with() => Assert.Equal(1234ul, Read((IntentOptions.Seed, "1234")).Run.Seed);

    [Fact]
    public void A_seed_extra_that_is_not_a_seed_is_named() =>
        Assert.Equal(IntentOptions.Seed, Assert.Throws<InputFormatException>(() => Read((IntentOptions.Seed, "lucky"))).Property);

    [Theory]
    [InlineData("easy", Difficulty.Easy)]
    [InlineData("hard", Difficulty.Hard)]
    public void The_difficulty_extra_gives_the_difficulty_to_play_at(string text, Difficulty expected) =>
        Assert.Equal(expected, Read((IntentOptions.DifficultyChoice, text)).Run.Difficulty);

    [Fact]
    public void A_difficulty_extra_that_is_not_one_is_named() =>
        Assert.Equal(IntentOptions.DifficultyChoice, Assert.Throws<InputFormatException>(() => Read((IntentOptions.DifficultyChoice, "brutal"))).Property);
}
