using System;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Rendering.Sprites;

namespace Game.Client.Rendering.Scene;

/// <summary>
/// One of the three scene passes (colour, normal, height). It holds the shader technique that draws the pass and which of a
/// sheet's textures the pass reads, so no caller keeps a technique name and a pass number for the same thing.
/// </summary>
internal sealed class RenderPass
{
    public static readonly RenderPass Colour = new("Colour", sheet => sheet.Colour);
    public static readonly RenderPass Normal = new("Normal", sheet => sheet.Normal);
    public static readonly RenderPass Height = new("Height", sheet => sheet.Height);

    RenderPass(string techniqueName, Func<Sheet, Texture2D> sheetTexture)
    {
        TechniqueName = techniqueName;
        SheetTexture = sheetTexture;
    }

    /// <summary>The technique of Sprite.fx that draws this pass.</summary>
    public string TechniqueName { get; }

    public Func<Sheet, Texture2D> SheetTexture { get; }

    /// <summary>The word that names this pass in saved debug images (colour, normal, height).</summary>
    public string FileLabel => TechniqueName.ToLowerInvariant();
}
