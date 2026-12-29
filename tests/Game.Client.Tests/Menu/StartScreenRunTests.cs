using System;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Menu;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Menu;

/// <summary>The start screen as <see cref="GameShell"/> runs it.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class StartScreenRunTests(HeadlessDisplay display)
{
    const int Frames = 5;

    static string[] Lines(GameShellHarness harness, string tag) =>
        harness.Output.Split('\n').Where(line => line.StartsWith($"{tag} ", StringComparison.Ordinal)).Select(line => line.TrimEnd()).ToArray();

    static void Run(GameShell game, int frames)
    {
        for (int frame = 0; frame < frames; frame++) game.RunOneFrame();
    }

    static void StartGame(GameShell game, int levelPlaces)
    {
        Run(game, 1);
        game.StartMenu!.MoveLevel(levelPlaces);
        game.StartMenu.Confirm();
        Run(game, Frames);
    }

    /// <summary>The repo's level files with a list of two made-up levels in place of the shipped one.</summary>
    static OverlayLevelFiles TwoListedLevels() => new(new()
    {
        [LevelOrder.ListFileName] = "first.tmj\nsecond.tmj\n",
        ["first.tmj"] = TestMaps.FileText(),
        ["second.tmj"] = TestMaps.FileText(),
    });

    // Breaks if a game is started before the player answers, or the line a script waits for is missing, repeated or renamed.
    [Fact]
    public void A_live_run_waits_at_the_start_screen_with_the_files_difficulty_highlighted()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, Frames);
        Assert.StartsWith($"{StartScreen.Tag} selected={Difficulty.Medium.Name()} easy=", Assert.Single(Lines(harness, StartScreen.Tag)));
        Assert.Empty(Lines(harness, RunningGameBuilder.RunStartTag));
        Assert.Empty(Lines(harness, LevelShownReport.Tag));
    }

    // Breaks if the game is not built at the chosen difficulty once the screen is answered, or its load is not reported.
    [Fact]
    public void Choosing_starts_a_game_at_that_difficulty()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, 1);
        game.StartMenu!.MoveDifficulty(1);
        game.StartMenu.Confirm();
        Run(game, Frames);
        Assert.Contains($" difficulty={Difficulty.Hard.Name()} seed=", Assert.Single(Lines(harness, RunningGameBuilder.RunStartTag)));
        Assert.Single(Lines(harness, LevelShownReport.Tag));
    }

    // Breaks if another level than the chosen one is loaded, reported or named in the run's line.
    [Fact]
    public void Choosing_a_level_starts_that_level()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        var second = game.StartMenu!.Levels[1];
        Run(game, 1);
        game.StartMenu.MoveLevel(1);
        game.StartMenu.Confirm();
        Run(game, Frames);
        Assert.Contains($" map={second.MapFileName} ", Assert.Single(Lines(harness, RunningGameBuilder.RunStartTag)));
        Assert.Contains($" map={second.MapFileName} ", Assert.Single(Lines(harness, LevelShownReport.Tag)));
    }

    // Breaks if a game from the start screen records another hero than the one it started, so its line cannot play it again.
    [Theory]
    [InlineData(null)]
    [InlineData("""{"version":1,"hp":3}""")]
    public void A_game_from_the_start_screen_records_the_hero_it_started(string? heroJson)
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        harness.Options = new GameOptions { Run = new RunOptions { HeroStartStateJson = heroJson } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 1);
        var entered = game.Running.World.HeroState();
        var expected = heroJson == null ? HeroState.NewHero(TestBalance.Shipped) : HeroStateJson.Parse(heroJson, TestBalance.Shipped);
        Assert.Equal(expected, entered); // the launch's hero wins over the new hero of a picked level
        Assert.EndsWith(RunningGameBuilder.HeroEntryStatePrefix + HeroStateJson.Format(entered), Assert.Single(Lines(harness, RunningGameBuilder.RunStartTag)));
    }

    // Breaks if a script cannot find a level's button to tap, or the highlighted level is not said.
    [Fact]
    public void The_screen_line_says_where_each_level_button_is()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, Frames);
        var levels = game.StartMenu!.Levels;
        string line = Assert.Single(Lines(harness, StartScreen.Tag));
        Assert.Contains($" selectedLevel={levels[0].MapFileName} ", line);
        Assert.All(levels, level => Assert.Matches($" level:{Regex.Escape(level.MapFileName)}=\\d+,\\d+( |$)", line));
    }

    // Breaks if a run that names its map offers levels it did not load.
    [Fact]
    public void A_run_given_a_map_offers_no_levels()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = Rooms.ScreenshotMap } };
        using var game = harness.NewGame(shotPrefix: null);
        Assert.Empty(game.StartMenu!.Levels);
    }

    public static TheoryData<RunOptions> NamedRuns => new()
    {
        new RunOptions { Difficulty = Difficulty.Easy },
        new RunOptions { Seed = 3 },
        new RunOptions { PlayScript = "0,tap,btn:fire" },
        new RunOptions { TuneMode = true },
    };

    // Breaks if an automated or named run stops at a screen nobody is there to answer.
    [Theory]
    [MemberData(nameof(NamedRuns))]
    public void A_run_that_names_itself_or_nobody_plays_has_no_start_screen(RunOptions run)
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        harness.Options = new GameOptions { Run = run };
        using var game = harness.NewGame(shotPrefix: null);
        Assert.Null(game.StartMenu);
    }

    [Fact]
    public void A_screenshot_run_has_no_start_screen()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        using var game = harness.NewGame("out/shot");
        Assert.Null(game.StartMenu);
    }

    [Fact]
    public void A_stress_run_has_no_start_screen()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        harness.Options = new GameOptions { Stress = new StressOptions { Spec = new StressSpec(1, 0) } };
        using var game = harness.NewGame(shotPrefix: null);
        Assert.Null(game.StartMenu);
    }

    // Breaks if a level played from its button, highlighted from the start or moved to, gives the hero anything but a new hero's state.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_level_picked_on_the_start_screen_starts_with_a_new_heros_state(int levelPlaces)
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces);
        var world = game.Running.World;
        Assert.Equal(HeroState.NewHero(world.Balance), world.HeroState());
    }

    // Breaks if restarting a picked level gives the hero what the map gives him.
    [Fact]
    public void A_picked_level_restarts_with_a_new_heros_state()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 1);
        var before = game.Running.World;
        game.Running.RestartLevel();
        var world = game.Running.World;
        Assert.NotSame(before, world);
        Assert.Equal(HeroState.NewHero(world.Balance), world.HeroState());
    }

    // Breaks if a level loaded in place of a picked one, the same or another, gives the hero what the map gives him.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_level_loaded_after_a_picked_one_starts_with_a_new_heros_state(int levelIndex)
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        var before = game.Running.World;
        game.RequestLevelLoad(levelIndex);
        Run(game, Frames);
        var world = game.Running.World;
        Assert.NotSame(before, world);
        Assert.Equal(HeroState.NewHero(world.Balance), world.HeroState());
    }

    // Breaks if a start screen that offers no levels takes the map's fire staff away.
    [Fact]
    public void A_level_named_at_launch_keeps_the_maps_fire_staff()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = Rooms.ScreenshotMap } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        Assert.True(game.Running.World.HeroControl.HasFireStaff);
    }

    // Breaks if a run that skips the start screen, so that nobody picked a level, loses the map's fire staff.
    [Theory]
    [MemberData(nameof(NamedRuns))]
    public void A_run_with_no_start_screen_keeps_the_maps_fire_staff(RunOptions run)
    {
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels() };
        harness.Options = new GameOptions { Run = run };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, 1);
        Assert.True(game.Running.World.HeroControl.HasFireStaff);
    }
}
