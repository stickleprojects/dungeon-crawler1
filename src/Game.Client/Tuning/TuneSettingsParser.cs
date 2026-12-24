using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using Game.Client.Input;

namespace Game.Client.Tuning;

/// <summary>One tune setting from the command line or a values file: a known tune name and its value.</summary>
public readonly record struct TuneSetting(string Name, float Value);

/// <summary>
/// Turns the text of --tune-set and of a tune values file into typed settings. Entries are separated by commas or spaces and
/// each is exactly <c>name=value</c>; anything else throws <see cref="InputFormatException"/> naming the entry.
/// </summary>
public static class TuneSettingsParser
{
    /// <summary>Separates the entries of one list (--tune-set uses commas, the P key writes commas and spaces).</summary>
    static readonly char[] _entrySeparators = { ',', ' ' };

    const char NameValueSeparator = '=';
    const int PartsOfNameAndValue = 2;
    const string NameSuffix = ".name";
    const string ValueSuffix = ".value";

    /// <summary>
    /// Parses one list of settings. <paramref name="source"/> is the option the text came from (<c>tune-set</c> or <c>tune-values</c>)
    /// and starts every Property. Settings are returned in input order; a name that appears twice throws.
    /// </summary>
    public static IReadOnlyList<TuneSetting> Parse(string text, string source, IReadOnlySet<string> knownNames)
    {
        var settings = new List<TuneSetting>();
        var seenNames = new HashSet<string>();
        var entries = text.Split(_entrySeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < entries.Length; index++)
        {
            string entry = entries[index];
            string property = $"{source}[{index}]";
            var nameAndValue = entry.Split(NameValueSeparator);
            if (nameAndValue.Length != PartsOfNameAndValue) throw new InputFormatException(property, $"'{entry}' is not name=value");
            string name = nameAndValue[0];
            if (!knownNames.Contains(name)) throw new InputFormatException(property + NameSuffix, $"unknown tune name '{name}'");
            if (!seenNames.Add(name)) throw new InputFormatException(property + NameSuffix, $"'{name}' appears twice in one list");
            settings.Add(new TuneSetting(name, ParseValue(nameAndValue[1], property + ValueSuffix)));
        }
        return settings;
    }

    /// <summary>
    /// Reads the values line of a tune values file: the last line that is not blank and does not start with '#'.
    /// Throws with <paramref name="source"/> as the Property when the file is missing or has no values line.
    /// </summary>
    public static IReadOnlyList<TuneSetting> ReadValuesFile(IFileSystem fileSystem, string path, string source, IReadOnlySet<string> knownNames)
    {
        if (!fileSystem.File.Exists(path)) throw new InputFormatException(source, $"values file '{path}' does not exist");
        string? valuesLine = fileSystem.File.ReadAllLines(path).LastOrDefault(IsValuesLine);
        if (valuesLine == null) throw new InputFormatException(source, $"values file '{path}' has no values line (only blank and # comment lines)");
        return Parse(valuesLine, source, knownNames);
    }

    static bool IsValuesLine(string line) => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#');

    static float ParseValue(string text, string property)
    {
        // The same call as float.Parse(text, CultureInfo.InvariantCulture), which the tune values have always used.
        if (!float.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float value))
        {
            throw new InputFormatException(property, $"'{text}' is not a number");
        }
        return value;
    }
}
