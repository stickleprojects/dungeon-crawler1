using System;
using System.Collections.Generic;
using System.Linq;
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
    static readonly Vec3 _heroStart = new(5.5f, 0f, 4.5f);
    static int ShippedHeroMaxHitPoints => TestBalance.Shipped.MaxHpOf(EntityKind.Hero);
    static int SwordId => TypeTables.AllItems.Single(item => item.Name == ItemNames.Sword).Id;

    /// <summary>Every value that can differ from a new hero's on a map with both weapons does.</summary>
    static LevelCarryOver NonDefaultHero => new(ShippedHeroMaxHitPoints - 1, true, WeaponKind.Fireball, true, new Dictionary<EquipSlot, int>
    {
        [EquipSlot.Weapon] = SwordId,
        [EquipSlot.Light] = TypeTables.TorchItem,
        [EquipSlot.Charm] = TypeTables.InstantCastItem,
    });

    static WorldSetup EmptyRoomWithHero => new(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _heroStart, [], [], TestBalance.Shipped);

    static LevelCarryOver MakeCarryOver(
        int? hp = null, bool hasFireStaff = true, WeaponKind weapon = WeaponKind.Melee, bool torchLit = false,
        IReadOnlyDictionary<EquipSlot, int>? items = null) =>
        new(hp ?? ShippedHeroMaxHitPoints, hasFireStaff, weapon, torchLit, items ?? new Dictionary<EquipSlot, int>());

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
        var w = new World(EmptyRoomWithHero with { Carried = MakeCarryOver(hp: ShippedHeroMaxHitPoints / 2) });

        Assert.Equal(ShippedHeroMaxHitPoints / 2, w.Hero.Hp);
        Assert.Equal(ShippedHeroMaxHitPoints, w.Hero.MaxHp);
    }

    // Breaks if the map's sword_only, or its lack, wins over what he carries.
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Whether_he_has_the_staff_is_as_he_carried_it_not_as_the_map_says(bool mapSwordOnly, bool carriedStaff)
    {
        var w = new World(EmptyRoomWithHero with { SwordOnly = mapSwordOnly, Carried = MakeCarryOver(hasFireStaff: carriedStaff) });

        Assert.Equal(carriedStaff, w.HeroControl.HasFireStaff);
    }

    // Breaks if an empty slot he carried is filled again with what a new hero has.
    [Fact]
    public void A_slot_he_carried_empty_stays_empty()
    {
        var w = new World(EmptyRoomWithHero with { Carried = MakeCarryOver() });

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

        Assert.Equal(ShippedHeroMaxHitPoints, entered.Hp);
        Assert.Equal(TypeTables.TorchItem, entered.Items[(int)EquipSlot.Light]);
    }

    // Breaks if it keeps the caller's dictionary, which can change under it.
    [Fact]
    public void It_does_not_change_when_the_items_it_was_made_from_do()
    {
        var items = new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem };
        var carried = MakeCarryOver(items: items);

        items[EquipSlot.Light] = TypeTables.NoItem;

        Assert.Equal(TypeTables.TorchItem, carried.Items[(int)EquipSlot.Light]);
    }

    // Breaks if two records of the same things are told apart, or two with different items are not.
    [Fact]
    public void Two_are_equal_when_everything_in_them_is()
    {
        Assert.Equal(NonDefaultHero, NonDefaultHero);
        Assert.Equal(NonDefaultHero.GetHashCode(), NonDefaultHero.GetHashCode());
        Assert.NotEqual(MakeCarryOver(), MakeCarryOver(items: new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem }));
    }

    // Breaks if a balance with a lower maximum lets him start with more than it, or cuts it silently.
    [Fact]
    public void Health_above_the_maximum_cannot_start_a_world()
    {
        var setup = EmptyRoomWithHero with { Carried = MakeCarryOver(hp: ShippedHeroMaxHitPoints + 1) };

        Assert.Equal(LevelCarryOverTextCodec.HpKey, Assert.Throws<InvalidLevelCarryOverException>(() => new World(setup)).Property);
    }

    // Breaks if a dead hero can be taken to the next level.
    [Fact]
    public void A_dead_heros_cannot_be_read()
    {
        var w = new World(EmptyRoomWithHero);
        w.Hero.LoseHp(ShippedHeroMaxHitPoints);

        Assert.Equal(LevelCarryOverTextCodec.HpKey, Assert.Throws<InvalidLevelCarryOverException>(() => w.HeroCarryOver()).Property);
    }

    // Each breaks if a hero who could not exist is let into a world.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Health_below_one_is_refused(int hp) =>
        Assert.Equal(LevelCarryOverTextCodec.HpKey, Assert.Throws<InvalidLevelCarryOverException>(() => MakeCarryOver(hp: hp)).Property);

    [Fact]
    public void The_fire_staff_in_hand_without_owning_it_is_refused() =>
        Assert.Equal(LevelCarryOverTextCodec.WieldedWeaponKey, Assert.Throws<InvalidLevelCarryOverException>(
            () => MakeCarryOver(hasFireStaff: false, weapon: WeaponKind.Fireball)).Property);

    [Fact]
    public void An_unknown_weapon_in_hand_is_refused() =>
        Assert.Equal(LevelCarryOverTextCodec.WieldedWeaponKey, Assert.Throws<InvalidLevelCarryOverException>(
            () => MakeCarryOver(weapon: (WeaponKind)Enum.GetValues<WeaponKind>().Length)).Property);

    [Fact]
    public void A_lit_torch_with_no_torch_is_refused() =>
        Assert.Equal(LevelCarryOverTextCodec.TorchLitKey, Assert.Throws<InvalidLevelCarryOverException>(() => MakeCarryOver(torchLit: true)).Property);

    [Fact]
    public void An_item_in_a_slot_it_does_not_fit_is_refused() =>
        Assert.Equal(LevelCarryOverTextCodec.KeyFor(EquipSlot.Weapon), Assert.Throws<InvalidLevelCarryOverException>(
            () => MakeCarryOver(items: new Dictionary<EquipSlot, int> { [EquipSlot.Weapon] = TypeTables.TorchItem })).Property);

    [Fact]
    public void An_unknown_item_is_refused() =>
        Assert.Equal(LevelCarryOverTextCodec.KeyFor(EquipSlot.Body), Assert.Throws<InvalidLevelCarryOverException>(
            () => MakeCarryOver(items: new Dictionary<EquipSlot, int> { [EquipSlot.Body] = TypeTables.AllItems.Count + 1 })).Property);

    [Fact]
    public void An_unknown_slot_is_refused()
    {
        var unknown = (EquipSlot)Enum.GetValues<EquipSlot>().Length;

        Assert.Equal(unknown.ToString(), Assert.Throws<InvalidLevelCarryOverException>(
            () => MakeCarryOver(items: new Dictionary<EquipSlot, int> { [unknown] = TypeTables.TorchItem })).Property);
    }
}
