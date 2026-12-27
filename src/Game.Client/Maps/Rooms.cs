using System.IO.Abstractions;
using Game.Core.Maps;

namespace Game.Client.Maps;

/// <summary>
/// Loads Tiled maps by file name from an <see cref="ILevelFiles"/> (the plain files in `data/levels`, copied or packed by each launcher).
/// Which map a run uses is data: the map named by purpose below, or `--map FILE`.
/// No MonoGame types, so it runs in the client tests.
/// </summary>
public static class Rooms
{
    /// <summary>The map files by purpose (data, not code paths): `ScreenshotMap` is what screenshots and `--tune` play on (its content is pinned, since the reference look and performance runs depend on it); `LiveMap` is what live play uses and is edited freely.</summary>
    public const string ScreenshotMap = "reference-room.tmj", LiveMap = "proving-hall.tmj";

    /// <summary>The stress run's room (`--stress L:E`); the spec gives the enemy count.</summary>
    public const string StressMap = "stress-room.tmj";

    /// <summary>The world seed for runs on a loaded map.</summary>
    public const ulong Seed = 7;

    /// <summary>Loads the map named <paramref name="file"/> and its tilesets from <paramref name="levels"/>.</summary>
    public static LoadedMap Load(string file, ILevelFiles levels) => TiledMap.Parse(levels.ReadText(file), levels.ReadText);

    /// <summary>Loads <paramref name="file"/> from <paramref name="fs"/> if it is a path to a file that exists there (its tilesets are read from the same folder), else by name from <paramref name="levels"/>.</summary>
    public static LoadedMap Load(string file, IFileSystem fs, ILevelFiles levels)
    {
        if (!fs.File.Exists(file)) return Load(file, levels);
        string dir = fs.Path.GetDirectoryName(fs.Path.GetFullPath(file)) ?? ".";
        return TiledMap.Parse(fs.File.ReadAllText(file), src => fs.File.ReadAllText(fs.Path.Combine(dir, src)));
    }
}
