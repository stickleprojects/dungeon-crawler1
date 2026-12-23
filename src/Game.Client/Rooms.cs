using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client;

/// <summary>A torch from the map: its tile and the map direction it faces (+x, +z, -x, -z).</summary>
public readonly record struct TorchSpec(int TileX, int TileZ, float FaceX, float FaceZ);

/// <summary>
/// The rooms the game loads from Tiled maps (`assets/tiled/*.tmj`, built into the assembly as resources named `tiled/<file>`).
/// No MonoGame types, so it runs in the client tests.
/// </summary>
public static class Rooms
{
    static LoadedMap? _sample;

    /// <summary>The room the live demo plays in.</summary>
    public static LoadedMap Sample => _sample ??= Load("sample-room.tmj");

    public static LoadedMap Load(string file) =>
        TiledMap.Parse(ReadResource(file), ReadResource);

    static string ReadResource(string file)
    {
        using var s = typeof(Rooms).Assembly.GetManifestResourceStream("tiled/" + file)
            ?? throw new FileNotFoundException("missing built-in map resource tiled/" + file);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    /// <summary>The map's torches, in file order. A torch's `facing` is N, E, S or W (default S): N is -z, E is +x, S is +z, W is -x.</summary>
    public static IReadOnlyList<TorchSpec> Torches(LoadedMap map) =>
        map.Spawns.Where(s => s.Type == "torch").Select(s =>
        {
            var (fx, fz) = s.Facing switch { "N" => (0f, -1f), "E" => (1f, 0f), "W" => (-1f, 0f), _ => (0f, 1f) };
            return new TorchSpec((int)MathF.Floor(s.Pos.X), (int)MathF.Floor(s.Pos.Z), fx, fz);
        }).ToList();

    /// <summary>
    /// The setup for the fixed reference scene (screenshots and tuning): only the first banshee, so the reference run stays the
    /// same fight. The live demo uses <see cref="LoadedMap.ToSetup"/> and so every banshee in the map.
    /// </summary>
    public static WorldSetup FixedSetup(LoadedMap map, ulong seed)
    {
        var full = map.ToSetup(seed);
        return full with { Banshees = full.Banshees.Take(1).ToList() };
    }
}
