using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Xunit;

namespace Game.Bots.Tests;

public class EyesTests
{
    // Breaks if a bot sees past its screen.
    [Fact]
    public void What_is_off_the_screen_is_not_seen()
    {
        var world = new World(Arena.Setup(Arena.Open(60, 60), Arena.At(30, 30),
            enemies: [Arena.Banshee(33, 30), Arena.Banshee(55, 55)], chests: [Arena.At(28, 30), Arena.At(2, 2)]));

        var seen = Eyes.Look(world);

        Assert.Equal(Arena.At(33, 30).X, Assert.Single(seen.Monsters).Pos.X);
        Assert.Equal(Arena.At(28, 30), Assert.Single(seen.Chests).Pos);
    }

    // Breaks if the bot reads an ambusher's type before it shows itself: to a player it is a chest.
    [Fact]
    public void A_sleeping_coffer_is_seen_as_a_shut_chest()
    {
        var world = new World(Arena.Setup(Arena.Open(20, 20), Arena.At(5, 5), enemies: [Arena.Coffer(10, 5)]));

        var seen = Eyes.Look(world);

        Assert.Empty(seen.Monsters);
        Assert.False(Assert.Single(seen.Chests).Open);
    }

    // Breaks if a coffer that has woken is still taken for a chest.
    [Fact]
    public void A_woken_coffer_is_seen_as_a_monster()
    {
        var world = new World(Arena.Setup(Arena.Open(20, 20), Arena.At(5, 5), enemies: [Arena.Coffer(6, 5)]));
        world.Tick();

        var seen = Eyes.Look(world);

        Assert.Empty(seen.Chests);
        Assert.Equal(EntityKind.GnashingCoffer, Assert.Single(seen.Monsters).Kind);
    }
}
