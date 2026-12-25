using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

/// <summary>The torch the hero carries.</summary>
public class TorchTests
{
    static readonly Vec3 _start = new(1.5f, 0f, 2.5f);

    static World NewWorld(params Vec3[] banshees) => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(12, 6)), _start, banshees: banshees);

    static int TorchSlot(World world) => world.Hero.Loadout[EquipSlot.Light];

    // Breaks if the hero starts without the torch, or with it already lit.
    [Fact]
    public void The_hero_starts_with_a_torch_put_away()
    {
        var world = NewWorld();

        Assert.Equal(TypeTables.TorchItem, TorchSlot(world));
        Assert.False(world.Hero.Loadout.TorchLit);
    }

    // Breaks if the torch takes a weapon's place: the sword or the staff could not be held with it.
    [Fact]
    public void The_torch_fits_its_own_slot_and_not_the_weapon_slot()
    {
        var world = NewWorld();

        Assert.False(world.Equip(world.Hero.Id, EquipSlot.Weapon, TypeTables.TorchItem));
        Assert.Equal(EquipSlot.Light, TypeTables.Item(TypeTables.TorchItem)!.Slot);
    }

    // Breaks if the command lights the torch but cannot put it away again.
    [Fact]
    public void Toggling_lights_the_torch_and_then_puts_it_away()
    {
        var world = NewWorld();

        Assert.True(world.Submit(new ToggleTorch()).Accepted);
        Assert.True(world.Hero.Loadout.TorchLit);
        Assert.True(world.Submit(new ToggleTorch()).Accepted);
        Assert.False(world.Hero.Loadout.TorchLit);
    }

    // Breaks if reaching for the torch stops the hero where he is.
    [Fact]
    public void Toggling_leaves_the_current_order_running()
    {
        var world = NewWorld();
        world.Submit(new MoveTo(new Vec3(8.5f, 0f, 2.5f)));

        world.Submit(new ToggleTorch());

        Assert.Equal(CommandOrder.Move, world.HeroControl.Order);
    }

    // Breaks if a hero with nothing to light gets a light anyway.
    [Fact]
    public void Without_a_torch_the_command_is_rejected()
    {
        var world = NewWorld();
        world.Equip(world.Hero.Id, EquipSlot.Light, TypeTables.NoItem);

        var result = world.Submit(new ToggleTorch());

        Assert.False(result.Accepted);
        Assert.False(world.Hero.Loadout.TorchLit);
    }

    // Breaks if a torch taken away goes on shining.
    [Fact]
    public void Taking_the_torch_away_puts_it_out()
    {
        var world = NewWorld();
        world.Submit(new ToggleTorch());

        world.Equip(world.Hero.Id, EquipSlot.Light, TypeTables.NoItem);

        Assert.False(world.Hero.Loadout.TorchLit);
    }

    // Breaks if a dead hero still acts.
    [Fact]
    public void A_dead_hero_cannot_use_the_torch()
    {
        var world = NewWorld(new Vec3(2.5f, 0f, 2.5f));
        for (int tick = 0; world.Hero.IsAlive && tick < GameConfig.TickRate * 120; tick++) world.Tick();
        Assert.False(world.Hero.IsAlive);

        Assert.False(world.Submit(new ToggleTorch()).Accepted);
    }

    // Breaks if two games that differ only in the torch hash the same: a desync would go unseen.
    [Fact]
    public void The_state_hash_tells_a_lit_torch_from_one_put_away()
    {
        var lit = NewWorld();
        var away = NewWorld();

        lit.Submit(new ToggleTorch());

        Assert.NotEqual(away.StateHash(), lit.StateHash());
    }
}
