using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core.Balancing;

namespace Game.Core.Tests.Balancing;

/// <summary>Builds the text of a balance file from the setting names, one a line, so a test states only the values it is about.</summary>
static class BalanceText
{
    /// <summary>A value every setting accepts, on its own and beside the others (damage_max = damage_min, wind-up = cooldown and so on).</summary>
    public const string Neutral = "1";

    /// <summary>The neutral value of a setting that is a list of words.</summary>
    public const string NoWords = "none";

    public static readonly string DifficultyLine = Line(BalanceKeys.DefaultDifficulty, Difficulty.Medium.Name());

    /// <summary>Every number at <see cref="Neutral"/>, every list at <see cref="NoWords"/>, every element earth, but those given, and medium asked for; a null value leaves the setting out.</summary>
    public static string WithText(params (BalanceKey Key, string? Value)[] given)
    {
        var values = BalanceKeys.All.ToDictionary(key => key.Name, key => (string?)(key.Rule switch
        {
            BalanceRule.Blockers => NoWords,
            BalanceRule.Element => Game.Core.Maps.Element.Earth.ToString().ToLowerInvariant(),
            _ => Neutral,
        }));
        foreach (var (key, value) in given) values[key.Name] = value;
        return Lines(values.Where(pair => pair.Value != null).Select(pair => Line(pair.Key, pair.Value!)).Append(DifficultyLine));
    }

    public static string With(params (BalanceKey Key, float Value)[] given) =>
        WithText(given.Select(pair => (pair.Key, (string?)pair.Value.ToString(CultureInfo.InvariantCulture))).ToArray());

    public static string Line(string name, string value) => $"{name} = {value}";

    public static string Lines(IEnumerable<string> lines) => string.Join("\n", lines);
}
