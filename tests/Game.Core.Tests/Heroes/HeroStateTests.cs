using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>The hero's saved state: what it refuses, reading it from a world and restoring a world's hero from it.</summary>
public class HeroStateTests
{
    static readonly Vec3 _heroStart = new(5.5f, 0f, 4.5f);
    static int ShippedHeroMaxHitPoints => TestBalance.Shipped.MaxHpOf(EntityKind.Hero);
    static ItemId SwordId => TypeTables.AllItems.Single(item => item.Name == ItemNames.Sword).Id;

    /// <summary>Every value that can differ from a new hero's on a map with both weapons does.</summary>
    static HeroState NonDefaultHero => new(ShippedHeroMaxHitPoints - 1, true, WeaponKind.Fireball, true, new Dictionary<EquipSlot, ItemId?>
    {
        [EquipSlot.Weapon] = SwordId,
        [EquipSlot.Light] = TypeTables.TorchItem,
        [EquipSlot.Charm] = TypeTables.InstantCastItem,
    });

    static WorldSetup EmptyRoomWithHero => new(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _heroStart, [], [], TestBalance.Shipped);

    static HeroState MakeHeroState(
        int? hp = null, bool hasFireStaff = true, WeaponKind weapon = WeaponKind.Melee, bool torchLit = false,
        IReadOnlyDictionary<EquipSlot, ItemId?>? items = null) =>
        new(hp ?? ShippedHeroMaxHitPoints, hasFireStaff, weapon, torchLit, items ?? new Dictionary<EquipSlot, ItemId?>());

    // Breaks if a new hero's health is a number of its own, or he is given more or less than the sword and an unlit torch.
    [Fact]
    public void A_new_hero_has_the_balances_full_health_the_sword_and_an_unlit_torch()
    {
        int hp = ShippedHeroMaxHitPoints + 1;
        var balance = Balance.Parse(TestBalance.Text.Replace($"hero.hp = {ShippedHeroMaxHitPoints}", $"hero.hp = {hp}"));

        var expected = MakeHeroState(hp: hp, hasFireStaff: false, items: new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Light] = TypeTables.TorchItem });

        Assert.Equal(expected, HeroState.NewHero(balance));
    }

    // Breaks if a run of a map by itself loses what its hero start says, or starts him as anything but a new hero otherwise.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_world_given_no_state_has_a_new_hero_with_the_maps_weapons(bool mapSwordOnly)
    {
        var w = new World(EmptyRoomWithHero with { SwordOnly = mapSwordOnly });

        var expected = MakeHeroState(hasFireStaff: !mapSwordOnly, items: new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Light] = TypeTables.TorchItem });

        Assert.Equal(expected, w.HeroState());
    }

    // Breaks if the map's fire staff is handed to a hero given the new hero's state, as a game from the start screen gives him.
    [Fact]
    public void A_world_given_the_new_hero_state_is_sword_only_whatever_the_map_says()
    {
        var given = new World(EmptyRoomWithHero with { Hero = HeroState.NewHero(TestBalance.Shipped) });
        var swordOnlyMap = new World(EmptyRoomWithHero with { SwordOnly = true });

        Assert.Equal(swordOnlyMap.StateHash(), given.StateHash());
    }

    // Breaks if reading a world misses or mixes up anything: the next level would start him with something else.
    [Fact]
    public void A_world_started_with_it_says_he_has_just_that()
    {
        var w = new World(EmptyRoomWithHero with { Hero = NonDefaultHero });

        Assert.Equal(NonDefaultHero, w.HeroState());
    }

    // Breaks if saved health is not the health he starts with.
    [Fact]
    public void He_starts_with_the_saved_health()
    {
        var w = new World(EmptyRoomWithHero with { Hero = MakeHeroState(hp: ShippedHeroMaxHitPoints / 2) });

        Assert.Equal(ShippedHeroMaxHitPoints / 2, w.Hero.Hp);
        Assert.Equal(ShippedHeroMaxHitPoints, w.Hero.MaxHp);
    }

    // Breaks if the map's sword_only, or its lack, wins over his saved state.
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Whether_he_has_the_staff_is_as_saved_not_as_the_map_says(bool mapSwordOnly, bool savedStaff)
    {
        var w = new World(EmptyRoomWithHero with { SwordOnly = mapSwordOnly, Hero = MakeHeroState(hasFireStaff: savedStaff) });

        Assert.Equal(savedStaff, w.HeroControl.HasFireStaff);
    }

    // Breaks if a slot saved empty is filled again with what a new hero has.
    [Fact]
    public void A_slot_saved_empty_stays_empty()
    {
        var w = new World(EmptyRoomWithHero with { Hero = MakeHeroState() });

        Assert.Null(w.Hero.Loadout[EquipSlot.Light]);
    }

    // Breaks if a level started with what a new hero has plays differently from a new one, so replays drift.
    [Fact]
    public void Restoring_what_a_new_hero_has_hashes_as_a_new_world()
    {
        var fresh = new World(EmptyRoomWithHero);
        var restored = new World(EmptyRoomWithHero with { Hero = fresh.HeroState() });

        Assert.Equal(fresh.StateHash(), restored.StateHash());
    }

    // Breaks if reading ignores what happened during the level.
    [Fact]
    public void It_is_read_as_things_are_now()
    {
        var w = new World(EmptyRoomWithHero);
        var before = w.HeroState();
        w.Hero.LoseHp(1);
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        Assert.True(w.Submit(new ToggleTorch()).Accepted);
        Assert.True(w.Equip(w.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem));

        var now = w.HeroState();

        Assert.Equal(before.Hp - 1, now.Hp);
        Assert.Equal(WeaponKind.Fireball, now.Weapon);
        Assert.True(now.TorchLit);
        Assert.Equal(TypeTables.InstantCastItem, now.Items[(int)EquipSlot.Charm]);
    }

    // Breaks if a value once read changes as the world goes on: a reload would not give back what he entered with.
    [Fact]
    public void It_does_not_change_when_the_world_does()
    {
        var w = new World(EmptyRoomWithHero);
        var entered = w.HeroState();

        w.Hero.LoseHp(1);
        w.Equip(w.Hero.Id, EquipSlot.Light, null);

        Assert.Equal(ShippedHeroMaxHitPoints, entered.Hp);
        Assert.Equal(TypeTables.TorchItem, entered.Items[(int)EquipSlot.Light]);
    }

    // Breaks if it keeps the caller's dictionary, which can change under it.
    [Fact]
    public void It_does_not_change_when_the_items_it_was_made_from_do()
    {
        var items = new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Light] = TypeTables.TorchItem };
        var saved = MakeHeroState(items: items);

        items[EquipSlot.Light] = null;

        Assert.Equal(TypeTables.TorchItem, saved.Items[(int)EquipSlot.Light]);
    }

    // Breaks if two records of the same things are told apart, or two with different items are not.
    [Fact]
    public void Two_are_equal_when_everything_in_them_is()
    {
        Assert.Equal(NonDefaultHero, NonDefaultHero);
        Assert.Equal(NonDefaultHero.GetHashCode(), NonDefaultHero.GetHashCode());
        Assert.NotEqual(MakeHeroState(), MakeHeroState(items: new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Light] = TypeTables.TorchItem }));
    }

    // Breaks if a balance with a lower maximum lets him start with more than it, or cuts it silently.
    [Fact]
    public void Health_above_the_maximum_cannot_start_a_world()
    {
        var setup = EmptyRoomWithHero with { Hero = MakeHeroState(hp: ShippedHeroMaxHitPoints + 1) };

        Assert.Equal(HeroStateJson.HpKey, Assert.Throws<InvalidHeroStateException>(() => new World(setup)).Property);
    }

    // Breaks if a dead hero can be saved.
    [Fact]
    public void A_dead_heros_cannot_be_read()
    {
        var w = new World(EmptyRoomWithHero);
        w.Hero.LoseHp(ShippedHeroMaxHitPoints);

        Assert.Equal(HeroStateJson.HpKey, Assert.Throws<InvalidHeroStateException>(() => w.HeroState()).Property);
    }

    // Each breaks if a hero who could not exist is let into a world.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Health_below_one_is_refused(int hp) =>
        Assert.Equal(HeroStateJson.HpKey, Assert.Throws<InvalidHeroStateException>(() => MakeHeroState(hp: hp)).Property);

    [Fact]
    public void The_fire_staff_in_hand_without_owning_it_is_refused() =>
        Assert.Equal(HeroStateJson.WieldedWeaponKey, Assert.Throws<InvalidHeroStateException>(
            () => MakeHeroState(hasFireStaff: false, weapon: WeaponKind.Fireball)).Property);

    [Fact]
    public void An_unknown_weapon_in_hand_is_refused() =>
        Assert.Equal(HeroStateJson.WieldedWeaponKey, Assert.Throws<InvalidHeroStateException>(
            () => MakeHeroState(weapon: (WeaponKind)Enum.GetValues<WeaponKind>().Length)).Property);

    [Fact]
    public void A_lit_torch_with_no_torch_is_refused() =>
        Assert.Equal(HeroStateJson.TorchLitKey, Assert.Throws<InvalidHeroStateException>(() => MakeHeroState(torchLit: true)).Property);

    [Fact]
    public void An_item_in_a_slot_it_does_not_fit_is_refused() =>
        Assert.Equal(HeroStateJson.KeyFor(EquipSlot.Weapon), Assert.Throws<InvalidHeroStateException>(
            () => MakeHeroState(items: new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Weapon] = TypeTables.TorchItem })).Property);

    [Fact]
    public void An_unknown_item_is_refused() =>
        Assert.Equal(HeroStateJson.KeyFor(EquipSlot.Body), Assert.Throws<InvalidHeroStateException>(
            () => MakeHeroState(items: new Dictionary<EquipSlot, ItemId?> { [EquipSlot.Body] = ItemId.From(TypeTables.AllItems.Count + 1) })).Property);

    [Fact]
    public void An_unknown_slot_is_refused()
    {
        var unknown = (EquipSlot)Enum.GetValues<EquipSlot>().Length;

        Assert.Equal(unknown.ToString(), Assert.Throws<InvalidHeroStateException>(
            () => MakeHeroState(items: new Dictionary<EquipSlot, ItemId?> { [unknown] = TypeTables.TorchItem })).Property);
    }
}
