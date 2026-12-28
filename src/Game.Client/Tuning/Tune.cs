using Game.Client.Rendering.Looks;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Client.Tuning;

/// <summary>
/// All look parameters in one place. GameShell reads them every frame (normal mode just never changes them,
/// so the defaults are the look). Names are the machine-readable keys listed in docs/archive/DECISIONS-to-2026-12-23.md.
/// </summary>
public sealed class Tune
{
    public readonly List<TuneParam> All = new();
    readonly Dictionary<string, TuneParam> _paramsByName = new();

    void Add(string name, float defaultValue, float step, float min, float max)
    {
        var param = new TuneParam(name, defaultValue, step, min, max);
        All.Add(param);
        _paramsByName[name] = param;
    }

    public float this[string name] => _paramsByName[name].Value;

    /// <summary>The darkness setting: no torch lights and no torch flames.</summary>
    public bool TorchesAreOff => this[TuneNames.TorchesOn] < TuneController.TorchesOnThreshold;

    public IReadOnlySet<string> Names => _paramsByName.Keys.ToHashSet();

    /// <summary>Applies start values, whose names the parser has already checked against <see cref="Names"/>.</summary>
    public void Set(IEnumerable<TuneSetting> settings)
    {
        foreach (var setting in settings) _paramsByName[setting.Name].Value = setting.Value;
    }

    /// <summary>The tuned look (Kieron, 2026-12-22): last line of tools/tune/tune-values.txt plus the H3 ghost values for the banshee.</summary>
    static readonly (CharacterTuneNames Names, CharacterTuning Values)[] _tunedCharacters =
    {
        (TuneNames.Hero, new(Gain: 1.25f, Gamma: 2.6f, Sat: 1f, Contrast: 1.45f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.44f, RimOn: 0f, RimGain: 1f, RimSelf: 0f, InnerDark: 0.15f)),
        (TuneNames.Banshee, new(Gain: 2.1f, Gamma: 0.8f, Sat: 0f, Contrast: 0.5f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.8f, RimOn: 1f, RimGain: 1.5f, RimSelf: 0.4f, InnerDark: 0.6f)),
        // From here: proposed, from the design sheet; not yet tuned by eye in the game.
        (TuneNames.Warden, new(Gain: 1.35f, Gamma: 2.2f, Sat: 1f, Contrast: 1.35f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.44f, RimOn: 0f, RimGain: 1f, RimSelf: 0f, InnerDark: 0.15f)),
        (TuneNames.Shade, new(Gain: 1.25f, Gamma: 1.2f, Sat: 1.15f, Contrast: 1.1f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.85f, RimOn: 0f, RimGain: 1f, RimSelf: 0f, InnerDark: 0.15f)),
        (TuneNames.Coffer, new(Gain: 0.85f, Gamma: 1.2f, Sat: 1f, Contrast: 1.1f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.25f, RimOn: 0f, RimGain: 1f, RimSelf: 0f, InnerDark: 0.15f)),
        (TuneNames.Crawler, new(Gain: 1.2f, Gamma: 1.2f, Sat: 1.2f, Contrast: 1.15f, WrapScale: 0.65f, WrapOff: 0.28f, MinSelf: 0.6f, RimOn: 0f, RimGain: 1f, RimSelf: 0f, InnerDark: 0.15f)),
    };

    /// <summary>The tuned values of the settings that are not one character's eleven.</summary>
    static readonly (string Name, float Value)[] _tunedOthers =
    {
        (TuneNames.RimHeightThreshold, 0.5f),
        (TuneNames.InnerHeightThreshold, 0.15f),
        (TuneNames.InnerNormalThreshold, 0.5f),
        (TuneNames.AmbientRed, 0.21f),
        (TuneNames.AmbientGreen, 0.24f),
        (TuneNames.AmbientBlue, 0.39f),
        (TuneNames.TorchMultiplier, 1.45f),
        (TuneNames.Attenuation, 0.08f),
        (TuneNames.Levels, 8f),
        (TuneNames.Knee, 0.8f),
        (TuneNames.BansheeTint, 0.7f),
    };

    /// <param name="factory">Start from the old neutral values instead of the tuned look (--tune-factory).</param>
    public Tune(bool factory = false)
    {
        foreach (var look in CharacterLooks.All)
        {
            if (look.Tune is not CharacterTuneNames character) continue;
            Add(character.Gain, 1f, 0.05f, 0f, 4f);
            Add(character.Gamma, 1f, 0.05f, 0.2f, 3f);
            Add(character.Sat, 1f, 0.05f, 0f, 4f);
            Add(character.Contrast, 1f, 0.05f, 0f, 4f);
            Add(character.WrapScale, 0.65f, 0.05f, 0f, 2f);
            Add(character.WrapOff, 0.28f, 0.02f, -1f, 1.5f);
            Add(character.MinSelf, 0f, 0.02f, 0f, 2f);
            Add(character.RimOn, 1f, 1f, 0f, 1f);
            Add(character.RimGain, 1f, 0.05f, 0f, 4f);
            Add(character.RimSelf, 0f, 0.02f, 0f, 2f);
            Add(character.InnerDark, 0f, 0.05f, 0f, 1f);
        }
        foreach (var look in CharacterLooks.All)
            if (look.TintTuneName != null) Add(look.TintTuneName, 0f, 0.05f, 0f, 1f); // 0 = as sampled, 1 = full cool blue-white tint on the (desaturated) colour
        Add(TuneNames.RimHeightThreshold, 0.5f, 0.05f, 0f, 3f);
        Add(TuneNames.InnerHeightThreshold, 0.15f, 0.01f, 0f, 3f);
        Add(TuneNames.InnerNormalThreshold, 0.5f, 0.05f, -1f, 1f);
        Add(TuneNames.AmbientRed, 0.21f, 0.01f, 0f, 2f);
        Add(TuneNames.AmbientGreen, 0.24f, 0.01f, 0f, 2f);
        Add(TuneNames.AmbientBlue, 0.39f, 0.01f, 0f, 2f);
        Add(TuneNames.TorchMultiplier, 1f, 0.05f, 0f, 4f);
        Add(TuneNames.TorchesOn, 1f, 1f, 0f, 1f);   // 1 = torch lights and flames, 0 = dark room (key L toggles)
        Add(TuneNames.Attenuation, 0.28f, 0.02f, 0f, 3f);
        Add(TuneNames.Levels, 8f, 1f, 2f, 64f);
        Add(TuneNames.Knee, 0.8f, 0.02f, 0.2f, 1f);
        if (factory) return;
        foreach (var (name, value) in _tunedCharacters.SelectMany(character => character.Values.Under(character.Names)).Concat(_tunedOthers))
        {
            var param = _paramsByName[name];
            param.Default = value;
            param.Value = value;
        }
    }

    public string Line() => string.Join(" ", All.Select(param => param.Name + "=" + param.Value.ToString(TuneParam.ValueFormat, CultureInfo.InvariantCulture)));
}
