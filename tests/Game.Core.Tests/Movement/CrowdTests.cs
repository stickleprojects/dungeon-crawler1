using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Movement;

/// <summary>Enemy spacing as it shows in a running world. The hero is immortal, so a crowd can be left to settle.</summary>
public class CrowdTests
{
    /// <summary>How much closer than the minimum a settled or queued pair may be (units).</summary>
    const float Tolerance = 0.05f;
    static readonly float Least = TestBalance.Shipped.EnemyOf(EntityKind.Banshee).Spacing - Tolerance;
    /// <summary>Ticks for a crowd to arrive and settle (20 s).</summary>
    const int SettleTicks = 600;
    const float Still = 0.001f;

    static readonly TileMap _openMap = TestWorlds.Map(TestWorlds.OpenRoom(16, 16));
    static readonly Vec3 _middle = new(8.5f, 0f, 8.5f);

    static World Crowd(TileMap map, Vec3 hero, IEnumerable<Vec3> banshees)
    {
        var w = TestWorlds.World(map, hero, banshees: banshees.ToList());
        w.Immortal = true;
        return w;
    }

    /// <summary>Wakes them all, those the walls hide the hero from too.</summary>
    static World Awake(World w)
    {
        Enemies(w).ForEach(e => e.Brain!.Become(BrainState.Approach));
        return w;
    }

    /// <summary>Banshees on the tiles of a ring round <see cref="_middle"/>, 3 to 5 units out.</summary>
    static IEnumerable<Vec3> Ring(int count) => Enumerable.Range(0, count).Select(i =>
    {
        float angle = i * MathF.PI * 2f / count, radius = i % 2 == 0 ? 3f : 5f;
        return new Vec3(MathF.Floor(_middle.X + MathF.Cos(angle) * radius) + 0.5f, 0f, MathF.Floor(_middle.Z + MathF.Sin(angle) * radius) + 0.5f);
    });

    static List<Entity> Enemies(World w) => w.Entities.Where(e => e.Kind == EntityKind.Banshee && e.IsAlive).ToList();

    static float Closest(World w)
    {
        var all = Enemies(w);
        return all.SelectMany((a, i) => all.Skip(i + 1).Select(b => a.Pos.GroundDistanceTo(b.Pos))).Min();
    }

    static void Run(World w, int ticks, Action? each = null)
    {
        for (int t = 0; t < ticks; t++)
        {
            w.Tick();
            each?.Invoke();
        }
    }

    // Breaks if enemies chasing a still hero stack up again.
    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(20)]
    public void A_crowd_round_a_still_hero_ends_the_minimum_apart(int count)
    {
        var w = Crowd(_openMap, _middle, Ring(count));
        Run(w, SettleTicks);
        Assert.True(Closest(w) >= Least, $"closest pair {Closest(w)}");
    }

    // Breaks if slides or pushes keep undoing each other (the crowd shuffles or shakes for ever).
    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(20)]
    public void A_settled_crowd_does_not_move(int count)
    {
        var w = Crowd(_openMap, _middle, Ring(count));
        Run(w, SettleTicks);
        var rest = Enemies(w).Select(e => e.Pos).ToList();
        Run(w, GameConfig.TickRate * 5, () => Assert.All(Enemies(w).Zip(rest), p => Assert.True(p.First.Pos.GroundDistanceTo(p.Second) <= Still, $"enemy {p.First.Id} moved")));
    }

    // Breaks if those behind wait in line instead of going round to the free sides of the hero.
    [Fact]
    public void A_row_spreads_round_the_hero()
    {
        var w = Crowd(_openMap, _middle, Enumerable.Range(0, 4).Select(i => new Vec3(10.5f + i, 0f, 8.5f)));
        Run(w, SettleTicks);
        var sides = Enemies(w).Where(e => e.Brain!.State == BrainState.Attack).Select(e => e.Pos.Z - _middle.Z).ToList();
        Assert.True(sides.Count >= 3, $"{sides.Count} attack");
        Assert.Contains(sides, z => z > TestBalance.Shipped.EnemyOf(EntityKind.Banshee).Spacing / 2);
        Assert.Contains(sides, z => z < -TestBalance.Shipped.EnemyOf(EntityKind.Banshee).Spacing / 2);
    }

    // Breaks if a one-tile gap jams: enemies waiting for each other in it or in front of it. The hero stands 3 units past the gap,
    // so the first to attack does not plug it.
    [Fact]
    public void A_group_gets_through_a_one_tile_gap_and_attacks()
    {
        const int WallRow = 3;
        var map = TestWorlds.Map(
            "...........",
            "...........",
            "...........",
            "#####.#####",
            "...........",
            "...........",
            "...........",
            "...........");
        var w = Awake(Crowd(map, new Vec3(5.5f, 0f, 6.5f), new[] { 3.5f, 4.5f, 5.5f, 6.5f, 7.5f }.Select(x => new Vec3(x, 0f, 1.5f))));
        var attackers = new HashSet<EntityId>();
        Run(w, SettleTicks, () => attackers.UnionWith(w.DrainEvents().Where(e => e.Kind == EventKind.EnemyAttack).Select(e => e.EntityId)));
        Assert.All(Enemies(w), e => Assert.True(e.Pos.TileZ > WallRow, $"enemy {e.Id} is still behind the wall at {e.Pos}"));
        Assert.True(attackers.Count >= 3, $"{attackers.Count} attacked");
    }

    // Breaks if a queue closes up in a corridor, where there is no way round.
    [Fact]
    public void Queued_enemies_in_a_corridor_stay_apart()
    {
        var map = TestWorlds.Map("##########", "..........", "##########");
        var w = Crowd(map, new Vec3(1.5f, 0f, 1.5f), new[] { 3.5f, 4.5f, 5.5f, 6.5f }.Select(x => new Vec3(x, 0f, 1.5f)));
        Run(w, SettleTicks, () => Assert.True(Closest(w) >= Least, $"tick {w.TickCount}: closest pair {Closest(w)}"));
        Assert.Single(Enemies(w), e => e.Brain!.State == BrainState.Attack);
    }

    static readonly TileMap _pillars = TestWorlds.Map(
        "##########",
        "#........#",
        "#..#..#..#",
        "#........#",
        "#.##..#..#",
        "#.....#..#",
        "#..#.....#",
        "#........#",
        "##########");

    static World PillarCrowd() => Awake(Crowd(_pillars, new Vec3(1.5f, 0f, 1.5f),
        new Vec3[] { new(3.5f, 0f, 3.5f), new(4.5f, 0f, 3.5f), new(3.5f, 0f, 1.5f), new(4.5f, 0f, 1.5f), new(5.5f, 0f, 3.5f), new(5.5f, 0f, 1.5f), new(1.5f, 0f, 5.5f), new(2.5f, 0f, 5.5f), new(4.5f, 0f, 5.5f), new(1.5f, 0f, 3.5f) }));

    /// <summary>No wall tile within the clearance (a circle), measured here independently of the code under test.</summary>
    static bool HasRoom(TileMap map, Vec3 p)
    {
        float c = GameConfig.BansheeWallClearance - Still;
        for (int x = -1; x <= map.Width; x++)
            for (int z = -1; z <= map.Depth; z++)
            {
                if (map.IsFloor(x, z)) continue;
                if (p.GroundDistanceTo(new Vec3(Math.Clamp(p.X, x, x + 1), 0f, Math.Clamp(p.Z, z, z + 1))) < c) return false;
            }
        return true;
    }

    // Breaks if a slide or push ends in a wall or closer to it than the clearance.
    [Fact]
    public void No_enemy_leaves_the_floor_or_loses_clearance_beside_walls()
    {
        var w = PillarCrowd();
        Run(w, SettleTicks, () => Assert.All(Enemies(w), e => Assert.True(HasRoom(_pillars, e.Pos), $"tick {w.TickCount}: enemy {e.Id} at {e.Pos}")));
    }

    // Breaks if an enemy pushed into another tile walks its old path from there, through the corner of a wall.
    [Fact]
    public void No_step_crosses_a_wall_after_a_push_into_another_tile()
    {
        var w = PillarCrowd();
        var before = Enemies(w).Select(e => e.Pos).ToList();
        Run(w, SettleTicks, () =>
        {
            var now = Enemies(w).Select(e => e.Pos).ToList();
            Assert.All(before.Zip(now), s => Assert.True(_pillars.LineClear(s.First.X, s.First.Z, s.Second.X, s.Second.Z), $"tick {w.TickCount}: {s.First} to {s.Second}"));
            before = now;
        });
    }

    // Breaks if enemies on the same spot stay merged, or the maths gives NaN.
    [Fact]
    public void Two_on_one_point_separate()
    {
        var spot = new Vec3(3.5f, 0f, 3.5f);
        var w = Crowd(_openMap, new Vec3(13.5f, 0f, 13.5f), new[] { spot, spot }); // too far to wake them
        Run(w, GameConfig.TickRate * 2);
        Assert.True(Closest(w) >= Least, $"closest pair {Closest(w)}");
    }

    // Breaks if the dead still take up room: in a corridor the one behind could never reach the hero.
    [Fact]
    public void A_dead_enemy_blocks_nobody()
    {
        var map = TestWorlds.Map("########", "........", "########");
        var w = Crowd(map, new Vec3(1.5f, 0f, 1.5f), new[] { new Vec3(2.5f, 0f, 1.5f), new Vec3(5.5f, 0f, 1.5f) });
        var front = Enemies(w)[0];
        var back = Enemies(w)[1];
        Run(w, GameConfig.TickRate * 3);
        w.Immortal = false;
        w.Submit(new Attack(front.Id));
        Run(w, GameConfig.TickRate * 3);
        Assert.False(front.IsAlive);
        Assert.Equal(BrainState.Attack, back.Brain!.State);
    }

    // Breaks if spacing keeps one fireball from hurting a bunch.
    [Fact]
    public void One_fireball_still_splashes_a_group()
    {
        var w = Crowd(_openMap, _middle, Ring(10));
        Run(w, SettleTicks);
        var target = Enemies(w).First(e => e.Brain!.State == BrainState.Attack);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(target.Id));
        var hurt = new HashSet<EntityId>();
        Run(w, GameConfig.TickRate, () => hurt.UnionWith(w.DrainEvents().Where(e => e.Kind == EventKind.EntityDamaged && e.EntityId != w.Hero.Id).Select(e => e.EntityId)));
        Assert.True(hurt.Count >= 2, $"hurt {hurt.Count}");
    }

    // Breaks if spacing uses anything that is not in the world state (order of a set, a random draw, a clock).
    [Fact]
    public void The_same_crowd_run_twice_hashes_the_same_on_every_tick()
    {
        List<ulong> Hashes()
        {
            var w = Crowd(_openMap, _middle, Ring(20));
            var hashes = new List<ulong>();
            Run(w, SettleTicks, () => hashes.Add(w.StateHash()));
            return hashes;
        }
        Assert.Equal(Hashes(), Hashes());
    }
}
