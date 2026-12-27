using System;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Balancing;

/// <summary>A world plays with the balance it is given, not with numbers of its own.</summary>
public class WorldBalanceTests
{
    static readonly Vec3 Hero = new(1.5f, 0f, 1.5f);
    static readonly Vec3 Banshee = new(6.5f, 0f, 1.5f);

    static World WorldWith(Balance balance) => new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(10, 3)), 1, Hero,
        [new EnemyPlacement(EntityKind.Banshee, Banshee)], Array.Empty<Vec3>(), balance));

    /// <summary>The shipped balance with one setting changed.</summary>
    static Balance ShippedBut(BalanceKey key, int value) => Balance.Parse(string.Join("\n",
        TestBalance.Text.Split('\n').Select(line => line.StartsWith(key.Name + " ", StringComparison.Ordinal) ? BalanceText.Line(key.Name, $"{value}") : line)));

    // Breaks if hit points come from anywhere but the world's balance.
    [Fact]
    public void Entities_have_the_hit_points_of_the_balance()
    {
        var keys = BalanceKeys.Enemy(TypeTables.Entity(EntityKind.Banshee).Name);
        int banshee = TestBalance.Shipped.MaxHpOf(EntityKind.Banshee) + 1;

        var world = WorldWith(ShippedBut(keys.Hp, banshee));

        Assert.Equal(banshee, world.Entities.Single(e => e.Kind == EntityKind.Banshee).MaxHp);
    }

    // Breaks if the hero's reach for a fireball is not the balance's: a short range makes him walk before he casts.
    [Fact]
    public void A_shorter_fireball_range_makes_the_hero_walk_first()
    {
        var shipped = WorldWith(TestBalance.Shipped);
        var shortRange = WorldWith(ShippedBut(BalanceKeys.FireballRange, 2));
        foreach (var world in new[] { shipped, shortRange })
        {
            world.Submit(new SelectWeapon(WeaponKind.Fireball));
            world.Submit(new Attack(world.Entities.Single(e => e.IsEnemy).Id));
            for (int tick = 0; tick <= TestBalance.Shipped.Fireball.WindUpTicks; tick++) world.Tick();
        }

        Assert.NotEmpty(shipped.Fireballs);
        Assert.Empty(shortRange.Fireballs);
    }
}
