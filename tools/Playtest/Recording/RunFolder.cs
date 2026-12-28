using System;
using System.Globalization;
using System.IO.Abstractions;

namespace Playtest.Recording;

/// <summary>The folder of one run: its log, the game's console output and the pictures the player was given. Nothing in it belongs in git.</summary>
public sealed class RunFolder
{
    public const string LogName = "run.jsonl", GameLogName = "game.log", PicturesName = "pictures";
    public const string ClipsName = "clips", PlaybackReportName = "playback.json", ReportName = "report.md", AiName = "ai.json", ReviewName = "review.json";
    const string NameFormat = "yyyyMMdd-HHmmss";

    readonly IFileSystem _fileSystem;

    RunFolder(IFileSystem fileSystem, string path)
    {
        _fileSystem = fileSystem;
        Path = path;
    }

    public string Path { get; }

    public string LogPath => _fileSystem.Path.Combine(Path, LogName);

    public string GameLogPath => _fileSystem.Path.Combine(Path, GameLogName);

    public string AiPath => _fileSystem.Path.Combine(Path, AiName);

    public string PicturePath(int turn) => _fileSystem.Path.Combine(Path, PicturesName, $"turn-{turn:D4}.png");

    /// <summary>Where runs go unless --out says otherwise: ~/.local/share/dungeon-crawler1/playtests on Linux.</summary>
    public static string DefaultRoot(IFileSystem fileSystem) =>
        fileSystem.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "dungeon-crawler1", "playtests");

    /// <summary>A new folder under <paramref name="root"/>, named after the time; runs in the same second are numbered.</summary>
    public static RunFolder Create(IFileSystem fileSystem, string root, TimeProvider time)
    {
        string name = time.GetLocalNow().ToString(NameFormat, CultureInfo.InvariantCulture);
        string path = fileSystem.Path.GetFullPath(fileSystem.Path.Combine(root, name));
        for (int number = 2; fileSystem.Directory.Exists(path); number++) path = fileSystem.Path.GetFullPath(fileSystem.Path.Combine(root, $"{name}-{number}"));
        fileSystem.Directory.CreateDirectory(fileSystem.Path.Combine(path, PicturesName));
        return new RunFolder(fileSystem, path);
    }
}
