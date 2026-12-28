using System;
using System.Linq;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Menu;
using Game.Core.Balancing;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tests.Support;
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
        game.StartMenu!.Move(1);
        game.StartMenu.Confirm();
        Run(game, Frames);
        Assert.Contains($" difficulty={Difficulty.Hard.Name()} seed=", Assert.Single(Lines(harness, RunningGameBuilder.RunStartTag)));
        Assert.Single(Lines(harness, LevelShownReport.Tag));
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
}
