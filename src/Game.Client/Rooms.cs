using System.IO;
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

    /// <summary>The world seed for runs on a loaded map.</summary>
    public const ulong Seed = 7;

    /// <summary>Loads a map by built-in name, or from disk if the name is a path to a file that exists (its tilesets are read from the same folder).</summary>
    public static LoadedMap Load(string file)
    {
        if (File.Exists(file))
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(file)) ?? ".";
            return TiledMap.Parse(File.ReadAllText(file), src => File.ReadAllText(Path.Combine(dir, src)));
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
