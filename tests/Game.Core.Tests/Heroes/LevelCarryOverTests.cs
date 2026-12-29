using System;
using System.Collections.Generic;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>What the hero takes from one level to the next: what it refuses, reading it from a world and starting a world with it.</summary>
public class LevelCarryOverTests
{
    static readonly Vec3 _hero = new(5.5f, 0f, 4.5f);
    static int FullHp => TestBalance.Shipped.MaxHpOf(EntityKind.Hero);
    static int Sword => Array.Find([.. TypeTables.AllItems], i => i.Name == ItemNames.Sword)!.Id;

    /// <summary>Every value that can differ from a new hero's on a map with both weapons does.</summary>
    static LevelCarryOver NonDefaultHero => new(FullHp - 1, true, WeaponKind.Fireball, true, new Dictionary<EquipSlot, int>
    {
        [EquipSlot.Weapon] = Sword,
        [EquipSlot.Light] = TypeTables.TorchItem,
        [EquipSlot.Charm] = TypeTables.InstantCastItem,
    });

    static WorldSetup EmptyRoomWithHero => new(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero, [], [], TestBalance.Shipped);

    static LevelCarryOver Carrying(
        int? hp = null, bool hasFireStaff = true, WeaponKind weapon = WeaponKind.Melee, bool torchLit = false,
        IReadOnlyDictionary<EquipSlot, int>? items = null) =>
        new(hp ?? FullHp, hasFireStaff, weapon, torchLit, items ?? new Dictionary<EquipSlot, int>());

    // Breaks if reading a world misses or mixes up anything: the next level would start him with something else.
    [Fact]
    public void A_world_started_with_it_says_he_has_just_that()
    {
        var w = new World(EmptyRoomWithHero with { Carried = NonDefaultHero });

        Assert.Equal(NonDefaultHero, w.HeroCarryOver());
    }

    // Breaks if carried health is not the health he starts with.
    [Fact]
    public void He_starts_with_the_health_he_carried()
    {
        var w = new World(EmptyRoomWithHero with { Carried = Carrying(hp: 3) });

        Assert.Equal(3, w.Hero.Hp);
        Assert.Equal(FullHp, w.Hero.MaxHp);
    }

    // Breaks if the map's sword_only, or its lack, wins over what he carries.
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Whether_he_has_the_staff_is_as_he_carried_it_not_as_the_map_says(bool mapSwordOnly, bool carriedStaff)
    {
        var w = new World(EmptyRoomWithHero with { SwordOnly = mapSwordOnly, Carried = Carrying(hasFireStaff: carriedStaff) });

        Assert.Equal(carriedStaff, w.HeroControl.HasFireStaff);
    }

    // Breaks if an empty slot he carried is filled again with what a new hero has.
    [Fact]
    public void A_slot_he_carried_empty_stays_empty()
    {
        var w = new World(EmptyRoomWithHero with { Carried = Carrying() });

        Assert.Equal(TypeTables.NoItem, w.Hero.Loadout[EquipSlot.Light]);
    }

    // Breaks if a level started with what a new hero has plays differently from a new one, so replays drift.
    [Fact]
    public void Carrying_what_a_new_hero_has_hashes_as_a_new_world()
    {
        var fresh = new World(EmptyRoomWithHero);
        var carried = new World(EmptyRoomWithHero with { Carried = fresh.HeroCarryOver() });

        Assert.Equal(fresh.StateHash(), carried.StateHash());
    }

    // Breaks if reading ignores what happened during the level.
    [Fact]
    public void It_is_read_as_things_are_now()
    {
        var w = new World(EmptyRoomWithHero);
        var before = w.HeroCarryOver();
        w.Hero.LoseHp(1);
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        Assert.True(w.Submit(new ToggleTorch()).Accepted);
        Assert.True(w.Equip(w.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem));

        var now = w.HeroCarryOver();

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
        var entered = w.HeroCarryOver();

        w.Hero.LoseHp(1);
        w.Equip(w.Hero.Id, EquipSlot.Light, TypeTables.NoItem);

        Assert.Equal(FullHp, entered.Hp);
        Assert.Equal(TypeTables.TorchItem, entered.Items[(int)EquipSlot.Light]);
    }

    // Breaks if it keeps the caller's dictionary, which can change under it.
    [Fact]
    public void It_does_not_change_when_the_items_it_was_made_from_do()
    {
        var items = new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem };
        var carried = Carrying(items: items);

        items[EquipSlot.Light] = TypeTables.NoItem;

        Assert.Equal(TypeTables.TorchItem, carried.Items[(int)EquipSlot.Light]);
    }

    // Breaks if two records of the same things are told apart, or two with different items are not.
    [Fact]
    public void Two_are_equal_when_everything_in_them_is()
    {
        Assert.Equal(NonDefaultHero, NonDefaultHero);
        Assert.Equal(NonDefaultHero.GetHashCode(), NonDefaultHero.GetHashCode());
        Assert.NotEqual(Carrying(), Carrying(items: new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem }));
    }

    // Breaks if a balance with a lower maximum lets him start with more than it, or cuts it silently.
    [Fact]
    public void Health_above_the_maximum_cannot_start_a_world()
    {
        var setup = EmptyRoomWithHero with { Carried = Carrying(hp: FullHp + 1) };

        Assert.Equal("hp", Assert.Throws<InvalidLevelCarryOverException>(() => new World(setup)).Property);
    }

    // Breaks if a dead hero can be taken to the next level.
    [Fact]
    public void A_dead_heros_cannot_be_read()
    {
        var w = new World(EmptyRoomWithHero);
        w.Hero.LoseHp(FullHp);

        Assert.Equal("hp", Assert.Throws<InvalidLevelCarryOverException>(() => w.HeroCarryOver()).Property);
    }

    // Each breaks if a hero who could not exist is let into a world.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Health_below_one_is_refused(int hp) =>
        Assert.Equal("hp", Assert.Throws<InvalidLevelCarryOverException>(() => Carrying(hp: hp)).Property);

    [Fact]
    public void The_fire_staff_in_hand_without_owning_it_is_refused() =>
        Assert.Equal("in_hand", Assert.Throws<InvalidLevelCarryOverException>(
            () => Carrying(hasFireStaff: false, weapon: WeaponKind.Fireball)).Property);

    [Fact]
    public void An_unknown_weapon_in_hand_is_refused() =>
        Assert.Equal("in_hand", Assert.Throws<InvalidLevelCarryOverException>(
            () => Carrying(weapon: (WeaponKind)Enum.GetValues<WeaponKind>().Length)).Property);

    [Fact]
    public void A_lit_torch_with_no_torch_is_refused() =>
        Assert.Equal("torch_lit", Assert.Throws<InvalidLevelCarryOverException>(() => Carrying(torchLit: true)).Property);

    [Fact]
    public void An_item_in_a_slot_it_does_not_fit_is_refused() =>
        Assert.Equal("weapon", Assert.Throws<InvalidLevelCarryOverException>(
            () => Carrying(items: new Dictionary<EquipSlot, int> { [EquipSlot.Weapon] = TypeTables.TorchItem })).Property);

    [Fact]
    public void An_unknown_item_is_refused() =>
        Assert.Equal("body", Assert.Throws<InvalidLevelCarryOverException>(
            () => Carrying(items: new Dictionary<EquipSlot, int> { [EquipSlot.Body] = TypeTables.AllItems.Count + 1 })).Property);

    [Fact]
    public void An_unknown_slot_is_refused()
    {
        var unknown = (EquipSlot)Enum.GetValues<EquipSlot>().Length;

        Assert.Equal(unknown.ToString(), Assert.Throws<InvalidLevelCarryOverException>(
            () => Carrying(items: new Dictionary<EquipSlot, int> { [unknown] = TypeTables.TorchItem })).Property);
    }
}
