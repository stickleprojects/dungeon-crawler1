using System;
using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Maps;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tuning;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Scene;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The light pass: lights the colour, normal and height targets into the lit target with the light shader, with the shadow casters and
/// the map's wall heights.
/// It needs a graphics device, so it has no unit tests: the screenshots and the lit shader cases are its test.
/// </summary>
sealed class LightPass : IDisposable
{
    const float ShadowReachUnits = 3f; // a shadow reaches about 3 tiles; casters further away are not sent
    const float NeutralCharacterGrade = 1.0f; // the exporter already grades characters: neutral saturation and contrast
    const float SceneSaturation = 0.6f;
    const int QuadTriangleCount = 2; // the full-screen light quad is a strip of two triangles
    const int LitSamplerCount = 4; // colour, normal, height and wall heights

    static readonly VertexPositionColorTexture[] _quad =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };

    readonly GraphicsDevice _graphicsDevice;
    readonly Effect _litEffect;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly Tune _tune;
    readonly LevelLooks _looks;
    readonly int _quadDraws;
    readonly BlendState _blend;
    readonly Texture2D _wallHeights;
    // Reused by every light pass, so it allocates nothing.
    readonly LitShaderParameters _litParameters;
    readonly ShadowCasters _shadowCasters = new();
    readonly CasterSlots _casterSlots = new();

    /// <param name="looks">The characters this level shows, with their slots in the light shader.</param>
    /// <param name="stress">The stress run, or null outside one; only in one do the two load settings count.</param>
    /// <param name="stressLoad">Stress run: how many times the light pass is drawn (1 = normal).</param>
    /// <param name="loadAdditive">Stress probe: draw the extra light passes additively.</param>
    public LightPass(GraphicsDevice graphicsDevice, Effect litEffect, Camera camera, WorldSession session, Tune tune, LevelLooks looks, StressSpec? stress, int stressLoad,
        bool loadAdditive)
    {
        _graphicsDevice = graphicsDevice;
        _litEffect = litEffect;
        _camera = camera;
        _session = session;
        _tune = tune;
        _looks = looks;
        // Extra passes redraw the same picture: a probe for spare GPU capacity.
        _quadDraws = Math.Max(1, stress.HasValue ? stressLoad : 1);
        _blend = stress.HasValue && stressLoad > 1 && loadAdditive ? BlendState.Additive : BlendState.Opaque;
        _litParameters = new LitShaderParameters(name => _litEffect.Parameters[name]);
        _wallHeights = CreateWallHeights(graphicsDevice, session.World.Map);
    }

    /// <summary>How many shadow casters the last light pass sent to the shader.</summary>
    public int ShadowCasterCount { get; private set; }

    /// <summary>Draws into the lit target of <paramref name="targets"/>, which is left set.</summary>
    /// <param name="torchCount">How many of the lights are torches.</param>
    /// <param name="shaderFlicker">The torch flicker applied after quantisation (1 = none).</param>
    public void Draw(SceneTargets targets, LightBuffer lights, int torchCount, float shaderFlicker, float alpha)
    {
        _casterSlots.Fill(SelectShadowCasters(targets, alpha));
        ShadowCasterCount = _casterSlots.Count;
        SetLitEffectParameters(targets, lights, torchCount, shaderFlicker);
        DrawLightQuad(targets.Lit);
    }

    public void Dispose() => _wallHeights.Dispose();

    static Texture2D CreateWallHeights(GraphicsDevice graphicsDevice, TileMap map)
    {
        var texture = new Texture2D(graphicsDevice, map.Width, map.Depth);
        texture.SetData(WallHeightTexels.Of(map));
        return texture;
    }

    IReadOnlyList<Caster> SelectShadowCasters(SceneTargets targets, float alpha)
    {
        _shadowCasters.Clear();
        var entities = _session.World.Entities;
        // By index: foreach over the interface would allocate an enumerator every frame.
        for (int i = 0; i < entities.Count; i++)
        {
            var entity = entities[i];
            if (!entity.IsAlive) continue;
            var renderPos = _session.RenderPos(entity, alpha);
            var screen = _camera.Proj(renderPos.X, renderPos.Y, renderPos.Z);
            _shadowCasters.Add(new CasterCandidate(entity.Id.Value, entity.LooksLikeChest ? EntityKind.Chest : entity.Kind, renderPos.X, renderPos.Y, renderPos.Z, screen.X, screen.Y));
        }
        return _shadowCasters.Select(_session.World.Hero.Id.Value, targets.RenderTargetWidth, targets.RenderTargetHeight, ShadowReachUnits * _camera.Ppu);
    }

    void SetLitEffectParameters(SceneTargets targets, LightBuffer lights, int torchCount, float shaderFlicker)
    {
        _litParameters.SetView(_camera.Ppu, new Vector2(targets.RenderTargetWidth, targets.RenderTargetHeight), new Vector2(_camera.Ox, _camera.Oy));
        _litParameters.SetLights(lights, torchCount, shaderFlicker);
        _litParameters.SetCasters(_casterSlots);
        // The exporter already grades the characters, so they get neutral saturation and contrast here.
        _litParameters.SetQuality(NeutralCharacterGrade, SceneSaturation);
        _litParameters.SetLook(_tune, _looks.All);
        _litParameters.SetSceneTextures(targets.Colour, targets.Normal, targets.Height);
        _litParameters.SetWalls(_wallHeights);
    }

    void DrawLightQuad(RenderTarget2D lit)
    {
        _graphicsDevice.SetRenderTarget(lit);
        _graphicsDevice.Clear(Color.Black);
        for (int i = 0; i < LitSamplerCount; i++) _graphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        _graphicsDevice.BlendState = _blend;
        for (int pass = 0; pass < _quadDraws; pass++)
        {
            _litEffect.CurrentTechnique.Passes[0].Apply();
            _graphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, _quad, 0, QuadTriangleCount);
        }
    }
}
