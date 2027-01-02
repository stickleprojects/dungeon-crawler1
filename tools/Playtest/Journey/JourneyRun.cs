using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Menu;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Screenplay;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>How a journey went.</summary>
/// <param name="FailedStepName">Null when it passed, as is <paramref name="Reason"/>.</param>
/// <param name="FirstLevelTicks">The ticks the bot's level took; 0 where no bot played.</param>
/// <param name="FinalStateHash">The state at the end; 0 when no level began.</param>
/// <param name="UnintendedTouches">The bot's gestures that did something other than it meant. They do not fail the journey.</param>
public sealed record JourneyResult(string? FailedStepName, string? Reason, IReadOnlyList<FrameInput> FrameInputs, int FirstLevelTicks, ulong FinalStateHash,
    IReadOnlyList<string> UnintendedTouches)
{
    public bool Succeeded => FailedStepName == null;
}

/// <summary>One run of one journey: its named steps, the waiting for the game, and the first failed step as the result.</summary>
public sealed class JourneyRun : IDisposable
{
    public const string PickSaveSlotOne = "pick save slot 1";
    public const string OpenFireStaffChest = "open the fire staff chest";

    /// <summary>Frames for the screen to show what a tap asked for, or a level to load: a few are needed, so this only stops a hung run.</summary>
    const int MaxWaitFrames = 60;
    /// <summary>Frames (30 a second) for something to happen in the world, such as a monster to reach the hero; only stops a hung run.</summary>
    public const int MaxWorldEventFrames = 30 * GameConfig.TickRate;
    public const int SaveSlotNumber = 1;
    const int FirstLevelIndex = 0;

    readonly StepRecorder _recorder;

    public JourneyRun(Func<IPlayableGame> open, StepRecorder recorder)
    {
        _recorder = recorder;
        Game = new DesktopGame(open);
        Actor = new Actor();
        Actor.Can(Game);
    }

    public DesktopGame Game { get; }

    public Actor Actor { get; }

    /// <summary>Plays the journey up to its end or its first failed step.</summary>
    public JourneyResult PlayAndReport(IJourney journey)
    {
        string? failedStepName = null, reason = null;
        try
        {
            journey.Play(this);
        }
        catch (JourneyStepFailedException failed)
        {
            (failedStepName, reason) = (failed.StepName, failed.Reason);
        }
        return new JourneyResult(failedStepName, reason, Game.FrameInputs, journey.FirstLevelTicks, Game.View.LevelsStarted > 0 ? Game.View.Facts.StateHash : 0,
            journey.UnintendedTouches);
    }

    /// <summary>A failure of any kind inside a step is that step's. Either way the step is recorded.</summary>
    public void RunStep(string name, Action action)
    {
        try
        {
            action();
            _recorder.WriteStep(name, failure: null, Game);
        }
        catch (Exception error)
        {
            string reason = error is JourneyStepFailedException failed ? failed.Reason : error.Message;
            _recorder.WriteStep(name, reason, Game);
            throw new JourneyStepFailedException(name, reason, error);
        }
    }

    /// <summary>
    /// For use inside a step: fails unless monsters' damage accounts for all the hit points the hero has lost, and nothing else hurt him.
    /// </summary>
    /// <param name="healthBefore">His hit points at the earlier moment.</param>
    /// <param name="eventsBefore">How long <see cref="DesktopGame.WorldHistory"/> was then.</param>
    public void RequireHealthLossOnlyFromMonsters(int healthBefore, int eventsBefore)
    {
        var world = Game.View.World;
        var monsters = world.Entities.Where(entity => entity.IsEnemy).Select(entity => entity.Id).ToHashSet();
        string? unexplained = MonsterDamageCheck.FindUnexplainedHealthLoss(Game.WorldHistory.Skip(eventsBefore), world.Hero.Id, monsters, healthBefore - world.Hero.Hp);
        Require(unexplained == null, unexplained ?? "");
    }

    /// <summary>
    /// For a state that must hold now; <see cref="RunFramesUntil"/> is for one the game takes frames to reach. For use inside a step,
    /// which names the failure.
    /// </summary>
    public static void Require(bool held, string otherwise)
    {
        if (!held) throw new JourneyStepFailedException("", otherwise);
    }

    public void RunFramesUntil(Func<bool> held, string otherwise, int maxFrames = MaxWaitFrames)
    {
        for (int frame = 0; frame < maxFrames && !held(); frame++) Game.StepFrame();
        Require(held(), otherwise);
    }

    /// <summary>From the start screen to the first level of a new game in save slot 1, each tap a step.</summary>
    public void StartNewGame(Difficulty difficulty)
    {
        RunStep("open the start screen", RunToStartScreen);
        RunStep(PickSaveSlotOne, () => TapStartButtonAndWaitFor(new SaveSlotButton(SaveSlotNumber), new NewGameButton()));
        RunStep("press NEW GAME", () => TapStartButtonAndWaitFor(new NewGameButton(), new DifficultyButton(difficulty)));
        RunStep($"choose {difficulty.Name()}", () => TapStartButtonAndWaitFor(new DifficultyButton(difficulty), new LevelButton(FirstLevelIndex)));
        RunStep("choose level 1", () =>
        {
            Require(Game.View.LevelsStarted == 0, $"{Game.View.LevelsStarted} levels have started before one is chosen");
            Actor.AttemptsTo(new TapStartButton(new LevelButton(FirstLevelIndex)));
            RunFramesUntil(() => Game.View.LevelsStarted == 1, "the level did not load");
            Require(Game.View.World.Balance.Difficulty == difficulty, $"the level is not on {difficulty.Name()} but on {Game.View.World.Balance.Difficulty.Name()}");
        });
    }

    public void RunToStartScreen() => RunFramesUntil(() => Game.View.VisibleStartButtons.Count > 0, "no start screen");

    /// <summary>Taps a chest and waits until it is open, for use inside a step.</summary>
    public void OpenChest(Entity chest)
    {
        Actor.AttemptsTo(new DeliverTouchCommand(new OpenChest(chest.Id)));
        RunFramesUntil(() => chest.IsOpened, "the chest is still shut", MaxWorldEventFrames);
    }

    /// <summary>For use inside a step: opens a chest and fails unless a hero who had no fire staff now has one.</summary>
    public void OpenFireStaffFrom(Entity chest)
    {
        Require(!Game.View.World.HeroControl.HasFireStaff, "he has a fire staff already");
        OpenChest(chest);
        Require(Game.View.World.HeroControl.HasFireStaff, "he has no fire staff");
    }

    /// <summary>A step: the fire staff's button is tapped.</summary>
    public void EquipFireStaff() => RunStep("take the fire staff in hand", () =>
    {
        var control = Game.View.World.HeroControl;
        Require(control.HasFireStaff, "he has no fire staff");
        Require(control.Weapon != WeaponKind.Fireball, "he holds the fire staff already");
        Actor.AttemptsTo(new DeliverTouchCommand(new SelectWeapon(WeaponKind.Fireball)));
        Require(control.Weapon == WeaponKind.Fireball, $"he holds {control.Weapon}, not the fire staff");
    });

    /// <summary>A step for a won level: a tap, and the next level loads.</summary>
    public void LoadNextLevel() => RunStep("tap to go on from LEVEL CLEARED", () =>
    {
        int levelsBefore = Game.View.LevelsStarted;
        AdvancePastEndedLevel();
        RunFramesUntil(() => Game.View.LevelsStarted > levelsBefore, "no other level loaded");
    });

    public void TapStartButtonAndWaitFor(StartScreenButton button, StartScreenButton expected)
    {
        Actor.AttemptsTo(new TapStartButton(button));
        RunFramesUntil(() => Game.View.VisibleStartButtons.Any(candidate => candidate.Button == expected), $"the screen did not go on to {expected}");
    }

    /// <summary>The tap after a win or a death, which the game takes only a second after it.</summary>
    public void AdvancePastEndedLevel()
    {
        for (int frame = 0; frame < GameConfig.TickRate; frame++) Game.StepFrame();
        var (width, height) = Game.View.ScreenSize;
        Actor.AttemptsTo(new TapPixel(width / 2, height / 2));
    }

    public void Dispose() => Game.Dispose();
}
