using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core.Maps;

namespace Game.Core.Balancing;

/// <summary>
/// The values of a balance file, checked: every setting of <see cref="BalanceKeys.All"/> and
/// <see cref="BalanceKeys.DefaultDifficulty"/> once, and no other. The format is one
/// <c>name = value</c> a line (a number, or for a few settings words); <c>#</c> starts a comment and blank lines are ignored.
/// </summary>
public sealed class BalanceSettings
{
    const char CommentMark = '#';
    const char NameValueSeparator = '=';
    const char WordSeparator = ',';
    const int WholePercent = 100;

    readonly IReadOnlyDictionary<string, float> _values;

    BalanceSettings(IReadOnlyDictionary<string, float> values, Difficulty defaultDifficulty)
    {
        _values = values;
        DefaultDifficulty = defaultDifficulty;
    }

    /// <summary>The difficulty the file asks for.</summary>
    public Difficulty DefaultDifficulty { get; }

    public float Number(BalanceKey key) => _values[key.Name];

    public int Whole(BalanceKey key) => (int)Number(key);

    /// <summary>
    /// A fingerprint of the numbers, not of the text, so editing a comment does not change it. Which difficulty the file asks for is not
    /// in it: a run records the difficulty it was played at beside the hash.
    /// </summary>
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
        Difficulty? difficulty = null;
        var lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Split(CommentMark)[0].Trim();
            if (line.Length == 0) continue;
            int separator = line.IndexOf(NameValueSeparator);
            if (separator < 0) throw new BalanceFormatException($"line {index + 1}", $"'{line}' is not name = value");
            string name = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim();
            if (name == BalanceKeys.DefaultDifficulty)
            {
                if (difficulty != null) throw new BalanceFormatException(name, $"given twice (line {index + 1})");
                difficulty = DifficultyNamed(value);
                continue;
            }
            if (!known.TryGetValue(name, out var key)) throw new BalanceFormatException(name, $"unknown setting (line {index + 1})");
            if (!values.TryAdd(name, Value(key, value))) throw new BalanceFormatException(name, $"given twice (line {index + 1})");
        }
        var missing = known.Keys.FirstOrDefault(name => !values.ContainsKey(name));
        if (missing != null) throw new BalanceFormatException(missing, "is missing");
        return new BalanceSettings(values, difficulty ?? throw new BalanceFormatException(BalanceKeys.DefaultDifficulty, "is missing"));
    }

    static Difficulty DifficultyNamed(string text) => Difficulties.TryParse(text, out var difficulty) ? difficulty
        : throw new BalanceFormatException(BalanceKeys.DefaultDifficulty, $"'{text}' is not {Difficulties.Choices}");

    /// <summary>The blockers named in the text, as one number: the OR of their values.</summary>
    static float Blockers(BalanceKey key, string text)
    {
        var blockers = Blocker.None;
        foreach (string word in text.Split(WordSeparator, StringSplitOptions.TrimEntries)) blockers |= Named<Blocker>(key, word);
        return (int)blockers;
    }

    /// <summary>The value of the enum whose name in lower case is the word.</summary>
    static TEnum Named<TEnum>(BalanceKey key, string word) where TEnum : struct, Enum
    {
        var names = Enum.GetNames<TEnum>().Select(name => name.ToLowerInvariant()).ToArray();
        int index = Array.IndexOf(names, word);
        return index >= 0 ? Enum.GetValues<TEnum>()[index]
            : throw new BalanceFormatException(key.Name, $"'{word}' is not one of {string.Join(", ", names)}");
    }

    static float Value(BalanceKey key, string text)
    {
        if (key.Rule == BalanceRule.Blockers) return Blockers(key, text);
        if (key.Rule == BalanceRule.Element) return (int)Named<Element>(key, text);
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a number");
        if (key.Rule != BalanceRule.PositiveNumber && value != MathF.Truncate(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a whole number");
        bool fromZero = key.Rule is BalanceRule.WholeFromZero or BalanceRule.Percent;
        if (fromZero ? value < 0 : value <= 0)
            throw new BalanceFormatException(key.Name, $"'{text}' must {(fromZero ? "not be negative" : "be more than zero")}");
        if (key.Rule == BalanceRule.Percent && value > WholePercent) throw new BalanceFormatException(key.Name, $"'{text}' is more than {WholePercent}");
        return value;
    }
}
