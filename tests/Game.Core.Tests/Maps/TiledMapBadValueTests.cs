using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Core.Tests.Maps;

/// <summary>Values the loader cannot read are a <see cref="MapFormatException"/> naming them, not a bare parse error.</summary>
public class TiledMapBadValueTests
{
    const string NotANumber = "tall";

    readonly ITestOutputHelper _out;
    public TiledMapBadValueTests(ITestOutputHelper output) => _out = output;
    MapBuilder NewMap() => new(_out);

    static int TileIdOf(MapBuilder b, string name) => b.Tiles.FindIndex(t => t.Name == name);

    /// <summary>Parses the builder's map with its tileset changed first.</summary>
    static MapFormatException RejectedTileset(MapBuilder b, Action<XElement> breakTile, string tileName = MapBuilder.WallTile)
    {
        var tsx = XDocument.Parse(b.Tsx());
        breakTile(tsx.Root!.Elements("tile").Single(t => (string?)t.Attribute("type") == tileName));
        return Assert.Throws<MapFormatException>(() => TiledMap.Parse(b.Json().ToJsonString(), _ => tsx.ToString()));
    }

    static XElement HeightProperty(XElement tile) => tile.Element("properties")!.Elements("property").Single(p => (string?)p.Attribute("name") == "height");

    // Breaks if a height that is not a number, or not a height, throws a bare FormatException or loads as floor.
    [Theory]
    [InlineData(NotANumber)]
    [InlineData("1,5")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-1")]
    public void A_bad_tile_height_is_rejected_by_name(string height)
    {
        var b = NewMap();

        var ex = RejectedTileset(b, tile => HeightProperty(tile).SetAttributeValue("value", height));

        Assert.Equal($"tilesets[0].tile[{TileIdOf(b, MapBuilder.WallTile)}].height", ex.Property);
    }

    // Breaks if a height property with no value leaves the wall out of the map.
    [Fact]
    public void A_tile_height_without_a_value_is_rejected_by_name()
    {
        var b = NewMap();

        var ex = RejectedTileset(b, tile => HeightProperty(tile).Attribute("value")!.Remove());

        Assert.Equal($"tilesets[0].tile[{TileIdOf(b, MapBuilder.WallTile)}].height", ex.Property);
    }

    // Breaks if a tile id that cannot be read throws a bare FormatException or NullReferenceException.
    [Theory]
    [InlineData("seven")]
    [InlineData(null)]
    public void A_bad_tile_id_is_rejected_by_name(string? id)
    {
        var ex = RejectedTileset(NewMap(), tile => tile.SetAttributeValue("id", id));

        Assert.Equal("tilesets[0].tile.id", ex.Property);
    }

    static MapFormatException RejectedMap(MapBuilder b, Action<JsonObject> breakIt)
    {
        var map = b.Json();
        breakIt(map);
        return Assert.Throws<MapFormatException>(() => b.Parse(map));
    }

    static JsonArray Cells(JsonObject map, string layer) =>
        (JsonArray)((JsonArray)map["layers"]!).Single(l => (string?)l!["name"] == layer)!["data"]!;

    static JsonNode BadCell(string kind) => kind == "text" ? JsonValue.Create(NotANumber) : JsonValue.Create(-1);

    // Breaks if a cell that is not a tile number throws a bare parse error instead of naming the cell.
    [Theory]
    [InlineData("text")]
    [InlineData("negative")]
    public void A_wall_cell_that_is_not_a_tile_number_is_rejected_by_name(string kind)
    {
        var ex = RejectedMap(NewMap(), map => Cells(map, "walls")[1] = BadCell(kind));

        Assert.Equal("walls.data[1]", ex.Property);
    }

    // Breaks if the same in the terrain layer throws a bare parse error.
    [Theory]
    [InlineData("text")]
    [InlineData("negative")]
    public void A_terrain_cell_that_is_not_a_tile_number_is_rejected_by_name(string kind)
    {
        var b = NewMap().Terrain(1, 0, MapBuilder.FireTile);

        var ex = RejectedMap(b, map => Cells(map, TiledMap.TerrainLayerName)[1] = BadCell(kind));

        Assert.Equal("terrain.data[1]", ex.Property);
    }

    // Breaks if an object's gid that is not a tile number throws a bare parse error.
    [Theory]
    [InlineData("text")]
    [InlineData("negative")]
    public void An_object_gid_that_is_not_a_tile_number_is_rejected_by_name(string kind)
    {
        var b = NewMap().Object(MapObjectTypes.Chest);

        var ex = RejectedMap(b, map =>
            ((JsonArray)((JsonArray)map["layers"]!).Single(l => (string?)l!["name"] == TiledMap.ObjectsLayerName)!["objects"]!)[0]!["gid"] = BadCell(kind));

        Assert.Equal("objects[0].gid", ex.Property);
    }
}
