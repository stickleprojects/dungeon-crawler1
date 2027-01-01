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
    public string Word => "continue";

    public IReadOnlyList<string> MapFileNames => ["journey-vault.tmj", "journey-landing.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        var chests = game.View.World.Entities.Where(entity => entity.Openable != null).ToList();
        run.RunStep(JourneyRun.OpenFireStaffChest, () =>
        {
            run.OpenChest(chests.Single(chest => chest.Openable!.Contents == ChestContents.FireStaff));
            JourneyRun.Require(game.View.World.HeroControl.HasFireStaff, "he has no fire staff");
        });
        run.EquipFireStaff();
        run.RunStep("open the goal chest", () =>
        {
            run.OpenChest(chests.Single(chest => chest.Openable!.IsGoal));
            JourneyRun.Require(game.View.World.Outcome == WorldOutcome.LevelCleared, "the level is not cleared");
        });
        var wonWith = HeroStateJson.Format(game.View.World.HeroState());
        run.LoadNextLevel();
        run.RunStep("close the game and start it again", () =>
        {
            game.Relaunch();
            run.RunToStartScreen();
        });
        run.RunStep("pick the saved slot", () => run.TapStartButtonAndWaitFor(new SaveSlotButton(JourneyRun.SaveSlotNumber), new ContinueButton()));
        run.RunStep("press CONTINUE", () =>
        {
            run.Actor.AttemptsTo(new TapStartButton(new ContinueButton()));
            run.RunFramesUntil(() => game.View.LevelsStarted == 1, "no level loaded");
        });
        run.RunStep("go on where he saved", () =>
        {
            var view = game.View;
            JourneyRun.Require(view.MapName == MapFileNames[^1], $"{view.MapName} was loaded, not {MapFileNames[^1]}");
            JourneyRun.Require(view.World.Balance.Difficulty == Difficulty.Easy, $"the level is not on easy but on {view.World.Balance.Difficulty.Name()}");
            JourneyRun.Require(view.HeroAtStart == wonWith, $"he won with {wonWith} and continued with {view.HeroAtStart}");
        });
    }
}
