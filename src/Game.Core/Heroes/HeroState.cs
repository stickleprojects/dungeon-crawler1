using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Core.Heroes;

/// <summary>
/// The hero's state that is saved and restored: his health, the fire staff, what is in his equipment slots (the instant cast is one),
/// the weapon in his hand and whether his torch is lit. It cannot change, and cannot describe a hero who could not exist; whether his
/// health fits the level's maximum needs that maximum, so <see cref="ValidateHealth"/> checks it. <see cref="World.HeroState"/> reads it,
/// <see cref="WorldSetup.Hero"/> starts a world with it and <see cref="HeroStateJson"/> writes it as JSON.
/// </summary>
public sealed record HeroState
{
    public HeroState(int hp, bool hasFireStaff, WeaponKind weapon, bool torchLit, IReadOnlyDictionary<EquipSlot, int> items)
    {
        if (hp < 1) throw new InvalidHeroStateException(HeroStateJson.HpKey, $"{hp} is not above 0");
        if (!Enum.IsDefined(weapon))
            throw new InvalidHeroStateException(HeroStateJson.WieldedWeaponKey, $"{weapon} is no weapon");
        if (weapon == WeaponKind.Fireball && !hasFireStaff)
            throw new InvalidHeroStateException(HeroStateJson.WieldedWeaponKey, "the fire staff is in his hand but he has none");
        var bySlot = new int[Enum.GetValues<EquipSlot>().Length];
        foreach (var (slot, itemId) in items)
        {
            if (!Enum.IsDefined(slot)) throw new InvalidHeroStateException(slot.ToString(), "no such equipment slot");
            if (itemId != TypeTables.NoItem && TypeTables.Item(itemId)?.Slot != slot)
                throw new InvalidHeroStateException(HeroStateJson.KeyFor(slot), $"item {itemId} does not go there");
            bySlot[(int)slot] = itemId;
        }
        if (torchLit && bySlot[(int)EquipSlot.Light] == TypeTables.NoItem)
            throw new InvalidHeroStateException(HeroStateJson.TorchLitKey, "lit, but he carries no torch");
        Hp = hp;
        HasFireStaff = hasFireStaff;
        Weapon = weapon;
        TorchLit = torchLit;
        Items = Array.AsReadOnly(bySlot);
    }

    /// <summary>
    /// The one definition of a new hero: full health, the sword and no fire staff, the torch carried and unlit, the other slots empty.
    /// He is who plays when there is no state to load, and what a loaded state leaves out is taken from him.
    /// </summary>
    public static HeroState NewHero(Balance balance) => NewHero(balance, hasFireStaff: false);

    /// <summary>A new hero on a map played by itself, whose hero start says whether he has the fire staff too.</summary>
    internal static HeroState NewHero(Balance balance, bool hasFireStaff) =>
        new(balance.MaxHpOf(EntityKind.Hero), hasFireStaff, WeaponKind.Melee, torchLit: false,
            new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem });

    public int Hp { get; }
    public bool HasFireStaff { get; }
    /// <summary>The weapon in his hand.</summary>
    public WeaponKind Weapon { get; }
    public bool TorchLit { get; }
    /// <summary>Item id per <see cref="EquipSlot"/> (<see cref="TypeTables.NoItem"/> = empty).</summary>
    public IReadOnlyList<int> Items { get; }

    /// <summary>Throws <see cref="InvalidHeroStateException"/> when his health is above <paramref name="maxHp"/>.</summary>
    internal void ValidateHealth(int maxHp)
    {
        if (Hp > maxHp) throw new InvalidHeroStateException(HeroStateJson.HpKey, $"{Hp} is more than his {maxHp}");
    }

    public bool Equals(HeroState? other) =>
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
