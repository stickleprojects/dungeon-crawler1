using System.Collections.Generic;
using System.Linq;
using Game.Client.Menu;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Items;

namespace Playtest.Journey;

/// <summary>
/// The hero takes the fire staff and wins; the game is closed and opened again, and CONTINUE in the same save slot starts the next level
/// with him as he won.
/// </summary>
public sealed class ContinueJourney : IJourney
{
    public const string CommandLineId = "continue";

    public string Id => CommandLineId;

    public const string PressContinue = "press CONTINUE";

    public IReadOnlyList<string> MapFileNames => ["journey-vault.tmj", "journey-landing.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        string heroAtStart = game.View.HeroAtStart;
        var chests = game.View.World.Entities.Where(entity => entity.Openable != null).ToList();
        run.RunStep(JourneyRun.OpenFireStaffChest, () => run.OpenFireStaffFrom(chests.Single(chest => chest.Openable!.Contents == ChestContents.FireStaff)));
        run.EquipFireStaff();
        run.RunStep("open the goal chest", () =>
        {
            JourneyRun.Require(game.View.World.Outcome == WorldOutcome.Playing, $"the level is {game.View.World.Outcome} before the goal chest");
            run.OpenChest(chests.Single(chest => chest.Openable!.IsGoal));
            JourneyRun.Require(game.View.World.Outcome == WorldOutcome.LevelCleared, "the level is not cleared");
        });
        var wonWith = HeroStateJson.Format(game.View.World.HeroState());
        run.LoadNextLevel();
        run.RunStep("close the game and start it again", () =>
        {
            game.Relaunch();
            run.RunToStartScreen();
            JourneyRun.Require(game.View.LevelsStarted == 0, "a level is running without CONTINUE");
        });
        run.RunStep("pick the saved slot", () => run.TapStartButtonAndWaitFor(new SaveSlotButton(JourneyRun.SaveSlotNumber), new ContinueButton()));
        run.RunStep(PressContinue, () =>
        {
            JourneyRun.Require(game.View.LevelsStarted == 0, $"{game.View.LevelsStarted} levels have started before CONTINUE");
            run.Actor.AttemptsTo(new TapStartButton(new ContinueButton()));
            run.RunFramesUntil(() => game.View.LevelsStarted == 1, "no level loaded");
        });
        run.RunStep("go on where he saved", () =>
        {
            var view = game.View;
            JourneyRun.Require(wonWith != heroAtStart, "he won as he began, so this shows nothing carried");
            JourneyRun.Require(view.MapName == MapFileNames[^1], $"{view.MapName} was loaded, not {MapFileNames[^1]}");
            JourneyRun.Require(view.World.Balance.Difficulty == Difficulty.Easy, $"the level is not on easy but on {view.World.Balance.Difficulty.Name()}");
            JourneyRun.Require(view.HeroAtStart == wonWith, $"he won with {wonWith} and continued with {view.HeroAtStart}");
        });
    }
}
