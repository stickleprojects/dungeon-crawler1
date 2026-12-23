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
            var t = TypeTables.Entity(k);
            Assert.Equal(k, t.Kind);
            Assert.False(string.IsNullOrEmpty(t.Look));
        }
        Assert.Equal(GameConfig.HeroHp, TypeTables.Entity(EntityKind.Hero).MaxHp);
        Assert.Equal(GameConfig.BansheeHp, TypeTables.Entity(EntityKind.Banshee).MaxHp);
    }

    [Fact]
    public void ItemIdsAreUniqueNonZeroAndLookUp()
    {
        var all = TypeTables.AllItems;
        Assert.Equal(all.Count, all.Select(i => i.Id).Distinct().Count());
        Assert.DoesNotContain(all, i => i.Id == TypeTables.NoItem);
        Assert.Equal(EquipSlot.Weapon, TypeTables.Item(1)!.Slot);
        Assert.Null(TypeTables.Item(99));
        Assert.Null(TypeTables.Item(TypeTables.NoItem));
    }

    static World NewWorld() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(8, 8)), new Vec3(2.5f, 0, 2.5f));

    [Fact]
    public void Equip_SetsAndClearsASlot()
    {
        var w = NewWorld();
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)EquipSlot.Weapon]);
        Assert.True(w.Equip(0, EquipSlot.Weapon, 1));
        Assert.Equal(1, w.Hero.Equipment[(int)EquipSlot.Weapon]);
        Assert.True(w.Equip(0, EquipSlot.Weapon, TypeTables.NoItem));
        Assert.Equal(TypeTables.NoItem, w.Hero.Equipment[(int)EquipSlot.Weapon]);
    }

    [Fact]
    public void Equip_RejectsBadInput()
    {
        var w = NewWorld();
        Assert.False(w.Equip(0, EquipSlot.Body, 1));       // a sword does not fit the body slot
        Assert.False(w.Equip(0, EquipSlot.Weapon, 99));
        Assert.False(w.Equip(5, EquipSlot.Weapon, 1));
    }

    [Fact]
    public void Equipment_ChangesTheStateHash()
    {
        var a = NewWorld(); var b = NewWorld();
        Assert.Equal(a.StateHash(), b.StateHash());
        b.Equip(0, EquipSlot.Weapon, 1);
        Assert.NotEqual(a.StateHash(), b.StateHash());
        var c = NewWorld();
        c.Equip(0, EquipSlot.Weapon, 2);
        Assert.NotEqual(b.StateHash(), c.StateHash());
        b.Equip(0, EquipSlot.Weapon, TypeTables.NoItem);
        Assert.Equal(a.StateHash(), b.StateHash());
    }
}
