using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests;

/// <summary>Every way a body moves, on maps with blockers: the hero's orders, chasing, keeping distance, hops and pushes.</summary>
public class BlockedTileWorldTests
{
    static Vec3 Centre(int x, int z) => new(x + 0.5f, 0f, z + 0.5f);

    static World WorldOf(string[] rows, Vec3 hero, params (EntityKind Kind, Vec3 Pos)[] enemies) =>
        new(new WorldSetup(TileMap.FromRows(rows), 1, hero, enemies.Select(e => new EnemyPlacement(e.Kind, e.Pos)).ToList(), Array.Empty<Vec3>(), TestBalance.Shipped));

    static IEnumerable<Entity> Enemies(World w) => w.Entities.Where(e => TypeTables.IsEnemy(e.Kind));

    static Blocker Under(World w, Entity e) => w.Map.BlockerAt(e.Pos.TileX, e.Pos.TileZ);

    static Blocker Crosses(Entity e) => TypeTables.IsEnemy(e.Kind) ? Crossing.CrossedBy(TypeTables.ShapeOf(e.Kind).Traits) : Blocker.None;

    /// <summary>Ticks the world, checking after every tick that no body stands on a blocker it cannot cross.</summary>
    static void Run(World w, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            w.Tick();
            foreach (var e in w.Entities)
                Assert.True((Under(w, e) & ~Crosses(e)) == Blocker.None, $"tick {w.TickCount}: {e.Kind} {e.Id} on {Under(w, e)} at {e.Pos.X},{e.Pos.Z}");
        }
    }

    // A pool in the middle of a room, with floor all round it.
    static readonly string[] Pool =
    {
        "##########",
        "#........#",
        "#..~~~~..#",
        "#..~::~..#",
        "#..~~~~..#",
        "#........#",
        "##########",
    };

    // Breaks if a move order onto a blocked tile is taken.
    [Theory]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    public void The_hero_is_not_sent_onto_a_blocked_tile(int x, int z)
    {
        var w = WorldOf(Pool, Centre(1, 3));
        var result = w.Submit(new MoveTo(Centre(x, z)));
        Assert.False(result.Accepted);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    // Breaks if his path cuts across the pool instead of going round it.
    [Fact]
    public void The_hero_walks_round_to_the_far_side()
    {
        var w = WorldOf(Pool, Centre(1, 3));
        var goal = Centre(8, 3);
        Assert.True(w.Submit(new MoveTo(goal)).Accepted);
        Run(w, 5 * GameConfig.TickRate);
        Assert.True(w.Hero.Pos.GroundDistanceTo(goal) < 0.01f);
    }

    // Breaks if a kind without the trait walks, hops or is pushed onto a blocker while it comes round the pool for him.
    [Theory]
    [InlineData(EntityKind.Banshee)]
    [InlineData(EntityKind.HollowWarden)]
    [InlineData(EntityKind.GnashingCoffer)]
    public void A_walker_goes_round_to_reach_him(EntityKind kind)
    {
        var w = WorldOf(Pool, Centre(8, 3), (kind, Centre(2, 3)));
        var enemy = Enemies(w).Single();
        w.Immortal = true;
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(Centre(2, 3))); // wakes a disguised one, and one out of its notice range
        const float ReachSlack = 0.4f; // it may still be striking from a little beyond its range
        float nearest = float.MaxValue;
        for (int i = 0; i < 10 * GameConfig.TickRate; i++)
        {
            Run(w, 1);
            nearest = MathF.Min(nearest, enemy.Pos.GroundDistanceTo(w.Hero.Pos));
        }
        Assert.True(nearest <= TestBalance.Shipped.EnemyOf(kind).AttackRange + ReachSlack, $"came no nearer than {nearest}");
    }

    // Breaks if a crowd's push-apart or slides round one another put one of them on a blocker.
    [Fact]
    public void A_crowd_on_a_narrow_way_is_never_pushed_onto_a_blocker()
    {
        string[] bridge = { "########", "#~~~~~.#", "#......#", "#~~~~~.#", "########" };
        var w = WorldOf(bridge, Centre(1, 2),
            (EntityKind.Banshee, Centre(4, 2)), (EntityKind.Banshee, Centre(4, 2)), (EntityKind.Banshee, Centre(5, 2)), (EntityKind.HollowWarden, Centre(6, 2)));
        w.Immortal = true;
        Run(w, 10 * GameConfig.TickRate);
    }

    // Floor east of x = 3, and two columns of blocker west of it.
    static string[] LedgeOver(char blocker) =>
        new[] { "##########", "#BB......#", "#BB......#", "#BB......#", "##########" }.Select(row => row.Replace('B', blocker)).ToArray();

    // Breaks if a flame creature will not back away into fire, or backs out over what it cannot cross.
    [Theory]
    [InlineData('~', true)]
    [InlineData(':', false)]
    [InlineData('w', false)]
    public void A_shade_backs_only_onto_what_it_crosses(char blocker, bool backsOnto)
    {
        var w = WorldOf(LedgeOver(blocker), Centre(4, 2), (EntityKind.CinderShade, Centre(3, 2)));
        Run(w, GameConfig.TickRate);
        Assert.Equal(backsOnto, Enemies(w).Single().Pos.X < 3f);
    }

    // Breaks if the banshee cannot come straight across water, or comes across what she cannot cross.
    [Theory]
    [InlineData('w', true)]
    [InlineData('~', false)]
    [InlineData(':', false)]
    public void A_banshee_crosses_only_water(char blocker, bool arrives)
    {
        string row = "#." + new string(blocker, 2) + "..#";
        var w = WorldOf(new[] { "#######", row, "#######" }, Centre(1, 1), (EntityKind.Banshee, Centre(5, 1)));
        w.Immortal = true;
        Run(w, 5 * GameConfig.TickRate);
        Assert.Equal(arrives, Enemies(w).Single().Pos.X < 3f);
    }

    // Breaks if a blocker stops the hero's shot.
    [Theory]
    [InlineData('~')]
    [InlineData(':')]
    [InlineData('w')]
    public void The_hero_shoots_across(char blocker)
    {
        string row = "#." + new string(blocker, 3) + "..#";
        var w = WorldOf(new[] { "########", row, "########" }, Centre(1, 1), (EntityKind.HollowWarden, Centre(5, 1)));
        var enemy = Enemies(w).Single();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(w.Submit(new Attack(enemy.Id)).Accepted);
        Run(w, GameConfig.TickRate);
        Assert.True(enemy.Hp < enemy.MaxHp);
    }

    // Breaks if an enemy standing in the fire near the edge cannot be struck: the hero has to walk to the edge, not onto its tile.
    [Fact]
    public void A_sword_order_on_an_enemy_in_the_fire_walks_him_to_the_edge()
    {
        var w = WorldOf(new[] { "########", "#.....~#", "########" }, Centre(1, 1), (EntityKind.CinderShade, Centre(6, 1)));
        var shade = Enemies(w).Single();
        Assert.True(w.Submit(new Attack(shade.Id)).Accepted);
        w.Immortal = true;
        int hits = 0;
        for (int i = 0; i < 5 * GameConfig.TickRate; i++)
        {
            Run(w, 1);
            hits += w.DrainEvents().Count(e => e.Kind == EventKind.EntityDamaged && e.EntityId == shade.Id);
        }
        Assert.True(hits > 0);
    }

    // Breaks if an order that can never be carried out is taken and the hero stands holding it.
    [Fact]
    public void A_sword_order_on_an_enemy_deep_in_the_fire_is_refused()
    {
        var w = WorldOf(new[] { "########", "#..~~~~#", "########" }, Centre(1, 1), (EntityKind.CinderShade, Centre(6, 1)));
        var result = w.Submit(new Attack(Enemies(w).Single().Id));
        Assert.Equal("no path", result.Reason);
    }
}
