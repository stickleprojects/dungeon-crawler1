using System.Linq;
using System.Text.Json.Nodes;
using Game.Core.Balancing;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Core.Tests.Maps;

/// <summary>The `terrain` layer: the terrain of each tile, the style it names, and what may be placed on it.</summary>
public class TerrainLayerTests
{
    const string UnknownTerrain = "lawn";
    readonly ITestOutputHelper _out;
    public TerrainLayerTests(ITestOutputHelper output) => _out = output;
    MapBuilder NewMap() => new(_out);

    static MapFormatException Rejected(MapBuilder b) => Assert.Throws<MapFormatException>(() => b.Load());

    // Breaks if a map written before there was a terrain layer loads with terrain on some tile.
    [Fact]
    public void A_map_without_a_terrain_layer_is_all_open()
    {
        var map = NewMap().Load().Map;
        Assert.All(Enumerable.Range(0, MapBuilder.Width), x => Assert.Equal(TerrainType.Open, map.TerrainAt(x, 0)));
    }

    // Breaks if a tile's terrain property is read as another terrain, or put on another tile.
    [Theory]
    [InlineData(MapBuilder.FireTile, TerrainType.Fire)]
    [InlineData(MapBuilder.ChasmTile, TerrainType.Chasm)]
    [InlineData(MapBuilder.WaterTile, TerrainType.Water)]
    [InlineData(MapBuilder.MudTile, TerrainType.Mud)]
    public void A_terrain_tile_gives_its_tile_its_terrain(string tile, TerrainType expected)
    {
        var map = NewMap().Terrain(2, 1, tile).Load().Map;
        Assert.Equal(expected, map.TerrainAt(2, 1));
        Assert.Equal(TerrainType.Open, map.TerrainAt(1, 2));
        Assert.Equal(0f, map.HeightAt(2, 1));
    }

    // Breaks if the client is not told what a tile should look like, or where the map said so.
    [Fact]
    public void A_styled_terrain_tile_is_carried_with_its_place()
    {
        var styled = NewMap().Terrain(2, 1, MapBuilder.StyledFireTile).Load().StyledTiles.Single();
        Assert.Equal(new StyledTile(2, 1, MapBuilder.AnyStyle, "terrain.data[5]"), styled);
    }

    // Breaks if an unknown terrain word is taken as open floor.
    [Fact]
    public void An_unknown_terrain_is_rejected_by_name()
    {
        var b = NewMap().Terrain(0, 0, MapBuilder.FireTile);
        int id = b.Tiles.FindIndex(t => t.Name == MapBuilder.FireTile);
        b.Tiles[id] = b.Tiles[id] with { Terrain = UnknownTerrain };
        var ex = Rejected(b);
        Assert.Equal($"tilesets[0].tile[{id}].{TiledMap.TerrainProperty}", ex.Property);
        Assert.Contains(UnknownTerrain, ex.Message);
    }

    // Breaks if a tile with no terrain painted into the layer is dropped in silence.
    [Fact]
    public void A_terrain_tile_without_a_terrain_property_is_rejected()
    {
        Assert.Equal("terrain.data[0]", Rejected(NewMap().Terrain(0, 0, MapObjectTypes.Chest)).Property);
    }

    // Breaks if terrain painted into the walls layer becomes plain floor.
    [Fact]
    public void A_terrain_tile_in_the_walls_layer_is_rejected()
    {
        var b = NewMap();
        Assert.Equal("walls.data[0]", Rejected(b.Cell(0, 0, b.Gid(MapBuilder.FireTile))).Property);
    }

    // Breaks if two layers can silently fill one tile.
    [Fact]
    public void Terrain_under_a_wall_is_rejected()
    {
        Assert.Equal("terrain.data[1]", Rejected(NewMap().Wall(1, 0).Terrain(1, 0, MapBuilder.FireTile)).Property);
    }

    // Breaks if a truncated layer is read as far as it goes.
    [Fact]
    public void A_terrain_layer_of_the_wrong_size_is_rejected()
    {
        var b = NewMap().Terrain(0, 0, MapBuilder.FireTile);
        var map = b.Json();
        var layer = ((JsonArray)map["layers"]!).Single(l => (string?)l!["name"] == TiledMap.TerrainLayerName)!;
        layer["data"] = new JsonArray(0);
        Assert.Equal("terrain.data", Assert.Throws<MapFormatException>(() => b.Parse(map)).Property);
    }

    // Breaks if a body can be placed where it could never have walked.
    [Theory]
    [InlineData(MapObjectTypes.HeroStart, MapBuilder.FireTile)]
    [InlineData(MapObjectTypes.Chest, MapBuilder.WaterTile)]
    [InlineData(MapObjectTypes.PatrolPoint, MapBuilder.ChasmTile)]
    [InlineData(MapObjectTypes.Banshee, MapBuilder.FireTile)]
    [InlineData(MapObjectTypes.HollowWarden, MapBuilder.WaterTile)]
    [InlineData(MapObjectTypes.CinderShade, MapBuilder.ChasmTile)]
    public void An_object_that_cannot_enter_the_terrain_under_it_is_rejected(string type, string tile)
    {
        var map = NewMap().Terrain(1, 1, tile).Placed(type, 1, 1).Load();
        Assert.Equal("objects[0]", Assert.Throws<MapFormatException>(() => map.ToSetup(1, TestBalance.Shipped)).Property);
    }

    // Breaks if a creature cannot be placed on what does not stop it.
    [Theory]
    [InlineData(MapObjectTypes.CinderShade, MapBuilder.FireTile)]
    [InlineData(MapObjectTypes.Banshee, MapBuilder.WaterTile)]
    [InlineData(MapObjectTypes.HollowWarden, MapBuilder.MudTile)]
    public void A_creature_may_be_placed_on_terrain_that_does_not_stop_it(string type, string tile)
    {
        var map = NewMap().Object(MapObjectTypes.HeroStart, 0, 0).Terrain(1, 1, tile).Placed(type, 1, 1).Load();
        Assert.Single(map.ToSetup(1, Balance.Parse(TestBalance.Text, Difficulty.Hard)).Enemies);
    }

    // Breaks if terrain stops changing the hash, so results from two different maps look the same.
    [Fact]
    public void The_content_hash_tells_terrain_apart()
    {
        ulong Hash(params string[] tiles) => tiles.Aggregate(NewMap(), (b, tile) => b.Terrain(0, 0, tile)).Load().ContentHash();
        Assert.NotEqual(Hash(), Hash(MapBuilder.FireTile));
        Assert.NotEqual(Hash(MapBuilder.FireTile), Hash(MapBuilder.ChasmTile));
    }
}
