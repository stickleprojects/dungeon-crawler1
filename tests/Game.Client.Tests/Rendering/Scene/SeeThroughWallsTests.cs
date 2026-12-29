using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Rendering.Scene;

namespace Game.Client.Tests.Rendering.Scene;

public class SeeThroughWallsTests
{
    const char LowWall = 'l', HighWall = 'H';
    const float TinyReach = 0.01f; // no tile centre is this close to a hero who stands off one, so floor plays no part
    const int Size = TestWorlds.RoomSize;
    const float Alpha = 0f;
    const int MaxTicks = 300; // an adjacent chest opens, and an adjacent banshee dies, well inside this

    /// <summary>The wall of most tests, and a thing two tiles straight behind it, where the wall hides it.</summary>
    const int WallX = 7, WallZ = 7;
    static readonly Vec3 _behind = new(5.5f, 0f, 5.5f), _inFront = new(8.5f, 0f, 8.5f);
    /// <summary>Far from the wall, and off the centre of its tile.</summary>
    static readonly Vec3 _aside = new(1.2f, 0f, 12.2f);

    readonly AnyInput _any;

    public SeeThroughWallsTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static Balance Reaching(float units) =>
        Balance.Parse(Regex.Replace(TestBalance.Text, @"fire_staff\.range\s*=\s*[\d.]+", FormattableString.Invariant($"fire_staff.range = {units}")));

    static string[] Room(char wall, params (int X, int Z)[] walls)
    {
        var rows = Enumerable.Range(0, Size).Select(_ => new string('.', Size).ToCharArray()).ToArray();
        foreach (var (x, z) in walls) rows[z][x] = wall;
        return rows.Select(row => new string(row)).ToArray();
    }

    WorldSession Session(string[] rows, Vec3 hero, float reach, IEnumerable<EnemyPlacement>? enemies = null, IReadOnlyList<Vec3>? chests = null, ChestContents? gift = null)
    {
        ulong seed = _any.AnyWorldSeed();
        return new WorldSession(() => new World(new WorldSetup(TileMap.FromRows(rows), seed, hero, (enemies ?? []).ToList(), chests ?? new List<Vec3>(), Reaching(reach))
        {
            ChestGifts = gift is ChestContents given ? new Dictionary<int, ChestContents> { [0] = given } : new Dictionary<int, ChestContents>(),
            SwordOnly = gift == ChestContents.FireStaff, // as on a map: with the staff already he would be given a potion
        }), smooth: false, _ => { }, null);
    }

    static SeeThroughWalls Chosen(WorldSession session)
    {
        var walls = new SeeThroughWalls(session);
        walls.Choose(Alpha);
        return walls;
    }

    static EnemyPlacement Banshee(Vec3 at) => new(EntityKind.Banshee, at);

    // Breaks if a monster behind a wall stays hidden.
    [Fact]
    public void A_wall_in_front_of_a_monster_is_seen_through()
    {
        var session = Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach, [Banshee(_behind)]);

        Assert.True(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if a wall is thinned for a monster that is drawn over it.
    [Fact]
    public void A_wall_behind_a_monster_is_left_whole()
    {
        var session = Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach, [Banshee(_inFront)]);

        Assert.False(Chosen(session).Hides(WallX, WallZ));
    }

    // A banshee floats, so a low wall hides less of it than of a chest, which stands on the floor.
    // Breaks if low walls are left out, though one right in front of a chest hides its foot.
    [Fact]
    public void A_low_wall_right_in_front_of_a_chest_is_seen_through()
    {
        var session = Session(Room(LowWall, (WallX, WallZ)), _aside, TinyReach, chests: [new Vec3(6.5f, 0f, 6.5f)]);

        Assert.True(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if the wall's height is not used: a low wall this far in front covers nothing of the chest.
    [Fact]
    public void A_low_wall_too_short_to_cover_a_chest_behind_it_is_left_whole()
    {
        var session = Session(Room(LowWall, (WallX, WallZ)), _aside, TinyReach, chests: [_behind]);

        Assert.False(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if the overlap across the picture is not checked: every wall in front of something would fade.
    [Fact]
    public void A_wall_off_to_the_side_of_a_monster_is_left_whole()
    {
        // Two across from the monster: the nearest place to the side where the wall and it do not overlap.
        var session = Session(Room(HighWall, (WallX + 1, WallZ - 1)), _aside, TinyReach, [Banshee(_behind)]);

        Assert.False(Chosen(session).Hides(WallX + 1, WallZ - 1));
    }

    // Breaks if a dead monster still thins the walls.
    [Fact]
    public void A_dead_monster_thins_no_wall()
    {
        var hero = new Vec3(4.4f, 0f, 5.5f);
        var session = Session(Room(HighWall, (WallX, WallZ)), hero, TinyReach, [Banshee(_behind)]);
        var banshee = session.World.Entities.Single(entity => entity.IsEnemy);
        session.World.Submit(new Attack(banshee.Id));
        for (int tick = 0; tick < MaxTicks && banshee.IsAlive; tick++) session.World.Tick();
        Assert.False(banshee.IsAlive);

        Assert.False(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if a chest behind a wall stays hidden.
    [Fact]
    public void A_wall_in_front_of_a_closed_chest_is_seen_through()
    {
        var session = Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach, chests: [_behind]);

        Assert.True(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if a disguised enemy, which is no enemy to the hero, is missed: a hidden "chest" would give it away by staying hidden.
    [Fact]
    public void A_wall_in_front_of_a_disguised_coffer_is_seen_through()
    {
        var session = Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach, [new EnemyPlacement(EntityKind.GnashingCoffer, _behind)]);
        Assert.True(session.World.Entities.Single(entity => entity.Kind == EntityKind.GnashingCoffer).IsDisguised);

        Assert.True(Chosen(session).Hides(WallX, WallZ));
    }

    // A chest at (6, 6) with a wall on every side but the hero's, so that what it gives can only lie on its own tile.
    static readonly Vec3 _pocket = new(6.5f, 0f, 6.5f), _besideThePocket = new(5.4f, 0f, 6.5f); // off its tile's centre, out of the tiny reach

    WorldSession OpenedChestInAPocket(ChestContents gift)
    {
        var rows = Room(HighWall, (5, 5), (6, 5), (7, 5), (7, 6), (5, 7), (6, 7), (7, 7));
        var session = Session(rows, _besideThePocket, TinyReach, chests: [_pocket], gift: gift);
        var chest = session.World.Entities.Single(entity => entity.LooksLikeChest);
        session.World.Submit(new OpenChest(chest.Id));
        for (int tick = 0; tick < MaxTicks && !chest.IsOpened; tick++) session.World.Tick();
        Assert.True(chest.IsOpened);
        return session;
    }

    // Breaks if a potion dropped behind a wall stays hidden.
    [Fact]
    public void A_wall_in_front_of_a_potion_on_the_floor_is_seen_through()
    {
        var session = OpenedChestInAPocket(ChestContents.HealingPotion);
        Assert.Equal(_pocket, Assert.Single(session.World.Pickups).Pos);

        Assert.True(Chosen(session).Hides(7, 7));
    }

    // Breaks if an opened chest still thins the walls: there is nothing left to find there.
    [Fact]
    public void An_opened_chest_thins_no_wall()
    {
        var session = OpenedChestInAPocket(ChestContents.FireStaff);
        Assert.Empty(session.World.Pickups);

        Assert.False(Chosen(session).Hides(7, 7));
    }

    // Breaks if floor the fire staff reaches stays hidden, so that it cannot be tapped.
    [Theory]
    [InlineData(HighWall)]
    [InlineData(LowWall)]
    public void A_wall_that_hides_floor_within_the_fire_staffs_range_is_seen_through(char wall)
    {
        var session = Session(Room(wall, (WallX, WallZ)), _behind, TestBalance.Shipped.Fireball.Range);

        Assert.True(Chosen(session).Hides(WallX, WallZ));
    }

    // Breaks if the range is not the balance file's: the same wall and hero, with a short staff and a long one.
    [Theory]
    [InlineData(7f, false)]
    [InlineData(20f, true)]
    public void The_floor_that_counts_is_what_the_balance_file_lets_the_staff_reach(float reach, bool seenThrough)
    {
        var session = Session(Room(HighWall, (12, 12)), new Vec3(1.5f, 0f, 1.5f), reach);

        Assert.Equal(seenThrough, Chosen(session).Hides(12, 12));
    }

    // Breaks if walls with no floor behind them fade: the back walls of the map would go thin for nothing.
    [Fact]
    public void A_wall_with_no_floor_behind_it_is_left_whole()
    {
        var session = Session(Room(HighWall, (0, 0)), new Vec3(1.5f, 0f, 1.5f), TestBalance.Shipped.Fireball.Range);

        Assert.False(Chosen(session).Hides(0, 0));
    }

    // Breaks if a choice outlives its frame, so that walls stay faded after the thing behind them has gone.
    [Fact]
    public void Choosing_again_forgets_the_walls_faded_round_the_hero()
    {
        var walls = Chosen(Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach));
        walls.AddFadedRoundHero(WallX, WallZ);
        Assert.True(walls.Contains(WallX, WallZ));

        walls.Choose(Alpha);

        Assert.False(walls.Contains(WallX, WallZ));
    }

    // Breaks if a tap off the map, or before the first frame, throws instead of passing no wall.
    [Fact]
    public void Nothing_is_seen_through_off_the_map_or_before_the_first_choice()
    {
        var session = Session(Room(HighWall, (WallX, WallZ)), _aside, TinyReach, [Banshee(_behind)]);
        var walls = new SeeThroughWalls(session);
        Assert.False(walls.Contains(WallX, WallZ));

        walls.Choose(Alpha);

        Assert.False(walls.Contains(-1, WallZ));
        Assert.False(walls.Contains(WallX, Size));
    }
}
