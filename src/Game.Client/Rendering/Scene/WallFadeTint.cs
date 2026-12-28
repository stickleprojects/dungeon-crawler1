using System;

namespace Game.Client.Rendering.Scene;

/// <summary>
/// The blue of a sprite's tint as Sprite.fx reads it for a wall faded all over: the wall's height in texels and whether its top-left
/// corner is on an odd column or row, so that the dither stays on the screen's pixels and every faded wall drops the same ones, without
/// a batch of its own. 0 and 255 (a tint that says nothing, and white) mean a sprite drawn as it is.
/// <see cref="UnderWall"/> marks the floor drawn under such a wall, which is given no light.
/// </summary>
public static class WallFadeTint
{
    /// <summary>The corner's parity: one of four.</summary>
    const int Parities = 4;

    /// <summary>The floor under a faded wall; below every wall's code, which is at least <see cref="Parities"/>.</summary>
    public const byte UnderWall = 1;

    /// <summary>The tallest wall texture, in texels, whose code stays below 255.</summary>
    public const int MaxTextureHeight = 62;

    public static byte Of(int screenLeft, int screenTop, int textureHeight)
    {
        if (textureHeight < 1 || textureHeight > MaxTextureHeight)
            throw new ArgumentOutOfRangeException(nameof(textureHeight), textureHeight, $"a faded wall's texture is 1 to {MaxTextureHeight} texels high");
        return (byte)(Parities * textureHeight + (screenLeft & 1) + 2 * (screenTop & 1));
    }
}
