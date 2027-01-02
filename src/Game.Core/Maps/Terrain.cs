using System;
using System.Linq;

namespace Game.Core.Maps;

/// <summary>
/// What a floor tile is, as far as getting about goes. How much each one hinders whom is the balance file's, and what it looks like
/// is its style, which Core never reads. It touches walking only, not sight or shots. The words for these (in a tileset and in the
/// balance file) are written out in <see cref="TerrainTypes"/>. Do not reorder them: the numbers are in the map's hash.
/// </summary>
public enum TerrainType { Open, Fire, Chasm, Water, Mud }

/// <summary>The word for each terrain, in a tileset, in the balance file and in messages. Open floor is the lack of one, so it is never read.</summary>
public static class TerrainTypes
{
    static readonly TerrainType[] _hinderingKinds = [.. Enum.GetValues<TerrainType>().Where(terrain => terrain != TerrainType.Open)];

    /// <summary>The words that can be read, as a refusal lists them.</summary>
    public static string Choices { get; } = string.Join(", ", _hinderingKinds.Select(terrain => terrain.Name()));

    public static string Name(this TerrainType terrain) =>
        !Enum.IsDefined(terrain) ? throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "unknown terrain") : terrain switch
        {
            TerrainType.Open => "open",
            TerrainType.Fire => "fire",
            TerrainType.Chasm => "chasm",
            TerrainType.Water => "water",
            TerrainType.Mud => "mud",
        };

    public static bool TryParse(string? word, out TerrainType terrain)
    {
        foreach (var each in _hinderingKinds)
            if (each.Name() == word) { terrain = each; return true; }
        terrain = default;
        return false;
    }
}

/// <summary>
/// What a creature is made of, one each. The balance file says which element each creature is and how much each terrain hinders each
/// element; its words are written out in <see cref="Elements"/>. Do not reorder them: the numbers are in the balance's hash.
/// </summary>
public enum Element { Earth, Air, Fire, Water, Spirit }

/// <summary>The word for each element, in the balance file.</summary>
public static class Elements
{
    static readonly Element[] _allElements = Enum.GetValues<Element>();

    /// <summary>The words there are, as a refusal lists them.</summary>
    public static string Choices { get; } = string.Join(", ", _allElements.Select(element => element.Name()));

    public static string Name(this Element element) =>
        !Enum.IsDefined(element) ? throw new ArgumentOutOfRangeException(nameof(element), element, "unknown element") : element switch
        {
            Element.Earth => "earth",
            Element.Air => "air",
            Element.Fire => "fire",
            Element.Water => "water",
            Element.Spirit => "spirit",
        };

    public static bool TryParse(string? word, out Element element)
    {
        foreach (var each in _allElements)
            if (each.Name() == word) { element = each; return true; }
        element = default;
        return false;
    }
}

/// <summary>
/// How much each terrain hinders one creature: 0 not at all, 1 it cannot enter, in between it is slowed by that share of its speed.
/// </summary>
public readonly record struct Hindrances(float Fire = 0f, float Chasm = 0f, float Water = 0f, float Mud = 0f)
{
    /// <summary>A hindrance of this or more bars the way.</summary>
    public const float Impassable = 1f;

    public float Of(TerrainType terrain) =>
        !Enum.IsDefined(terrain) ? throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "unknown terrain") : terrain switch
        {
            TerrainType.Open => 0f,
            TerrainType.Fire => Fire,
            TerrainType.Chasm => Chasm,
            TerrainType.Water => Water,
            TerrainType.Mud => Mud,
        };

    public bool Bars(TerrainType terrain) => Of(terrain) >= Impassable;
}

/// <summary>A tile of the terrain layer that names a style. Core only carries it; the client parses <see cref="Style"/> as it loads.</summary>
/// <param name="Property">Where the map says it, for a <see cref="MapFormatException"/>.</param>
public readonly record struct StyledTile(int X, int Z, string Style, string Property);
