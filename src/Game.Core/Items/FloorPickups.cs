using System;
using System.Collections.Generic;

namespace Game.Core.Items;

/// <summary>The items lying on the floor, in the order they were dropped.</summary>
public sealed class FloorPickups
{
    readonly List<Pickup> _items = new();
    int _nextId;

    public IReadOnlyList<Pickup> Items => _items;

    public Pickup Drop(PickupKind kind, Vec3 pos)
    {
        var pickup = new Pickup(PickupId.From(_nextId++), kind, pos);
        _items.Add(pickup);
        return pickup;
    }

    /// <summary>Whether something already lies on this tile.</summary>
    public bool IsOn(int tileX, int tileZ) => _items.Exists(item => item.Pos.TileX == tileX && item.Pos.TileZ == tileZ);

    /// <summary>Offers every item within <paramref name="range"/> of the point to <paramref name="take"/>; one it takes is gone.</summary>
    public void TakeWithin(Vec3 point, float range, Func<Pickup, bool> take)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Pos.GroundDistanceTo(point) > range || !take(_items[i])) continue;
            _items.RemoveAt(i);
            i--;
        }
    }
}
