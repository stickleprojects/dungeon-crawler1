using Game.Core;
using Xunit;

namespace Game.Bots.Tests;

public class MemoryTests
{
    static readonly Vec3 Chest = Arena.At(3, 3);
    const int ChestId = 7;

    static Sighting Seen(Vec3 from, params SeenChest[] chests) => Sighting.Nothing(from) with { Chests = chests };

    // Breaks if a chest is forgotten as soon as it leaves the screen.
    [Fact]
    public void A_chest_is_remembered_off_screen()
    {
        var memory = new Memory();
        memory.Remember(Seen(Arena.At(2, 3), new SeenChest(ChestId, Chest, Open: false)));

        memory.Remember(Seen(Arena.At(100, 100)));

        Assert.Equal(ChestId, Assert.Single(memory.ShutChests).Id);
    }

    // Breaks if a chest that turns out to be a coffer, or is gone, is gone back to for ever.
    [Fact]
    public void A_chest_that_should_be_on_screen_and_is_not_is_forgotten()
    {
        var memory = new Memory();
        memory.Remember(Seen(Arena.At(2, 3), new SeenChest(ChestId, Chest, Open: false)));

        memory.Remember(Seen(Arena.At(2, 3)));

        Assert.Empty(memory.ShutChests);
    }

    [Fact]
    public void An_opened_chest_is_not_shut()
    {
        var memory = new Memory();

        memory.Remember(Seen(Arena.At(2, 3), new SeenChest(ChestId, Chest, Open: true)));

        Assert.Empty(memory.ShutChests);
    }
}
