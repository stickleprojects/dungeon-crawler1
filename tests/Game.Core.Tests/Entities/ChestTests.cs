using System.Linq;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

/// <summary>A world with several chests: every one is there, opens on its own and counts in the state hash.</summary>
public class ChestTests
{
    const int RoomWidth = 16, RoomDepth = 8;
    const int TickBudget = 600; // well over the walk from the hero to any chest of the room
    static readonly Vec3 _hero = new(2.5f, 0f, 4.5f);
    static readonly Vec3[] _chests = { new(6.5f, 0f, 1.5f), new(9.5f, 0f, 6.5f), new(13.5f, 0f, 2.5f) };

    static World Make(params Vec3[] chests) => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(RoomWidth, RoomDepth)), _hero, chests: chests);

    static Entity[] ChestsOf(World world) => world.Entities.Where(e => e.Kind == EntityKind.Chest).ToArray();

    [Fact]
    public void Every_chest_of_the_setup_is_in_the_world_in_order() =>
        Assert.Equal(_chests, ChestsOf(Make(_chests)).Select(chest => chest.Pos));

    [Fact]
    public void Opening_one_chest_leaves_the_others_closed()
    {
        var w = Make(_chests);
        var chosen = ChestsOf(w)[1];

        w.Submit(new OpenChest(chosen.Id));
        for (int i = 0; i < TickBudget && !chosen.IsOpened; i++) w.Tick();

        Assert.Equal(new[] { chosen }, ChestsOf(w).Where(chest => chest.IsOpened));
    }

    [Fact]
    public void Each_driver_call_opens_another_chest_until_none_is_closed()
    {
        var w = Make(_chests);
        var driver = new Driver(w, TickBudget);

        foreach (var _ in _chests) Assert.Equal(DriverOutcome.Done, driver.OpenChest());

        Assert.All(ChestsOf(w), chest => Assert.True(chest.IsOpened));
        Assert.Equal(DriverOutcome.Rejected, driver.OpenChest());
    }

    [Fact]
    public void The_state_hash_covers_chests_after_the_first()
    {
        var moved = _chests.ToArray();
        moved[^1] = new Vec3(moved[^1].X, moved[^1].Y, moved[^1].Z + 1);

        Assert.NotEqual(Make(_chests).StateHash(), Make(moved).StateHash());
    }
}
