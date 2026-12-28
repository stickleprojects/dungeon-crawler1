using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Movement;
using Xunit;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Diagnostics.Stress;
using Game.Client.Maps;

namespace Game.Client.Tests.Diagnostics.Stress;

public class StressSpecTests
{
    [Theory]
    [InlineData("8:30", 8, 30)]
    [InlineData("1:0", 1, 0)]
    [InlineData("0:5", 0, 5)]
    [InlineData("20:99", 8, 60)] // clamped: 8 lights in the shader, 60 enemies is the most the map takes
    public void Parses_lights_and_enemies(string s, int l, int e)
    {
        Assert.True(StressSpec.TryParse(s, out var spec));
        Assert.Equal(new StressSpec(l, e), spec);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("8")]
    [InlineData("a:b")]
    [InlineData("-1:3")]
    [InlineData("1:2:3")]
    public void Rejects_bad_text(string? s) => Assert.False(StressSpec.TryParse(s, out _));
}

/// <summary>The real stress room (embedded in this assembly): the tests below check what a stress run needs of it, so they use the real file.</summary>
static class RealStress
{
    public static readonly StressWorld World = new(Level.Load(Rooms.StressMap, new MockFileSystem(), new EmbeddedLevelFiles()));
}

public class StressBotTests
{
    // Breaks if the guard goes: a stress room with no patrol points would then divide by zero in the middle of a run.
    [Fact]
    public void A_bot_without_patrol_points_throws_and_names_the_argument()
    {
        var ex = Assert.Throws<ArgumentException>(() => new StressBot(Array.Empty<Vec3>()));
        Assert.Equal("patrolPoints", ex.ParamName);
    }

    static Balance WithFireStaffWait(int ticks) => Balance.Parse(string.Join("\n", TestBalance.Text.Split('\n').Select(line =>
        line.StartsWith(BalanceKeys.FireballCooldown.Name + " ", StringComparison.Ordinal) ? $"{BalanceKeys.FireballCooldown.Name} = {ticks}" : line)));

    /// <summary>The ticks at which the bot asks for an attack in its first loop, up to the melee part.</summary>
    static List<int> AttackTicks(Balance balance)
    {
        var world = RealStress.World.Create(new StressSpec(1, 1), balance);
        var bot = new StressBot(RealStress.World.Patrol);
        var asked = new List<int>();
        while (world.TickCount <= StressBot.MeleeStartTick)
        {
            foreach (var command in bot.Next(world))
            {
                if (command is Attack) asked.Add(world.TickCount);
                world.Submit(command);
            }
            world.Tick();
        }
        return asked;
    }

    // Breaks if the second cast does not follow the balance file's wait: it would be refused, or come late.
    [Fact]
    public void The_bot_casts_again_when_the_fire_staffs_wait_is_over()
    {
        int wait = (StressBot.MeleeStartTick - StressBot.FireballStartTick) / 2;

        Assert.Equal(new[] { StressBot.FireballStartTick, StressBot.FireballStartTick + wait, StressBot.MeleeStartTick }, AttackTicks(WithFireStaffWait(wait)));
    }

    // Breaks if a wait longer than the fireball part makes the bot take up the staff again during its sword part.
    [Fact]
    public void A_wait_longer_than_the_fireball_part_gives_one_cast()
    {
        int wait = StressBot.MeleeStartTick - StressBot.FireballStartTick + 1;

        Assert.Equal(new[] { StressBot.FireballStartTick, StressBot.MeleeStartTick }, AttackTicks(WithFireStaffWait(wait)));
    }
}

public class StressWorldTests
{
    // Breaks if a stress run loads only what its room's map places (nothing), so its enemies have no sprites.
    [Fact]
    public void A_stress_runs_characters_are_the_hero_and_the_enemy_it_spawns()
    {
        var spawned = RealStress.World.Create(new StressSpec(1, 1), TestBalance.Shipped).Entities.Where(entity => entity.IsEnemy).Select(entity => entity.Kind);

        var looks = RealStress.World.Looks.All.ToArray().Select(slotted => slotted.Look.Id);

        Assert.Equal(spawned.Prepend(EntityKind.Hero).Select(kind => TypeTables.Entity(kind).Look), looks);
    }

    [Fact]
    public void Every_floor_tile_is_reachable_from_the_hero()
    {
        var m = RealStress.World.Map;
        var s = RealStress.World.HeroStart;
        for (int z = 0; z < m.Depth; z++) for (int x = 0; x < m.Width; x++)
                if (m.IsFloor(x, z)) Assert.True(Pathfinder.FindPath(m, (s.TileX, s.TileZ), (x, z)).Found, $"{x},{z}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(60)]
    public void Spawns_exact_count_on_unique_floor_tiles_away_from_the_hero(int n)
    {
        var m = RealStress.World.Map;
        var pts = StressWorld.Spawns(m, RealStress.World.HeroStart, RealStress.World.ChestPositions, n, seed: 3);
        Assert.Equal(n, pts.Count);
        Assert.Equal(n, pts.Select(p => (p.TileX, p.TileZ)).Distinct().Count());
        foreach (var p in pts) { Assert.True(m.IsFloor(p.TileX, p.TileZ)); Assert.True(p.GroundDistanceTo(RealStress.World.HeroStart) >= 2.4f); }
    }

    [Fact]
    public void Spawns_are_repeatable_and_depend_on_the_seed()
    {
        var m = RealStress.World.Map;
        var a = StressWorld.Spawns(m, RealStress.World.HeroStart, RealStress.World.ChestPositions, 20, 5); var b = StressWorld.Spawns(m, RealStress.World.HeroStart, RealStress.World.ChestPositions, 20, 5); var c = StressWorld.Spawns(m, RealStress.World.HeroStart, RealStress.World.ChestPositions, 20, 6);
        Assert.Equal(a, b); Assert.NotEqual(a, c);
    }

    [Fact]
    public void Create_makes_an_immortal_world_with_the_requested_enemies()
    {
        var w = RealStress.World.Create(new StressSpec(4, 12), TestBalance.Shipped);
        Assert.True(w.Immortal);
        Assert.Equal(12, w.Entities.Count(e => e.Kind == EntityKind.Banshee));
        Assert.Equal(RealStress.World.HeroStart.X, w.Hero.Pos.X);
    }

    [Fact]
    public void Patrol_waypoints_are_floor_and_reachable()
    {
        var m = RealStress.World.Map;
        foreach (var p in RealStress.World.Patrol)
        {
            Assert.True(m.IsFloor(p.TileX, p.TileZ));
            Assert.True(Pathfinder.FindPath(m, (RealStress.World.HeroStart.TileX, RealStress.World.HeroStart.TileZ), (p.TileX, p.TileZ)).Found);
        }
    }

    [Fact]
    public void Bot_keeps_the_hero_busy_and_the_same_run_gives_the_same_state()
    {
        ulong Run()
        {
            var w = RealStress.World.Create(new StressSpec(4, 10), TestBalance.Shipped); var bot = new StressBot(RealStress.World.Patrol);
            double moved = 0; var last = w.Hero.Pos;
            for (int i = 0; i < 1800; i++) // 60 s
            {
                foreach (var c in bot.Next(w)) w.Submit(c);
                w.Tick();
                moved += w.Hero.Pos.GroundDistanceTo(last); last = w.Hero.Pos;
            }
            Assert.True(w.Hero.IsAlive);
            Assert.Equal(10, w.Entities.Count(e => e.Kind == EntityKind.Banshee && e.IsAlive));
            Assert.True(moved > 40, $"hero walked only {moved}");
            return w.StateHash();
        }
        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void Bot_fights_and_the_enemies_chase_and_attack()
    {
        var w = RealStress.World.Create(new StressSpec(2, 10), TestBalance.Shipped); var bot = new StressBot(RealStress.World.Patrol);
        bool swung = false, hit = false, shot = false;
        for (int i = 0; i < 1800; i++)
        {
            foreach (var c in bot.Next(w)) w.Submit(c);
            w.Tick();
            foreach (var e in w.DrainEvents()) { swung |= e.Kind == EventKind.MeleeSwing; shot |= e.Kind == EventKind.FireballLaunched; hit |= e.Kind == EventKind.EnemyAttack; }
        }
        Assert.True(swung && shot && hit, $"swing {swung} shot {shot} banshee hit {hit}");
    }

    [Fact]
    public void Bot_with_no_enemies_just_patrols()
    {
        var w = RealStress.World.Create(new StressSpec(1, 0), TestBalance.Shipped); var bot = new StressBot(RealStress.World.Patrol);
        double moved = 0; var last = w.Hero.Pos;
        for (int i = 0; i < 900; i++) { foreach (var c in bot.Next(w)) w.Submit(c); w.Tick(); moved += w.Hero.Pos.GroundDistanceTo(last); last = w.Hero.Pos; }
        Assert.True(moved > 30);
    }
}

public class StressLightTests
{
    [Fact]
    public void Lights_stay_near_the_centre_and_at_a_sensible_height()
    {
        for (int n = 1; n <= 8; n++)
            for (int i = 0; i < n; i++)
                for (float t = 0; t < 30; t += 0.37f)
                {
                    var (x, y, z) = StressLights.Position(i, n, 10f, 12f, t);
                    Assert.True(MathF.Sqrt((x - 10f) * (x - 10f) + (z - 12f) * (z - 12f)) <= StressLights.MaxRadius + 1e-3f);
                    Assert.InRange(y, 0.8f, 2.4f);
                }
    }

    [Fact]
    public void Lights_move_smoothly_and_differ_from_each_other()
    {
        var a = StressLights.Position(2, 8, 5f, 5f, 1f); var b = StressLights.Position(2, 8, 5f, 5f, 1.0333f);
        float step = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
        Assert.InRange(step, 0.001f, 0.35f); // one tick: a short, smooth move
        var pts = Enumerable.Range(0, 8).Select(i => StressLights.Position(i, 8, 5f, 5f, 0f)).Distinct().Count();
        Assert.Equal(8, pts);
        Assert.Equal(StressLights.Position(3, 8, 5f, 5f, 2f), StressLights.Position(3, 8, 5f, 5f, 2f));
    }

    [Fact]
    public void Colours_are_bright_enough_to_register_but_do_not_white_out()
    {
        for (int i = 0; i < 8; i++) { var (r, g, b) = StressLights.Colour(i); Assert.InRange(r + g + b, 1.5f, 3.2f); } // a torch is 5.45; eight of these together stay near that
    }
}

public class RunSummaryTests
{
    [Fact]
    public void Computes_average_worst_percentiles_and_counts()
    {
        var s = new RunSummary();
        for (int i = 0; i < 98; i++) s.Add(16.6, 2.0, 0.5, 0.2);
        s.Add(25.0, 6.0, 1.0, 0.4); s.Add(40.0, 9.0, 3.0, 0.4);
        var r = s.Compute();
        Assert.Equal(100, r.Frames);
        Assert.Equal((98 * 16.6 + 65.0) / 100, r.AvgMs, 6);
        Assert.Equal(40.0, r.WorstMs);
        Assert.Equal(16.6, r.P50Ms);
        Assert.Equal(16.6, r.P95Ms);
        Assert.Equal(25.0, r.P99Ms);   // nearest rank: the 99th of 100
        Assert.Equal(2, r.Over16_7); Assert.Equal(2, r.Over20); Assert.Equal(1, r.Over33);
        Assert.Equal(9.0, r.DrawCpuWorst); Assert.Equal(3.0, r.TickWorst);
        Assert.Equal((98 * 2.0 + 15.0) / 100, r.DrawCpuAvg, 6);
    }

    [Fact]
    public void Empty_summary_is_all_zero_and_the_line_is_parseable()
    {
        var r = new RunSummary().Compute();
        Assert.Equal(0, r.Frames); Assert.Equal(0.0, r.AvgMs);
        var s = new RunSummary(); s.Add(16.7, 3, 1, 0.5);
        string line = s.Compute().Line("lights=4 enemies=10");
        Assert.StartsWith("STRESS_SUMMARY ", line);
        Assert.Contains("frames=1", line); Assert.Contains("avg=16.70", line); Assert.Contains("lights=4", line);
    }
}

public class StressChestTests
{
    [Fact]
    public void No_enemy_spawns_on_any_of_several_chests()
    {
        var map = RealStress.World.Map;
        var hero = RealStress.World.HeroStart;
        // Put the chests where enemies would otherwise spawn, so the test fails if any one chest is ignored.
        var chests = StressWorld.Spawns(map, hero, [], count: 3, seed: StressWorld.Seed);

        var spawns = StressWorld.Spawns(map, hero, chests, count: 20, seed: StressWorld.Seed);

        Assert.DoesNotContain(spawns, spawn => chests.Contains(spawn));
    }

    [Fact]
    public void Stress_world_has_one_chest_on_a_floor_tile_that_no_enemy_shares()
    {
        var w = RealStress.World.Create(new StressSpec(8, 60), TestBalance.Shipped);
        var chests = w.Entities.Where(e => e.Kind == EntityKind.Chest).ToList();
        Assert.Single(chests);
        Assert.True(w.Map.IsFloor(chests[0].Pos.TileX, chests[0].Pos.TileZ));
        Assert.DoesNotContain(w.Entities.Where(e => e.Kind == EntityKind.Banshee), e => e.Pos.TileX == chests[0].Pos.TileX && e.Pos.TileZ == chests[0].Pos.TileZ);
    }
}

public class StressInfoTests
{
    static readonly LoadedMap Room = new(TileMap.FromRows("###", "#.#"), new[]
    {
        new MapObject(MapObjectTypes.HeroStart, new Vec3(1.5f, 0, 1.5f), Facing.South),
        new MapObject(MapObjectTypes.PatrolPoint, new Vec3(1.5f, 0, 1.5f), Facing.South),
        new MapObject(MapObjectTypes.PatrolPoint, new Vec3(1.5f, 0, 1.5f), Facing.South),
    });

    // The same extraction tools/phone-stress.sh uses: ` key=value`, the value running to the next space.
    static string? Field(string line, string key)
    {
        var m = System.Text.RegularExpressions.Regex.Match(line, " " + key + "=([^ ]*)");
        return m.Success ? m.Groups[1].Value : null;
    }

    [Fact]
    public void The_room_keys_come_from_the_loaded_map()
    {
        string keys = StressInfo.MapKeys("some-room.tmj", Room);
        Assert.Equal("some-room.tmj", Field(" " + keys, "map"));
        Assert.Equal("3", Field(" " + keys, "mapWidth"));
        Assert.Equal("2", Field(" " + keys, "mapDepth"));
        Assert.Equal("5", Field(" " + keys, "wallTiles"));
        Assert.Equal("hero_start:1,patrol_point:2", Field(" " + keys, "objects"));
        Assert.Equal(Room.ContentHash().ToString("x16"), Field(" " + keys, "mapHash"));
    }

    [Fact]
    public void The_summary_line_keeps_the_old_keys_and_adds_the_room_keys_without_breaking_them()
    {
        var s = new RunSummary(); s.Add(16.7, 5, 0.1, 0.2);
        string line = s.Compute().Line("lights=4 enemies=10 " + StressInfo.MapKeys("some-room.tmj", Room));
        Assert.NotNull(Field(line, "avg"));                 // the keys the phone script reads are still found
        Assert.NotNull(Field(line, "sceneAvg"));
        Assert.Equal("4", Field(line, "lights"));
        Assert.Equal("some-room.tmj", Field(line, "map"));
        Assert.Null(Field(line, "mapHash2"));
    }

    [Fact]
    public void No_room_value_contains_a_space()
    {
        string keys = StressInfo.MapKeys("some-room.tmj", Room);
        foreach (var pair in keys.Split(' ')) Assert.Contains('=', pair);   // every space-separated piece is one key=value
    }

    [Fact]
    public void The_stress_rooms_keys_are_computed_from_its_map_file()
    {
        string keys = RealStress.World.Level.Keys();
        Assert.Equal(RealStress.World.Level.ContentHash().ToString("x16"), Field(" " + keys, "mapHash"));
        Assert.Equal(RealStress.World.Map.Width.ToString(), Field(" " + keys, "mapWidth"));
    }
}
