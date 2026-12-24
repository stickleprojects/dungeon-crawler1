using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Client.Input;

namespace Game.Client.Tuning;

/// <summary>
/// The tune settings a run starts with: --tune-values (or the tune log, for --tune-set file) first, then --tune-set,
/// so a --tune-set entry overrides the file. Decides which sources apply and reads them; applying the result is the caller's job.
/// </summary>
public static class TuneStartSettings
{
    /// <summary>The tune mode's append-only log (P key). Relative to the working directory (the repo root).</summary>
    public const string TuneLogPath = "tools/tune/tune-values.txt";

    /// <summary>The value of --tune-set that means "use the last values line of the tune log".</summary>
    public const string TuneSetFromLogWord = "file";

    public const string TuneSetOption = "tune-set";
    public const string TuneValuesOption = "tune-values";

    /// <summary>Which file to read and which option to blame for it, and the --tune-set text that is a list of settings.</summary>
    public readonly record struct Sources(string? ValuesFilePath, string ValuesFileOption, string? SetText);

    /// <summary>
    /// The word <c>file</c> in --tune-set names the tune log, so it cannot also be a list; and it cannot be combined with
    /// --tune-values, which names a different file.
    /// </summary>
    public static Sources ResolveSources(string? tuneSet, string? tuneValues)
    {
        if (tuneSet != TuneSetFromLogWord) return new Sources(tuneValues, TuneValuesOption, tuneSet);
        if (tuneValues != null) throw new InputFormatException(TuneSetOption, $"'{TuneSetFromLogWord}' reads the tune log, but --tune-values names another file ('{tuneValues}')");
        return new Sources(TuneLogPath, TuneSetOption, null);
    }

    /// <summary>The file's settings, then the --tune-set settings. A name in both is applied twice, so the later one (the set) wins.</summary>
    public static IReadOnlyList<TuneSetting> OrderedSettings(IReadOnlyList<TuneSetting> fileSettings, IReadOnlyList<TuneSetting> setSettings)
    {
        var ordered = new List<TuneSetting>(fileSettings);
        ordered.AddRange(setSettings);
        return ordered;
    }

    /// <summary>Reads and parses both sources, and returns the settings in the order they are applied.</summary>
    public static IReadOnlyList<TuneSetting> Load(IFileSystem fileSystem, string? tuneSet, string? tuneValues, IReadOnlySet<string> knownNames)
    {
        var sources = ResolveSources(tuneSet, tuneValues);
        var fileSettings = sources.ValuesFilePath == null
            ? new List<TuneSetting>()
            : TuneSettingsParser.ReadValuesFile(fileSystem, sources.ValuesFilePath, sources.ValuesFileOption, knownNames);
        var setSettings = sources.SetText == null
            ? new List<TuneSetting>()
            : TuneSettingsParser.Parse(sources.SetText, TuneSetOption, knownNames);
        return OrderedSettings(fileSettings, setSettings);
    }
}
