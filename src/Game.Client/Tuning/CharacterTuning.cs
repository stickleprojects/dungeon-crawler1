using System.Collections.Generic;

namespace Game.Client.Tuning;

/// <summary>The tuned values of one character's settings; see <see cref="CharacterTuneNames"/> for the names.</summary>
public sealed record CharacterTuning(
    float Gain,
    float Gamma,
    float Sat,
    float Contrast,
    float WrapScale,
    float WrapOff,
    float MinSelf,
    float RimOn,
    float RimGain,
    float RimSelf,
    float InnerDark)
{
    /// <summary>Each value under the character's name for it.</summary>
    public IEnumerable<(string Name, float Value)> Under(CharacterTuneNames names) =>
    [
        (names.Gain, Gain),
        (names.Gamma, Gamma),
        (names.Sat, Sat),
        (names.Contrast, Contrast),
        (names.WrapScale, WrapScale),
        (names.WrapOff, WrapOff),
        (names.MinSelf, MinSelf),
        (names.RimOn, RimOn),
        (names.RimGain, RimGain),
        (names.RimSelf, RimSelf),
        (names.InnerDark, InnerDark),
    ];
}
