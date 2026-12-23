using System;
using System.Linq;
using Game.Core;
using Xunit;

namespace Game.Core.Tests;

public class TypeTableTests
{
    [Fact]
    public void EveryEntityKindHasAType()
    {
        foreach (EntityKind k in Enum.GetValues<EntityKind>())
        {
            var t = EntityTypes.Get(k);
            Assert.Equal(k, t.Kind);
            Assert.False(string.IsNullOrEmpty(t.Look));
        }
        Assert.Equal(GameConfig.HeroHp, EntityTypes.Get(EntityKind.Hero).MaxHp);
        Assert.Equal(GameConfig.BansheeHp, EntityTypes.Get(EntityKind.Banshee).MaxHp);
    }

    [Theory]
    [InlineData("hero_start", EntityKind.Hero)]
    [InlineData("hero", EntityKind.Hero)]
    [InlineData("banshee", EntityKind.Banshee)]
    [InlineData("chest", EntityKind.Chest)]
    public void MapNamesResolve(string name, EntityKind kind)
    {
        Assert.True(EntityTypes.TryGetByMapName(name, out var t));
        Assert.Equal(kind, t.Kind);
    }

    [Fact]
    public void TorchIsNotAnEntity() => Assert.False(EntityTypes.TryGetByMapName("torch", out _));

    [Fact]
    public void ItemIdsAreUniqueNonZeroAndLookUp()
    {
        var all = ItemTypes.All.ToList();
        Assert.Equal(all.Count, all.Select(i => i.Id).Distinct().Count());
        Assert.DoesNotContain(all, i => i.Id == ItemTypes.None);
        Assert.True(ItemTypes.TryGet(ItemTypes.Sword, out var sword));
        Assert.Equal(EquipSlot.Weapon, sword.Slot);
        Assert.False(ItemTypes.TryGet(99, out _));
        Assert.Throws<ArgumentException>(() => ItemTypes.Get(99));
    }

    static World NewWorld() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(8, 8)), new Vec3(2.5f, 0, 2.5f));

    [Fact]
    public void Equip_SetsAndClearsASlot()
    {
        var w = NewWorld();
        Assert.Equal(0, w.Hero.EquippedItem(EquipSlot.Weapon));
        w.Equip(0, EquipSlot.Weapon, ItemTypes.Sword);
        Assert.Equal(ItemTypes.Sword, w.Hero.EquippedItem(EquipSlot.Weapon));
        w.Equip(0, EquipSlot.Weapon, ItemTypes.None);
        Assert.Equal(0, w.Hero.EquippedItem(EquipSlot.Weapon));
    }

    [Fact]
    public void Equip_RejectsBadInput()
    {
        var w = NewWorld();
        Assert.Throws<ArgumentException>(() => w.Equip(0, EquipSlot.Body, ItemTypes.Sword));
        Assert.Throws<ArgumentException>(() => w.Equip(0, EquipSlot.Weapon, 99));
        Assert.Throws<ArgumentException>(() => w.Equip(5, EquipSlot.Weapon, ItemTypes.Sword));
    }

    [Fact]
    public void Equipment_ChangesTheStateHash()
    {
        var a = NewWorld(); var b = NewWorld();
        Assert.Equal(a.StateHash(), b.StateHash());
        b.Equip(0, EquipSlot.Weapon, ItemTypes.Sword);
        Assert.NotEqual(a.StateHash(), b.StateHash());
        var c = NewWorld();
        c.Equip(0, EquipSlot.Weapon, ItemTypes.Staff);
        Assert.NotEqual(b.StateHash(), c.StateHash());
        b.Equip(0, EquipSlot.Weapon, ItemTypes.None);
        Assert.Equal(a.StateHash(), b.StateHash());
    }
}
