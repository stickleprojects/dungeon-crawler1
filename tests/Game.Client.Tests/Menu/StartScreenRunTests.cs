using System;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Client.Audio;
using Game.Client.Diagnostics;
using Game.Client.Saves;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Menu;
using Game.Core.Balancing;
using Game.Core;
using Game.Core.Heroes;
using Game.Core.Saves;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Menu;

/// <summary>The start screen as <see cref="GameShell"/> runs it.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class StartScreenRunTests(HeadlessDisplay display)
{
    internal const int Frames = 5;
    const int MaxFramesToWin = 600;

    internal static string[] Lines(GameShellHarness harness, string tag) =>
        harness.Output.Split('\n').Where(line => line.StartsWith($"{tag} ", StringComparison.Ordinal)).Select(line => line.TrimEnd()).ToArray();

    internal static void Run(GameShell game, int frames)
    {
        for (int frame = 0; frame < frames; frame++) game.RunOneFrame();
    }

    internal static void StartGame(GameShell game, int levelPlaces)
    {
        Run(game, 1);
        var menu = game.StartMenu!;
        if (menu.ButtonRows[0][0] is SaveSlotButton first)
        {
            menu.ClickButton(first);
            menu.ClickButton(new NewGameButton());
        }
        menu.Confirm(); // the highlighted difficulty
        if (menu.Chosen == null) menu.ClickButton(new LevelButton(levelPlaces));
        Run(game, Frames);
    }

    /// <summary>Saved games handed to the run as a person's own, without any sound.</summary>
    internal static PlayerDevices DevicesWith(ISaveSlotTextStore store) => new(() => new SilentSoundOutput(), new MemoryAudioSettingsStore(), store);

    internal static MemorySaveSlotTextStore StoreWithASave(SaveSlot save)
    {
        var store = new MemorySaveSlotTextStore();
        store.WriteSlotText(1, SaveSlotJson.Format(save));
        return store;
    }

    /// <summary>Has the hero open the chest beside him, which wins the level, and runs until it is won.</summary>
    internal static void Win(GameShell game)
    {
        var world = game.Running.World;
        var chest = world.Entities.First(entity => entity.LooksLikeClosedChest);
        Assert.True(world.Submit(new OpenChest(chest.Id)).Accepted);
        for (int frame = 0; world.Outcome != WorldOutcome.LevelCleared; frame++)
        {
            Assert.True(frame < MaxFramesToWin, "the level was not won");
            game.RunOneFrame();
        }
    }

    /// <summary>The repo's level files with a list of two made-up levels in place of the shipped one.</summary>
    internal static OverlayLevelFiles TwoListedLevels() => new(new()
    {
        [LevelOrder.ListFileName] = "first.tmj\nsecond.tmj\n",
        ["first.tmj"] = TestMaps.FileText(),
        ["second.tmj"] = TestMaps.FileText(),
    });

    // Breaks if a game is started before the player answers, a slot is highlighted for him, or the line a script waits for is missing,
    // repeated or renamed.
    [Fact]
    public void A_live_run_waits_at_the_start_screen_on_the_slots_with_none_highlighted()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, Frames);
        Assert.Matches($"^{StartScreen.Tag} selected=none slot1=\\d+,\\d+ slot2=\\d+,\\d+ slot3=\\d+,\\d+$", Assert.Single(Lines(harness, StartScreen.Tag)));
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
        var menu = game.StartMenu!;
        menu.ClickButton(new SaveSlotButton(1));
        menu.ClickButton(new NewGameButton());
        menu.ClickButton(new DifficultyButton(Difficulty.Hard));
        menu.ClickButton(new LevelButton(0));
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
        StartGame(game, levelPlaces: 1);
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

    // Breaks if a script cannot find a button to tap: each screen with other buttons must say where they are.
    [Fact]
    public void Each_screen_says_where_its_buttons_are()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels() };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        Run(game, Frames);
        var menu = game.StartMenu!;
        menu.ClickButton(new SaveSlotButton(1));
        Run(game, Frames);
        menu.ClickButton(new NewGameButton());
        Run(game, Frames);
        menu.Confirm();
        Run(game, Frames);
        var lines = Lines(harness, StartScreen.Tag);
        Assert.Equal(4, lines.Length);
        Assert.Matches(" new=\\d+,\\d+$", lines[1]);
        Assert.Matches($" {Difficulty.Easy.Name()}=\\d+,\\d+ ", lines[2]);
        Assert.All(menu.Levels, level => Assert.Matches($" level:{Regex.Escape(level.MapFileName)}=\\d+,\\d+( |$)", lines[3]));
    }

    // Breaks if a run that names its map offers levels it did not load.
    [Fact]
    public void A_run_given_a_map_offers_no_levels()
    {
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = Rooms.ScreenshotMap } };
        using var game = harness.NewGame(shotPrefix: null);
        Assert.Empty(game.StartMenu!.Levels);
        Assert.IsType<DifficultyButton>(game.StartMenu.ButtonRows[0][0]); // no slots: nothing is saved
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
        Run(game, GameShellLevelEndTests.LevelChangeFrameCount);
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

    // Breaks if "CONTINUE" loads another level, hero, difficulty or seed than the slot kept.
    [Fact]
    public void Continue_plays_the_slots_last_level_with_what_it_saved()
    {
        var save = SampleSaves.SampleSaveSlot("second.tmj");
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels(), Devices = DevicesWith(StoreWithASave(save)) };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.Confirm();
        Run(game, Frames);
        Assert.Equal(SampleSaves.Veteran, game.Running.World.HeroState());
        var line = Assert.Single(Lines(harness, RunningGameBuilder.RunStartTag));
        Assert.Contains(" map=second.tmj ", line);
        Assert.Contains($" difficulty={save.Difficulty.Name()} seed={save.Seed} ", line);
    }

    // Breaks if a picked level does not start with its saved state, or one with none gets another level's or the map's.
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void A_level_picked_on_a_saved_slot_starts_with_its_state_or_a_new_heros(int levelIndex, bool hasState)
    {
        var store = StoreWithASave(SampleSaves.SampleSaveSlot("second.tmj"));
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels(), Devices = DevicesWith(store) };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.StartMenu!.ClickButton(new SaveSlotButton(1));
        game.StartMenu.ClickButton(new LevelButton(levelIndex));
        Run(game, Frames);
        var world = game.Running.World;
        Assert.Equal(hasState ? SampleSaves.Veteran : HeroState.NewHero(world.Balance), world.HeroState());
    }

    // Breaks if a win is not saved at the moment it happens, with no tap, or is saved for another level.
    [Fact]
    public void Winning_saves_the_next_level_at_once()
    {
        var store = new MemorySaveSlotTextStore();
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels(), Devices = DevicesWith(store) };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        Assert.Null(store.ReadSlotText(1)); // only a win writes a save
        Win(game);
        var save = SaveSlotJson.Parse(store.ReadSlotText(1)!, TestBalance.Shipped);
        Assert.Equal(("second.tmj", harness.SaveClock.GetLocalNow()), (save.LastLevelMapFile, save.SavedAt));
        Assert.Equal(game.Running.World.HeroState(), save.HeroStatesByLevel["second.tmj"]);
    }

    // Breaks if a run that names its map or its hero reads or writes the player's saves.
    [Theory]
    [InlineData("first.tmj", null)]
    [InlineData(null, """{"version":1,"hp":3}""")]
    public void A_run_that_names_its_map_or_hero_leaves_the_saves_alone(string? map, string? heroJson)
    {
        var store = new MemorySaveSlotTextStore();
        using var harness = new GameShellHarness(display) { LeaveStartScreenUp = true, LevelSource = TwoListedLevels(), Devices = DevicesWith(store) };
        harness.Options = new GameOptions { Run = new RunOptions { MapFile = map, HeroStartStateJson = heroJson } };
        using var game = harness.NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        StartGame(game, levelPlaces: 0);
        Win(game);
        Assert.All(Enumerable.Range(1, ISaveSlotTextStore.SlotCount), slot => Assert.Null(store.ReadSlotText(slot)));
    }
}
