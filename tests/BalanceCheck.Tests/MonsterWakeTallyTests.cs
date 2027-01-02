using System.Drawing;
using Game.Bots;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class MonsterWakeTallyTests
{
    // Breaks if a monster that has not noticed him counts as awake, or a death does not say who was awake and from where.
    [Fact]
    public void Only_those_that_noticed_him_are_awake_and_their_start_rooms_are_kept()
    {
        // Two banshees in his room, and one behind a wall that hides it.
        var world = new World(new WorldSetup(TileMap.FromRows(".....H...", ".....H...", ".....H..."), 1, new Vec3(0.5f, 0f, 1.5f),
            [
                new EnemyPlacement(EntityKind.Banshee, new Vec3(3.5f, 0f, 0.5f)),
                new EnemyPlacement(EntityKind.Banshee, new Vec3(3.5f, 0f, 2.5f)),
                new EnemyPlacement(EntityKind.Banshee, new Vec3(7.5f, 0f, 1.5f)),
            ], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var wakes = new MonsterWakeTally(figures, new RoomLookup([new Room(4, new Rectangle(0, 0, 5, 3))]));
        for (int tick = 0; tick < 2; tick++)
        {
            world.Tick();
            wakes.RecordTick(world);
        }
        wakes.RecordOutcome(world, new GameResult(GameEnd.Died, world.TickCount, 0));

        Assert.Equal(2, figures.SortedFigures[("monsters awake", "most awake at once")]);
        Assert.Equal(1, figures.SortedFigures[("death: the crowd", "start rooms they came from")]);
        Assert.Equal(2, figures.SortedFigures[("death: monsters awake, by kind", "banshee")]);
        Assert.Equal(1, figures.SortedFigures[("death: where he stood", "room 4")]);
        Assert.Equal(RoomLookup.NoRoom, wakes.StartRoomOf(EntityId.From(3)));
    }
}
