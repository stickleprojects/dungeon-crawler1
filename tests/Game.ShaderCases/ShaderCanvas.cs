using System.Linq;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.ShaderCases;

/// <summary>What a shader case draws with: the graphics device and the content of the game that runs it.</summary>
sealed class ShaderCanvas(GraphicsDevice device, ContentManager content)
{
    public ShaderPicture[] DrawLit(params LitScene[] scenes)
    {
        var rig = new LitShaderRig(device, content);
        return scenes.Select(rig.Draw).ToArray();
    }

    public ShaderPicture[] DrawSprites(params SpriteScene[] scenes)
    {
        using var rig = new SpriteShaderRig(device, content);
        return scenes.Select(rig.Draw).ToArray();
    }
}
