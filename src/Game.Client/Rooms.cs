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
    /// <summary>Default maps per mode (data, not code paths): screenshots and tuning, and live play.</summary>
    public const string ReferenceMapDefault = "reference-room.tmj", PlayMapDefault = "sample-room.tmj";

    /// <summary>The world seed for runs on a loaded map.</summary>
    public const ulong Seed = 7;

    public static LoadedMap Load(string file) =>
        TiledMap.Parse(ReadResource(file), ReadResource);

    static string ReadResource(string file)
    {
        using var s = typeof(Rooms).Assembly.GetManifestResourceStream("tiled/" + file)
            ?? throw new FileNotFoundException("missing built-in map resource tiled/" + file);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
}
