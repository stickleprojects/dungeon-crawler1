using System;
using Game.Client.Rendering.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.ShaderCases;

/// <summary>
/// Draws <see cref="SpriteScene"/>s the way <c>SpritePasses</c> draws a sprite, and returns the pixels. It needs only a graphics device and
/// the content, so the same scenes can be drawn wherever the game runs.
/// </summary>
sealed class SpriteShaderRig : IDisposable
{
    readonly GraphicsDevice _device;
    readonly Effect _effect;
    readonly SpriteBatch _batch;

    public SpriteShaderRig(GraphicsDevice device, ContentManager content)
    {
        _device = device;
        _effect = content.Load<Effect>("Sprite");
        _batch = new SpriteBatch(device);
    }

    public ShaderPicture Draw(SpriteScene scene)
    {
        var texels = new Color[SpriteScene.SizePx * SpriteScene.SizePx];
        for (int y = 0; y < SpriteScene.SizePx; y++)
        {
            for (int x = 0; x < SpriteScene.SizePx; x++) texels[y * SpriteScene.SizePx + x] = scene.Texel(x, y);
        }
        using var sprite = new Texture2D(_device, SpriteScene.SizePx, SpriteScene.SizePx);
        sprite.SetData(texels);
        using var target = new RenderTarget2D(_device, SpriteScene.SizePx, SpriteScene.SizePx);

        _device.SetRenderTarget(target);
        _device.Clear(SpriteScene.Background);
        _effect.CurrentTechnique = _effect.Techniques[scene.Pass.TechniqueName];
        SetFade(scene);
        _effect.Parameters["Dissolve"].SetValue(scene.Dissolve);
        _effect.Parameters["TexSize"].SetValue(new Vector2(SpriteScene.SizePx));
        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _effect);
        var tint = scene.Tint;
        if (scene.SeeThrough) tint.B = WallFadeTint.Of(scene.Left, 0, SpriteScene.SizePx);
        if (scene.UnderWall) tint.B = WallFadeTint.UnderWall;
        _effect.Parameters["WallTexWidth"].SetValue((float)SpriteScene.SizePx);
        _batch.Draw(sprite, new Vector2(scene.Left, 0f), tint);
        _batch.End();
        _device.SetRenderTarget(null);
        return ShaderPicture.Of(target);
    }

    // The same parameter names as the sprite passes' faded draw.
    void SetFade(SpriteScene scene)
    {
        _effect.Parameters["FadeOn"].SetValue(scene.Fade != null && scene.FadeOn ? 1f : 0f);
        if (scene.Fade == null) return;
        _effect.Parameters["SpriteOrigin"].SetValue(Vector2.Zero);
        _effect.Parameters["FadeCentre"].SetValue(scene.Fade.Centre);
        _effect.Parameters["FadeRadius"].SetValue(scene.Fade.Radius);
    }

    public void Dispose() => _batch.Dispose();
}
