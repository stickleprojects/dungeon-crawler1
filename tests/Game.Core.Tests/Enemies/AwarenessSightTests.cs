using System;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Enemies;

/// <summary>A wall between them hides the hero, so distance alone wakes nobody. Every type in the table is tried, so a new one is covered too.</summary>
public class AwarenessSightTests
{
    /// <summary>Between the hero and the enemy (units): inside every notice range, the coffer's short one too.</summary>
    const float Apart = 1.4f;
    const int WallColumn = 2, Row = 2;
    const int RoomWidth = 6, RoomDepth = 8;
    /// <summary>Tiles of <see cref="TestWorlds.Map"/>: open floor, a wall 1 unit high and one half that.</summary>
    const char Floor = '.', Wall = 'm', LowWall = 'l';
    const ulong AnySeed = 1;
    /// <summary>How far the hero stands short of the wall (units), so that <see cref="Apart"/> takes the enemy just past it.</summary>
    const float ShortOfWall = 0.2f;
    static readonly Vec3 _hero = new(WallColumn - ShortOfWall, 0f, Row + 0.5f);
    static readonly Vec3 _near = new(_hero.X + Apart, 0f, _hero.Z);

    public static TheoryData<EntityKind> EnemyKinds => new(TypeTables.AllEnemies.Select(e => e.Kind));

    /// <summary>A room split by a wall with one gap far from the two, so it can still be walked round.</summary>
    static string[] Room(char between)
    {
        var rows = TestWorlds.OpenRoom(RoomWidth, RoomDepth);
        for (int z = 0; z < rows.Length - 1; z++) rows[z] = rows[z].Remove(WallColumn, 1).Insert(WallColumn, between.ToString());
        return rows;
    }

    static World Split(EntityKind kind, char between) =>
        new(new WorldSetup(TestWorlds.Map(Room(between)), AnySeed, _hero, [new EnemyPlacement(kind, _near)], Array.Empty<Vec3>(), TestBalance.Shipped));

    static Brain Enemy(World w) => w.Entities.Single(e => e.Brain != null).Brain!;

    static BrainState StateAfterATick(EntityKind kind, char between)
    {
        var w = Split(kind, between);
        w.Tick();
        return Enemy(w).State;
    }

    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void A_wall_hides_a_near_hero(EntityKind kind) => Assert.Equal(BrainState.Idle, StateAfterATick(kind, Wall));

    /// <summary>Breaks if only walls high enough to stop a ball hide him.</summary>
    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void A_low_wall_hides_him_too(EntityKind kind) => Assert.Equal(BrainState.Idle, StateAfterATick(kind, LowWall));

    /// <summary>Breaks if the wall check is also made of one already awake, which would end its chase.</summary>
    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void An_awake_one_does_not_go_back_to_sleep_behind_a_wall(EntityKind kind)
    {
        var w = Split(kind, Wall);
        Enemy(w).Become(BrainState.Approach);
        w.Tick();
        Assert.NotEqual(BrainState.Idle, Enemy(w).State);
    }

    /// <summary>The control for the test above: the same places without the wall do wake it.</summary>
    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void A_near_hero_in_the_open_is_noticed(EntityKind kind) => Assert.NotEqual(BrainState.Idle, StateAfterATick(kind, Floor));
}
