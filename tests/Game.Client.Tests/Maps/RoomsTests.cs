using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Core.Maps;
using Xunit;
using Game.Client.Maps;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Maps;

public class RoomsTests
{
    const string TilesetFile = "t.tsx";
    const string MapFile = "m.tmj";

    // the object uses tile 1 of this fixture's own tileset (first gid 1, so its tile id 0)
    static readonly string _tsx = $"""
        <tileset name="t">
          <tile id="0" type="{MapObjectTypes.HeroStart}" />
        </tileset>
        """;
    static readonly string _tmj = $$"""
        {
          "orientation": "isometric", "width": 1, "height": 1, "tileheight": 10,
          "tilesets": [ { "firstgid": 1, "source": "{{TilesetFile}}" } ],
          "layers": [
            { "name": "walls", "type": "tilelayer", "data": [0] },
            { "name": "objects", "type": "objectgroup", "objects": [ { "gid": 1, "x": 5, "y": 5 } ] }
          ]
        }
        """;

    sealed class DictionaryLevelFiles(Dictionary<string, string> texts) : ILevelFiles
    {
        public string ReadText(string name) => texts.TryGetValue(name, out var text) ? text : throw new FileNotFoundException("no such level", name);
    }

    static DictionaryLevelFiles MapAndTileset() => new(new() { [MapFile] = _tmj, [TilesetFile] = _tsx });

    // Breaks if the map or its tileset stops coming from the level files.
    [Fact]
    public void A_map_loads_by_name_with_its_tileset_from_the_level_files()
    {
        var map = Rooms.Load(MapFile, MapAndTileset());
        Assert.Equal(MapObjectTypes.HeroStart, map.Objects.Single().Type);
    }

    // Breaks if a missing map is swallowed or replaced by another one.
    [Fact]
    public void A_map_the_level_files_do_not_have_throws_and_names_it()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => Rooms.Load(MapFile, new DictionaryLevelFiles(new())));
        Assert.Equal(MapFile, ex.FileName);
    }

    // Breaks if a tileset that is not shipped is skipped, leaving objects with no type.
    [Fact]
    public void A_missing_tileset_throws_and_names_it()
    {
        var levels = new DictionaryLevelFiles(new() { [MapFile] = _tmj });
        var ex = Assert.Throws<FileNotFoundException>(() => Rooms.Load(MapFile, levels));
        Assert.Equal(TilesetFile, ex.FileName);
    }

    // Breaks if `--map <path>` stops reading the file and its tilesets from disk.
    [Fact]
    public void A_path_that_exists_loads_from_that_file_system_with_its_tilesets_beside_it()
    {
        var fs = new MockFileSystem();
        fs.AddFile(fs.Path.Combine("maps", MapFile), new MockFileData(_tmj));
        fs.AddFile(fs.Path.Combine("maps", TilesetFile), new MockFileData(_tsx));
        var map = Rooms.Load(fs.Path.Combine("maps", MapFile), fs, new DictionaryLevelFiles(new()));
        Assert.Equal(MapObjectTypes.HeroStart, map.Objects.Single().Type);
    }

    // Breaks if a plain level name is only looked for on disk.
    [Fact]
    public void A_name_that_is_not_a_file_on_that_file_system_is_read_from_the_level_files()
    {
        var map = Rooms.Load(MapFile, new MockFileSystem(), MapAndTileset());
        Assert.Equal(MapObjectTypes.HeroStart, map.Objects.Single().Type);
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
        ulong actual = Rooms.Load(Rooms.ScreenshotMap, new EmbeddedLevelFiles()).ContentHash();
        Assert.True(pinned == actual,
            $"reference map changed: regenerate screenshot and performance baselines, then update screenshots/reference-room.hash (pinned {pinned:x16}, now {actual:x16})");
    }
}
