using System;

namespace Game.Core.Heroes;

/// <summary>
/// A <see cref="LevelCarryOver"/> cannot be used, as text or as made. <see cref="Property"/> names the wrong value by its key in the text
/// (<c>hp</c>, <c>charm</c>), or gives the whole part when it is no key and value.
/// </summary>
public sealed class InvalidLevelCarryOverException(string property, string reason) : FormatException($"carried value '{property}': {reason}")
{
    public string Property { get; } = property;
}
