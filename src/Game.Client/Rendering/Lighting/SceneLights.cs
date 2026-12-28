using System;
using System.Collections.Generic;
using Game.Core;
using Microsoft.Xna.Framework;
using Game.Client.Cameras;
using Game.Client.Diagnostics.Stress;
using Game.Client.Maps;
using Game.Client.Tuning;
using static Game.Client.Rendering.Scene.SceneMetrics;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The point lights of a frame, read from the world: stress lights, torches, the hero's carried torch, fireballs, gathering balls and
/// impacts, in that order, with the torches' count for the light shader.
/// </summary>
sealed class SceneLights
{
    // Light colours are linear RGB multipliers where 1 is full white; above 1 they overexpose and the level steps clip them.
    // Hand-tuned (torches warm orange, fire a little hotter); changing them changes every lit screenshot.
    static readonly Vector3 _torchLightColour = new(3.2f, 1.6f, 0.65f);
    static readonly Vector3 _fireLightColour = new(4.0f, 1.7f, 0.5f);

    const float TorchLightOutUnits = 0.35f; // how far the light sits out from the wall face, past the mount point
    const float TorchLightHeightUnits = 1.9f;
    const float WallImpactMinDistanceUnits = 0.01f; // below this the hero is too close to give a direction
    const float WallImpactPullUnits = 0.45f; // a wall impact light moves this far towards the hero, into the room
    const float ImpactLightMinHeightUnits = 0.6f;
    internal const float ImpactLightTicks = 8f; // an impact light fades out over this many ticks

    // The torch flicker (see Flicker.At): amplitudes as fractions of full light, rates in radians per tick.
    const float TorchFlickerAmplitude = 0.06f;
    const float TorchFlickerRate = 0.9f;
    const float TorchFlickerSecondAmplitude = 0.04f;
    const float TorchFlickerSecondRate = 2.3f;

    readonly WorldSession _session;
    readonly Camera _camera;
    readonly Tune _tune;
    readonly IReadOnlyList<Torch> _torches;
    readonly bool _smooth;
    readonly StressSpec? _stress;
    readonly bool _noFlicker;
    // Reused every frame, so filling it allocates nothing.
    readonly LightBuffer _lights = new();
    readonly TorchLightSelector _torchChoice;

    /// <param name="torches">The torches to light (none in a stress run).</param>
    /// <param name="smooth">Smooth modes: the torch flicker is applied after quantisation, in the shader, not to the light colours.</param>
    /// <param name="stress">The stress run's light count, or null outside one.</param>
    /// <param name="noFlicker">Trial aid: no torch flicker.</param>
    public SceneLights(WorldSession session, Camera camera, Tune tune, IReadOnlyList<Torch> torches, bool smooth, StressSpec? stress, bool noFlicker)
    {
        _session = session;
        _camera = camera;
        _tune = tune;
        _torches = torches;
        _torchChoice = new TorchLightSelector(torches);
        _smooth = smooth;
        _stress = stress;
        _noFlicker = noFlicker;
    }

    /// <summary>The lights of the last <see cref="Fill"/>; the torches are the first of them after any stress lights.</summary>
    public LightBuffer Buffer => _lights;

    /// <summary>The torch flicker the shader applies after quantisation on the last <see cref="Fill"/>'s frame; 1 (none) outside the smooth modes.</summary>
    public float ShaderFlicker { get; private set; } = 1f;

    /// <summary>Replaces the contents of <see cref="Buffer"/> with this frame's lights; returns how many of them are torches.</summary>
    public int Fill(float fractionalTick, float alpha)
    {
        _lights.Clear();
        float flicker = Flicker.At(fractionalTick, TorchFlickerAmplitude, TorchFlickerRate, TorchFlickerSecondAmplitude, TorchFlickerSecondRate);
        if (_noFlicker) flicker = 1f;
        float torchFlicker = _smooth ? 1f : flicker; // smooth modes: the flicker is applied after quantisation, in the shader
        ShaderFlicker = _smooth ? flicker : 1f;
        if (_stress.HasValue) AddStressLights(fractionalTick, alpha);
        bool carriesLight = CarriedTorch.TryPlace(_session.World.Hero, _session.RenderPos(_session.World.Hero, alpha), _session.World.Map, out var carried);
        int torchCount = AddTorchLights(torchFlicker, fractionalTick, alpha, carriesLight ? 1 : 0);
        if (carriesLight)
        {
            // Counted with the torches, so it flickers as they do; added whatever the map's torches take, so it is never the one dropped.
            _lights.Add(ToScene(carried.X, CarriedTorch.LightHeightUnits, carried.Z), _torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier] * CarriedTorch.Brightness);
            torchCount++;
        }
        AddFireballLights();
        AddGatheringLights(alpha);
        AddImpactLights(alpha);
        return torchCount;
    }

    void AddStressLights(float fractionalTick, float alpha)
    {
        var heroPos = _session.RenderPos(_session.World.Hero, alpha);
        float seconds = fractionalTick * GameConfig.TickSeconds;
        for (int i = 0; i < _stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, _stress!.Value.Lights, heroPos.X, heroPos.Z, seconds);
            var (red, green, blue) = StressLights.Colour(i);
            _lights.Add(ToScene(x, y, z), new Vector3(red, green, blue));
        }
    }

    /// <summary>
    /// One light on the room-side face of its wall for each torch that <see cref="TorchLightSelector"/> chooses; returns how many were added
    /// (the shader needs the count, and takes the first that many lights as torches). The fire lights added after them keep their slots.
    /// </summary>
    int AddTorchLights(float torchFlicker, float fractionalTick, float alpha, int carriedLights)
    {
        if (_tune.TorchesAreOff) return 0;
        var (viewX, viewZ) = _camera.FloorAtViewCentre;
        int otherLights = _lights.Count + carriedLights + _session.World.Fireballs.Count + GatheringCount(alpha) + GlowingImpactCount(alpha);
        _torchChoice.Update(viewX, viewZ, TorchLightSelector.Budget(_torches.Count, otherLights), fractionalTick);
        int torchCount = 0;
        for (int i = 0; i < _torches.Count; i++)
        {
            float strength = _torchChoice.Strength(i);
            if (strength <= 0f) continue;
            var torch = _torches[i];
            // Its own expression, not the mount point plus an offset: that sum rounds differently.
            float lightX = torch.TileX + TileCentreUnits + torch.FaceDirX * (Torch.MountOffsetUnits + TorchLightOutUnits);
            float lightZ = torch.TileZ + TileCentreUnits + torch.FaceDirZ * (Torch.MountOffsetUnits + TorchLightOutUnits);
            _lights.Add(ToScene(lightX, TorchLightHeightUnits, lightZ), _torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier] * strength);
            torchCount++;
        }
        return torchCount;
    }

    void AddFireballLights()
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            var fireballPos = fireball.Position;
            _lights.Add(ToScene(fireballPos.X, fireballPos.Y, fireballPos.Z), _fireLightColour);
        }
    }

    int GatheringCount(float alpha)
    {
        int count = 0;
        var entities = _session.World.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (GatheringBall.TryPlace(entities[i], _session, alpha, out _, out _)) count++;
        }
        return count;
    }

    /// <summary>A gathering ball lights the room as it grows.</summary>
    void AddGatheringLights(float alpha)
    {
        var entities = _session.World.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (GatheringBall.TryPlace(entities[i], _session, alpha, out var at, out float size)) _lights.Add(ToScene(at.X, at.Y, at.Z), _fireLightColour * size);
        }
    }

    static bool StillGlows(float impactAge) => impactAge >= 0 && impactAge <= ImpactLightTicks;

    int GlowingImpactCount(float alpha)
    {
        int count = 0;
        var impacts = _session.Impacts;
        for (int i = 0; i < impacts.Count; i++)
        {
            if (StillGlows(impacts[i].AgeTicks(_session.World.TickCount, alpha))) count++;
        }
        return count;
    }

    /// <summary>A fading light at each recent impact; a wall impact is moved towards the hero so the light sits in the room.</summary>
    void AddImpactLights(float alpha)
    {
        var heroPos = _session.World.Hero.Pos;
        foreach (var impact in _session.Impacts)
        {
            float age = impact.AgeTicks(_session.World.TickCount, alpha);
            if (!StillGlows(age)) continue;
            var lightPos = new Vector3(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            if (impact.IsWall)
            {
                float dx = heroPos.X - lightPos.X;
                float dz = heroPos.Z - lightPos.Z;
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                if (distance > WallImpactMinDistanceUnits)
                {
                    lightPos.X += dx / distance * WallImpactPullUnits;
                    lightPos.Z += dz / distance * WallImpactPullUnits;
                }
            }
            _lights.Add(ToScene(lightPos.X, Math.Max(ImpactLightMinHeightUnits, lightPos.Y), lightPos.Z), _fireLightColour * (1f - age / ImpactLightTicks));
        }
    }

    static Vector3 ToScene(float wx, float y, float wz)
    {
        var scenePos = Camera.ToScene(wx, y, wz);
        return new Vector3(scenePos.X, scenePos.Y, scenePos.Z);
    }
}
