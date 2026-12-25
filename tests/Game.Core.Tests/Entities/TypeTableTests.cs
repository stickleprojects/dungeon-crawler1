using System;
using System.Linq;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

public class TypeTableTests
{
    static ItemType Sword => TypeTables.AllItems.First(i => i.Name == "sword");

    static World NewWorld() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(8, 8)), new Vec3(2.5f, 0, 2.5f),
        banshees: new[] { new Vec3(5.5f, 0.5f, 5.5f) });

    // ---- the entity table ----

    [Fact]
    public void Every_entity_kind_has_a_type_with_its_own_kind_and_a_look()
    {
        foreach (EntityKind kind in Enum.GetValues<EntityKind>())
        {
            var type = TypeTables.Entity(kind);
            Assert.Equal(kind, type.Kind);
            Assert.False(string.IsNullOrEmpty(type.Look));
        }
    }

    // These two check the wiring only: the table takes the hero's and the banshee's hit points from GameConfig, and a new world uses the table.
    [Fact] public void The_heros_max_hp_comes_from_GameConfig() => Assert.Equal(GameConfig.HeroHp, TypeTables.Entity(EntityKind.Hero).MaxHp);
    [Fact] public void The_banshees_max_hp_comes_from_GameConfig() => Assert.Equal(GameConfig.BansheeHp, TypeTables.Entity(EntityKind.Banshee).MaxHp);

    [Fact]
    public void A_new_world_gives_each_entity_its_types_max_hp()
    {
        var w = NewWorld();
        foreach (var e in w.Entities) Assert.Equal(TypeTables.Entity(e.Kind).MaxHp, e.MaxHp);
    }

    // ---- the item table ----

    [Fact]
    public void Item_ids_are_unique_and_not_the_no_item_id()
    {
        // Item ids go into the state hash and the empty slot is NoItem, so a duplicate or a zero would corrupt both.
        var ids = TypeTables.AllItems.Select(i => i.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.DoesNotContain(TypeTables.NoItem, ids);
    }

    [Fact]
    public void An_item_is_found_by_its_id_and_an_unknown_id_or_no_item_is_not()
    {
        int unknown = TypeTables.AllItems.Max(i => i.Id) + 1;
        Assert.Equal(Sword, TypeTables.Item(Sword.Id));
        Assert.Null(TypeTables.Item(unknown));
        Assert.Null(TypeTables.Item(TypeTables.NoItem));
    }

    // ---- equipping: World.Equip works on any entity by id, not only the hero ----

    [Fact]
    public void Equip_puts_the_item_in_the_slot_of_the_entity_with_that_id()
    {
        var w = NewWorld();
        Assert.True(w.Equip(w.Hero.Id, Sword.Slot, Sword.Id));
        Assert.Equal(Sword.Id, w.Hero.Equipment[(int)Sword.Slot]);
    }

    [Fact]
    public void Equip_works_on_an_entity_that_is_not_the_hero()
    {
        var w = NewWorld();
        var banshee = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Assert.True(w.Equip(banshee.Id, Sword.Slot, Sword.Id));
        Assert.Equal(Sword.Id, banshee.Equipment[(int)Sword.Slot]);
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)Sword.Slot]);
    }

    [Fact]
    public void Equipping_no_item_empties_the_slot()
    {
        var w = NewWorld();
        w.Equip(w.Hero.Id, Sword.Slot, Sword.Id);
        Assert.True(w.Equip(w.Hero.Id, Sword.Slot, TypeTables.NoItem));
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)Sword.Slot]);
    }

    [Fact]
    public void Equip_refuses_an_item_in_a_slot_it_does_not_fit()
    {
        var w = NewWorld();
        var wrongSlot = Enum.GetValues<EquipSlot>().First(s => s != Sword.Slot);
        Assert.False(w.Equip(w.Hero.Id, wrongSlot, Sword.Id));
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)wrongSlot]);
    }

    [Fact]
    public void Equip_refuses_an_unknown_item()
    {
        var w = NewWorld();
        int unknownItem = TypeTables.AllItems.Max(i => i.Id) + 1;
        Assert.False(w.Equip(w.Hero.Id, Sword.Slot, unknownItem));
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)Sword.Slot]);
    }

    [Fact]
    public void Equip_refuses_an_unknown_entity()
    {
        var w = NewWorld();
        int unknownEntity = w.Entities.Max(e => e.Id) + 1;
        Assert.False(w.Equip(unknownEntity, Sword.Slot, Sword.Id));
    }

    // ---- the state hash: set the slot directly so Equip is not part of what is tested ----

    [Fact]
    public void The_state_hash_includes_what_an_entity_has_equipped()
    {
        var plain = NewWorld(); var armed = NewWorld();
        Assert.Equal(plain.StateHash(), armed.StateHash());
        armed.Hero.Equipment[(int)Sword.Slot] = Sword.Id;
        Assert.NotEqual(plain.StateHash(), armed.StateHash());
    }

    [Fact]
    public void The_state_hash_tells_two_different_items_apart()
    {
        var other = TypeTables.AllItems.First(i => i.Id != Sword.Id);
        var a = NewWorld(); var b = NewWorld();
        a.Hero.Equipment[(int)Sword.Slot] = Sword.Id;
        b.Hero.Equipment[(int)Sword.Slot] = other.Id;
        Assert.NotEqual(a.StateHash(), b.StateHash());
    }
}
