namespace Game.Core.Maps;

/// <summary>
/// What a floor tile is, as far as getting about goes. How much each one hinders whom is the balance file's, and what it looks like
/// is its style, which Core never reads. It touches walking only, not sight or shots. The words for these (in a tileset and in the
/// balance file) are the names in lower case. Do not reorder them: the numbers are in the map's hash.
/// </summary>
public enum TerrainType { Open, Fire, Chasm, Water, Mud }

/// <summary>
/// What a creature is made of, one each. The balance file says which element each creature is and how much each terrain hinders each
/// element; its words are these names in lower case. Do not reorder them: the numbers are in the balance's hash.
/// </summary>
public enum Element { Earth, Air, Fire, Water, Spirit }

/// <summary>
/// How much each terrain hinders one creature: 0 not at all, 1 it cannot enter, in between it is slowed by that share of its speed.
/// </summary>
public readonly record struct Hindrances(float Fire = 0f, float Chasm = 0f, float Water = 0f, float Mud = 0f)
{
    /// <summary>A hindrance of this or more bars the way.</summary>
    public const float Impassable = 1f;

    public float Of(TerrainType terrain) => terrain switch
    {
        TerrainType.Open => 0f,
        TerrainType.Fire => Fire,
        TerrainType.Chasm => Chasm,
        TerrainType.Water => Water,
        TerrainType.Mud => Mud,
        _ => throw new System.ArgumentOutOfRangeException(nameof(terrain), terrain, "unknown terrain"),
    };

    public bool Bars(TerrainType terrain) => Of(terrain) >= Impassable;
}

/// <summary>A tile of the terrain layer that names a style. Core only carries it; the client parses <see cref="Style"/> as it loads.</summary>
/// <param name="Property">Where the map says it, for a <see cref="MapFormatException"/>.</param>
public readonly record struct StyledTile(int X, int Z, string Style, string Property);
