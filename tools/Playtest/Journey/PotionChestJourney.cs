using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;

namespace Playtest.Journey;

/// <summary>A banshee hurts the hero; he kills it, opens the chest that gives a potion and walks onto the potion, and is healed.</summary>
public sealed class PotionChestJourney : IJourney
{
    public const string SwordKill = "kill the monster with the sword";

    public string Word => "potion-chest";

    public IReadOnlyList<string> MapFileNames => ["journey-cellar.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        var world = game.View.World;
        var monster = world.Entities.Single(entity => entity.IsEnemy);
        run.RunStep("let the monster hurt the hero", () =>
            run.RunFramesUntil(() => world.Hero.Hp < world.Hero.MaxHp, "he is not hurt", JourneyRun.MaxWorldEventFrames));
        run.RunStep(SwordKill, () =>
        {
            run.Actor.AttemptsTo(new DeliverTouchCommand(new Attack(monster.Id)));
            run.RunFramesUntil(() => !monster.IsAlive, "the monster is still alive", JourneyRun.MaxWorldEventFrames);
        });
        int hurtHp = world.Hero.Hp;
        run.RunStep("open the potion chest", () =>
        {
            var chest = world.Entities.Single(entity => entity.Openable is { IsGoal: false });
            run.OpenChest(chest);
        });
        run.RunStep("take the potion", () =>
        {
            // Where he stands near enough he has it already.
            if (world.Pickups.Count > 0) run.Actor.AttemptsTo(new DeliverTouchCommand(new MoveTo(world.Pickups[0].Pos)));
            run.RunFramesUntil(() => world.Pickups.Count == 0, "the potion is still lying", JourneyRun.MaxWorldEventFrames);
            JourneyRun.Require(world.Hero.Hp > hurtHp, $"he has {world.Hero.Hp} hit points, no more than before");
        });
    }
}
