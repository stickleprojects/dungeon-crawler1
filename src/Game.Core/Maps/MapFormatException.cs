using System;

namespace Game.Core.Maps;

/// <summary>A map that cannot be loaded. <see cref="Property"/> names what is wrong, with a path when the name alone is not unique (for example "objects[3].x", "walls.data[12]", "tileheight").</summary>
public sealed class MapFormatException : FormatException
{
    public string Property { get; }
    public MapFormatException(string property, string reason) : base($"{property}: {reason}") => Property = property;
}
