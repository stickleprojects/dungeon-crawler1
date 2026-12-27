using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>The beast that lives in lava. The hero is placed by hand, so each test controls where he is.</summary>
public class SlagCrawlerTests
{
    /// <summary>A pool of lava five tiles wide at the west end of an open floor.</summary>
    static readonly string[] _pool =
    {
        "################",
        "#~~~~~.........#",
        "#~~~~~.........#",
        "#~~~~~.........#",
        "#~~~~~.........#",
        "#~~~~~.........#",
        "################",
    };

    static readonly string[] _stone =
    {
        "################",
        "#..............#",
        "#..............#",
        "#..............#",
        "################",
    };

    const float Row = 3.5f;

    static EnemyType Type => TestBalance.Shipped.EnemyOf(EntityKind.SlagCrawler);
    static HomeGround Home => Type.Home!;

    static Vec3 At(float x, float z = Row) => new(x, 0f, z);

    static World WorldOf(string[] rows, Vec3 hero, Vec3 crawler, Balance? balance = null) =>
        new(new WorldSetup(TestWorlds.Map(rows), 1, hero, new[] { new EnemyPlacement(EntityKind.SlagCrawler, crawler) },
            Array.Empty<Vec3>(), balance ?? TestBalance.Shipped));

    /// <summary>The shipped balance with some settings changed.</summary>
    static Balance WithSettings(params (BalanceKey Key, int Value)[] changed) => Balance.Parse(changed.Aggregate(TestBalance.Text, (text, setting) =>
        Regex.Replace(text, $@"^{Regex.Escape(setting.Key.Name)} *= *\d+", $"{setting.Key.Name} = {setting.Value}", RegexOptions.Multiline)));

    static Entity Crawler(World w) => w.Entities.Single(e => e.Kind == EntityKind.SlagCrawler);

    static bool InLava(World w, Vec3 pos) => w.Map.TerrainAt(pos.TileX, pos.TileZ) == TerrainType.Fire;

    static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    /// <summary>Sword blows until it is under its retreat share; the hero is left immortal so its bites do not end the test.</summary>
    static void Wound(World w)
    {
        w.Immortal = false;
        var crawler = Crawler(w);
        w.Submit(new Attack(crawler.Id));
        for (int i = 0; i < GameConfig.TickRate * 20 && crawler.Hp * 100 >= crawler.MaxHp * Home.RetreatPercent; i++) w.Tick();
        Assert.True(crawler.Hp * 100 < crawler.MaxHp * Home.RetreatPercent && crawler.IsAlive);
        w.Submit(new MoveTo(w.Hero.Pos)); // stop swinging
        w.DrainEvents();
    }

    /// <summary>Each step it takes over a few ticks, in units a second.</summary>
    static float SpeedOverATick(World w)
    {
        var before = Crawler(w).Pos;
        w.Tick();
        return Crawler(w).Pos.GroundDistanceTo(before) / GameConfig.TickSeconds;
    }

    [Fact]
    public void It_waits_while_the_hero_is_beyond_its_aggro_range()
    {
        var w = WorldOf(_stone, At(1.5f, 2.5f), At(1.5f + Type.AggroRange + 1f, 2.5f));
        Run(w, GameConfig.TickRate);
        Assert.Equal(BrainState.Idle, Crawler(w).Brain!.State);
    }

    [Fact]
    public void It_wades_faster_than_it_walks()
    {
        var w = WorldOf(_pool, At(8.5f), At(2.5f));
        w.Tick(); // it notices him
        Assert.Equal(Home.Speed, SpeedOverATick(w), 2);
        for (int i = 0; i < GameConfig.TickRate * 3 && InLava(w, Crawler(w).Pos); i++) w.Tick();
        Assert.Equal(Type.Speed, SpeedOverATick(w), 2);
    }

    [Fact]
    public void It_warns_then_bites_a_hero_who_stands_still()
    {
        var w = WorldOf(_stone, At(3.5f, 2.5f), At(4.5f, 2.5f));
        var events = Run(w, Type.WindUpTicks + 2);
        var warning = Assert.Single(events, e => e.Kind == EventKind.EnemyWindUp);
        var bite = Assert.Single(events, e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id);
        Assert.Equal(Type.WindUpTicks, bite.Tick - warning.Tick);
    }

    [Fact]
    public void Badly_hurt_it_goes_back_into_the_lava_and_heals_until_whole()
    {
        var w = WorldOf(_pool, At(9.5f), At(8.5f));
        Wound(w);
        w.Submit(new MoveTo(At(14.5f))); // well out of its way
        var crawler = Crawler(w);
        for (int i = 0; i < GameConfig.TickRate * 6 && !InLava(w, crawler.Pos); i++) w.Tick();
        Assert.True(InLava(w, crawler.Pos));
        int hp = crawler.Hp;
        Assert.True(hp < crawler.MaxHp);
        Run(w, Home.HealIntervalTicks * 3);
        Assert.Equal(Math.Min(crawler.MaxHp, hp + 3), crawler.Hp);
        Run(w, Home.HealIntervalTicks * crawler.MaxHp);
        Assert.Equal(crawler.MaxHp, crawler.Hp);
    }

    // Breaks if it stands out the rest of its bite's cooldown where it is, as one with no home does.
    [Fact]
    public void Badly_hurt_after_a_bite_it_leaves_at_once()
    {
        // A cooldown far longer than it takes to wound it, so it is still standing after its first bite.
        var balance = WithSettings((BalanceKeys.Enemy(TypeTables.Entity(EntityKind.SlagCrawler).Name).AttackCooldown, 900));
        var w = WorldOf(_pool, At(9.5f), At(8.5f), balance);
        var brain = Crawler(w).Brain!;
        for (int i = 0; i < GameConfig.TickRate * 3 && brain.State != BrainState.Recover; i++) w.Tick();
        Assert.Equal(BrainState.Recover, brain.State);
        Wound(w);
        w.Submit(new MoveTo(At(14.5f)));
        var before = Crawler(w).Pos;
        Run(w, 3);
        Assert.True(Crawler(w).Pos.X < before.X);
    }

    // Breaks if it rests anywhere a hero on stone can reach it with his sword, a corner of the bank included.
    [Fact]
    public void It_rests_out_of_a_swords_way()
    {
        var w = WorldOf(_pool, At(9.5f), At(8.5f));
        Wound(w);
        w.Submit(new MoveTo(At(14.5f)));
        Run(w, GameConfig.TickRate * 3);
        var rest = Crawler(w).Pos;
        var stone = from x in Enumerable.Range(0, w.Map.Width)
                    from z in Enumerable.Range(0, w.Map.Depth)
                    where w.Map.IsFloor(x, z) && w.Map.TerrainAt(x, z) == TerrainType.Open
                    select rest.GroundDistanceTo(At(Math.Clamp(rest.X, x, x + 1), Math.Clamp(rest.Z, z, z + 1)));
        Assert.All(stone, distance => Assert.True(distance > TestBalance.Shipped.Sword.Range));
    }

    // Breaks if two that are hurt make for the same spot, so that the second is stopped short of the lava.
    [Fact]
    public void Two_badly_hurt_ones_both_get_into_the_lava()
    {
        var keys = BalanceKeys.Enemy(TypeTables.Entity(EntityKind.SlagCrawler).Name);
        var balance = WithSettings((keys.RetreatPercent, 100), (keys.HealInterval, 1000));
        // One column of lava and the two in a line to it: stopped behind the first, the second would be on stone.
        var rows = new[] { "###############", "#~............#", "#~............#", "#~............#", "#~............#", "#~............#", "###############" };
        var w = new World(new WorldSetup(TestWorlds.Map(rows), 1, At(8.5f, 1.5f),
            new[] { new EnemyPlacement(EntityKind.SlagCrawler, At(7.5f, 3.5f)), new EnemyPlacement(EntityKind.SlagCrawler, At(9.5f, 3.5f)) },
            Array.Empty<Vec3>(), balance));
        var crawlers = w.Entities.Where(e => e.Kind == EntityKind.SlagCrawler).ToList();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        foreach (var crawler in crawlers)
        {
            w.Submit(new Attack(crawler.Id));
            for (int i = 0; i < GameConfig.TickRate * 2 && crawler.Hp == crawler.MaxHp; i++) w.Tick();
        }
        Assert.All(crawlers, c => Assert.True(c.Hp < c.MaxHp && c.IsAlive));
        w.Submit(new MoveTo(At(13.5f, 1.5f)));
        Run(w, GameConfig.TickRate * 6);
        Assert.All(crawlers, c => Assert.True(InLava(w, c.Pos)));
    }

    // Breaks if lava it has no way to is taken for a refuge, and it stands there instead of fighting.
    [Fact]
    public void With_lava_it_cannot_reach_it_fights_on()
    {
        var rows = new[] { "################", "#~#............#", "#~#............#", "################" };
        var w = WorldOf(rows, At(5.5f, 1.5f), At(6.5f, 1.5f));
        Wound(w);
        var events = Run(w, Type.AttackCooldown * 2);
        Assert.Null(Crawler(w).Brain!.Refuge);
        Assert.Contains(events, e => e.Kind == EventKind.EnemyWindUp);
    }

    [Fact]
    public void A_hero_between_it_and_the_lava_is_fought()
    {
        var w = WorldOf(_pool, At(9.5f), At(8.5f));
        Wound(w);
        w.Submit(new MoveTo(At(6.2f))); // round to its lava side
        Run(w, GameConfig.TickRate * 2);
        var events = Run(w, Type.AttackCooldown);
        Assert.Contains(events, e => e.Kind == EventKind.EnemyWindUp);
        Assert.False(InLava(w, Crawler(w).Pos));
    }

    [Fact]
    public void With_no_lava_it_fights_on_and_does_not_heal()
    {
        var w = WorldOf(_stone, At(3.5f, 2.5f), At(4.5f, 2.5f));
        Wound(w);
        int hp = Crawler(w).Hp;
        var events = Run(w, Type.AttackCooldown * 2);
        Assert.Null(Crawler(w).Brain!.Refuge);
        Assert.Contains(events, e => e.Kind == EventKind.EnemyWindUp);
        Assert.Equal(hp, Crawler(w).Hp);
    }
}
