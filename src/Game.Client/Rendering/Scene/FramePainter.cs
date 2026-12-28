using Game.Client.Diagnostics.Frames;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Sprites;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Scene;

/// <summary>
/// Draws the lit scene of a frame: the sprite passes, the light pass and the glows, in that order, into the scene targets.
/// It needs a graphics device, so it has no unit tests: the screenshots, the tune run and the jitter trace are its test (docs/plan-lookgame-split.md).
/// </summary>
sealed class FramePainter
{
    readonly GraphicsDevice _graphicsDevice;
    readonly SceneTargets _targets;
    readonly SpritePasses _sprites;
    readonly SceneLights _lights;
    readonly LightPass _lightPass;
    readonly GlowEffects _glows;
    readonly PartTimer _parts;

    /// <param name="parts">Gets a lap for each pass, the light pass and the glows.</param>
    public FramePainter(GraphicsDevice graphicsDevice, SceneTargets targets, SpritePasses sprites, SceneLights lights, LightPass lightPass, GlowEffects glows, PartTimer parts)
    {
        _graphicsDevice = graphicsDevice;
        _targets = targets;
        _sprites = sprites;
        _lights = lights;
        _lightPass = lightPass;
        _glows = glows;
        _parts = parts;
    }

    /// <summary>How many shadow casters the last light pass sent to the shader.</summary>
    public int ShadowCasterCount => _lightPass.ShadowCasterCount;

    /// <summary>The lights the last light pass sent to the shader.</summary>
    public LightBuffer Lights => _lights.Buffer;

    /// <summary>The colour, normal and height passes, the light pass, then the torch flames, fireballs and bursts, all in the low-res targets; the lit target is left set.</summary>
    public void DrawScene(DrawListBuilder<Sheet> drawList, float fractionalTick, float alpha)
    {
        _parts.Mark();
        _sprites.Draw(_targets.Colour, RenderPass.Colour, drawList);
        _parts.Lap(DrawPart.ColourPass);
        _sprites.Draw(_targets.Normal, RenderPass.Normal, drawList);
        _parts.Lap(DrawPart.NormalPass);
        _sprites.Draw(_targets.Height, RenderPass.Height, drawList);
        _parts.Lap(DrawPart.HeightPass);
        int torchCount = _lights.Fill(fractionalTick, alpha);
        _lightPass.Draw(_targets, _lights.Buffer, torchCount, _lights.ShaderFlicker, alpha);
        _parts.Lap(DrawPart.LightPass);
        _graphicsDevice.SetRenderTarget(_targets.Lit);
        _glows.Draw(fractionalTick, alpha);
        _parts.Lap(DrawPart.Glows);
    }
}
