using System;

namespace Game.Core;

/// <summary>How an enum value is written in the text the game reads and prints: its name in lower case.</summary>
public static class EnumWords
{
    public static string Word<TEnum>(this TEnum value) where TEnum : struct, Enum => value.ToString().ToLowerInvariant();
}
