using System;

namespace Game.Core.Heroes;

/// <summary>
/// A <see cref="HeroState"/> cannot be used, as JSON or as made. <see cref="Property"/> names the wrong value by its property in the JSON
/// (<c>hp</c>, <c>charm</c>), or gives the whole text when it is no JSON object.
/// </summary>
public sealed class InvalidHeroStateException(string property, string reason) : FormatException($"hero state value '{property}': {reason}")
{
    public string Property { get; } = property;
}
