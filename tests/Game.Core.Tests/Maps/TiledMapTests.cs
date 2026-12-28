using Game.Core.Balancing;
using Game.Core.Entities;
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Core.Tests.Maps;

public class TiledMapTests
{
    readonly ITestOutputHelper _out;
    public TiledMapTests(ITestOutputHelper output) => _out = output;
    MapBuilder NewMap() => new(_out);

    static MapFormatException Rejected(MapBuilder b, Action<JsonObject> breakIt)
    {
        var map = b.Json();
        breakIt(map);
        return Assert.Throws<MapFormatException>(() => b.Parse(map));
    }

    // ---- walls ----

    [Fact]
    public void A_wall_tile_gives_its_height_property_and_an_empty_cell_is_floor()
    {
        var m = NewMap().Wall(1, 0).Load().Map;
        Assert.Equal(MapBuilder.WallHeight, m.HeightAt(1, 0));
        Assert.Equal(0f, m.HeightAt(0, 0));
        Assert.True(m.IsFloor(0, 0));
    }

    [Fact]
    public void Flip_bits_in_a_cell_are_ignored()
    {
        // Tiled sets the top bits of a cell's number for a flipped tile; the low bits are still the tile.
        const uint HorizontalFlipBit = 0x80000000;
        var b = NewMap();
        var m = b.Cell(1, 0, HorizontalFlipBit | b.Gid(MapBuilder.WallTile)).Load().Map;
        Assert.Equal(MapBuilder.WallHeight, m.HeightAt(1, 0));
    }

    // ---- objects: type and facing ----

    [Fact]
    public void An_objects_type_comes_from_its_tile()
    {
        var map = NewMap().Object(MapObjectTypes.Chest, writeTypeField: false).Load();
        Assert.Equal(MapObjectTypes.Chest, map.Objects.Single().Type);
    }

    [Fact]
    public void An_objects_own_type_field_wins_over_its_tile()
    {
        var b = NewMap();
        var o = new JsonObject { ["gid"] = b.Gid(MapObjectTypes.Torch), ["type"] = MapObjectTypes.Chest, ["x"] = 0, ["y"] = 0 };
        Assert.Equal(MapObjectTypes.Chest, b.RawObject(o).Load().Objects.Single().Type);
    }

    [Fact]
    public void An_object_without_a_tile_or_type_is_rejected_with_its_index()
    {
        var o = new JsonObject { ["x"] = 0, ["y"] = 0 };
        Assert.Equal("objects[0].type", Rejected(NewMap().RawObject(o), _ => { }).Property);
    }

    [Fact]
    public void An_object_with_a_misspelt_type_is_rejected_not_dropped()
    {
        var o = new JsonObject { ["type"] = MapObjectTypes.Torch + "x", ["x"] = 0, ["y"] = 0 };
        var b = NewMap().Object(MapObjectTypes.Chest).RawObject(o);   // the second object is the bad one
        var ex = Rejected(b, _ => { });
        Assert.Equal("objects[1].type", ex.Property);
        Assert.Contains(MapObjectTypes.Torch + "x", ex.Message);   // the bad name is shown to the author
    }

    [Fact]
    public void Every_known_object_type_is_accepted()
    {
        var b = NewMap();
        foreach (var type in MapObjectTypes.All) b.RawObject(new JsonObject { ["type"] = type, ["x"] = 0, ["y"] = 0 });
        Assert.Equal(MapObjectTypes.All, b.Load().Objects.Select(o => o.Type).ToArray());
    }

    [Fact]
    public void An_objects_facing_defaults_to_its_tiles_facing()
    {
        // the torch tile in MapBuilder faces W
        Assert.Equal(Facing.West, NewMap().Object(MapObjectTypes.Torch).Load().Objects.Single().Facing);
    }

    [Fact]
    public void An_objects_own_facing_property_overrides_its_tiles()
    {
        Assert.Equal(Facing.North, NewMap().Object(MapObjectTypes.Torch, facing: "N").Load().Objects.Single().Facing);
    }

    [Fact]
    public void An_object_with_no_facing_anywhere_faces_south()
    {
        Assert.Equal(Facing.South, NewMap().Object(MapObjectTypes.Chest).Load().Objects.Single().Facing);
    }

    [Theory]
    [InlineData("N", Facing.North)]
    [InlineData("E", Facing.East)]
    [InlineData("S", Facing.South)]
    [InlineData("W", Facing.West)]
    [InlineData("", Facing.South)]
    [InlineData(null, Facing.South)]
    public void Facing_letters_read_as_the_facing(string? letter, Facing expected)
    {
        Assert.True(FacingExtensions.TryParse(letter, out var f));
        Assert.Equal(expected, f);
    }

    [Fact]
    public void An_unknown_facing_letter_does_not_parse() => Assert.False(FacingExtensions.TryParse("Q", out _));

    [Theory]
    [InlineData(Facing.North, 0f, -1f)]
    [InlineData(Facing.East, 1f, 0f)]
    [InlineData(Facing.South, 0f, 1f)]
    [InlineData(Facing.West, -1f, 0f)]
    public void A_facing_has_a_unit_ground_direction(Facing f, float dx, float dz) => Assert.Equal((dx, dz), f.Direction());

    // ---- the pixel to tile conversion: tested here, and only here ----

    [Fact]
    public void Object_pixels_are_divided_by_the_maps_tileheight()
    {
        var b = NewMap();
        var o = new JsonObject { ["gid"] = b.Gid(MapObjectTypes.Chest), ["x"] = 35, ["y"] = 45 };
        var pos = b.RawObject(o).Load().Objects.Single().Pos;   // tileheight 10
        Assert.Equal(3.5f, pos.X);
        Assert.Equal(4.5f, pos.Z);
    }

    [Fact]
    public void The_divisor_is_read_from_the_map_not_assumed()
    {
        var b = NewMap();
        var o = new JsonObject { ["gid"] = b.Gid(MapObjectTypes.Chest), ["x"] = 70, ["y"] = 90 };
        var map = b.RawObject(o).Json();
        map["tileheight"] = 20;
        var pos = b.Parse(map).Objects.Single().Pos;
        Assert.Equal(3.5f, pos.X);
        Assert.Equal(4.5f, pos.Z);
    }

    [Fact]
    public void An_objects_height_is_zero() => Assert.Equal(0f, NewMap().Object(MapObjectTypes.Chest).Load().Objects.Single().Pos.Y);

    // ---- rejections: each names the property that is wrong ----

    [Fact]
    public void A_non_isometric_map_is_rejected() =>
        Assert.Equal("orientation", Rejected(NewMap(), m => m["orientation"] = "orthogonal").Property);

    [Fact]
    public void A_map_without_a_walls_layer_is_rejected() =>
        Assert.Equal("walls", Rejected(NewMap(), m => MapBuilder.RemoveLayer(m, "walls")).Property);

    [Fact]
    public void A_missing_walls_layer_is_reported_before_any_object_is_read()
    {
        // the object has no x, which would be reported as objects[0].x if objects were read first
        var b = NewMap().RawObject(new JsonObject { ["y"] = 0 });
        Assert.Equal("walls", Rejected(b, m => MapBuilder.RemoveLayer(m, "walls")).Property);
    }

    [Fact]
    public void A_walls_layer_of_the_wrong_length_is_rejected() =>
        Assert.Equal("walls.data", Rejected(NewMap(), m => ((JsonArray)((JsonObject)((JsonArray)m["layers"]!)[0]!)["data"]!).RemoveAt(0)).Property);

    [Fact]
    public void An_unknown_wall_tile_is_rejected_with_its_cell()
    {
        var b = NewMap();
        b.Cell(2, 0, b.UnknownGid);
        Assert.Equal("walls.data[2]", Rejected(b, _ => { }).Property);
    }

    [Fact]
    public void An_embedded_tileset_is_rejected() =>
        Assert.Equal("tilesets[0].source", Rejected(NewMap(), m => ((JsonObject)((JsonArray)m["tilesets"]!)[0]!).Remove("source")).Property);

    [Fact]
    public void Overlapping_tilesets_are_rejected_with_the_second_tilesets_path()
    {
        var ex = Rejected(NewMap().WithOverlappingTileset(), _ => { });
        Assert.StartsWith("tilesets[1]", ex.Property);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void A_tileheight_of_zero_or_less_is_rejected_before_any_division(int tileHeight)
    {
        var b = NewMap().Object(MapObjectTypes.Chest);
        Assert.Equal("tileheight", Rejected(b, m => m["tileheight"] = tileHeight).Property);
    }

    [Fact]
    public void A_missing_tileheight_is_rejected() =>
        Assert.Equal("tileheight", Rejected(NewMap(), m => m.Remove("tileheight")).Property);

    [Theory]
    [InlineData("x")]
    [InlineData("y")]
    public void An_object_without_a_position_is_rejected_with_its_index_and_field(string field)
    {
        var o = new JsonObject { ["type"] = MapObjectTypes.Chest, ["x"] = 0, ["y"] = 0 };
        o.Remove(field);
        var b = NewMap().Object(MapObjectTypes.Chest).RawObject(o);   // the second object is the bad one
        Assert.Equal($"objects[1].{field}", Rejected(b, _ => { }).Property);
    }

    [Fact]
    public void An_unknown_facing_on_an_object_is_rejected()
    {
        var b = NewMap().Object(MapObjectTypes.Torch, facing: "Q");
        Assert.Equal("objects[0].properties.facing", Rejected(b, _ => { }).Property);
    }

    [Fact]
    public void An_unknown_facing_on_a_tile_is_rejected_with_the_tile()
    {
        var b = NewMap();
        int torchId = b.Tiles.FindIndex(t => t.Name == MapObjectTypes.Torch);
        b.Tiles[torchId] = new MapBuilder.TileDef(MapObjectTypes.Torch, Facing: "Q");
        Assert.Equal($"tilesets[0].tile[{torchId}].facing", Rejected(b, _ => { }).Property);
    }

    // ---- turning a map into a world ----

    [Fact]
    public void A_map_with_no_hero_start_cannot_make_a_setup()
    {
        var map = NewMap().Object(MapObjectTypes.Chest).Load();   // a chest, but no hero
        Assert.Equal("objects", Assert.Throws<MapFormatException>(() => map.ToSetup(1, TestBalance.Shipped)).Property);
    }

    [Fact]
    public void A_map_with_a_hero_start_makes_a_setup()
    {
        var setup = NewMap().Object(MapObjectTypes.HeroStart).Load().ToSetup(1, TestBalance.Shipped);
        Assert.Empty(setup.Enemies);
        Assert.Empty(setup.Chests);
    }

    [Fact]
    public void The_setup_takes_the_first_hero_start_and_every_chest_and_enemy()
    {
        var first = new Vec3(0.5f, 0, 0.5f); var second = new Vec3(1.5f, 0, 1.5f);
        var loaded = new LoadedMap(TileMap.FromRows("..", ".."), new[]
        {
            new MapObject(MapObjectTypes.HeroStart, first, Facing.South), new MapObject(MapObjectTypes.HeroStart, second, Facing.South),
            new MapObject(MapObjectTypes.Chest, first, Facing.South), new MapObject(MapObjectTypes.Chest, second, Facing.South),
            new MapObject(MapObjectTypes.Banshee, first, Facing.South), new MapObject(MapObjectTypes.Banshee, second, Facing.South),
            new MapObject(MapObjectTypes.Torch, second, Facing.South),
        });
        var setup = loaded.ToSetup(1, Balance.Parse(TestBalance.Text, Difficulty.Hard));   // hard: every monster turns up
        Assert.Equal(first, setup.HeroStart);
        Assert.Equal(new[] { first, second }, setup.Chests.ToArray());
        Assert.Equal(new[] { new EnemyPlacement(EntityKind.Banshee, first), new EnemyPlacement(EntityKind.Banshee, second) }, setup.Enemies.ToArray());
    }

    // Breaks if a world is built with every placed monster whatever the difficulty's chance is.
    [Fact]
    public void The_setup_leaves_out_monsters_by_the_difficultys_chance()
    {
        var at = new Vec3(0.5f, 0, 0.5f);
        var placed = Enumerable.Repeat(new MapObject(MapObjectTypes.Banshee, at, Facing.South), 50)
            .Prepend(new MapObject(MapObjectTypes.HeroStart, at, Facing.South)).ToArray();
        var loaded = new LoadedMap(TileMap.FromRows(".."), placed);
        var easy = loaded.ToSetup(1, Balance.Parse(TestBalance.Text, Difficulty.Easy)).Enemies.Count();
        var hard = loaded.ToSetup(1, Balance.Parse(TestBalance.Text, Difficulty.Hard)).Enemies.Count();
        Assert.InRange(easy, 1, hard - 1);
        Assert.Equal(50, hard);
    }

    // ---- the monsters a map allows ----

    LoadedMap AllowingAndPlacing(string? allowed, params string[] placed)
    {
        var b = NewMap();
        foreach (string type in placed) b.RawObject(new JsonObject { ["type"] = type, ["x"] = 0, ["y"] = 0 });
        var map = b.Json();
        if (allowed != null)
            map["properties"] = new JsonArray(
                new JsonObject { ["name"] = "note", ["type"] = "string", ["value"] = "another property" },
                new JsonObject { ["name"] = TiledMap.AllowedMonstersProperty, ["type"] = "string", ["value"] = allowed });
        return b.Parse(map);
    }

    [Fact]
    public void A_placed_monster_the_map_allows_loads() =>
        Assert.Equal(2, AllowingAndPlacing($" {MapObjectTypes.Banshee} , {MapObjectTypes.CinderShade}", MapObjectTypes.CinderShade, MapObjectTypes.Banshee).Objects.Count);

    [Fact]
    public void A_placed_monster_the_map_does_not_allow_is_named()
    {
        var error = Assert.Throws<MapFormatException>(() => AllowingAndPlacing(MapObjectTypes.Banshee, MapObjectTypes.Banshee, MapObjectTypes.HollowWarden));
        Assert.Equal("objects[1].type", error.Property);
        Assert.Contains($"'{MapObjectTypes.HollowWarden}'", error.Message);
    }

    // Breaks if the list is taken to speak of anything but monsters.
    [Fact]
    public void An_empty_list_allows_no_monster_but_every_other_object()
    {
        Assert.Single(AllowingAndPlacing("", MapObjectTypes.Chest).Objects);
        Assert.Equal("objects[0].type", Assert.Throws<MapFormatException>(() => AllowingAndPlacing("", MapObjectTypes.Banshee)).Property);
    }

    [Fact]
    public void A_map_with_no_list_allows_whatever_it_places() =>
        Assert.Equal(2, AllowingAndPlacing(null, MapObjectTypes.Banshee, MapObjectTypes.HollowWarden).Objects.Count);

    // Breaks if a level with a list loads only what it places: a monster raised later would have nothing to be drawn with.
    [Fact]
    public void A_levels_monster_kinds_are_those_it_allows_placed_or_not() =>
        Assert.Equal(new[] { EntityKind.Banshee, EntityKind.CinderShade },
            AllowingAndPlacing($"{MapObjectTypes.CinderShade},{MapObjectTypes.Banshee}", MapObjectTypes.Banshee).MonsterKinds);

    // Breaks if a map without a list has no kinds, or repeats one for each monster placed.
    [Fact]
    public void Without_a_list_a_levels_monster_kinds_are_those_it_places_once_each() =>
        Assert.Equal(new[] { EntityKind.Banshee, EntityKind.HollowWarden },
            AllowingAndPlacing(null, MapObjectTypes.HollowWarden, MapObjectTypes.Banshee, MapObjectTypes.HollowWarden).MonsterKinds);

    [Theory]
    [InlineData("banshe")]
    [InlineData("chest")]
    public void A_list_naming_something_that_is_no_monster_names_it(string word)
    {
        var error = Assert.Throws<MapFormatException>(() => AllowingAndPlacing($"{MapObjectTypes.Banshee},{word}"));
        Assert.Equal(TiledMap.AllowedMonstersPath, error.Property);
        Assert.Contains($"'{word}'", error.Message);
    }
}
