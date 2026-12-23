using System.IO;
using System.IO.Abstractions;
using Game.Core;

namespace Game.Client;

/// <summary>
/// Loads Tiled maps (`assets/tiled/*.tmj`, built into the assembly as resources named `tiled/<file>`) by file name.
/// Which map a run uses is data: a default per mode in <see cref="Options"/>, or `--map <file>`.
/// No MonoGame types, so it runs in the client tests.
/// </summary>
public static class Rooms
{
    /// <summary>The map files by purpose (data, not code paths): `ScreenshotMap` is what screenshots and `--tune` play on (its content is pinned, since the reference look and performance runs depend on it); `LiveMap` is what live play uses and is edited freely.</summary>
    public const string ScreenshotMap = "reference-room.tmj", LiveMap = "sample-room.tmj";

    /// <summary>The stress run's room (`--stress L:E`); the spec gives the enemy count.</summary>
    public const string StressMap = "stress-room.tmj";

    /// <summary>The world seed for runs on a loaded map.</summary>
    public const ulong Seed = 7;

    /// <summary>Loads a map from the real file system (or a built-in name): see <see cref="Load(string, IFileSystem)"/>.</summary>
    public static LoadedMap Load(string file) => Load(file, new FileSystem());

    /// <summary>Loads a map by built-in name, or from <paramref name="fs"/> if the name is a path to a file that exists there (its tilesets are read from the same folder).</summary>
    public static LoadedMap Load(string file, IFileSystem fs)
    {
        if (fs.File.Exists(file))
        {
            string dir = fs.Path.GetDirectoryName(fs.Path.GetFullPath(file)) ?? ".";
            return TiledMap.Parse(fs.File.ReadAllText(file), src => fs.File.ReadAllText(fs.Path.Combine(dir, src)));
        }
        return TiledMap.Parse(ReadResource(file), ReadResource);
    }

    static string ReadResource(string file)
    {
        using var s = typeof(Rooms).Assembly.GetManifestResourceStream("tiled/" + file)
            ?? throw new FileNotFoundException("missing built-in map resource tiled/" + file);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
}
