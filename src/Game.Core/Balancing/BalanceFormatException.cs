using System;

namespace Game.Core.Balancing;

/// <summary>The balance text cannot be used. <see cref="Property"/> names the wrong setting (<c>banshee.speed</c>), or the line when it has no setting name.</summary>
public sealed class BalanceFormatException(string property, string reason) : FormatException($"balance setting '{property}': {reason}")
{
    public string Property { get; } = property;
}
