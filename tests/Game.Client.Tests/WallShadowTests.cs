using System.Collections.Generic;
using System.Linq;
using Game.Client.Launch;
using Game.Client.Runs;
using Game.Core;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests;

/// <summary>
/// Whether a wall stops torch light, judged on rendered pictures of the room behind it: with the torch in the map and without.
/// The view is so small that neither the torch nor the lit room is in it; only light that crosses the wall can change the picture.
/// This covers the desktop's software driver only: a driver that reads the compiled shader differently needs its own look (Android).
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class WallShadowTests(HeadlessDisplay display)
{
    const string MapFolder = "maps", MapFile = MapFolder + "/rooms.tmj", TilesetFile = "tiles.tsx", ShotPrefix = "out/shot";
    const int WallGid = 1, HeroGid = 2, TorchGid = 3;
    const int TileHeightPx = 10;
    const char Wall = 'H', Floor = '.', TorchWall = 't';

    // The view: 64 internal pixels are 4.6 units across, aimed two tiles behind the dividing wall, in the row of the torch.
    const int ViewPx = RenderOptions.MinInternalHeightPx;
    const float FocusAlongTheRay = 7.5f, FocusAcrossTheRay = 4.5f;

    static string Tileset(char facing) => $"""
        <tileset name="t">
          <tile id="{WallGid - 1}"><properties><property name="height" type="float" value="3.0"/></properties></tile>
          <tile id="{HeroGid - 1}" type="{MapObjectTypes.HeroStart}"/>
          <tile id="{TorchGid - 1}" type="{MapObjectTypes.Torch}"><properties><property name="facing" value="{facing}"/></properties></tile>
        </tileset>
        """;

    // H = wall, . = floor, t = a torch on a wall, facing the next room, h = the hero. As written, the light runs along x.
    static readonly string[] _dividedRooms =
    {
        "HHHHHHHHHHH",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "t....H....H",
        "H....H....H",
        "H....H....H",
        "H....H...hH",
        "HHHHHHHHHHH",
    };

    static readonly string[] _roomsWithADoorway =
    {
        "HHHHHHHHHHH",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "t.........H",
        "H....H....H",
        "H....H....H",
        "H....H...hH",
        "HHHHHHHHHHH",
    };

    static string[] WithoutTorch(string[] rows) => rows.Select(row => row.Replace(TorchWall, Wall)).ToArray();

    /// <summary>The same rooms with x and z swapped, so the light runs along z.</summary>
    static string[] Turned(string[] rows) => Enumerable.Range(0, rows[0].Length).Select(x => string.Concat(rows.Select(row => row[x]))).ToArray();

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

    byte[] PictureBehindTheWall(string[] rows, bool lightAlongZ)
    {
        using var harness = new GameShellHarness(display);
        harness.FileSystem.AddFile(MapFile, new(MapOf(lightAlongZ ? Turned(rows) : rows)));
        harness.FileSystem.AddFile(MapFolder + "/" + TilesetFile, new(Tileset(facing: lightAlongZ ? 'S' : 'E')));
        harness.Options = new GameOptions
        {
            Run = new RunOptions { MapFile = MapFile, ShotTicks = [0] },
            Render = new RenderOptions { InternalHeightPx = ViewPx, WindowSize = new Point(ViewPx, ViewPx), Focus = lightAlongZ ? (FocusAcrossTheRay, FocusAlongTheRay) : (FocusAlongTheRay, FocusAcrossTheRay) },
        };
        harness.RunToEnd(ShotPrefix);
        return harness.FileSystem.File.ReadAllBytes(harness.FileSystem.AllFiles.Single(path => path.EndsWith(ShotFiles.PngExtension)));
    }

    // Breaks if walls stop casting shadows: the torch then lights the floor of the room behind the wall.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_torch_does_not_light_the_room_behind_a_wall(bool lightAlongZ)
    {
        Assert.Equal(PictureBehindTheWall(WithoutTorch(_dividedRooms), lightAlongZ), PictureBehindTheWall(_dividedRooms, lightAlongZ));
    }

    // Breaks if the shadow covers open floor too, or the ray runs on past the light into the wall behind it: nothing then comes through the doorway.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_torch_lights_the_next_room_through_a_doorway(bool lightAlongZ)
    {
        Assert.NotEqual(PictureBehindTheWall(WithoutTorch(_roomsWithADoorway), lightAlongZ), PictureBehindTheWall(_roomsWithADoorway, lightAlongZ));
    }
}
