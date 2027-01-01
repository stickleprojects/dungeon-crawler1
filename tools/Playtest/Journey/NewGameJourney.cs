using System;
using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using Game.Client.Menu;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Screenplay;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>How a journey went.</summary>
/// <param name="FailedStepName">Null when it passed, as is <paramref name="Reason"/>.</param>
/// <param name="FirstLevelTicks">The ticks the first level took; 0 when it was never played.</param>
/// <param name="FinalStateHash">The state at the end; 0 when no level began.</param>
/// <param name="UnintendedTouches">The gestures that did something other than the bot meant. They do not fail the journey.</param>
public sealed record JourneyResult(string? FailedStepName, string? Reason, IReadOnlyList<FrameInput> FrameInputs, int FirstLevelTicks, ulong FinalStateHash,
    IReadOnlyList<string> UnintendedTouches)
{
    public bool Succeeded => FailedStepName == null;
}

/// <summary>
/// Start screen, slot 1, NEW GAME, easy, level 1; the bot wins it; LEVEL CLEARED, a tap, and the next level loads with the hero's state
/// carried. Everything is done by touch. It serves one run of one game.
/// </summary>
public sealed class NewGameJourney(IPlayableGame running, BotSettings settings, int maxTicksToWinLevel = NewGameJourney.MaxTicksToWinLevel)
{
    public const string PickSaveSlotOne = "pick save slot 1";
    public const string WinFirstLevel = "win level 1";

    /// <summary>The game time the bot has for the level, as long as the balance check gives it.</summary>
    public const int MaxTicksToWinLevel = BotGame.TickLimit;
    /// <summary>Frames for the screen to show what a tap asked for, or a level to load: a few are needed, so this only stops a hung run.</summary>
    const int MaxWaitFrames = 60;
    const int SaveSlotNumber = 1;
    const int FirstLevelIndex = 0;

    readonly DesktopGame _game = new(running);
    readonly Actor _actor = new();
    PlayLevelWithBot? _firstLevelTask;
    int _firstLevelTicks;

    public JourneyResult PlayAndReport()
    {
        _actor.Can(_game);
        string? failedStepName = null, reason = null;
        try
        {
            RunAllSteps();
        }
        catch (JourneyStepFailedException failed)
        {
            (failedStepName, reason) = (failed.StepName, failed.Reason);
        }
        return new JourneyResult(failedStepName, reason, _game.FrameInputs, _firstLevelTicks, _game.View.LevelsStarted > 0 ? _game.View.Facts.StateHash : 0,
            _firstLevelTask?.UnintendedTouches ?? []);
    }

    void RunAllSteps()
    {
        RunStep("open the start screen", () => RunFramesUntil(() => _game.View.VisibleStartButtons.Count > 0, "no start screen"));
        RunStep(PickSaveSlotOne, () => TapStartButtonAndWaitFor(new SaveSlotButton(SaveSlotNumber), new NewGameButton()));
        RunStep("press NEW GAME", () => TapStartButtonAndWaitFor(new NewGameButton(), new DifficultyButton(Difficulty.Easy)));
        RunStep("choose easy", () => TapStartButtonAndWaitFor(new DifficultyButton(Difficulty.Easy), new LevelButton(FirstLevelIndex)));
        RunStep("choose level 1", () =>
        {
            TapStartButton(new LevelButton(FirstLevelIndex));
            RunFramesUntil(() => _game.View.LevelsStarted == 1, "the level did not load");
            Require(_game.View.World.Balance.Difficulty == Difficulty.Easy, $"the level is not on easy but on {_game.View.World.Balance.Difficulty}");
        });
        string firstMap = _game.View.MapName;
        RunStep(WinFirstLevel, PlayFirstLevelToWin);
        var wonWith = HeroStateJson.Format(_game.View.World.HeroState());
        RunStep("tap to go on from LEVEL CLEARED", () =>
        {
            // The game takes the tap only a second after the win.
            for (int frame = 0; frame < GameConfig.TickRate; frame++) _game.StepFrame();
            var (width, height) = _game.View.ScreenSize;
            _actor.AttemptsTo(new TapPixel(width / 2, height / 2));
            RunFramesUntil(() => _game.View.LevelsStarted == 2, "no other level loaded");
            Require(_game.View.MapName != firstMap, $"{firstMap} was loaded again");
        });
        RunStep("carry the hero's state to the next level", () =>
            Require(_game.View.HeroAtStart == wonWith, $"he won with {wonWith} and began with {_game.View.HeroAtStart}"));
    }

    void PlayFirstLevelToWin()
    {
        _actor.Can(new SimulatedWorldView(_game.View.World));
        _actor.Can(new FingerDriver(_game));
        _firstLevelTask = new PlayLevelWithBot(settings, maxTicksToWinLevel);
        _actor.AttemptsTo(_firstLevelTask);
        var world = _game.View.World;
        _firstLevelTicks = world.TickCount;
        Require(world.Outcome == WorldOutcome.LevelCleared, world.Outcome == WorldOutcome.HeroDead ? "the hero died" : $"not won in {maxTicksToWinLevel} ticks");
    }

    /// <summary>A failure of any kind inside a step is that step's.</summary>
    static void RunStep(string name, Action action)
    {
        try
        {
            action();
        }
        catch (JourneyStepFailedException failed)
        {
            throw new JourneyStepFailedException(name, failed.Reason, failed);
        }
        catch (Exception error)
        {
            throw new JourneyStepFailedException(name, error.Message, error);
        }
    }

    static void Require(bool held, string otherwise)
    {
        if (!held) throw new JourneyStepFailedException("", otherwise); // Step names it
    }

    void RunFramesUntil(Func<bool> held, string otherwise)
    {
        for (int frame = 0; frame < MaxWaitFrames && !held(); frame++) _game.StepFrame();
        Require(held(), otherwise);
    }

    void TapStartButton(StartScreenButton button)
    {
        var shown = _game.View.VisibleStartButtons.Where(candidate => candidate.Button == button).ToList();
        Require(shown.Count == 1, $"no {button} on the start screen");
        _actor.AttemptsTo(new TapPixel(shown[0].X, shown[0].Y));
    }

    void TapStartButtonAndWaitFor(StartScreenButton button, StartScreenButton expected)
    {
        TapStartButton(button);
        RunFramesUntil(() => _game.View.VisibleStartButtons.Any(candidate => candidate.Button == expected), $"the screen did not go on to {expected}");
    }
}
