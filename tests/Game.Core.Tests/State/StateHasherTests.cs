using System.Linq;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.State;

/// <summary>
/// What <see cref="World.StateHash"/> tells apart: only where floor items lie, where later chests stand and whether the torch is lit.
/// The full list of what it mixes, and the order, is checked by <see cref="PinnedRunTests"/>.
/// </summary>
public class StateHasherTests
{
    static readonly Vec3 _hero = new(2.5f, 0f, 4.5f);

    // Breaks if the state hash ignores what lies on the floor: a replay could then drift unseen.
    // The wall only moves where the potion lands; nothing else in the two worlds differs.
    [Fact]
    public void The_state_hash_covers_where_things_lie_on_the_floor()
    {
        var hero = new Vec3(5.5f, 0f, 4.5f);
        var chest = new Vec3(6.5f, 0f, 4.5f);
        var rows = TestWorlds.OpenRoom(12, 10);
        var open = TestWorlds.World(TestWorlds.Map(rows), hero, chests: new[] { chest });
        var walledRows = (string[])rows.Clone();
        walledRows[6] = "......#.....";
        var walled = TestWorlds.World(TestWorlds.Map(walledRows), hero, chests: new[] { chest });

        OpenTheChest(open);
        OpenTheChest(walled);

        Assert.NotEqual(open.Pickups.Single().Pos, walled.Pickups.Single().Pos);
        Assert.NotEqual(open.StateHash(), walled.StateHash());
    }

    static void OpenTheChest(World w)
    {
        var chest = w.Entities.Single(e => e.Kind == EntityKind.Chest);
        Assert.True(w.Submit(new OpenChest(chest.Id)).Accepted);
        for (int i = 0; i < GameConfig.TickRate * 10 && !chest.IsOpened; i++) w.Tick();
        Assert.True(chest.IsOpened);
    }

    [Fact]
    public void The_state_hash_covers_chests_after_the_first()
    {
        Vec3[] chests = { new(6.5f, 0f, 1.5f), new(9.5f, 0f, 6.5f), new(13.5f, 0f, 2.5f) };
        var moved = chests.ToArray();
        moved[^1] = new Vec3(moved[^1].X, moved[^1].Y, moved[^1].Z + 1);
        var map = TestWorlds.Map(TestWorlds.OpenRoom(16, 8));

        Assert.NotEqual(TestWorlds.World(map, _hero, chests: chests).StateHash(), TestWorlds.World(map, _hero, chests: moved).StateHash());
    }

    // Breaks if two games that differ only in the torch hash the same: a desync would go unseen.
    [Fact]
    public void The_state_hash_tells_a_lit_torch_from_one_put_away()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 6));
        var lit = TestWorlds.World(map, _hero);
        var away = TestWorlds.World(map, _hero);

        lit.Submit(new ToggleTorch());

        Assert.NotEqual(away.StateHash(), lit.StateHash());
    }

    // Breaks if two games that differ only in whether he has the staff hash the same.
    [Fact]
    public void The_state_hash_tells_a_hero_without_the_staff_from_one_with_it()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 6));
        var armed = new WorldSetup(map, 1, _hero, [], [], TestBalance.Shipped);

        Assert.NotEqual(new World(armed).StateHash(), new World(armed with { SwordOnly = true }).StateHash());
    }
}
