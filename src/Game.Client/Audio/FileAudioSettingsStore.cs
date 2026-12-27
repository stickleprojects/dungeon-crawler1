using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;

namespace Game.Client.Audio;

/// <summary>The choices in a small text file of <c>name = value</c> lines in the player's own data folder.</summary>
public sealed class FileAudioSettingsStore : IAudioSettingsStore
{
    public const string FileName = "settings.cfg";
    const string AppFolderName = "dungeon-crawler1";
    const string TemporarySuffix = ".new";
    const char Separator = '=';
    const string MusicLevel = "music_level", MusicMuted = "music_muted", EffectsLevel = "sound_level", EffectsMuted = "sound_muted";

    readonly IFileSystem _fileSystem;
    readonly string _path;

    public FileAudioSettingsStore(IFileSystem fileSystem, string path)
    {
        _fileSystem = fileSystem;
        _path = path;
    }

    /// <summary>The file in this user's application data (on Android, the app's private files).</summary>
    public static FileAudioSettingsStore InUserData() =>
        new(new FileSystem(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), AppFolderName, FileName));

    /// <summary>A setting the file does not have keeps its default. A line that cannot be understood throws, naming it.</summary>
    public AudioSettings Load()
    {
        var settings = AudioSettings.Default;
        if (!_fileSystem.File.Exists(_path)) return settings;
        var music = settings.Music;
        var effects = settings.Effects;
        var seen = new HashSet<string>();
        foreach (string line in _fileSystem.File.ReadAllLines(_path))
        {
            if (line.Trim().Length == 0) continue;
            var parts = line.Split(Separator, StringSplitOptions.TrimEntries);
            if (parts.Length != 2) throw new InputFormatException(FileName, $"'{line}' is not name = value in {_path}");
            string name = parts[0], value = parts[1];
            if (!seen.Add(name)) throw Bad(name, "appears twice");
            switch (name)
            {
                case MusicLevel: music = music with { Level = Level(name, value) }; break;
                case MusicMuted: music = music with { Muted = Muted(name, value) }; break;
                case EffectsLevel: effects = effects with { Level = Level(name, value) }; break;
                case EffectsMuted: effects = effects with { Muted = Muted(name, value) }; break;
                default: throw Bad(name, "is not a setting");
            }
        }
        return new AudioSettings(music, effects);
    }

    /// <summary>Written beside the file and then moved over it, so that a game stopped half way does not leave half a file.</summary>
    public void Save(AudioSettings settings)
    {
        string folder = _fileSystem.Path.GetDirectoryName(_path) ?? throw new InvalidOperationException($"'{_path}' is in no folder");
        if (folder.Length > 0) _fileSystem.Directory.CreateDirectory(folder);
        string written = _path + TemporarySuffix;
        _fileSystem.File.WriteAllLines(written, new[]
        {
            Line(MusicLevel, settings.Music.Level.ToString(CultureInfo.InvariantCulture)),
            Line(MusicMuted, settings.Music.Muted ? bool.TrueString : bool.FalseString),
            Line(EffectsLevel, settings.Effects.Level.ToString(CultureInfo.InvariantCulture)),
            Line(EffectsMuted, settings.Effects.Muted ? bool.TrueString : bool.FalseString),
        });
        _fileSystem.File.Move(written, _path, overwrite: true);
    }

    static string Line(string name, string value) => $"{name} {Separator} {value}";

    int Level(string name, string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int level) && level <= ChannelSettings.MaxLevel
            ? level
            : throw Bad(name, $"'{value}' is not a whole number from 0 to {ChannelSettings.MaxLevel}");

    bool Muted(string name, string value) => bool.TryParse(value, out bool muted) ? muted : throw Bad(name, $"'{value}' is not true or false");

    InputFormatException Bad(string name, string reason) => new($"{FileName}.{name}", $"{reason} in {_path}");
}
