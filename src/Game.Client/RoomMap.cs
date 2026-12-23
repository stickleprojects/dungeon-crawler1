using System;
using System.IO;
using Game.Core;

namespace Game.Client;

/// <summary>
/// The room, loaded from the Tiled map assets/tiled/sample-room.tmj (built into the game as an embedded resource, so edit it in Tiled and rebuild).
/// For a quick look without rebuilding, set DC_MAP to a .tmj path. Wall heights come from the map file alone.
/// </summary>
public static class RoomMap
{
    public const string ResourceName = "sample-room.tmj";

    public static readonly LoadedMap Current = Load();

    static LoadedMap Load()
    {
        string? path = Environment.GetEnvironmentVariable("DC_MAP");
        if (!string.IsNullOrEmpty(path)) return TiledMapLoader.Load(path);
        using var s = typeof(RoomMap).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("the map " + ResourceName + " is not built into the game");
        using var r = new StreamReader(s);
        return TiledMapLoader.Parse(r.ReadToEnd());
    }
}
