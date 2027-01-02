using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;

namespace Playtest.Journey;

/// <summary>One monster is hurt by the sword, by an aimed fireball and by an instant cast, each given by touch.</summary>
public sealed class AllAttacksJourney : IJourney
{
    public const string CommandLineId = "attacks";

    public string Id => CommandLineId;

    public IReadOnlyList<string> MapFileNames => ["journey-range.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        var world = game.View.World;
        var monster = world.Entities.Single(entity => entity.IsEnemy);
        var chests = world.Entities.Where(entity => entity.Openable != null && !entity.Openable.IsGoal).ToList();
        run.RunStep(JourneyRun.OpenFireStaffChest, () => run.OpenFireStaffFrom(chests.Single(chest => chest.Openable!.Contents == ChestContents.FireStaff)));
        run.RunStep("open the instant cast chest", () =>
        {
            JourneyRun.Require(!world.Hero.Loadout.HasInstantCast, "he has the instant cast already");
            run.OpenChest(chests.Single(chest => chest.Openable!.Contents == ChestContents.InstantCast));
            JourneyRun.Require(world.Hero.Loadout.HasInstantCast, "he has no instant cast");
        });
        run.RunStep("hit the monster with the sword", () =>
        {
            JourneyRun.Require(world.HeroControl.Weapon == WeaponKind.Melee, $"he holds {world.HeroControl.Weapon}, not the sword");
            AttackAndAwaitDamage(run, new Attack(monster.Id), monster, EventKind.MeleeSwing);
        });
        run.EquipFireStaff();
        run.RunStep("aim a fireball at the monster", () => AttackAndAwaitDamage(run, new Attack(monster.Id), monster, EventKind.FireballLaunched));
        run.RunStep("cast at once at the monster", () => AttackAndAwaitDamage(run, new InstantCast(monster.Id), monster, EventKind.InstantCastThrown));
    }

    /// <param name="attackEvent">What the world reports of this kind of attack, so that damage from another kind does not count.</param>
    static void AttackAndAwaitDamage(JourneyRun run, Command attack, Entity monster, EventKind attackEvent)
    {
        var game = run.Game;
        EntityId heroId = game.View.World.Hero.Id;
        JourneyRun.Require(monster.IsAlive, "the monster is already dead");
        int health = monster.Hp, eventsBefore = game.WorldHistory.Count;
        run.Actor.AttemptsTo(new DeliverTouchCommand(attack));
        run.RunFramesUntil(() => monster.Hp < health, "the monster is not hurt", JourneyRun.MaxWorldEventFrames);
        var since = game.WorldHistory.Skip(eventsBefore).ToList();
        JourneyRun.Require(since.Any(worldEvent => worldEvent.Kind == attackEvent && worldEvent.EntityId == heroId), $"the monster was hurt with no {attackEvent}");
        // An instant cast launches a fireball too.
        JourneyRun.Require(attackEvent == EventKind.InstantCastThrown || since.All(worldEvent => worldEvent.Kind != EventKind.InstantCastThrown),
            "an instant cast was thrown instead");
    }
}
