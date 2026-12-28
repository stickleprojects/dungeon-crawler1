using Game.Client.Rendering;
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
    static readonly Dictionary<string, float> _tuned = new()
    {
        [TuneNames.HeroGain] = 1.25f,
        [TuneNames.HeroGamma] = 2.6f,
        [TuneNames.HeroSat] = 1f,
        [TuneNames.HeroContrast] = 1.45f,
        [TuneNames.HeroWrapScale] = 0.65f,
        [TuneNames.HeroWrapOff] = 0.28f,
        [TuneNames.HeroMinSelf] = 0.44f,
        [TuneNames.HeroRimOn] = 0f,
        [TuneNames.HeroRimGain] = 1f,
        [TuneNames.HeroRimSelf] = 0f,
        [TuneNames.HeroInnerDark] = 0.15f,
        [TuneNames.BansheeGain] = 2.1f,
        [TuneNames.BansheeGamma] = 0.8f,
        [TuneNames.BansheeSat] = 0f,
        [TuneNames.BansheeContrast] = 0.5f,
        [TuneNames.BansheeWrapScale] = 0.65f,
        [TuneNames.BansheeWrapOff] = 0.28f,
        [TuneNames.BansheeMinSelf] = 0.8f,
        [TuneNames.BansheeRimOn] = 1f,
        [TuneNames.BansheeRimGain] = 1.5f,
        [TuneNames.BansheeRimSelf] = 0.4f,
        [TuneNames.BansheeInnerDark] = 0.6f,
        [TuneNames.RimHeightThreshold] = 0.5f,
        [TuneNames.InnerHeightThreshold] = 0.15f,
        [TuneNames.InnerNormalThreshold] = 0.5f,
        [TuneNames.AmbientRed] = 0.21f,
        [TuneNames.AmbientGreen] = 0.24f,
        [TuneNames.AmbientBlue] = 0.39f,
        [TuneNames.TorchMultiplier] = 1.45f,
        [TuneNames.Attenuation] = 0.08f,
        [TuneNames.Levels] = 8f,
        [TuneNames.Knee] = 0.8f,
        [TuneNames.BansheeTint] = 0.7f,
        // Proposed, from the design sheet; not yet tuned by eye in the game.
        [TuneNames.WardenGain] = 1.35f,
        [TuneNames.WardenGamma] = 2.2f,
        [TuneNames.WardenSat] = 1f,
        [TuneNames.WardenContrast] = 1.35f,
        [TuneNames.WardenWrapScale] = 0.65f,
        [TuneNames.WardenWrapOff] = 0.28f,
        [TuneNames.WardenMinSelf] = 0.44f,
        [TuneNames.WardenRimOn] = 0f,
        [TuneNames.WardenRimGain] = 1f,
        [TuneNames.WardenRimSelf] = 0f,
        [TuneNames.WardenInnerDark] = 0.15f,
        [TuneNames.ShadeGain] = 1.25f,
        [TuneNames.ShadeGamma] = 1.2f,
        [TuneNames.ShadeSat] = 1.15f,
        [TuneNames.ShadeContrast] = 1.1f,
        [TuneNames.ShadeWrapScale] = 0.65f,
        [TuneNames.ShadeWrapOff] = 0.28f,
        [TuneNames.ShadeMinSelf] = 0.85f,
        [TuneNames.ShadeRimOn] = 0f,
        [TuneNames.ShadeRimGain] = 1f,
        [TuneNames.ShadeRimSelf] = 0f,
        [TuneNames.ShadeInnerDark] = 0.15f,
        [TuneNames.CofferGain] = 0.85f,
        [TuneNames.CofferGamma] = 1.2f,
        [TuneNames.CofferSat] = 1f,
        [TuneNames.CofferContrast] = 1.1f,
        [TuneNames.CofferWrapScale] = 0.65f,
        [TuneNames.CofferWrapOff] = 0.28f,
        [TuneNames.CofferMinSelf] = 0.25f,
        [TuneNames.CofferRimOn] = 0f,
        [TuneNames.CofferRimGain] = 1f,
        [TuneNames.CofferRimSelf] = 0f,
        [TuneNames.CofferInnerDark] = 0.15f,
        [TuneNames.CrawlerGain] = 1.2f,
        [TuneNames.CrawlerGamma] = 1.2f,
        [TuneNames.CrawlerSat] = 1.2f,
        [TuneNames.CrawlerContrast] = 1.15f,
        [TuneNames.CrawlerWrapScale] = 0.65f,
        [TuneNames.CrawlerWrapOff] = 0.28f,
        [TuneNames.CrawlerMinSelf] = 0.6f,
        [TuneNames.CrawlerRimOn] = 0f,
        [TuneNames.CrawlerRimGain] = 1f,
        [TuneNames.CrawlerRimSelf] = 0f,
        [TuneNames.CrawlerInnerDark] = 0.15f,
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
        foreach (var tuned in _tuned)
        {
            var param = _paramsByName[tuned.Key];
            param.Default = tuned.Value;
            param.Value = tuned.Value;
        }
    }

    public string Line() => string.Join(" ", All.Select(param => param.Name + "=" + param.Value.ToString(TuneParam.ValueFormat, CultureInfo.InvariantCulture)));
}
