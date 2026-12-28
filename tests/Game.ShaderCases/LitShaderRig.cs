using System;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Looks;
using Game.Client.Tuning;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.ShaderCases;

/// <summary>
/// Draws <see cref="LitScene"/>s with the light shader on its own and returns the pixels. It needs only a graphics device and the
/// content, so the same scenes can be drawn wherever the game runs.
/// </summary>
sealed class LitShaderRig
{
    const int SamplerCount = 4; // colour, normal, height, wall heights
    const int StripTriangles = 2;

    readonly GraphicsDevice _device;
    readonly Effect _effect;

    public LitShaderRig(GraphicsDevice device, ContentManager content)
    {
        _device = device;
        _effect = content.Load<Effect>("Lit");
    }

    public ShaderPicture Draw(LitScene scene)
    {
        using var colour = Picture(scene.Colour);
        using var normal = Picture(scene.Normal);
        using var height = Picture((x, y) => LitScene.HeightTexel(scene.HeightUnits(x, y)));
        using var walls = new Texture2D(_device, scene.WallRowUnits.Count, 1);
        var wallTexels = new Color[scene.WallRowUnits.Count];
        for (int x = 0; x < wallTexels.Length; x++) wallTexels[x] = LitScene.HeightTexel(scene.WallRowUnits[x]);
        walls.SetData(wallTexels);
        using var target = new RenderTarget2D(_device, LitScene.SizePx, LitScene.SizePx);

        SetParameters(scene, colour, normal, height, walls);
        _device.SetRenderTarget(target);
        for (int i = 0; i < SamplerCount; i++) _device.SamplerStates[i] = SamplerState.PointClamp;
        _device.BlendState = BlendState.Opaque;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, FullTarget(), 0, StripTriangles);
        _device.SetRenderTarget(null);
        return ShaderPicture.Of(target);
    }

    void SetParameters(LitScene scene, Texture2D colour, Texture2D normal, Texture2D height, Texture2D walls)
    {
        var tune = new Tune(factory: true);
        tune.Set(scene.Look);
        var casters = new CasterSlots();
        casters.Fill(scene.Casters);

        var parameters = new LitShaderParameters(name => _effect.Parameters[name]);
        parameters.SetView(LitScene.PixelsPerUnit, new Vector2(LitScene.SizePx), new Vector2(LitScene.SizePx / 2));
        parameters.SetLights(scene.Lights, scene.TorchCount, scene.Flicker);
        parameters.SetCasters(casters);
        parameters.SetQuality(characterGrade: 1f, scene.SceneSaturation);
        // The hero in his slot and the banshee in the next, as on a level with banshees.
        parameters.SetLook(tune, LevelLooks.For([EntityKind.Banshee], nameof(LitScene), nameof(LitScene)).All);
        if (scene.HeroLookSlot != null) parameters.SetLook(tune, [new SlottedLook(CharacterLooks.Of(EntityKind.Hero), scene.HeroLookSlot.Value)]);
        parameters.SetSceneTextures(colour, normal, height);
        parameters.SetWalls(walls);
    }

    Texture2D Picture(Func<int, int, Color> texel)
    {
        var texels = new Color[LitScene.SizePx * LitScene.SizePx];
        for (int y = 0; y < LitScene.SizePx; y++)
        {
            for (int x = 0; x < LitScene.SizePx; x++) texels[y * LitScene.SizePx + x] = texel(x, y);
        }
        var texture = new Texture2D(_device, LitScene.SizePx, LitScene.SizePx);
        texture.SetData(texels);
        return texture;
    }

    static VertexPositionColorTexture[] FullTarget() =>
    [
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    ];
}
