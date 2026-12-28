using System.Collections.Generic;
using System.Linq;
using Game.Core.Maps;

namespace Game.Client.Rendering.Looks;

/// <summary>What a tile with terrain can look like. A new style (a water, a pit) is a value here and a row in <see cref="TerrainStyles"/>.</summary>
public enum TerrainStyle { Lava }

/// <param name="Name">The word for it in a tileset's `style` property.</param>
/// <param name="Terrain">The terrain it shows: a tile may not look like one thing and act like another.</param>
/// <param name="SelfLit">It shows its own colour, whatever light falls on it. This belongs to the look, not to the terrain.</param>
public sealed record TerrainLook(TerrainStyle Style, string Name, TerrainType Terrain, bool SelfLit);

public static class TerrainStyles
{
    static readonly TerrainLook[] Looks = { new(TerrainStyle.Lava, "lava", TerrainType.Fire, SelfLit: true) };

    /// <param name="property">Where the map names it, for the error.</param>
    public static TerrainLook Named(string name, string property) => Looks.FirstOrDefault(look => look.Name == name)
        ?? throw new MapFormatException(property, $"unknown {TiledMap.StyleProperty} '{name}' (expected one of {string.Join(", ", Looks.Select(look => look.Name))})");

    public static IReadOnlyList<TerrainLook> All => Looks;
}
