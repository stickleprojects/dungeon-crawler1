using System;
using Game.Client.Tuning;
using Game.Client.Rendering.Looks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The parameters of Lit.fx, looked up by name once, so setting them each frame neither searches nor allocates. A parameter the
/// shader must have is checked when this is made; the others may be absent (the compiler drops a parameter a shader does not use).
/// </summary>
public sealed class LitShaderParameters
{
    readonly EffectParameter _ppu, _resolution, _origin, _mapSize;
    readonly EffectParameter _lightPositions, _lightColours, _lightCount;
    readonly EffectParameter _casterPositions, _casterRadii, _casterCount;
    readonly EffectParameter _ambient, _attenuation, _levels, _debug;
    readonly EffectParameter _grade, _light, _rim, _edge, _knee;
    readonly EffectParameter _colourTexture, _normalTexture, _heightTexture, _tileTexture;
    readonly EffectParameter? _torchCount, _flicker, _characterSaturation, _characterContrast, _saturation;
    readonly Vector4[] _gradeValues = new Vector4[CharacterLooks.ShaderSlots];
    readonly Vector4[] _lightValues = new Vector4[CharacterLooks.ShaderSlots];
    readonly Vector4[] _rimValues = new Vector4[CharacterLooks.ShaderSlots];

    /// <param name="find">The effect's parameter of a name, or null when it has none.</param>
    public LitShaderParameters(Func<string, EffectParameter?> find)
    {
        EffectParameter Required(string name) => find(name) ?? throw new ArgumentException($"the light shader has no parameter '{name}'", name);
        _ppu = Required("Ppu");
        _resolution = Required("Res");
        _origin = Required("Origin");
        _mapSize = Required("MapSize");
        _lightPositions = Required("LightPos");
        _lightColours = Required("LightCol");
        _lightCount = Required("LightCount");
        _casterPositions = Required("CharPos");
        _casterRadii = Required("CharRadius");
        _casterCount = Required("CharCount");
        _ambient = Required("Ambient");
        _attenuation = Required("Atten");
        _levels = Required("Levels");
        _debug = Required("Debug");
        _grade = Required("CGrade");
        _light = Required("CLight");
        _rim = Required("CRim");
        _edge = Required("CEdge");
        _knee = Required("Knee");
        _colourTexture = Required("ColourTex");
        _normalTexture = Required("NormalTex");
        _heightTexture = Required("HeightTex");
        _tileTexture = Required("TileTex");
        _torchCount = find("TorchCount");
        _flicker = find("Flicker");
        _characterSaturation = find("CharSaturation");
        _characterContrast = find("CharContrast");
        _saturation = find("Saturation");
    }

    public void SetView(float ppu, Vector2 resolution, Vector2 origin)
    {
        _ppu.SetValue(ppu);
        _resolution.SetValue(resolution);
        _origin.SetValue(origin);
    }

    /// <param name="torchCount">How many of the lights are torches.</param>
    /// <param name="flicker">The torch flicker applied after quantisation (1 = none).</param>
    public void SetLights(LightBuffer lights, int torchCount, float flicker)
    {
        _lightPositions.SetValue(lights.Positions);
        _lightColours.SetValue(lights.Colours);
        _lightCount.SetValue((float)lights.Count);
        _torchCount?.SetValue((float)torchCount);
        _flicker?.SetValue(flicker);
    }

    /// <summary>The shadow casters. <see cref="CasterSlots"/> keeps every slot of its arrays safe for the shader to read.</summary>
    public void SetCasters(CasterSlots casters)
    {
        _casterPositions.SetValue(casters.Positions);
        _casterCount.SetValue((float)casters.Count);
        _casterRadii.SetValue(casters.Radii);
    }

    /// <summary>The values that are the same every frame.</summary>
    public void SetQuality(float characterGrade, float sceneSaturation)
    {
        _characterSaturation?.SetValue(characterGrade);
        _characterContrast?.SetValue(characterGrade);
        _saturation?.SetValue(sceneSaturation);
        _debug.SetValue(0f);
    }

    /// <summary>The tunable look.</summary>
    /// <param name="looks">The characters whose looks go into their shader slots; the game's are the level's (<see cref="LevelLooks"/>).</param>
    public void SetLook(Tune tune, ReadOnlySpan<SlottedLook> looks)
    {
        _ambient.SetValue(new Vector3(tune[TuneNames.AmbientRed], tune[TuneNames.AmbientGreen], tune[TuneNames.AmbientBlue]));
        _attenuation.SetValue(tune[TuneNames.Attenuation]);
        _levels.SetValue(MathF.Round(tune[TuneNames.Levels]));
        foreach (var (look, slot) in looks) SetCharacterLook(tune, look, slot);
        _grade.SetValue(_gradeValues);
        _light.SetValue(_lightValues);
        _rim.SetValue(_rimValues);
        _edge.SetValue(new Vector4(tune[TuneNames.RimHeightThreshold], tune[TuneNames.InnerHeightThreshold], tune[TuneNames.InnerNormalThreshold], 0));
        _knee.SetValue(tune[TuneNames.Knee]);
    }

    void SetCharacterLook(Tune tune, CharacterLook look, int index)
    {
        // Only a self-lit look has no tune names, and it takes no slot, so it never gets here.
        var character = look.Tune ?? throw new InvalidOperationException($"the look '{look.Id}' has a shader slot but no tune names");
        float tint = look.TintTuneName == null ? 0f : tune[look.TintTuneName];
        _gradeValues[index] = new Vector4(tune[character.Gain], tune[character.Gamma], tune[character.Sat], tune[character.Contrast]);
        _lightValues[index] = new Vector4(tune[character.WrapScale], tune[character.WrapOff], tune[character.MinSelf], tune[character.InnerDark]);
        _rimValues[index] = new Vector4(tune[character.RimOn], tune[character.RimGain], tune[character.RimSelf], tint);
    }

    /// <summary>The map's wall heights, one texel per tile (<see cref="WallHeightTexels"/>).</summary>
    public void SetWalls(Texture2D wallHeights)
    {
        _mapSize.SetValue(new Vector2(wallHeights.Width, wallHeights.Height));
        _tileTexture.SetValue(wallHeights);
    }

    public void SetSceneTextures(Texture2D colour, Texture2D normal, Texture2D height)
    {
        _colourTexture.SetValue(colour);
        _normalTexture.SetValue(normal);
        _heightTexture.SetValue(height);
    }
}
