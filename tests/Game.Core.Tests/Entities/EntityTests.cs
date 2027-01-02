using System;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Entities;

public class EntityTests
{
    static Entity With(Brain? brain = null, Openable? openable = null, int maxHp = 1) =>
        new(AnyId(), AnyKind(), default, maxHp) { Brain = brain, Openable = openable };

    // Neither the id nor the kind matters here: what an entity does follows from its parts.
    static EntityId AnyId() => EntityId.From(_random.Next(1, 1000));
    static EntityKind AnyKind() => (EntityKind)_random.Next(Enum.GetValues<EntityKind>().Length);
    static readonly Random _random = new(Seed);
    const int Seed = 1225;

    // Breaks if an enemy's death is taken from its hit points (an immortal one, or a dead one with hit points, would differ).
    [Fact]
    public void Something_with_a_brain_lives_until_the_brain_is_dead()
    {
        var brain = new Brain();
        var enemy = With(brain, maxHp: 0);
        Assert.True(enemy.IsAlive);
        brain.Become(BrainState.Dead);
        Assert.False(enemy.IsAlive);
    }

    // Breaks if anything with a brain counts as an enemy, so that a companion could be attacked as one.
    [Fact]
    public void Having_a_brain_does_not_make_something_an_enemy()
    {
        var companion = new Entity(AnyId(), EntityKind.Hero, default, 1) { Brain = new Brain() };
        Assert.False(companion.IsEnemy);
    }

    // Breaks if a chest, which is never hurt, is treated as dead for having no hit points.
    [Fact]
    public void Something_openable_is_alive_with_no_hit_points() => Assert.True(With(openable: new Openable(), maxHp: 0).IsAlive);

    // Breaks if the hero can go below zero hit points or lives on without any.
    [Fact]
    public void Anything_else_dies_when_its_hit_points_are_gone()
    {
        var hero = With(maxHp: 1);
        Assert.True(hero.IsAlive);
        hero.LoseHp(hero.MaxHp + 1);
        Assert.Equal(0, hero.Hp);
        Assert.False(hero.IsAlive);
    }

    // Breaks if facing a point where it stands turns it (atan2 of nothing is 0).
    [Fact]
    public void Facing_the_spot_it_stands_on_leaves_the_facing_as_it_was()
    {
        var e = With();
        e.Face(new Vec3(1f, 0f, 0f));
        float before = e.Facing;
        Assert.NotEqual(0f, before);
        e.Face(e.Pos);
        Assert.Equal(before, e.Facing);
    }

    // Breaks if the world builds a kind with a part missing or one it should not have.
    [Fact]
    public void A_world_gives_each_kind_of_thing_its_own_parts()
    {
        var w = TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(8, 8)), new Vec3(2.5f, 0, 2.5f),
            banshees: new[] { new Vec3(5.5f, 0, 5.5f) }, chests: new[] { new Vec3(3.5f, 0, 5.5f) });
        foreach (var e in w.Entities)
        {
            Assert.Equal(e.Kind == EntityKind.Hero, e.Control != null);
            Assert.Equal(e.Kind == EntityKind.Banshee, e.IsEnemy);
            Assert.Equal(e.Kind == EntityKind.Chest, e.Openable != null);
            Assert.Equal(e.Kind != EntityKind.Chest, e.Walker != null);
        }
    }
}
