namespace Game.Core.Balancing;

/// <summary>What a setting's value must be.</summary>
public enum BalanceRule
{
    /// <summary>A number more than zero: anything divided by, and ranges that would be useless at zero.</summary>
    PositiveNumber,

    /// <summary>A whole number more than zero.</summary>
    PositiveWhole,

    /// <summary>A whole number, zero or more.</summary>
    WholeFromZero,

    /// <summary>A whole number from 0 to 100.</summary>
    Percent,

    /// <summary>A number from 0 to 1: how much a terrain hinders an element.</summary>
    Hindrance,

    /// <summary>A word naming one <see cref="Maps.Element"/>.</summary>
    Element,
}

/// <summary>One setting of the balance file: the name it has there and what its value must be.</summary>
public readonly record struct BalanceKey(string Name, BalanceRule Rule);
