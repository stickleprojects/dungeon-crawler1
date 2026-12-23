using System;
using System.Collections.Generic;

namespace Game.Core;

/// <summary>Where an item is worn or held. The slot values are part of the state hash, so do not renumber.</summary>
public enum EquipSlot { Body = 0, Armour = 1, Weapon = 2 }

/// <summary>
/// A kind of entity, as data. <see cref="Look"/> is an id the client maps to a sprite or model; Core never reads it.
/// </summary>
public sealed record EntityType(EntityKind Kind, string Name, int MaxHp, string Look);

/// <summary>A kind of item, as data. Id 0 is reserved for "nothing equipped". <see cref="Look"/> is for rendering only.</summary>
public sealed record ItemType(int Id, string Name, EquipSlot Slot, string Look);

/// <summary>The entity type table. Hit points come from <see cref="GameConfig"/>.</summary>
public static class EntityTypes
{
    static readonly Dictionary<EntityKind, EntityType> ByKind = new()
    {
        [EntityKind.Hero] = new(EntityKind.Hero, "hero", GameConfig.HeroHp, "hero"),
        [EntityKind.Banshee] = new(EntityKind.Banshee, "banshee", GameConfig.BansheeHp, "banshee"),
        [EntityKind.Chest] = new(EntityKind.Chest, "chest", 1, "chest"),
    };

    public static EntityType Get(EntityKind kind) => ByKind[kind];

    /// <summary>Looks a type up by its map name (the Tiled object type): hero_start maps to the hero.</summary>
    public static bool TryGetByMapName(string name, out EntityType type)
    {
        var kind = name switch
        {
            "hero_start" or "hero" => (EntityKind?)EntityKind.Hero,
            "banshee" => EntityKind.Banshee,
            "chest" => EntityKind.Chest,
            _ => null,
        };
        if (kind is { } k) { type = ByKind[k]; return true; }
        type = null!;
        return false;
    }
}

/// <summary>The item type table. Ids are stable: they are stored in the state hash and, later, in saves.</summary>
public static class ItemTypes
{
    public const int None = 0;
    public const int Sword = 1;
    public const int Staff = 2;

    static readonly Dictionary<int, ItemType> ById = new()
    {
        [Sword] = new(Sword, "sword", EquipSlot.Weapon, "sword"),
        [Staff] = new(Staff, "staff", EquipSlot.Weapon, "staff"),
    };

    public static IEnumerable<ItemType> All => ById.Values;

    public static bool TryGet(int id, out ItemType type)
    {
        if (ById.TryGetValue(id, out var t)) { type = t; return true; }
        type = null!;
        return false;
    }

    public static ItemType Get(int id) =>
        ById.TryGetValue(id, out var t) ? t : throw new ArgumentException($"unknown item type {id}");
}
