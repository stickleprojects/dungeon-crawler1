using System;
using Game.Client.Audio;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Saves;
using Game.Client.Tests.Audio;
using Game.Client.Tests.Support;
using Game.Core.Heroes;
using Game.Core.Maps;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace Game.Client.Tests;

/// <summary>The real game changing level during a run: what is released, what is kept and which level comes up.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class GameShellLevelReloadTests(HeadlessDisplay display)
{
    const int LevelChangeWaitFrames = 8;

    // The first level has what the second has not: a monster drawn by the game (the wisp) and one with loaded sheets (the banshee).
    static OverlayLevelFiles MakeLevelFiles()
    {
        string withWisp = $$"""
            {
              "orientation": "isometric", "width": 5, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "{{MapObjectTypes.HeroStart}}", "x": 5, "y": 5 },
                  { "type": "ember_wisp", "x": 45, "y": 5 },
                  { "type": "{{MapObjectTypes.Banshee}}", "x": 35, "y": 5 },
                  { "type": "{{MapObjectTypes.Chest}}", "x": 25, "y": 5, "properties": [ { "name": "{{TiledMap.GoalProperty}}", "type": "bool", "value": true } ] }
                ] }
              ]
            }
            """;
        return new(new() { [LevelOrder.ListFileName] = "wisp.tmj\nplain.tmj\n", ["wisp.tmj"] = withWisp, ["plain.tmj"] = TestMaps.FileText() });
    }

    static void RunFrames(GameShell game, int frames)
    {
        for (int frame = 0; frame < frames; frame++) game.RunOneFrame();
    }

    // Breaks if anything a level holds on the graphics device outlives it: the memory would grow with every level.
    [Fact]
    public void Textures_and_shaders_do_not_pile_up_over_level_changes()
    {
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        var ledger = new GraphicsResourceLedger();
        RunFrames(game, 1);
        ledger.RecordLiveResources(game.GraphicsDevice);
        int afterFirstLoad = ledger.UndisposedCount;

        foreach (int levelIndex in new[] { 1, 0, 0, 1, 0 })
        {
            game.RequestLevelLoad(levelIndex);
            RunFrames(game, LevelChangeWaitFrames);
            ledger.RecordLiveResources(game.GraphicsDevice);
        }

        Assert.Equal(afterFirstLoad, ledger.UndisposedCount);
    }

    // Breaks if a death retry reads the sheets again, or if another level keeps the ones of the level before.
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void The_sheets_are_unloaded_only_for_a_different_level(int levelIndex, bool isUnloaded)
    {
        const string floorSheet = "sprites/floor_block_colour"; // every level has a floor
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);
        var loaded = game.Content.Load<Texture2D>(floorSheet);

        game.RequestLevelLoad(levelIndex);
        RunFrames(game, LevelChangeWaitFrames);

        Assert.Equal((isUnloaded, !isUnloaded), (loaded.IsDisposed, ReferenceEquals(loaded, game.Content.Load<Texture2D>(floorSheet))));
    }

    // Breaks if sheets kept for a reload stay loaded when another level is asked for after the old one has gone.
    [Fact]
    public void A_different_level_asked_for_during_a_reload_leaves_nothing_of_the_old_one()
    {
        const int framesUntilTornDown = 2;
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        var ledger = new GraphicsResourceLedger();
        RunFrames(game, 1);
        game.RequestLevelLoad(1);
        RunFrames(game, LevelChangeWaitFrames);
        ledger.RecordLiveResources(game.GraphicsDevice);
        int secondLevelAlone = ledger.UndisposedCount;
        game.RequestLevelLoad(0);
        RunFrames(game, LevelChangeWaitFrames);

        game.RequestLevelLoad(0);
        RunFrames(game, framesUntilTornDown);
        Assert.Throws<InvalidOperationException>(() => game.Running); // the premise: the old level has gone
        ledger.RecordLiveResources(game.GraphicsDevice);
        game.RequestLevelLoad(1);
        RunFrames(game, LevelChangeWaitFrames);
        ledger.RecordLiveResources(game.GraphicsDevice);

        Assert.Equal(secondLevelAlone, ledger.UndisposedCount);
    }

    // Breaks if the level asked for is not the one that comes up, or comes up without saying so.
    [Fact]
    public void The_requested_level_is_loaded_and_reported()
    {
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);

        game.RequestLevelLoad(1);
        RunFrames(game, LevelChangeWaitFrames);

        Assert.Contains($"{RunningGameBuilder.RunStartTag} map=plain.tmj ", harness.Output);
        Assert.Contains($"{LevelShownReport.Tag} map=plain.tmj ", harness.Output);
    }

    // Breaks if a level loaded after the first does not record what the hero entered it with.
    [Fact]
    public void Every_level_loaded_records_the_hero_entering_it()
    {
        const string heroJson = """{"version":1,"hp":3}""";
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        harness.Options = new GameOptions { Run = new RunOptions { HeroStartStateJson = heroJson } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);

        game.RequestLevelLoad(1);
        RunFrames(game, LevelChangeWaitFrames);

        string recorded = RunningGameBuilder.HeroEntryStatePrefix + HeroStateJson.Format(game.Running.World.HeroState());
        var lines = harness.Output.Split('\n').Where(line => line.StartsWith($"{RunningGameBuilder.RunStartTag} ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, lines.Length);
        Assert.All(lines, line => Assert.EndsWith(recorded, line.TrimEnd()));
    }

    // Breaks if the level is torn down under the update that asked for it, or if asking for the running level does nothing.
    [Fact]
    public void The_running_level_is_replaced_between_frames_not_at_the_request()
    {
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);
        var first = game.Running;

        game.RequestLevelLoad(0);
        var atTheRequest = game.Running;
        RunFrames(game, LevelChangeWaitFrames);

        Assert.Same(first, atTheRequest);
        Assert.NotSame(first, game.Running);
    }

    // Breaks if every level loads the sounds again.
    [Fact]
    public void The_sounds_are_loaded_once_for_all_levels()
    {
        int opened = 0;
        var devices = new PlayerDevices(() =>
        {
            opened++;
            return new RecordingSoundOutput();
        }, new MemoryAudioSettingsStore(), new MemorySaveSlotTextStore());
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles(), Devices = devices };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);

        game.RequestLevelLoad(1);
        RunFrames(game, LevelChangeWaitFrames);

        Assert.Equal(1, opened);
    }

    // Breaks if a place outside the list is accepted, to fail later or load the wrong level.
    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void A_level_outside_the_list_is_rejected_by_its_index(int levelIndex)
    {
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);

        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => game.RequestLevelLoad(levelIndex));

        Assert.Equal((nameof(levelIndex), (object)levelIndex), (thrown.ParamName, thrown.ActualValue));
    }

    // Breaks if a request made while the start screen is up is silently replaced by the screen's choice.
    [Fact]
    public void A_level_cannot_be_requested_while_the_start_screen_is_up()
    {
        using var harness = new GameShellHarness(display) { LevelSource = MakeLevelFiles(), LeaveStartScreenUp = true };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        RunFrames(game, 1);

        Assert.Throws<InvalidOperationException>(() => game.RequestLevelLoad(0));
    }
}
