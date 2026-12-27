using System;

namespace Game.Core.Maps;

/// <summary>
/// What bars the way onto a tile that has no wall. It bars walking, not sight or shots. What such a tile looks like is its style,
/// which Core never reads. A tile has one; <see cref="Crossing.CrossedBy"/> gives the set a creature can cross.
/// </summary>
[Flags]
public enum Blocker
{
    None = 0,
    Fire = 1,
    Chasm = 2,
    Water = 4,
}

/// <summary>What sets a kind of creature apart in where it can go. It may have several.</summary>
[Flags]
public enum CreatureTraits
{
    None = 0,
    Flame = 1,
    Flying = 2,
    Spirit = 4,
}

/// <summary>The one table of which traits cross which blockers.</summary>
public static class Crossing
{
    static readonly (CreatureTraits Trait, Blocker Crosses)[] Table =
    {
        (CreatureTraits.Flame, Blocker.Fire),
        (CreatureTraits.Flying, Blocker.Chasm),
        (CreatureTraits.Spirit, Blocker.Water),
    };

    public static Blocker CrossedBy(CreatureTraits traits)
    {
        var crossed = Blocker.None;
        foreach (var (trait, crosses) in Table)
            if (traits.HasFlag(trait)) crossed |= crosses;
        return crossed;
    }
}

/// <summary>A tile of the terrain layer that names a style. Core only carries it; the client parses <see cref="Style"/> as it loads.</summary>
/// <param name="Property">Where the map says it, for a <see cref="MapFormatException"/>.</param>
public readonly record struct StyledTile(int X, int Z, string Style, string Property);
