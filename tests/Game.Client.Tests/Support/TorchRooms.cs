using System.Collections.Generic;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core.Tests.Support;
using Game.Client.Launch;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Scene;
using Game.Client.Runs;
using Game.Core.Maps;
using Microsoft.Xna.Framework;

namespace Game.Client.Tests.Support;

/// <summary>
/// Small rooms drawn as rows of characters, rendered to a picture through the whole game. The view is <see cref="ViewPx"/> pixels
/// (4.6 units) square, so a test chooses what is in it with the focus.
/// </summary>
sealed class TorchRooms(HeadlessDisplay display, char facing, (float X, float Z) focus)
{
    public const char Wall = 'H', Floor = '.', TorchWall = 't', Hero = 'h';

    const string MapFolder = "maps", MapFile = MapFolder + "/rooms.tmj", TilesetFile = "tiles.tsx", ShotPrefix = "out/shot";
    const int WallGid = 1, HeroGid = 2, TorchGid = 3;
    const int TileHeightPx = 10;
    const int ViewPx = RenderOptions.MinInternalHeightPx;

    /// <summary>The play script to run before the picture, or none.</summary>
    public string? PlayScript { get; init; }

    /// <summary>The screenshot tick of the picture.</summary>
    public int Tick { get; init; }

    /// <summary>
    /// True when no wall may fade: for tests of what light a wall stops, which a wall seen through would spoil. The rooms are then
    /// played with a fire staff that reaches no floor (<see cref="SeeThroughWalls"/>).
    /// </summary>
    public bool SolidWalls { get; init; }

    const string BalanceFile = "balance.cfg";
    const float NoReach = 0.01f; // reaches only the tile the hero stands on the centre of

    /// <summary>The square window, and so the picture, in pixels; the view inside it stays <see cref="ViewPx"/> pixels.</summary>
    public int WindowPx { get; init; } = ViewPx;

    string Tileset => $"""
        <tileset name="t">
          <tile id="{WallGid - 1}"><properties><property name="height" type="float" value="3.0"/></properties></tile>
          <tile id="{HeroGid - 1}" type="{MapObjectTypes.HeroStart}"/>
          <tile id="{TorchGid - 1}" type="{MapObjectTypes.Torch}"><properties><property name="facing" value="{facing}"/></properties></tile>
        </tileset>
        """;

    static string WithStaffReach(float units) =>
        Regex.Replace(TestBalance.Text, @"fire_staff\.range\s*=\s*[\d.]+", FormattableString.Invariant($"fire_staff.range = {units}"));

    static string MapOf(string[] rows)
    {
        var cells = rows.SelectMany(row => row).Select(tile => tile is Wall or TorchWall ? WallGid : 0);
        var objects = new List<string>();
        for (int z = 0; z < rows.Length; z++)
        {
            for (int x = 0; x < rows[z].Length; x++)
            {
                if (rows[z][x] is Wall or Floor) continue;
                int gid = rows[z][x] == TorchWall ? TorchGid : HeroGid;
                objects.Add($$"""{ "gid": {{gid}}, "x": {{x * TileHeightPx + TileHeightPx / 2}}, "y": {{z * TileHeightPx + TileHeightPx / 2}} }""");
            }
        }
        return $$"""
            {
              "orientation": "isometric", "width": {{rows[0].Length}}, "height": {{rows.Length}}, "tileheight": {{TileHeightPx}},
              "tilesets": [ { "firstgid": 1, "source": "{{TilesetFile}}" } ],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [{{string.Join(",", cells)}}] },
                { "name": "objects", "type": "objectgroup", "objects": [{{string.Join(",", objects)}}] }
              ]
            }
            """;
    }

    /// <summary>The saved picture (PNG bytes) of these rooms.</summary>
    public byte[] Picture(string[] rows)
    {
        using var harness = Run(rows, game => game.RunToEnd(ShotPrefix));
        return harness.FileSystem.File.ReadAllBytes(harness.FileSystem.AllFiles.Single(path => path.EndsWith(ShotFiles.PngExtension)));
    }

    /// <summary>The same picture as pixels, row by row.</summary>
    public Color[] Pixels(string[] rows)
    {
        Color[] pixels = [];
        using var harness = Run(rows, game => pixels = game.RunToEndAndRead(ShotPrefix));
        return pixels;
    }

    /// <summary>What the game wrote to its console while taking the picture, the CMD lines of the play script among it.</summary>
    public string Log(string[] rows)
    {
        using var harness = Run(rows, game => game.RunToEnd(ShotPrefix));
        return harness.Output;
    }

    /// <summary>The lights the picture of these rooms was lit with.</summary>
    public LightBuffer Lights(string[] rows)
    {
        LightBuffer? lights = null;
        using var harness = Run(rows, game => lights = game.RunToEndAndReadLights(ShotPrefix));
        return lights!;
    }

    /// <summary>A harness that has run these rooms with <paramref name="run"/>; the caller disposes it.</summary>
    GameShellHarness Run(string[] rows, System.Action<GameShellHarness> run)
    {
        var harness = new GameShellHarness(display);
        harness.FileSystem.AddFile(MapFile, new(MapOf(rows)));
        harness.FileSystem.AddFile(MapFolder + "/" + TilesetFile, new(Tileset));
        if (SolidWalls) harness.FileSystem.AddFile(BalanceFile, new(WithStaffReach(NoReach)));
        harness.Options = new GameOptions
        {
            Run = new RunOptions { MapFile = MapFile, BalanceFile = SolidWalls ? BalanceFile : null, ShotTicks = [Tick], PlayScript = PlayScript },
            Render = new RenderOptions { InternalHeightPx = ViewPx, WindowSize = new Point(WindowPx, WindowPx), Focus = focus },
        };
        run(harness);
        return harness;
    }
}
