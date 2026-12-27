using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core.Balancing;

/// <summary>
/// The values of a balance file, checked: every setting of <see cref="BalanceKeys.All"/> once, and no other. The format is one
/// <c>name = value</c> a line; <c>#</c> starts a comment and blank lines are ignored.
/// </summary>
public sealed class BalanceSettings
{
    const char CommentMark = '#';
    const char NameValueSeparator = '=';

    readonly IReadOnlyDictionary<string, float> _values;

    BalanceSettings(IReadOnlyDictionary<string, float> values) => _values = values;

    public float Number(BalanceKey key) => _values[key.Name];

    public int Whole(BalanceKey key) => (int)Number(key);

    /// <summary>A fingerprint of the values, not of the text, so editing a comment does not change it.</summary>
    public ulong Hash()
    {
        var hash = new Fnv1a();
        foreach (var (name, value) in _values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            foreach (char c in name) hash.Mix((ulong)c);
            hash.Mix(value);
        }
        return hash.Value;
    }

    /// <summary>Reads the text of a balance file; a <see cref="BalanceFormatException"/> names the first setting that is wrong.</summary>
    public static BalanceSettings Parse(string text)
    {
        var known = BalanceKeys.All.ToDictionary(key => key.Name, StringComparer.Ordinal);
        var values = new Dictionary<string, float>(StringComparer.Ordinal);
        var lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Split(CommentMark)[0].Trim();
            if (line.Length == 0) continue;
            int separator = line.IndexOf(NameValueSeparator);
            if (separator < 0) throw new BalanceFormatException($"line {index + 1}", $"'{line}' is not name = value");
            string name = line[..separator].Trim();
            if (!known.TryGetValue(name, out var key)) throw new BalanceFormatException(name, $"unknown setting (line {index + 1})");
            if (!values.TryAdd(name, Value(key, line[(separator + 1)..].Trim()))) throw new BalanceFormatException(name, $"given twice (line {index + 1})");
        }
        var missing = known.Keys.FirstOrDefault(name => !values.ContainsKey(name));
        if (missing != null) throw new BalanceFormatException(missing, "is missing");
        return new BalanceSettings(values);
    }

    static float Value(BalanceKey key, string text)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a number");
        if (key.Rule != BalanceRule.PositiveNumber && value != MathF.Truncate(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a whole number");
        if (key.Rule == BalanceRule.WholeFromZero ? value < 0 : value <= 0)
            throw new BalanceFormatException(key.Name, $"'{text}' must {(key.Rule == BalanceRule.WholeFromZero ? "not be negative" : "be more than zero")}");
        return value;
    }
}
