using System;
using System.Globalization;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client;
using Game.Core;
using Xunit;
using Game.Client.Maps;

namespace Game.Client.Tests;

public class RoomsTests
{
    [Fact]
    public void A_built_in_map_loads_by_name() =>
        Assert.Single(Rooms.Load(Rooms.ScreenshotMap).Objects, o => o.Type == MapObjectTypes.HeroStart);

    [Fact]
    public void An_unknown_map_name_throws() =>
        Assert.Throws<FileNotFoundException>(() => Rooms.Load("nope.tmj"));

    [Fact]
    public void A_path_that_exists_loads_from_that_file_system_with_its_tilesets_beside_it()
    {
        string tsx = $"""
            <tileset name="t">
              <tile id="0" type="{MapObjectTypes.HeroStart}" />
            </tileset>
            """;
        // the object uses tile 1 of this fixture's own tileset (first gid 1, so its tile id 0)
        const string tmj = """
            {
              "orientation": "isometric", "width": 1, "height": 1, "tileheight": 10,
              "tilesets": [ { "firstgid": 1, "source": "t.tsx" } ],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0] },
                { "name": "objects", "type": "objectgroup", "objects": [ { "gid": 1, "x": 5, "y": 5 } ] }
              ]
            }
            """;
        var fs = new MockFileSystem();
        fs.AddFile(fs.Path.Combine("maps", "m.tmj"), new MockFileData(tmj));
        fs.AddFile(fs.Path.Combine("maps", "t.tsx"), new MockFileData(tsx));
        var map = Rooms.Load(fs.Path.Combine("maps", "m.tmj"), fs);
        Assert.Equal(MapObjectTypes.HeroStart, map.Objects.Single().Type);
    }

    [Fact]
    public void A_name_that_is_not_in_that_file_system_falls_back_to_the_built_in_maps()
    {
        var map = Rooms.Load(Rooms.ScreenshotMap, new MockFileSystem());
        Assert.NotEmpty(map.Objects);
    }

    // The screenshot map feeds the screenshot and performance baselines, so a change to it must be loud.
    // The hash is of the parsed map (walls, objects, positions, facing), so a Tiled re-save that changes nothing does not trip it.
    [Fact]
    public void The_screenshot_map_still_has_the_content_the_baselines_were_made_from()
    {
        ulong pinned;
        using (var s = typeof(RoomsTests).Assembly.GetManifestResourceStream("reference-room.hash")!)
        using (var r = new StreamReader(s))
            pinned = ulong.Parse(r.ReadToEnd().Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        ulong actual = Rooms.Load(Rooms.ScreenshotMap).ContentHash();
        Assert.True(pinned == actual,
            $"reference map changed: regenerate screenshot and performance baselines, then update screenshots/reference-room.hash (pinned {pinned:x16}, now {actual:x16})");
    }
}
