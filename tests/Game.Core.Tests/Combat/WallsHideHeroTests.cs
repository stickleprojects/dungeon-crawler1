using System;
using System.Linq;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>A wall between them hides the hero, so distance alone wakes nobody. Every type in the table is tried, so a new one is covered too.</summary>
public class WallsHideHeroTests
{
    /// <summary>Between the hero and the enemy (units): inside every notice range, the coffer's short one too.</summary>
    const float Apart = 1.4f;
    const int WallColumn = 2, Row = 2;
    /// <summary>How far the hero stands short of the wall (units), so that <see cref="Apart"/> takes the enemy just past it.</summary>
    const float ShortOfWall = 0.2f;
    static readonly Vec3 _hero = new(WallColumn - ShortOfWall, 0f, Row + 0.5f);
    static readonly Vec3 _near = new(_hero.X + Apart, 0f, _hero.Z);

    public static TheoryData<EntityKind> EnemyKinds => new(TypeTables.AllEnemies.Select(e => e.Kind));

    /// <summary>A room split by a wall with one gap far from the two, so it can still be walked round.</summary>
    static string[] Room(char between)
    {
        var rows = TestWorlds.OpenRoom(6, 8);
        for (int z = 0; z < rows.Length - 1; z++) rows[z] = rows[z].Remove(WallColumn, 1).Insert(WallColumn, between.ToString());
        return rows;
    }

    static BrainState StateAfterATick(EntityKind kind, char between)
    {
        var w = new World(new WorldSetup(TestWorlds.Map(Room(between)), 1, _hero, [new EnemyPlacement(kind, _near)], Array.Empty<Vec3>(), TestBalance.Shipped));
        w.Tick();
        return w.Entities.Single(e => e.Brain != null).Brain!.State;
    }

    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void A_wall_hides_a_near_hero(EntityKind kind) => Assert.Equal(BrainState.Idle, StateAfterATick(kind, 'm'));

    /// <summary>The control for the test above: the same places without the wall do wake it.</summary>
    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void A_near_hero_in_the_open_is_noticed(EntityKind kind) => Assert.NotEqual(BrainState.Idle, StateAfterATick(kind, '.'));
}
