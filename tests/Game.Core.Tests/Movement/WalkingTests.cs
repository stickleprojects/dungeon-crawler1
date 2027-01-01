using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Movement;

/// <summary>Every way a body moves, on maps with terrain: the hero's orders, chasing, keeping distance, hops and pushes.</summary>
public class WalkingTests
{
    static Vec3 Centre(int x, int z) => new(x + 0.5f, 0f, z + 0.5f);

    static World WorldOf(string[] rows, Vec3 hero, params (EntityKind Kind, Vec3 Pos)[] enemies) =>
        new(new WorldSetup(TileMap.FromRows(rows), 1, hero, enemies.Select(e => new EnemyPlacement(e.Kind, e.Pos)).ToList(), Array.Empty<Vec3>(), TestBalance.Shipped));

    static IEnumerable<Entity> Enemies(World w) => w.Entities.Where(e => TypeTables.IsEnemy(e.Kind));

    static TerrainType Under(World w, Entity e) => w.Map.TerrainAt(e.Pos.TileX, e.Pos.TileZ);

    static bool Barred(World w, Entity e) => e.LooksLikeChest && !e.IsAlive ? false
        : w.Balance.HindrancesOf(e.Kind == EntityKind.Chest ? EntityKind.Hero : e.Kind).Bars(Under(w, e));

    /// <summary>Ticks the world, checking after every tick that no body stands on terrain it cannot enter.</summary>
    static void Run(World w, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            w.Tick();
            foreach (var e in w.Entities)
                Assert.False(Barred(w, e), $"tick {w.TickCount}: {e.Kind} {e.Id} on {Under(w, e)} at {e.Pos.X},{e.Pos.Z}");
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

    // Breaks if a move order onto a tile that bars him is taken.
    [Theory]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    public void The_hero_is_not_sent_onto_a_tile_that_bars_him(int x, int z)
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

    // Breaks if a kind without the trait walks, hops or is pushed onto what bars it while it comes round the pool for him.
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

    // Breaks if a crowd's push-apart or slides round one another put one of them on terrain that bars it.
    [Fact]
    public void A_crowd_on_a_narrow_way_is_never_pushed_into_what_bars_them()
    {
        string[] bridge = { "########", "#~~~~~.#", "#......#", "#~~~~~.#", "########" };
        var w = WorldOf(bridge, Centre(1, 2),
            (EntityKind.Banshee, Centre(4, 2)), (EntityKind.Banshee, Centre(4, 2)), (EntityKind.Banshee, Centre(5, 2)), (EntityKind.HollowWarden, Centre(6, 2)));
        w.Immortal = true;
        Run(w, 10 * GameConfig.TickRate);
    }

    // Floor east of x = 3, and two columns of terrain west of it.
    static string[] LedgeOver(char terrain) =>
        new[] { "##########", "#BB......#", "#BB......#", "#BB......#", "##########" }.Select(row => row.Replace('B', terrain)).ToArray();

    // Breaks if a flame creature will not back away into fire, or backs out over what it cannot cross.
    [Theory]
    [InlineData('~', true)]
    [InlineData(':', false)]
    [InlineData('w', false)]
    public void A_shade_backs_only_onto_what_it_crosses(char terrain, bool backsOnto)
    {
        var w = WorldOf(LedgeOver(terrain), Centre(4, 2), (EntityKind.CinderShade, Centre(3, 2)));
        Run(w, GameConfig.TickRate);
        Assert.Equal(backsOnto, Enemies(w).Single().Pos.X < 3f);
    }

    // Breaks if the banshee cannot come straight across water, or comes across what she cannot cross.
    [Theory]
    [InlineData('w', true)]
    [InlineData('~', false)]
    [InlineData(':', false)]
    public void A_banshee_crosses_only_water(char terrain, bool arrives)
    {
        string row = "#." + new string(terrain, 2) + "..#";
        var w = WorldOf(new[] { "#######", row, "#######" }, Centre(1, 1), (EntityKind.Banshee, Centre(5, 1)));
        w.Immortal = true;
        Run(w, 5 * GameConfig.TickRate);
        Assert.Equal(arrives, Enemies(w).Single().Pos.X < 3f);
    }

    // Breaks if terrain stops the hero's shot.
    [Theory]
    [InlineData('~')]
    [InlineData(':')]
    [InlineData('w')]
    public void The_hero_shoots_across(char terrain)
    {
        string row = "#." + new string(terrain, 3) + "..#";
        var w = WorldOf(new[] { "########", row, "########" }, Centre(1, 1), (EntityKind.HollowWarden, Centre(5, 1)));
        var enemy = Enemies(w).Single();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(w.Submit(new Attack(enemy.Id)).Accepted);
        Run(w, w.Balance.Fireball.WindUpTicks + GameConfig.TickRate);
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

    // ---- mud ----

    static float Walked(string middle, int ticks)
    {
        var w = WorldOf(new[] { "########", middle, "########" }, Centre(1, 1));
        float from = w.Hero.Pos.X;
        Assert.True(w.Submit(new MoveTo(Centre(6, 1))).Accepted);
        Run(w, ticks);
        return w.Hero.Pos.X - from;
    }

    // Breaks if mud does not slow him by its share: half the hindrance, half the ground covered.
    [Fact]
    public void The_hero_covers_half_the_ground_in_mud()
    {
        const int Ticks = 6; // still in the first stretch
        Assert.Equal(Walked("#......#", Ticks) / 2f, Walked("#uuuuuu#", Ticks), 3);
    }

    // Breaks if an enemy's own walk, or its hop, ignores mud.
    [Theory]
    [InlineData(EntityKind.HollowWarden)]
    [InlineData(EntityKind.GnashingCoffer)]
    public void An_earth_enemy_comes_slower_through_mud(EntityKind kind)
    {
        float Left(char floor)
        {
            var w = WorldOf(new[] { "#########", "#" + new string(floor, 7) + "#", "#########" }, Centre(1, 1), (kind, Centre(6, 1)));
            w.Immortal = true;
            w.Submit(new SelectWeapon(WeaponKind.Fireball));
            w.Submit(new Attack(Centre(6, 1))); // wakes a disguised one
            var enemy = Enemies(w).Single();
            Run(w, 2 * GameConfig.TickRate);
            return enemy.Pos.GroundDistanceTo(w.Hero.Pos);
        }
        Assert.True(Left('u') > Left('.') + 0.5f, $"{Left('u')} against {Left('.')}");
    }
}
