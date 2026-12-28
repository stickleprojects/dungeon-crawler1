using System;
using System.Collections.Generic;
using Game.Client.Cameras;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Scene;
using Game.Client.Tuning;
using Game.Core.Entities;
using Microsoft.Xna.Framework;

namespace Game.ShaderCases;

/// <summary>
/// What the light shader is given for one picture (<see cref="LitShaderRig"/>): a bare white floor with no wall, light or character
/// unless a test adds one. The look starts from the factory values, so tuning the game does not change these pictures.
/// </summary>
sealed record LitScene
{
    public const int SizePx = 32;
    public const float PixelsPerUnit = 16f; // the picture is 2 units wide and, on the floor, 4 deep, with the scene's origin in the middle

    /// <summary>Enough brightness steps that a small change of light still shows.</summary>
    public const float FineSteps = 64f;

    /// <summary>Where the middle pixel's point of the floor is, in scene units: half a pixel right of and below the origin, twice as deep as tall.</summary>
    public static readonly Vector3 MiddleOfTheFloor = new(0.5f / PixelsPerUnit, 0f, 1f / PixelsPerUnit);

    /// <summary>The normal of a floor, straight up.</summary>
    public static readonly Vector3 Up = Vector3.Up;

    public LightBuffer Lights { get; init; } = new();
    /// <summary>How many of the first <see cref="Lights"/> are torches.</summary>
    public int TorchCount { get; init; }
    public float Flicker { get; init; } = 1f;
    public IReadOnlyList<Caster> Casters { get; init; } = [];
    public float SceneSaturation { get; init; } = 1f;
    public IReadOnlyList<TuneSetting> Look { get; init; } = [];
    /// <summary>The shader slot the hero's look is put in; null leaves every look in its own.</summary>
    public int? HeroLookSlot { get; init; }
    public Func<int, int, Color> Colour { get; init; } = (_, _) => Color.White;
    public Func<int, int, Color> Normal { get; init; } = (_, _) => NormalTexel(Up);
    public Func<int, int, float> HeightUnits { get; init; } = (_, _) => 0f;
    /// <summary>Wall height per map tile, along x; one tile with no wall unless a test sets it.</summary>
    public IReadOnlyList<float> WallRowUnits { get; init; } = [0f];

    /// <summary>A texel of the normal picture; its alpha says what kind of surface it is.</summary>
    public static Color NormalTexel(Vector3 normal, int markAlpha = byte.MaxValue)
    {
        var packed = (normal * 0.5f + new Vector3(0.5f)) * byte.MaxValue;
        return new Color((int)MathF.Round(packed.X), (int)MathF.Round(packed.Y), (int)MathF.Round(packed.Z), markAlpha);
    }

    /// <summary>A texel of the height picture, or of the wall height picture.</summary>
    public static Color HeightTexel(float units)
    {
        int value = (int)MathF.Round(units / SceneMetrics.MaxWallHeightUnits * byte.MaxValue);
        return new Color(value, value, value);
    }

    public static LightBuffer LightsOf(params (Vector3 Position, Vector3 Colour)[] lights)
    {
        var buffer = new LightBuffer();
        foreach (var (position, colour) in lights) buffer.Add(position, colour);
        return buffer;
    }

    /// <summary>A character-sized caster with its centre at a scene position (the shader's space; a caster is made in world space).</summary>
    public static Caster CasterAt(Vector3 sceneCentre)
    {
        float worldX = (sceneCentre.X + sceneCentre.Z) / MathF.Sqrt(2f);
        float worldZ = (sceneCentre.Z - sceneCentre.X) / MathF.Sqrt(2f);
        return new Caster(0, EntityKind.Hero, worldX, sceneCentre.Y, worldZ, ShadowCasters.RadiusOf(EntityKind.Hero));
    }

    /// <summary>The look with no ambient light, so only the lights show.</summary>
    public static IReadOnlyList<TuneSetting> Dark(params TuneSetting[] more) =>
        [new(TuneNames.AmbientRed, 0f), new(TuneNames.AmbientGreen, 0f), new(TuneNames.AmbientBlue, 0f), .. more];
}
