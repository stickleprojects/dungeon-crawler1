using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Tests.Support;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Maps;

public sealed class LevelListLoaderTests
{
    static IReadOnlyList<Level> Load(string list, Dictionary<string, string?> maps, bool strict = false)
    {
        var levels = new OverlayLevelFiles(new(maps) { [LevelOrder.ListFileName] = list });
        return LevelListLoader.LoadInOrder(LevelListLoader.Read(levels), levels, new MapCheck(TextWriter.Null, strict), TestBalance.Shipped, seed: 1);
    }

    /// <summary>What refusing a list says, when its second line is a map with this text.</summary>
    static LevelListFormatException RefusalOfSecond(string? secondMap, bool strict = false)
    {
        var thrown = Assert.Throws<LevelListFormatException>(() =>
            Load("a.tmj\nb.tmj", new() { ["a.tmj"] = TestMaps.FileText(), ["b.tmj"] = secondMap }, strict));
        Assert.Equal((2, "b.tmj"), (thrown.LineNumber, thrown.MapFileName));
        return thrown;
    }

    // Breaks if the game would start on any map but the first listed.
    [Fact]
    public void Every_listed_map_is_loaded_in_the_listed_order()
    {
        var levels = Load("b.tmj\na.tmj", new() { ["a.tmj"] = TestMaps.FileText(), ["b.tmj"] = TestMaps.FileText() });
        Assert.Equal(["b.tmj", "a.tmj"], levels.Select(level => level.FileName));
    }

    // Breaks if a missing list is replaced by a built-in one, or escapes as a bare missing file.
    [Fact]
    public void A_missing_list_file_is_refused()
    {
        var levels = new OverlayLevelFiles(new() { [LevelOrder.ListFileName] = null });
        var thrown = Assert.Throws<LevelListFormatException>(() => LevelListLoader.Read(levels));
        Assert.IsType<FileNotFoundException>(thrown.InnerException);
    }

    // Breaks if an entry with no file is found out only when its level is reached.
    [Fact]
    public void An_entry_with_no_map_file_is_refused() => Assert.IsType<FileNotFoundException>(RefusalOfSecond(null).InnerException);

    // Breaks if the map's own reason is lost.
    [Fact]
    public void A_listed_map_that_does_not_load_is_refused_with_its_reason()
    {
        var thrown = RefusalOfSecond("""{ "orientation": "orthogonal" }""");
        Assert.Equal("orientation", Assert.IsType<MapFormatException>(thrown.InnerException).Property);
    }

    // Breaks if a map that loads but cannot be played waits until it is reached to fail.
    [Fact]
    public void A_listed_map_with_no_hero_start_is_refused()
    {
        var thrown = RefusalOfSecond(TestMaps.FileText(hasHeroStart: false));
        Assert.Equal("objects", Assert.IsType<MapFormatException>(thrown.InnerException).Property);
    }

    // Breaks if a level that can never be won is played, so that the next is never reached.
    [Fact]
    public void A_listed_map_with_no_goal_chest_is_refused() => Assert.Null(RefusalOfSecond(TestMaps.FileText(hasGoalChest: false)).InnerException);

    // Breaks if --strict-maps is not applied to the maps played later.
    [Fact]
    public void With_strict_maps_a_listed_map_with_findings_is_refused()
    {
        const string twoStarts = """
            {
              "orientation": "isometric", "width": 2, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "hero_start", "x": 5, "y": 5 },
                  { "type": "hero_start", "x": 15, "y": 5 }
                ] }
              ]
            }
            """;
        Assert.IsType<MapValidationException>(RefusalOfSecond(twoStarts, strict: true).InnerException);
    }
}
