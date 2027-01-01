using System.Linq;
using System.Threading;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core;
using Game.Core.Heroes;
using Game.Core.Maps;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Client.Tests.Menu.StartScreenRunTests;

namespace Game.Client.Tests;

/// <summary>What follows the end of a level in the real game: the next level, the start screen, or the same level again.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class GameShellLevelEndTests(HeadlessDisplay display)
{
    /// <summary>More frames than a level change takes (a drawn frame before the old level goes, two before the new one comes).</summary>
    internal const int LevelChangeFrameCount = 8;

    const int MaxFramesToEnd = 1200;

    /// <summary>Taps once the second after the level's end has passed in which a tap does nothing.</summary>
    static void WaitThenTapAfterLevelEnd(GameShell game)
    {
        var world = game.Running.World;
        int tapTick = world.TickCount + GameConfig.TickRate;
        for (int frame = 0; world.TickCount < tapTick; frame++)
        {
            Assert.True(frame < MaxFramesToEnd, "the world stopped ticking after the level ended");
            game.RunOneFrame();
        }
        game.Running.ForwardPointerEvent(PointerPhase.Down, 1, 1);
    }

    static void LightTorchAndWin(GameShell game)
    {
        Assert.True(game.Running.World.Submit(new ToggleTorch()).Accepted);
        Win(game);
    }

    static OverlayLevelFiles BuildLevelFilesWithMonsterBesideHero()
    {
        string map = $$"""
            {
              "orientation": "isometric", "width": 3, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "{{MapObjectTypes.HeroStart}}", "x": 5, "y": 5 },
                  { "type": "{{MapObjectTypes.Banshee}}", "x": 15, "y": 5 },
                  { "type": "{{MapObjectTypes.Chest}}", "x": 25, "y": 5, "properties": [ { "name": "{{TiledMap.GoalProperty}}", "type": "bool", "value": true } ] }
                ] }
              ]
            }
            """;
        return new(new() { [LevelOrder.ListFileName] = "fight.tmj\n", ["fight.tmj"] = map });
    }

    GameShellHarness Harness(ISaveSlotTextStore store, OverlayLevelFiles? levels = null) =>
        new(display) { LeaveStartScreenUp = true, LevelSource = levels ?? TwoListedLevels(), Devices = DevicesWith(store) };

    // Breaks if the tap does not move on, or the hero does not arrive with what he won with.
    [Fact]
    public void The_tap_after_a_win_loads_the_next_level_with_the_hero_as_he_won()
    {
        using var harness = Harness(new MemorySaveSlotTextStore());
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        LightTorchAndWin(game);
        var won = game.Running.World.HeroState();

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.Contains(" map=second.tmj ", Lines(harness, RunningGameBuilder.RunStartTag).Last());
        Assert.Equal(won, game.Running.World.HeroState());
    }

    // Breaks if the level is torn down inside the update that received the tap.
    [Fact]
    public void The_tap_does_not_change_the_level_until_a_later_update()
    {
        using var harness = Harness(new MemorySaveSlotTextStore());
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        Win(game);
        var running = game.Running;

        WaitThenTapAfterLevelEnd(game);

        Assert.Same(running, game.Running);
    }

    // Breaks if the last level leads anywhere but the start screen, or its win writes a save that "CONTINUE" would follow.
    [Fact]
    public void The_tap_after_the_last_level_returns_to_the_start_screen_and_saves_nothing_new()
    {
        var store = StoreWithASave(SampleSaves.SampleSaveSlot("second.tmj"));
        string saved = store.ReadSlotText(1)!;
        using var harness = Harness(store);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.Confirm(); // "CONTINUE", which reaches the last level
        Run(game, Frames);
        var firstMenu = game.StartMenu;
        Win(game);

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.Throws<System.InvalidOperationException>(() => game.Running);
        Assert.NotSame(firstMenu, game.StartMenu);
        Assert.Null(game.StartMenu.Chosen);
        Assert.Equal(saved, store.ReadSlotText(1));
    }

    // Breaks if the start screen come back to cannot start a game.
    [Fact]
    public void A_game_can_be_continued_from_the_start_screen_come_back_to()
    {
        var store = StoreWithASave(SampleSaves.SampleSaveSlot("second.tmj"));
        using var harness = Harness(store);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.Confirm();
        Run(game, Frames);
        Win(game);
        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.Confirm();
        Run(game, LevelChangeFrameCount);

        Assert.Contains(" map=second.tmj ", Lines(harness, RunningGameBuilder.RunStartTag).Last());
        Assert.Equal(SampleSaves.Veteran, game.Running.World.HeroState());
    }

    // Breaks if starting a later level over keeps what happened in it instead of what he entered with.
    [Fact]
    public void Starting_the_next_level_over_gives_back_the_hero_who_entered_it()
    {
        using var harness = Harness(new MemorySaveSlotTextStore());
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        LightTorchAndWin(game);
        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);
        var entered = game.Running.World.HeroState();
        var first = game.Running.World;
        Assert.True(first.Submit(new ToggleTorch()).Accepted);
        Run(game, Frames);

        game.Running.RestartLevel();
        Run(game, LevelChangeFrameCount);

        Assert.NotSame(first, game.Running.World);
        Assert.Equal(entered, game.Running.World.HeroState());
    }

    // Breaks if the tap after dying does not load the level again with the state saved for it.
    [Fact]
    public void The_tap_after_dying_loads_the_level_again_with_the_state_saved_for_it()
    {
        var weak = HeroStateJson.Parse("""{"version":1,"hp":1}""", TestBalance.Shipped);
        var save = new SaveSlot("fight.tmj", "FIGHT", Game.Core.Balancing.Difficulty.Hard, loopCount: 0, seed: 1, SampleSaves.Date,
            new System.Collections.Generic.Dictionary<string, HeroState> { ["fight.tmj"] = weak });
        using var harness = Harness(StoreWithASave(save), BuildLevelFilesWithMonsterBesideHero());
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.Confirm();
        Run(game, Frames);
        var died = game.Running.World;
        for (int frame = 0; died.Outcome != WorldOutcome.HeroDead; frame++)
        {
            Assert.True(frame < MaxFramesToEnd, "the hero did not die");
            game.RunOneFrame();
        }

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.NotSame(died, game.Running.World);
        Assert.Equal(weak, game.Running.World.HeroState());
    }

    // Breaks if the shipped developer's file is not read, so that winning a level again replaces the state whatever it says.
    [Fact]
    public void A_developer_file_that_says_keep_starts_the_next_level_with_the_older_state()
    {
        var levels = new OverlayLevelFiles(new()
        {
            [LevelOrder.ListFileName] = "first.tmj\nsecond.tmj\n",
            ["first.tmj"] = TestMaps.FileText(),
            ["second.tmj"] = TestMaps.FileText(),
            [DeveloperConfig.ShippedName] = $"{DeveloperConfig.ReplayOverwritesNextLevelStateKey} = false",
        });
        using var harness = Harness(StoreWithASave(SampleSaves.SampleSaveSlot("second.tmj")), levels);
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.ClickButton(new LevelButton(0));
        Run(game, Frames);
        Win(game);

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.Equal(SampleSaves.Veteran, game.Running.World.HeroState());
    }

    // Breaks if a run that saves nothing stays on its level after a win, or drops what the hero won with.
    [Fact]
    public void A_run_that_saves_nothing_still_goes_to_the_next_level_with_the_hero()
    {
        var store = new MemorySaveSlotTextStore();
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels(), Devices = DevicesWith(store) };
        harness.Options = new GameOptions { Run = new RunOptions { Seed = 3 } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, Frames);
        LightTorchAndWin(game);
        var won = game.Running.World.HeroState();

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.Contains(" map=second.tmj ", Lines(harness, RunningGameBuilder.RunStartTag).Last());
        Assert.Equal(won, game.Running.World.HeroState());
        Assert.Null(store.ReadSlotText(1));
    }

    // Breaks if a map named at launch leads on to a level of the list.
    [Fact]
    public void The_tap_after_winning_a_named_map_loads_that_map_again()
    {
        using var harness = new GameShellHarness(display) { LevelSource = TwoListedLevels() };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = "second.tmj" } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, 1);
        game.StartMenu!.Confirm();
        Run(game, Frames);
        var won = game.Running.World;
        Win(game);

        WaitThenTapAfterLevelEnd(game);
        Run(game, LevelChangeFrameCount);

        Assert.NotSame(won, game.Running.World);
        Assert.Equal(2, Lines(harness, RunningGameBuilder.RunStartTag).Count(line => line.Contains(" map=second.tmj ")));
    }
}
