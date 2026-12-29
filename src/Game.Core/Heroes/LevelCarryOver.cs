using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Core.Heroes;

/// <summary>
/// What the hero takes from one level to the next, and has again when he reloads it: his health, the fire staff, what is in his
/// equipment slots (the instant cast is one), the weapon in his hand and whether his torch is lit. Orders, waits and potions on the floor
/// are not his. It cannot change, and cannot describe a hero who could not exist; whether his health fits the level's maximum is the
/// world's to check. <see cref="World.HeroCarryOver"/> reads it, <see cref="WorldSetup.Carried"/> starts a world with it and
/// <see cref="LevelCarryOverTextCodec"/> writes it as text.
/// </summary>
public sealed record LevelCarryOver
{
    public LevelCarryOver(int hp, bool hasFireStaff, WeaponKind weapon, bool torchLit, IReadOnlyDictionary<EquipSlot, int> items)
    {
        if (hp < 1) throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.HpKey, $"{hp} is not above 0");
        if (!Enum.IsDefined(weapon))
            throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.WieldedWeaponKey, $"{weapon} is no weapon");
        if (weapon == WeaponKind.Fireball && !hasFireStaff)
            throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.WieldedWeaponKey, "the fire staff is in his hand but he has none");
        var bySlot = new int[Enum.GetValues<EquipSlot>().Length];
        foreach (var (slot, itemId) in items)
        {
            if (!Enum.IsDefined(slot)) throw new InvalidLevelCarryOverException(slot.ToString(), "no such equipment slot");
            if (itemId != TypeTables.NoItem && TypeTables.Item(itemId)?.Slot != slot)
                throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.KeyFor(slot), $"item {itemId} does not go there");
            bySlot[(int)slot] = itemId;
        }
        if (torchLit && bySlot[(int)EquipSlot.Light] == TypeTables.NoItem)
            throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.TorchLitKey, "lit, but he carries no torch");
        Hp = hp;
        HasFireStaff = hasFireStaff;
        Weapon = weapon;
        TorchLit = torchLit;
        Items = Array.AsReadOnly(bySlot);
    }

    public int Hp { get; }
    public bool HasFireStaff { get; }
    /// <summary>The weapon in his hand.</summary>
    public WeaponKind Weapon { get; }
    public bool TorchLit { get; }
    /// <summary>Item id per <see cref="EquipSlot"/> (<see cref="TypeTables.NoItem"/> = empty).</summary>
    public IReadOnlyList<int> Items { get; }

    public bool Equals(LevelCarryOver? other) =>
        other != null && Hp == other.Hp && HasFireStaff == other.HasFireStaff && Weapon == other.Weapon && TorchLit == other.TorchLit
        && Items.SequenceEqual(other.Items);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Hp);
        hash.Add(HasFireStaff);
        hash.Add(Weapon);
        hash.Add(TorchLit);
        foreach (int itemId in Items) hash.Add(itemId);
        return hash.ToHashCode();
    }
}
