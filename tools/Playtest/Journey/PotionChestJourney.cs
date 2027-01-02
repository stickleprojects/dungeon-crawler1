using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Items;

namespace Playtest.Journey;

/// <summary>A banshee hurts the hero; he kills it, opens the chest that gives a potion and walks onto the potion, and is healed.</summary>
public sealed class PotionChestJourney : IJourney
{
    public const string SwordKill = "kill the monster with the sword";
    public const string OpenPotionChest = "open the potion chest";
    public const string NoPotionReason = "the chest dropped no healing potion";

    public const string CommandLineId = "potion-chest";

    public string Id => CommandLineId;

    public IReadOnlyList<string> MapFileNames => ["journey-cellar.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        var world = game.View.World;
        var monster = world.Entities.Single(entity => entity.IsEnemy);
        var chest = world.Entities.Single(entity => entity.Openable is { IsGoal: false });
        run.RunStep("let the monster hurt the hero", () =>
        {
            JourneyRun.Require(monster.IsAlive, "the monster is dead before it can hurt him");
            JourneyRun.Require(world.Hero.Hp == world.Hero.MaxHp, $"he starts with {world.Hero.Hp} hit points, not whole");
            int health = world.Hero.Hp, eventsBefore = game.WorldHistory.Count;
            run.RunFramesUntil(() => world.Hero.Hp < health, "he is not hurt", JourneyRun.MaxWorldEventFrames);
            run.RequireHealthLossOnlyFromMonsters(health, eventsBefore);
        });
        run.RunStep(SwordKill, () =>
        {
            JourneyRun.Require(monster.IsAlive, "the monster is already dead");
            JourneyRun.Require(world.HeroControl.Weapon == WeaponKind.Melee, $"he holds {world.HeroControl.Weapon}, not the sword");
            run.Actor.AttemptsTo(new DeliverTouchCommand(new Attack(monster.Id)));
            run.RunFramesUntil(() => !monster.IsAlive, "the monster is still alive", JourneyRun.MaxWorldEventFrames);
        });
        run.RunStep(OpenPotionChest, () =>
        {
            JourneyRun.Require(!chest.IsOpened, "the chest is already open");
            JourneyRun.Require(world.Pickups.Count == 0, "something is lying before the chest is opened");
            run.OpenChest(chest);
            // A potion never falls within the hero's reach, so it is still lying.
            JourneyRun.Require(world.Pickups.Count(pickup => pickup.Kind == PickupKind.HealingPotion) == 1, NoPotionReason);
        });
        run.RunStep("take the potion", () =>
        {
            int hurtHealth = world.Hero.Hp;
            JourneyRun.Require(hurtHealth < world.Hero.MaxHp, "he is not hurt, so a potion cannot heal him");
            var potion = world.Pickups.Single(pickup => pickup.Kind == PickupKind.HealingPotion);
            run.Actor.AttemptsTo(new DeliverTouchCommand(new MoveTo(potion.Pos)));
            run.RunFramesUntil(() => world.Pickups.Count == 0, "the potion is still lying", JourneyRun.MaxWorldEventFrames);
            JourneyRun.Require(world.Hero.Hp > hurtHealth, $"he has {world.Hero.Hp} hit points, no more than before");
        });
    }
}
