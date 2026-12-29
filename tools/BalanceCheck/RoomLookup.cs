using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace BalanceCheck;

/// <summary>What the diagnostics call the place a position is in: a room of the goals file, or the doorways.</summary>
public sealed class RoomLookup(IReadOnlyList<Room> rooms)
{
    public const string NoRoom = "doorways";

    public string AreaLabelAt(Vec3 position)
    {
        var room = rooms.FirstOrDefault(r => r.FloorTiles.Contains(position.TileX, position.TileZ));
        return room == null ? NoRoom : $"room {room.PlanNumber}";
    }
}
