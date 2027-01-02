using Game.Core;
using Game.Core.Entities;
using Xunit;

namespace Game.Bots.Tests;

public class MemoryTests
{
    static readonly Vec3 Chest = Arena.At(3, 3);
    static readonly EntityId ChestId = EntityId.From(7);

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

    static Sighting SeenMonsterAt(Vec3 from) =>
        Sighting.Nothing(from) with { Monsters = [new SeenMonster(ChestId, EntityKind.Banshee, Chest, 0f, false, true)] };

    // Breaks if a monster is forgotten as soon as it leaves the screen.
    [Fact]
    public void A_monster_is_remembered_off_screen()
    {
        var memory = new Memory();
        memory.Remember(SeenMonsterAt(Arena.At(2, 3)));

        memory.Remember(Seen(Arena.At(100, 100)));

        Assert.Equal(Chest, Assert.Single(memory.Monsters).Pos);
    }

    // Breaks if a monster that has died, or gone, is hunted for ever.
    [Fact]
    public void A_monster_that_should_be_on_screen_and_is_not_is_forgotten()
    {
        var memory = new Memory();
        memory.Remember(SeenMonsterAt(Arena.At(2, 3)));

        memory.Remember(Seen(Arena.At(2, 3)));

        Assert.Empty(memory.Monsters);
    }

    [Fact]
    public void An_opened_chest_is_not_shut()
    {
        var memory = new Memory();

        memory.Remember(Seen(Arena.At(2, 3), new SeenChest(ChestId, Chest, Open: true)));

        Assert.Empty(memory.ShutChests);
    }
}
