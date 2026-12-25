using System.Collections.Generic;

namespace Game.Core.Entities;

/// <summary>The torch has a slot of its own (<see cref="Light"/>) and takes no hand. New slots go at the end: the numbers index the equipment array.</summary>
public enum EquipSlot { Weapon, Body, Head, Light }

/// <summary>
/// A kind of entity: ids, stats and a <see cref="Look"/> id only. <see cref="Spacing"/> is how far apart enemies of the kind keep (units; 0 for the others). Core never draws; the client maps a look id to its sprite layers.
/// </summary>
public sealed record EntityType(EntityKind Kind, string Name, string Look, int MaxHp, float Spacing);

/// <summary>A kind of item. <see cref="Look"/> is the client's layer id; the stats are Core's.</summary>
public sealed record ItemType(int Id, string Name, string Look, EquipSlot Slot, int Damage);

/// <summary>The data tables. Item id 0 means "nothing equipped".</summary>
public static class TypeTables
{
    public const int NoItem = 0;
    /// <summary>The torch the hero carries.</summary>
    public const int TorchItem = 3;

    static readonly EntityType[] Entities =
    {
        new(EntityKind.Hero, "hero", "hero", GameConfig.HeroHp, 0f),
        new(EntityKind.Banshee, "banshee", "banshee", GameConfig.BansheeHp, GameConfig.BansheeSpacing),
        new(EntityKind.Chest, "chest", "chest", 1, 0f),
    };

    static readonly ItemType[] Items =
    {
        new(1, "sword", "sword", EquipSlot.Weapon, GameConfig.MeleeDamageMin),
        new(2, "fire_staff", "fire_staff", EquipSlot.Weapon, GameConfig.FireballDamageMin),
        new(TorchItem, "torch", "torch", EquipSlot.Light, 0),
    };

    public static EntityType Entity(EntityKind kind) => Entities[(int)kind];

    /// <summary>The item with this id, or null for <see cref="NoItem"/> or an unknown id.</summary>
    public static ItemType? Item(int id)
    {
        foreach (var i in Items) if (i.Id == id) return i;
        return null;
    }

    public static IReadOnlyList<ItemType> AllItems => Items;
}
