using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class CombatTallyTests
{
    // Breaks if a blow counts more than the hero had, is put down to the wrong monster, or a death names no killer.
    [Fact]
    public void A_killing_blow_is_counted_at_what_was_left_and_names_the_killer()
    {
        var world = new World(new WorldSetup(TileMap.FromRows("....."), 1, new Vec3(0.5f, 0f, 0.5f),
            [new EnemyPlacement(EntityKind.Banshee, new Vec3(1.5f, 0f, 0.5f))], [], Balance.Parse(TestBalance.Text.Replace($"hero.hp = {TestBalance.Shipped.Hero.Hp}", "hero.hp = 1"))));
        var figures = new GameFigures();
        var combat = new CombatTally(figures, new HitPointLedger(), new RoomLookup([]), _ => "room 3");
        while (world.Hero.IsAlive)
        {
            world.Tick();
            combat.RecordTick(world, world.DrainEvents());
        }
        combat.RecordOutcome(world);

        var found = figures.SortedFigures.Where(figure => figure.Key.Measure == "banshee").Select(figure => figure.Value);
        Assert.Equal([1d, 1d, 1d], found);
        Assert.Contains(figures.SortedFigures.Keys, key => key.Measure == $"{RoomLookup.NoRoom} from room 3");
    }

    // Breaks if sword blows and fireballs are mistaken for each other.
    [Theory]
    [InlineData(WeaponKind.Melee, "sword")]
    [InlineData(WeaponKind.Fireball, "fireball")]
    public void Damage_dealt_is_put_down_to_the_weapon(WeaponKind weapon, string measure)
    {
        var world = new World(new WorldSetup(TileMap.FromRows("....."), 1, new Vec3(0.5f, 0f, 0.5f),
            [new EnemyPlacement(EntityKind.Banshee, new Vec3(1.5f, 0f, 0.5f))], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var combat = new CombatTally(figures, new HitPointLedger(), new RoomLookup([]), _ => "room 1");
        var banshee = world.Entities.Single(entity => entity.IsEnemy).Id;
        world.Submit(new SelectWeapon(weapon));
        Assert.True(world.Submit(new Attack(banshee)).Accepted);
        for (int tick = 0; tick <= 2 * TestBalance.Shipped.Fireball.WindUpTicks; tick++)
        {
            world.Tick();
            combat.RecordTick(world, world.DrainEvents());
        }

        Assert.Equal([measure], figures.SortedFigures.Keys.Where(key => key.Section == "hit points dealt, by weapon").Select(key => key.Measure));
    }

    // Breaks if a ball that hurts no one is not told from one that does.
    [Fact]
    public void A_ball_that_hurts_nothing_is_counted()
    {
        var world = new World(new WorldSetup(TileMap.FromRows("......."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var combat = new CombatTally(figures, new HitPointLedger(), new RoomLookup([]), _ => "");
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(world.Submit(new Attack(new Vec3(5.5f, 0f, 0.5f))).Accepted);
        for (int tick = 0; tick < 3 * TestBalance.Shipped.Fireball.WindUpTicks; tick++)
        {
            world.Tick();
            combat.RecordTick(world, world.DrainEvents());
        }

        Assert.Equal(1, figures.SortedFigures[("his attacks, a game", "fireballs that hurt nothing")]);
    }

    // Breaks if a walk ordered after a warning is not told from none, or the blow that then lands is missed.
    [Theory]
    [InlineData(true, "warned blows that landed after a walk order")]
    [InlineData(false, "warned blows that landed with no walk order")]
    public void A_warned_blow_that_lands_says_whether_he_tried_to_leave(bool walks, string measure)
    {
        var world = new World(new WorldSetup(TileMap.FromRows(".....", ".....", "....."), 1, new Vec3(1.5f, 0f, 1.5f),
            [new EnemyPlacement(EntityKind.HollowWarden, new Vec3(2.5f, 0f, 1.5f))], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var combat = new CombatTally(figures, new HitPointLedger(), new RoomLookup([]), _ => "");
        bool ordered = false;
        while (world.Hero.Hp == world.Hero.MaxHp && world.TickCount < 10 * GameConfig.TickRate)
        {
            world.Tick();
            var events = world.DrainEvents();
            combat.RecordTick(world, events);
            if (walks && !ordered && events.Any(happened => happened.Kind == EventKind.EnemyWindUp))
            {
                // A walk too short to take him out of reach, so that the blow still lands.
                var walk = new MoveTo(world.Hero.Pos);
                combat.RecordCommand(walk, world.Submit(walk));
                ordered = true;
            }
        }

        Assert.Equal(1, figures.SortedFigures[("warned blows, a game", measure)]);
    }
}
