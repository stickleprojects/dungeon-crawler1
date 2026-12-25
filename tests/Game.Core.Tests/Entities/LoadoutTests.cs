using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

public class LoadoutTests
{
    // Breaks if a torch can stay lit with nothing to burn.
    [Fact]
    public void Emptying_the_light_slot_puts_the_torch_out()
    {
        var loadout = new Loadout();
        loadout.Put(EquipSlot.Light, TypeTables.TorchItem);
        loadout.ToggleTorch();
        loadout.Put(EquipSlot.Light, TypeTables.NoItem);
        Assert.False(loadout.TorchLit);
    }

    // Breaks if changing another slot puts the torch out.
    [Fact]
    public void Emptying_another_slot_leaves_the_torch_lit()
    {
        var loadout = new Loadout();
        loadout.Put(EquipSlot.Light, TypeTables.TorchItem);
        loadout.ToggleTorch();
        loadout.Put(EquipSlot.Head, TypeTables.NoItem);
        Assert.True(loadout.TorchLit);
    }
}
