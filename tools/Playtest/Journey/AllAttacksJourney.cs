using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Items;

namespace Playtest.Journey;

/// <summary>One monster is hurt by the sword, by an aimed fireball and by an instant cast, each given by touch.</summary>
public sealed class AllAttacksJourney : IJourney
{
    public string Word => "attacks";

    public IReadOnlyList<string> MapFileNames => ["journey-range.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        var world = game.View.World;
        var monster = world.Entities.Single(entity => entity.IsEnemy);
        var chests = world.Entities.Where(entity => entity.Openable != null && !entity.Openable.IsGoal).ToList();
        run.RunStep(JourneyRun.OpenFireStaffChest, () => run.OpenChest(chests.Single(chest => chest.Openable!.Contents == ChestContents.FireStaff)));
        run.RunStep("open the instant cast chest", () => run.OpenChest(chests.Single(chest => chest.Openable!.Contents == ChestContents.InstantCast)));
        run.RunStep("hit the monster with the sword", () => AttackAndAwaitDamage(run, new Attack(monster.Id), monster));
        run.EquipFireStaff();
        run.RunStep("aim a fireball at the monster", () => AttackAndAwaitDamage(run, new Attack(monster.Id), monster));
        run.RunStep("cast at once at the monster", () => AttackAndAwaitDamage(run, new InstantCast(monster.Id), monster));
    }

    static void AttackAndAwaitDamage(JourneyRun run, Command attack, Entity monster)
    {
        int hp = monster.Hp;
        run.Actor.AttemptsTo(new DeliverTouchCommand(attack));
        run.RunFramesUntil(() => monster.Hp < hp, "the monster is not hurt", JourneyRun.MaxWorldEventFrames);
    }
}
