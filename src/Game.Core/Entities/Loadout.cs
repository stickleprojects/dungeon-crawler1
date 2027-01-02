using System;
using System.Collections.Generic;

namespace Game.Core.Entities;

/// <summary>The item in each equipment slot and whether the carried torch is lit. Both are part of the state hash.</summary>
public sealed class Loadout
{
    readonly ItemId?[] _items = new ItemId?[Enum.GetValues<EquipSlot>().Length];

    /// <summary>Item id per <see cref="EquipSlot"/>; null is an empty slot.</summary>
    public IReadOnlyList<ItemId?> Items => _items;

    public ItemId? this[EquipSlot slot] => _items[(int)slot];

    /// <summary>The carried torch is lit (only ever with an item in the <see cref="EquipSlot.Light"/> slot).</summary>
    public bool TorchLit { get; private set; }

    /// <summary>The instant cast is in its slot.</summary>
    public bool HasInstantCast => this[EquipSlot.Charm] == TypeTables.InstantCastItem;

    /// <summary>Fills or empties a slot; <see cref="World.Equip"/> checks that the item fits. Emptying the light slot puts the torch out.</summary>
    internal void Put(EquipSlot slot, ItemId? itemId)
    {
        _items[(int)slot] = itemId;
        if (slot == EquipSlot.Light && itemId == null) TorchLit = false;
    }

    internal void ToggleTorch() => TorchLit = !TorchLit;
}
