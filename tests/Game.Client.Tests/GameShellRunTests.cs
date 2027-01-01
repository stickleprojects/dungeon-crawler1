using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Game.Core.Balancing;
using System;
using System.Globalization;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Maps;
using Game.Core.Maps;
using Xunit;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Runs;
using Game.Client.Diagnostics.Stress;
using Game.Core.Heroes;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class GameShellRunTests(HeadlessDisplay display)
{
    const string ShotPrefix = "out/shot";
    const double ShortestMeasureSeconds = 0.001; // the summary is written on the second frame

    [Fact]
    public void Screenshot_run_saves_one_png_per_fixed_scene_tick()
    {
        using var harness = new GameShellHarness(display);
        harness.RunToEnd(ShotPrefix);
        Assert.Equal(FixedScene.ShotTicks.Length, harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)));
    }

    /// <summary>The repo's level files with a list of two made-up levels in place of the shipped one.</summary>
    static OverlayLevelFiles TwoListedLevels(string? secondMap) => new(new()
    {
        [LevelOrder.ListFileName] = "first.tmj\nsecond.tmj\n",
        ["first.tmj"] = TestMaps.FileText(),
        ["second.tmj"] = secondMap,
    });

    static OverlayLevelFiles NoLevelList() => new(new() { [LevelOrder.ListFileName] = null });

    // Breaks if a game starts anywhere but on the first level listed.
    [Theory]
    [InlineData(null)]
    [InlineData("1,tap,chest")] // an automatic run reads the list too
    public void A_run_that_names_no_map_plays_the_first_listed_level(string? playScript)
    {
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels(TestMaps.FileText()) };
        harness.Options = new GameOptions { Run = new RunOptions { PlayScript = playScript } };
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Contains($"{LevelShownReport.Tag} map=first.tmj ", harness.Output);
    }

    // Breaks if a mistake in a later level waits until somebody has won the one before.
    [Fact]
    public void A_wrong_later_entry_stops_the_launch()
    {
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels(secondMap: null) };
        var thrown = Assert.Throws<LevelListFormatException>(() => harness.RunFrames(1));
        Assert.Equal("second.tmj", thrown.MapFileName);
    }

    // Breaks if a file in the working folder can stand in for a listed level, which the check did not see.
    [Fact]
    public void A_listed_level_is_read_from_the_level_files_not_from_a_file_of_its_name()
    {
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels(TestMaps.FileText()) };
        harness.FileSystem.AddFile("first.tmj", new MockFileData("not a map"));
        harness.RunFrames(1);
    }

    // Breaks if a run that names its map depends on the list being right.
    [Fact]
    public void A_run_given_a_map_does_not_read_the_level_list()
    {
        using var harness = new GameShellHarness(display) { LevelSource = NoLevelList() };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = PlayScriptMap } };
        harness.RunFrames(1);
    }

    // Breaks if the reference pictures come to depend on the list.
    [Fact]
    public void A_screenshot_run_does_not_read_the_level_list()
    {
        using var harness = new GameShellHarness(display) { LevelSource = NoLevelList() };
        harness.Options = new GameOptions { Run = new RunOptions { ShotTicks = [FixedScene.ShotTicks[0]] } };
        harness.RunToEnd(ShotPrefix);
    }

    // Breaks if a stress run, which draws its own room, comes to depend on the list.
    [Fact]
    public void A_stress_run_does_not_read_the_level_list()
    {
        using var harness = new GameShellHarness(display) { LevelSource = NoLevelList() };
        harness.Options = new GameOptions { Stress = new StressOptions { Spec = new StressSpec(StressSpec.MaxLights, StressSpec.MaxEnemies) } };
        harness.RunFrames(1);
    }

    /// <summary>A map file that loads and has one finding: two hero starts. It reads the repo's object tileset, copied beside it.</summary>
    static string AddMapWithAFinding(GameShellHarness harness)
    {
        const string path = "maps/two-starts.tmj";
        const string map = """
            {
              "orientation": "isometric", "width": 3, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "hero_start", "x": 5, "y": 5 },
                  { "type": "hero_start", "x": 15, "y": 5 }
                ] }
              ]
            }
            """;
        harness.FileSystem.AddFile(path, new MockFileData(map));
        return path;
    }

    // Breaks if a character the game draws itself has no sheets, or a frame outside them is asked for while it swells and bursts.
    [Fact]
    public void A_run_with_an_ember_wisp_draws_it_until_it_has_burst()
    {
        const string path = "maps/one-wisp.tmj";
        const string map = """
            {
              "orientation": "isometric", "width": 5, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "hero_start", "x": 5, "y": 5 },
                  { "type": "ember_wisp", "x": 35, "y": 5 }
                ] }
              ]
            }
            """;
        using var harness = new GameShellHarness(display);
        harness.FileSystem.AddFile(path, new MockFileData(map));
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = path, ShotTicks = [10, 45, 60, 90], PlayScript = "1,tap,floor@0,0" } };

        harness.RunToEnd(ShotPrefix);

        Assert.Contains("Burst", harness.Output);
    }

    // Breaks if the shell stops checking the map it loads.
    [Fact]
    public void A_map_with_findings_is_warned_about_and_played()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = AddMapWithAFinding(harness) } };
        harness.RunFrames(1);
        Assert.Contains($"{MapCheck.WarningTag} map=", harness.Output);
    }

    // Breaks if the strict option is not handed to the check.
    [Fact]
    public void Strict_maps_stop_the_launch_on_a_map_with_findings()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = AddMapWithAFinding(harness), StrictMaps = true } };
        Assert.Throws<MapValidationException>(() => harness.RunFrames(1));
    }

    [Fact]
    public void Live_run_draws_frames()
    {
        using var harness = new GameShellHarness(display);
        harness.RunFrames(GameShellHarness.LiveFrames);
    }

    // Breaks if the running game stops releasing the atlas it made, which then lives until the device goes.
    [Fact]
    public void Disposing_the_running_game_releases_its_atlas()
    {
        using var harness = new GameShellHarness(display);
        Assert.Equal((false, true), harness.AtlasReleasedAroundDisposeAfterOneFrame());
    }

    [Fact]
    public void The_shell_asks_for_no_depth_buffer()
    {
        using var harness = new GameShellHarness(display);
        Assert.Equal(DepthFormat.None, harness.PresentationAfterOneFrame().DepthStencilFormat);
    }

    // Breaks if the shell stops reporting the frame it presented, reports every frame, or names the wrong map.
    [Fact]
    public void A_live_run_writes_one_level_shown_line_naming_the_live_map()
    {
        using var harness = new GameShellHarness(display);
        harness.RunFrames(GameShellHarness.LiveFrames);
        string line = Assert.Single(harness.Output.Split('\n'), line => line.StartsWith($"{LevelShownReport.Tag} ", StringComparison.Ordinal));
        Assert.Contains($"map={EmbeddedLevelFiles.StartMapFileName} ", line);
        Assert.All(Enum.GetValues<LoadStage>(), stage => Assert.Contains($" {LevelShownReport.StageKey(stage)}=", line));
    }

    // Breaks if a stress run names the level it loaded rather than the room it draws.
    [Theory]
    [InlineData(null)]
    [InlineData(PlayScriptMap)]
    public void A_stress_run_names_the_stress_map_in_its_level_shown_line(string? namedMap)
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = namedMap }, Stress = new StressOptions { Spec = new StressSpec(StressSpec.MaxLights, StressSpec.MaxEnemies) } };
        harness.RunFrames(1);
        Assert.Contains($"{LevelShownReport.Tag} map={Rooms.StressMap} ", harness.Output);
    }

    // Every action and target kind; the hero dies and restarts (see tools/verify/lookgame-artefacts.sh, A3). Ticks are the screenshot clock.
    const string PlayScript = "0,tap,btn:fire;2,tap,floor@3.5,5.5;10,down,floor@3.5,3.5;12,move,floor@4.5,3.5;14,UP,floor@4.5,3.5;16,tap,btn:sword;18,down,floor@6.5,5.5;20,move,floor@7.5,5.5;26,up;28,down,floor@5.5,4.5;29,cancel;30,tap,banshee;31,tap,chest;40,tap,btn:fire;50,down,banshee;60,up,banshee";
    const string PlayScriptMap = "proving-hall.tmj"; // the script's targets are on it, not on whatever the live map is
    static readonly int[] PlayShotTicks = { 0, 14, 31, 41, 60, 91 };

    [Fact]
    public void Play_script_run_saves_the_requested_shots_and_logs_the_commands()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = PlayScriptMap, PlayScript = PlayScript, ShotTicks = PlayShotTicks } };
        harness.RunToEnd(ShotPrefix);
        Assert.Equal(PlayShotTicks.Length, harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)));
        Assert.Contains("CMD", harness.Output);
    }

    [Fact]
    public void Debug_passes_save_extra_images_beside_each_shot()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Run = new RunOptions { ShotTicks = [FixedScene.ShotTicks[0]] } };
        harness.RunToEnd(ShotPrefix, debugPasses: true);
        Assert.True(harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)) > 1);
    }

    [Fact]
    public void Tune_auto_shot_saves_the_picture_and_the_overlay_and_exits()
    {
        using var harness = new GameShellHarness(display);
        const string autoShot = "out/tune.png";
        harness.Options = new GameOptions { Run = new RunOptions { TuneMode = true, TuneAutoShot = autoShot } };
        harness.RunToEnd(null);
        Assert.True(harness.FileSystem.File.Exists(autoShot));
        Assert.True(harness.FileSystem.File.Exists("out/tune-overlay.png"));
    }

    [Fact]
    public void Jitter_trace_writes_one_row_per_display_frame_and_exits()
    {
        using var harness = new GameShellHarness(display);
        const string trace = "out/jitter.csv";
        harness.FileSystem.Directory.CreateDirectory("out"); // the trace file is created in an existing directory, as on disk
        harness.Options = new GameOptions { Run = new RunOptions { JitterTrace = trace } };
        harness.RunToEnd(ShotPrefix);
        Assert.True(harness.FileSystem.File.ReadAllLines(trace).Length > 2);
    }

    [Fact]
    public void Stress_run_draws_frames_with_the_diagnostic_overlays_on()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions
        {
            Stress = new StressOptions { Spec = new StressSpec(StressSpec.MaxLights, StressSpec.MaxEnemies) },
            Diagnostics = new DiagnosticsOptions { LogCommands = true, ShowFps = true, CamLog = true },
        };
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Contains("STRESS_START", harness.Output);
    }

    [Fact]
    public void A_live_run_with_logging_on_starts_a_summary_that_counts_the_live_maps_torches_and_enemies()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Diagnostics = new DiagnosticsOptions { LogCommands = true } };
        harness.RunFrames(GameShellHarness.LiveFrames);
        var map = Level.Load(EmbeddedLevelFiles.StartMapFileName, harness.FileSystem, new EmbeddedLevelFiles());
        string start = harness.Output.Split('\n').Single(line => line.StartsWith("STRESS_START ", StringComparison.Ordinal));
        // At medium some of the placed enemies may not turn up, so the count is the world's: the start line's seed says which.
        var seed = ulong.Parse(start.Split(" seed=")[1].Split(' ')[0], CultureInfo.InvariantCulture);
        Assert.Contains($"lights={map.Torches.Count} enemies={map.Setup(seed, TestBalance.Shipped).Enemies.Count()} ", start);
        Assert.Contains($"map={EmbeddedLevelFiles.StartMapFileName} ", start);
    }

    static string RunStartLine(GameShellHarness harness) =>
        Assert.Single(harness.Output.Split('\n'), line => line.StartsWith($"{RunningGameBuilder.RunStartTag} ", StringComparison.Ordinal)).TrimEnd();

    // Breaks if a game somebody plays does not say which seed and difficulty it got, so it cannot be played again.
    [Fact]
    public void A_live_run_says_the_seed_and_difficulty_it_was_given()
    {
        using var harness = new GameShellHarness(display);
        const ulong seed = 4321;
        harness.Options = new GameOptions { Run = new RunOptions { Seed = seed, Difficulty = Difficulty.Hard } };
        harness.RunFrames(1);
        string line = RunStartLine(harness);
        Assert.Contains($" map={EmbeddedLevelFiles.StartMapFileName} ", line);
        Assert.Contains($" difficulty={Difficulty.Hard.Name()} seed={seed} ", line);
    }

    // Breaks if live games all share one seed again.
    [Fact]
    public void Two_live_runs_get_different_seeds()
    {
        string Seed()
        {
            using var harness = new GameShellHarness(display);
            harness.RunFrames(1);
            return RunStartLine(harness).Split(" seed=")[1].Split(' ')[0];
        }

        Assert.NotEqual(Seed(), Seed());
    }

    // Breaks if a run that is compared with earlier ones takes a new seed, or the difficulty edited into a balance file.
    [Fact]
    public void A_play_script_run_keeps_the_fixed_seed_and_medium_whatever_the_file_asks_for()
    {
        using var harness = new GameShellHarness(display);
        const string path = "mine.cfg", medium = "difficulty = medium";
        harness.FileSystem.File.WriteAllText(path, TestBalance.Text.Replace(medium, "difficulty = hard"));
        harness.Options = new GameOptions { Run = new RunOptions { BalanceFile = path, PlayScript = PlayScript } };
        harness.RunFrames(1);
        Assert.Contains($" difficulty={Difficulty.Medium.Name()} seed={Rooms.Seed} ", RunStartLine(harness));
    }

    /// <summary>A state unlike a new hero's in health, weapons, torch and charm, with every property written.</summary>
    const string ChangedHeroJson = """{"version":1,"hp":7,"fire_staff":true,"in_hand":"fire_staff","torch_lit":true,"weapon":"sword","body":null,"head":null,"light":"torch","charm":"instant_cast"}""";

    static string RunStartHeroJson(GameShellHarness harness) => RunStartLine(harness).Split($" {RunningGameBuilder.HeroEntryStatePrefix}")[1];

    static GameShellHarness SoloMapHarness(HeadlessDisplay display, string? heroJson)
    {
        var harness = new GameShellHarness(display) { LevelSource = new OverlayLevelFiles(new() { ["plain.tmj"] = TestMaps.FileText() }) };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = "plain.tmj", HeroStartStateJson = heroJson } };
        return harness;
    }

    // Breaks if a map played by itself stops giving the hero its weapons, or the run's line does not say what he entered with.
    [Fact]
    public void A_map_with_no_named_hero_gives_its_weapons_and_the_run_line_records_them()
    {
        using var harness = SoloMapHarness(display, heroJson: null);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        var entered = game.Running.World.HeroState();
        Assert.True(entered.HasFireStaff);
        Assert.Equal(HeroStateJson.Format(entered), RunStartHeroJson(harness));
    }

    // Breaks if the hero= of a log line, given back at launch, does not start the hero as the line says.
    [Fact]
    public void A_named_hero_state_starts_the_hero_and_is_recorded_as_it_was_named()
    {
        using var harness = SoloMapHarness(display, ChangedHeroJson);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        Assert.Equal(HeroStateJson.Parse(ChangedHeroJson, TestBalance.Shipped), game.Running.World.HeroState());
        Assert.Equal(ChangedHeroJson, RunStartHeroJson(harness));
    }

    // Breaks if what a named state leaves out is taken from the map and not from the new hero.
    [Fact]
    public void What_a_named_hero_state_leaves_out_is_the_new_heros_not_the_maps()
    {
        using var harness = SoloMapHarness(display, """{"version":1,"hp":3}""");
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        Assert.False(game.Running.World.HeroState().HasFireStaff);
    }

    // Breaks if starting the level over forgets the state he entered it with.
    [Fact]
    public void A_restart_gives_the_named_hero_state_again()
    {
        using var harness = SoloMapHarness(display, ChangedHeroJson);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        var first = game.Running.World;
        game.Running.RestartLevel();
        for (int frame = 0; frame < GameShellLevelEndTests.LevelChangeFrameCount; frame++) game.RunOneFrame();
        Assert.NotSame(first, game.Running.World);
        Assert.Equal(HeroStateJson.Parse(ChangedHeroJson, TestBalance.Shipped), game.Running.World.HeroState());
    }

    // Breaks if a bad hero state is dropped or cut down, or the error does not say which value is wrong.
    [Theory]
    [InlineData("""{"version":1,"colour":"red"}""", "colour")]
    [InlineData("""{"hp":3}""", "version")]
    [InlineData("""{"version":1,"hp":9999}""", "hp")]
    [InlineData("nonsense", "nonsense")]
    public void A_bad_hero_state_stops_the_launch_naming_the_wrong_value(string heroJson, string property)
    {
        using var harness = SoloMapHarness(display, heroJson);
        // At the launch: no frame has run, so no level has been built.
        Assert.Equal(property, Assert.Throws<InvalidHeroStateException>(() => harness.NewGame(shotPrefix: null)).Property);
    }

    // Breaks if the file named at launch is not the one played, or a result does not say so.
    [Fact]
    public void A_run_given_a_balance_file_plays_it_and_records_its_hash()
    {
        using var harness = new GameShellHarness(display);
        const string path = "mine.cfg", hp = "hero.hp = ";
        int heroHp = TestBalance.Shipped.Hero.Hp + 1;
        string text = TestBalance.Text.Replace(hp + TestBalance.Shipped.Hero.Hp, hp + heroHp);
        harness.FileSystem.File.WriteAllText(path, text);
        harness.Options = new GameOptions { Run = new RunOptions { BalanceFile = path }, Diagnostics = new DiagnosticsOptions { LogCommands = true } };

        harness.RunFrames(GameShellHarness.LiveFrames);

        Assert.Contains(StressInfo.BalanceKey(Balance.Parse(text).Hash), harness.Output);
    }

    [Fact]
    public void A_stress_summary_carries_a_time_for_every_part_of_draw_and_the_draw_counts()
    {
        using var harness = new GameShellHarness(display);
        var spec = new StressSpec(StressSpec.MaxLights, StressSpec.MaxEnemies);
        harness.Options = new GameOptions { Stress = new StressOptions { Spec = spec, WarmupSeconds = 0, MeasuredSeconds = ShortestMeasureSeconds } };
        harness.RunFrames(GameShellHarness.LiveFrames);
        var values = harness.Output.Split('\n').Single(line => line.StartsWith("STRESS_SUMMARY ", StringComparison.Ordinal))
            .Split(' ').Where(pair => pair.Contains('=')).Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => pair[1]);
        string[] measured = { "colourMs", "normalMs", "heightMs", "lightMs", "glowsMs", "presentMs", "hudMs", "drawCalls", "sprites", "textures", "targets", "clears" };
        Assert.All(measured, key => Assert.True(double.Parse(values[key], CultureInfo.InvariantCulture) > 0, $"{key}={values[key]}"));
    }
}
