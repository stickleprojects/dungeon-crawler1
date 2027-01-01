using System;

namespace Game.Core.Saves;

/// <summary>A saved slot's text cannot be used. <see cref="Property"/> names the wrong value by its property in the JSON, or is the whole text when it is no JSON object.</summary>
public sealed class InvalidSaveSlotException(string property, string reason) : FormatException($"save slot value '{property}': {reason}")
{
    public string Property { get; } = property;
}
