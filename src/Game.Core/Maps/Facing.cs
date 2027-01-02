namespace Game.Core.Maps;

/// <summary>The way a placed object faces, on the ground: N is -z, E is +x, S is +z, W is -x.</summary>
public enum Facing { South = 0, East = 1, North = 2, West = 3 }

public static class FacingExtensions
{
    /// <summary>The ground direction (x, z) as a unit vector.</summary>
    public static (float X, float Z) Direction(this Facing f) => f switch
    {
        Facing.North => (0f, -1f),
        Facing.East => (1f, 0f),
        Facing.West => (-1f, 0f),
        Facing.South => (0f, 1f),
    };

    /// <summary>Reads Tiled's "N", "E", "S" or "W"; null or empty means South. False for anything else.</summary>
    public static bool TryParse(string? letter, out Facing facing)
    {
        facing = Facing.South;
        switch (letter)
        {
            case null or "" or "S": return true;
            case "N": facing = Facing.North; return true;
            case "E": facing = Facing.East; return true;
            case "W": facing = Facing.West; return true;
            default: return false;
        }
    }
}
