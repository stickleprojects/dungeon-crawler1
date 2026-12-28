using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core.Maps;

namespace Game.Core.Balancing;

/// <summary>
/// The values of a balance file, checked: every setting of <see cref="BalanceKeys.All"/> and
/// <see cref="BalanceKeys.DefaultDifficulty"/> once, and no other. The format is one
/// <c>name = value</c> a line (a number, or a word for an element); <c>#</c> starts a comment and blank lines are ignored.
/// </summary>
public sealed class BalanceSettings
{
    const char CommentMark = '#';
    const char NameValueSeparator = '=';
    const int WholePercent = 100;

    readonly IReadOnlyDictionary<string, float> _numbers;
    readonly IReadOnlyDictionary<string, Element> _elements;

    BalanceSettings(IReadOnlyDictionary<string, float> numbers, IReadOnlyDictionary<string, Element> elements, Difficulty defaultDifficulty)
    {
        _numbers = numbers;
        _elements = elements;
        DefaultDifficulty = defaultDifficulty;
    }

    /// <summary>The difficulty the file asks for.</summary>
    public Difficulty DefaultDifficulty { get; }

    public float Number(BalanceKey key) => _numbers[key.Name];

    public int Whole(BalanceKey key) => (int)Number(key);

    /// <summary>The element a <see cref="BalanceRule.Element"/> setting names.</summary>
    public Element ElementOf(BalanceKey key) => _elements[key.Name];

    /// <summary>
    /// A fingerprint of the numbers, not of the text, so editing a comment does not change it. Which difficulty the file asks for is not
    /// in it: a run records the difficulty it was played at beside the hash.
    /// </summary>
    public ulong Hash()
    {
        var hash = new Fnv1a();
        // An element is mixed in as its number, among the other settings by name, as it always has been.
        var everySetting = _numbers.Concat(_elements.Select(pair => KeyValuePair.Create(pair.Key, (float)pair.Value)));
        foreach (var (name, value) in everySetting.OrderBy(pair => pair.Key, StringComparer.Ordinal))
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
        var numbers = new Dictionary<string, float>(StringComparer.Ordinal);
        var elements = new Dictionary<string, Element>(StringComparer.Ordinal);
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
            bool added = key.Rule == BalanceRule.Element
                ? elements.TryAdd(name, Named<Element>(key, value))
                : numbers.TryAdd(name, NumberFrom(key, value));
            if (!added) throw new BalanceFormatException(name, $"given twice (line {index + 1})");
        }
        var missing = known.Keys.FirstOrDefault(name => !numbers.ContainsKey(name) && !elements.ContainsKey(name));
        if (missing != null) throw new BalanceFormatException(missing, "is missing");
        return new BalanceSettings(numbers, elements, difficulty ?? throw new BalanceFormatException(BalanceKeys.DefaultDifficulty, "is missing"));
    }

    static Difficulty DifficultyNamed(string text) => Difficulties.TryParse(text, out var difficulty) ? difficulty
        : throw new BalanceFormatException(BalanceKeys.DefaultDifficulty, $"'{text}' is not {Difficulties.Choices}");

    /// <summary>The value of the enum whose name in lower case is the word.</summary>
    static TEnum Named<TEnum>(BalanceKey key, string word) where TEnum : struct, Enum
    {
        var names = Enum.GetValues<TEnum>().Select(value => value.Word()).ToArray();
        int index = Array.IndexOf(names, word);
        return index >= 0 ? Enum.GetValues<TEnum>()[index]
            : throw new BalanceFormatException(key.Name, $"'{word}' is not one of {string.Join(", ", names)}");
    }

    static float NumberFrom(BalanceKey key, string text)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a number");
        if (key.Rule == BalanceRule.Hindrance)
            return value is >= 0f and <= Hindrances.Impassable ? value
                : throw new BalanceFormatException(key.Name, $"'{text}' is not from 0 to {Hindrances.Impassable}");
        if (key.Rule != BalanceRule.PositiveNumber && value != MathF.Truncate(value))
            throw new BalanceFormatException(key.Name, $"'{text}' is not a whole number");
        bool fromZero = key.Rule is BalanceRule.WholeFromZero or BalanceRule.Percent;
        if (fromZero ? value < 0 : value <= 0)
            throw new BalanceFormatException(key.Name, $"'{text}' must {(fromZero ? "not be negative" : "be more than zero")}");
        if (key.Rule == BalanceRule.Percent && value > WholePercent) throw new BalanceFormatException(key.Name, $"'{text}' is more than {WholePercent}");
        return value;
    }
}
