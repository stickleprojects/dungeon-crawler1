namespace Game.Client.Rendering.Scene;

/// <summary>The box of a chest, in world units, standing on the floor: what a tap picks it by and what a wall can hide of it.</summary>
public static class ChestShape
{
    public const float WidthUnits = 1f;
    public const float HalfWidthUnits = WidthUnits / 2f;
    public const float HeightUnits = 0.8f;
    /// <summary>Where a script target taps the chest.</summary>
    public const float CentreHeightUnits = HeightUnits / 2f;
}
