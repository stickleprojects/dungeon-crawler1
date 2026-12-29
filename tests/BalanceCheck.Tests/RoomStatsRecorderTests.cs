using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Bots;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class RoomStatsRecorderTests
{
    static Vec3 At(int x, int z) => new(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre);

    /// <summary>An open hall of one room, with the hero and some banshees in it and the goal chest at its far end.</summary>
    static SimulatedGameResult Played(BotKind bot, int banshees, Rectangle room, out GameResult result)
    {
        var map = TileMap.FromRows(Enumerable.Repeat(new string('.', 12), 8).ToArray());
        var enemies = Enumerable.Range(0, banshees).Select(i => new EnemyPlacement(EntityKind.Banshee, At(5 + i % 3, 2 + i / 3))).ToList();
        var setup = new WorldSetup(map, 1, At(1, 3), enemies, [At(10, 3)], TestBalance.Shipped) { GoalChest = 0 };
        var recorder = new RoomStatsRecorder([new Room(1, room)]);
        World? played = null;
        result = BotGame.Play(setup, BotSettings.For(bot), afterTick: (world, events) =>
        {
            played = world;
            recorder.RecordTick(world, events);
        });
        return recorder.CountEndInLastRoom(played!, result);
    }

    // Breaks if health lost is missed, counted twice, or given to the wrong monster or place.
    [Fact]
    public void Health_the_hero_loses_is_counted_in_his_room()
    {
        var game = Played(BotKind.Regular, 3, new Rectangle(0, 0, 12, 8), out var result);

        long lost = game.RoomTallies[0].HitPointsLostByMonster[EntityKind.Banshee];
        Assert.True(lost > 0);
        Assert.Equal(TestBalance.Shipped.Hero.Hp - result.HeroHp, lost);
        Assert.Equal(result.Ticks, game.RoomTallies[0].TicksSpent);
        Assert.Equal(0, game.RoomTallies[1].TicksSpent);
    }

    // Breaks if a death is not put down to the monster that struck the last blow, or is counted more than once.
    [Fact]
    public void A_death_is_counted_once_for_the_monster()
    {
        var game = Played(BotKind.SwordOnly, 18, new Rectangle(0, 0, 12, 8), out var result);

        Assert.Equal(GameEnd.Died, result.End);
        Assert.Equal(1, game.RoomTallies.Sum(room => room.HeroDeathsByMonster.GetValueOrDefault(EntityKind.Banshee)));
    }

    // Breaks if sword blows and fireballs are mistaken for each other.
    [Theory]
    [InlineData(BotKind.SwordOnly, true)]
    [InlineData(BotKind.FireballOnly, false)]
    public void Damage_to_monsters_is_told_apart_by_weapon(BotKind bot, bool sword)
    {
        var room = Played(bot, 2, new Rectangle(0, 0, 12, 8), out _).RoomTallies[0];

        Assert.True((sword ? room.HitPointsTakenBySword : room.HitPointsTakenByFireballs) > 0);
        Assert.Equal(0, sword ? room.HitPointsTakenByFireballs : room.HitPointsTakenBySword);
    }

    // Breaks if a hero outside every room is counted in one.
    [Fact]
    public void Outside_every_room_counts_as_doorway()
    {
        var game = Played(BotKind.Regular, 0, new Rectangle(0, 0, 1, 1), out var result);

        Assert.Equal(result.Ticks, game.RoomTallies[1].TicksSpent);
    }

    // Breaks if a time-out is not counted where the hero was left. The chest is walled off.
    [Fact]
    public void A_time_out_is_counted_where_the_hero_is_left()
    {
        var map = TileMap.FromRows("...H...", "...H...", "...H...");
        var setup = new WorldSetup(map, 1, At(1, 1), [], [At(5, 1)], TestBalance.Shipped) { GoalChest = 0 };
        var recorder = new RoomStatsRecorder([new Room(1, new Rectangle(0, 0, 3, 3))]);
        var world = new World(setup);
        world.Tick();
        recorder.RecordTick(world, world.DrainEvents());

        var game = recorder.CountEndInLastRoom(world, new GameResult(GameEnd.TimedOut, 1, TestBalance.Shipped.Hero.Hp));

        Assert.Equal(1, game.RoomTallies[0].TimeoutsWithHero);
    }

    // Breaks if a fireball thrown where a wall hides the spot is not told from one thrown in the open.
    [Theory]
    [InlineData(5, 1)]
    [InlineData(2, 0)]
    public void A_throw_over_a_wall_is_counted(int targetZ, int expected)
    {
        var map = TileMap.FromRows(".....", ".....", ".....", "mmmmm", ".....", ".....");
        var world = new World(new WorldSetup(map, 1, At(2, 1), [], [], TestBalance.Shipped));
        var recorder = new RoomStatsRecorder([]);
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(world.Submit(new Attack(At(2, targetZ))).Accepted);
        for (int tick = 0; tick < TestBalance.Shipped.Fireball.WindUpTicks; tick++)
        {
            world.Tick();
            recorder.RecordTick(world, world.DrainEvents());
        }

        var game = recorder.CountEndInLastRoom(world, new GameResult(GameEnd.Won, 1, 1));

        Assert.Equal(expected, game.RoomTallies[0].FireballsLobbedOverWall);
    }
}
