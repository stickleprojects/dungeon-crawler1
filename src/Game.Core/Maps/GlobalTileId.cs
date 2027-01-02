using Vogen;

namespace Game.Core.Maps;

/// <summary>A tile as a map's cells and objects name it (Tiled's "gid"): its tileset's first number plus its number within that tileset.</summary>
[ValueObject<int>]
internal readonly partial struct GlobalTileId;
