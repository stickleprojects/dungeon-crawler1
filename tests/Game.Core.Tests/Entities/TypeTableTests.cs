using Game.Core.Maps;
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

    // Breaks if an enemy stops being one, or something else starts to be one.
    [Fact]
    public void Only_the_enemies_have_enemy_numbers()
    {
        foreach (EntityKind kind in Enum.GetValues<EntityKind>())
            Assert.Equal(kind is EntityKind.Banshee or EntityKind.HollowWarden or EntityKind.CinderShade or EntityKind.GnashingCoffer, TypeTables.Entity(kind).Enemy != null);
    }

    // Breaks if an enemy type cannot be placed on a map by its name, or a name that is no enemy's passes for one.
    [Fact]
    public void Every_enemy_is_found_by_its_name_and_is_a_map_object_type()
    {
        foreach (var enemy in TypeTables.AllEnemies)
        {
            Assert.True(TypeTables.TryEnemyNamed(enemy.Name, out var found));
            Assert.Equal(enemy.Kind, found);
            Assert.Contains(enemy.Name, MapObjectTypes.All);
        }
        Assert.False(TypeTables.TryEnemyNamed(MapObjectTypes.Chest, out _));
    }

    // Breaks if asking for the enemy numbers of a thing that is no enemy stops naming the wrong kind.
    [Fact]
    public void Asking_for_the_enemy_numbers_of_the_hero_throws_and_names_the_kind()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => TypeTables.EnemyOf(EntityKind.Hero));
        Assert.Equal(EntityKind.Hero, error.ActualValue);
    }

    // Breaks if a world places an enemy at a height other than its type's.
    [Fact]
    public void A_new_world_floats_an_enemy_at_its_types_height()
    {
        var enemy = NewWorld().Entities.Single(e => e.IsEnemy);
        Assert.Equal(TypeTables.EnemyOf(enemy.Kind).FloatHeight, enemy.Pos.Y);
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
        Assert.Equal(Sword.Id, w.Hero.Loadout[Sword.Slot]);
    }

    [Fact]
    public void Equip_works_on_an_entity_that_is_not_the_hero()
    {
        var w = NewWorld();
        var banshee = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Assert.True(w.Equip(banshee.Id, Sword.Slot, Sword.Id));
        Assert.Equal(Sword.Id, banshee.Loadout[Sword.Slot]);
        Assert.Equal(TypeTables.NoItem, w.Hero.Loadout[Sword.Slot]);
    }

    [Fact]
    public void Equipping_no_item_empties_the_slot()
    {
        var w = NewWorld();
        w.Equip(w.Hero.Id, Sword.Slot, Sword.Id);
        Assert.True(w.Equip(w.Hero.Id, Sword.Slot, TypeTables.NoItem));
        Assert.Equal(TypeTables.NoItem, w.Hero.Loadout[Sword.Slot]);
    }

    [Fact]
    public void Equip_refuses_an_item_in_a_slot_it_does_not_fit()
    {
        var w = NewWorld();
        var wrongSlot = Enum.GetValues<EquipSlot>().First(s => s != Sword.Slot);
        Assert.False(w.Equip(w.Hero.Id, wrongSlot, Sword.Id));
        Assert.Equal(TypeTables.NoItem, w.Hero.Loadout[wrongSlot]);
    }

    [Fact]
    public void Equip_refuses_an_unknown_item()
    {
        var w = NewWorld();
        int unknownItem = TypeTables.AllItems.Max(i => i.Id) + 1;
        Assert.False(w.Equip(w.Hero.Id, Sword.Slot, unknownItem));
        Assert.Equal(TypeTables.NoItem, w.Hero.Loadout[Sword.Slot]);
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
        armed.Hero.Loadout.Put(Sword.Slot, Sword.Id);
        Assert.NotEqual(plain.StateHash(), armed.StateHash());
    }

    [Fact]
    public void The_state_hash_tells_two_different_items_apart()
    {
        var other = TypeTables.AllItems.First(i => i.Id != Sword.Id);
        var a = NewWorld(); var b = NewWorld();
        a.Hero.Loadout.Put(Sword.Slot, Sword.Id);
        b.Hero.Loadout.Put(Sword.Slot, other.Id);
        Assert.NotEqual(a.StateHash(), b.StateHash());
    }
}
