namespace Game.Client.Rendering.Scene;

/// <summary>
/// Draw order: standing items sort by x + z (tiles further from the viewer first) plus an offset that puts one kind in front of another
/// on the same tile. Changing an offset makes walls, torches or characters draw in the wrong order, and changes which walls are in front
/// of a thing (<see cref="SeeThroughWalls"/>).
/// </summary>
static class DrawOrder
{
    /// <summary>A wall tile's key is its x + z plus this.</summary>
    public const float Wall = 1f;
    public const float Torch = 0.6f;
    /// <summary>Chests, characters and the hero's own key (walls fade round him only in front of this).</summary>
    public const float Standing = 0.3f;
    /// <summary>Under whoever stands on the same spot.</summary>
    public const float Pickup = 0.2f;
}
