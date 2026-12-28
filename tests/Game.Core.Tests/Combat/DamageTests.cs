using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>What a blow does to whoever takes it, told by the events and the hit points.</summary>
public class DamageTests
{
    /// <summary>A banshee next to the hero, so the sword is in reach at once.</summary>
    static World FightWithABanshee() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(8, 6)), new Vec3(2.5f, 0f, 2.5f),
        banshees: new[] { new Vec3(3.5f, 0.5f, 2.5f) });

    static Entity Banshee(World w) => w.Entities.Single(e => e.Kind == EntityKind.Banshee);

    // Breaks if the stress run's enemies lose hit points and die, or its blows go unreported.
    [Fact]
    public void In_an_immortal_world_a_blow_is_reported_and_costs_nothing()
    {
        var w = FightWithABanshee();
        w.Immortal = true;
        var banshee = Banshee(w);
        w.Submit(new Attack(banshee.Id));

        w.Tick();

        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.EntityDamaged && e.EntityId == banshee.Id && e.Amount > 0);
        Assert.Equal(banshee.MaxHp, banshee.Hp);
        Assert.Equal(w.TickCount, banshee.LastHitTick);
    }

    // Breaks if the death is told before the blow that caused it, or without one: the client would fade a corpse nobody hit.
    [Fact]
    public void A_killing_blow_is_reported_and_then_the_death()
    {
        var w = FightWithABanshee();
        var banshee = Banshee(w);
        w.Submit(new Attack(banshee.Id));
        var events = TestWorlds.Run(w, 1);
        for (int i = 0; i < GameConfig.TickRate * 20 && banshee.IsAlive; i++)
        {
            w.Submit(new Attack(banshee.Id));
            events.AddRange(TestWorlds.Run(w, 1));
        }

        var death = events.FindIndex(e => e.Kind == EventKind.EntityDied && e.EntityId == banshee.Id);
        Assert.True(death > 0);
        var blow = events[death - 1];
        Assert.Equal((EventKind.EntityDamaged, banshee.Id), (blow.Kind, blow.EntityId));
        Assert.Equal(0, banshee.Hp);
    }
}
