using System;

namespace Game.Core.Maps;

/// <summary>
/// What bars the way onto a tile that has no wall. It bars walking, not sight or shots. What such a tile looks like is its style,
/// which Core never reads. A tile has one; <see cref="Balancing.Balance.CrossedBy"/> gives the set a creature can cross.
/// A balance file's words for these are the names in lower case.
/// </summary>
[Flags]
public enum Blocker
{
    None = 0,
    Fire = 1,
    Chasm = 2,
    Water = 4,
}

/// <summary>
/// What a creature is made of, one each. The balance file says which element each creature is and which blockers each element
/// crosses; its words are these names in lower case, so renaming one is a change here and there. Do not reorder them: the numbers
/// are in the balance's hash.
/// </summary>
public enum Element { Earth, Air, Fire, Water, Spirit }

/// <summary>A tile of the terrain layer that names a style. Core only carries it; the client parses <see cref="Style"/> as it loads.</summary>
/// <param name="Property">Where the map says it, for a <see cref="MapFormatException"/>.</param>
public readonly record struct StyledTile(int X, int Z, string Style, string Property);
