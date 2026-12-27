using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Client.Rendering;

/// <summary>A character look and the slot of the light shader's look arrays it has on this level.</summary>
public readonly record struct SlottedLook(CharacterLook Look, int Slot);

/// <summary>
/// The characters one level shows: the hero and the monster kinds it allows. Each is given a slot in the light shader's look arrays when
/// the level loads, and only their sprite sheets are loaded.
/// </summary>
public sealed class LevelLooks
{
    readonly SlottedLook[] _looks; // the slot is the index
    readonly Dictionary<EntityKind, int> _slots;

    LevelLooks(IReadOnlyList<EntityKind> kinds)
    {
        _looks = kinds.Select((kind, slot) => new SlottedLook(CharacterLooks.Of(kind), slot)).ToArray();
        _slots = kinds.Select((kind, slot) => (kind, slot)).ToDictionary(entry => entry.kind, entry => entry.slot);
    }

    /// <summary>The hero first, then the monsters in <see cref="EntityKind"/> order.</summary>
    public ReadOnlySpan<SlottedLook> All => _looks;

    /// <summary>
    /// The looks of a level with these monster kinds (no repeats; the hero is added). More kinds than the slots hold is a
    /// <see cref="MapFormatException"/> naming them.
    /// </summary>
    /// <param name="property">What in the map listed the kinds, for the error.</param>
    /// <param name="mapName">The map, for the error.</param>
    /// <param name="slots">The size of the shader's look arrays.</param>
    public static LevelLooks For(IEnumerable<EntityKind> monsters, string property, string mapName, int slots = CharacterLooks.ShaderSlots)
    {
        var kinds = monsters.Order().ToList();
        int room = slots - 1; // the hero has one
        if (kinds.Count > room)
            throw new MapFormatException(property, $"map '{mapName}' has {kinds.Count} monster kinds ({string.Join(", ", kinds.Select(kind => TypeTables.Entity(kind).Name))}); a level has room for {room}");
        return new LevelLooks([EntityKind.Hero, .. kinds]);
    }

    /// <summary>The light shader slot of a kind of character; throws, naming the kind, for one this level did not load.</summary>
    public int SlotOf(EntityKind kind) => _slots.TryGetValue(kind, out int slot) ? slot
        : throw new ArgumentOutOfRangeException(nameof(kind), kind, $"this level did not load the look of a {TypeTables.Entity(kind).Name}");
}
