using System;
using Game.Client.Tuning;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering;

/// <summary>
/// The parameters of Lit.fx, looked up by name once, so setting them each frame neither searches nor allocates. A parameter the
/// shader must have is checked when this is made; the others may be absent (the compiler drops a parameter a shader does not use).
/// </summary>
public sealed class LitShaderParameters
{
    // The array slots of the two character kinds in CGrade, CLight and CRim; a mismatch leaves the look swapped.
    const int CharacterKinds = 2;
    const int HeroIndex = 0;
    const int BansheeIndex = 1;

    readonly EffectParameter _ppu, _resolution, _origin, _mapSize;
    readonly EffectParameter _lightPositions, _lightColours, _lightCount;
    readonly EffectParameter _casterPositions, _casterRadii, _casterCount;
    readonly EffectParameter _steps, _ambient, _attenuation, _levels, _debug;
    readonly EffectParameter _grade, _light, _rim, _edge, _knee;
    readonly EffectParameter _colourTexture, _normalTexture, _heightTexture, _tileTexture;
    readonly EffectParameter? _torchCount, _flicker, _characterSaturation, _characterContrast, _saturation;
    readonly Vector4[] _gradeValues = new Vector4[CharacterKinds];
    readonly Vector4[] _lightValues = new Vector4[CharacterKinds];
    readonly Vector4[] _rimValues = new Vector4[CharacterKinds];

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
        _steps = Required("Steps");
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

    public void SetView(float ppu, Vector2 resolution, Vector2 origin, Vector2 mapSize)
    {
        _ppu.SetValue(ppu);
        _resolution.SetValue(resolution);
        _origin.SetValue(origin);
        _mapSize.SetValue(mapSize);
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

    /// <summary>The shadow casters; the arrays are the shader's length and only the first <paramref name="count"/> are read.</summary>
    public void SetCasters(Vector3[] positions, Vector3[] radii, int count)
    {
        _casterPositions.SetValue(positions);
        _casterCount.SetValue((float)count);
        _casterRadii.SetValue(radii);
    }

    /// <summary>The values that are the same every frame.</summary>
    public void SetQuality(float marchSteps, float characterGrade, float sceneSaturation)
    {
        _steps.SetValue(marchSteps);
        _characterSaturation?.SetValue(characterGrade);
        _characterContrast?.SetValue(characterGrade);
        _saturation?.SetValue(sceneSaturation);
        _debug.SetValue(0f);
    }

    /// <summary>The tunable look.</summary>
    public void SetLook(Tune tune)
    {
        _ambient.SetValue(new Vector3(tune[TuneNames.AmbientRed], tune[TuneNames.AmbientGreen], tune[TuneNames.AmbientBlue]));
        _attenuation.SetValue(tune[TuneNames.Attenuation]);
        _levels.SetValue(MathF.Round(tune[TuneNames.Levels]));
        SetCharacterLook(tune, TuneNames.Hero, HeroIndex, 0f);
        SetCharacterLook(tune, TuneNames.Banshee, BansheeIndex, tune[TuneNames.BansheeTint]);
        _grade.SetValue(_gradeValues);
        _light.SetValue(_lightValues);
        _rim.SetValue(_rimValues);
        _edge.SetValue(new Vector4(tune[TuneNames.RimHeightThreshold], tune[TuneNames.InnerHeightThreshold], tune[TuneNames.InnerNormalThreshold], 0));
        _knee.SetValue(tune[TuneNames.Knee]);
    }

    void SetCharacterLook(Tune tune, CharacterTuneNames character, int index, float tint)
    {
        _gradeValues[index] = new Vector4(tune[character.Gain], tune[character.Gamma], tune[character.Sat], tune[character.Contrast]);
        _lightValues[index] = new Vector4(tune[character.WrapScale], tune[character.WrapOff], tune[character.MinSelf], tune[character.InnerDark]);
        _rimValues[index] = new Vector4(tune[character.RimOn], tune[character.RimGain], tune[character.RimSelf], tint);
    }

    public void SetSceneTextures(Texture2D colour, Texture2D normal, Texture2D height, Texture2D tiles)
    {
        _colourTexture.SetValue(colour);
        _normalTexture.SetValue(normal);
        _heightTexture.SetValue(height);
        _tileTexture.SetValue(tiles);
    }
}
