using System;
using System.IO;
using System.Linq;
using Game.Core;
using Xunit;

namespace Game.Core.Tests;

public class TiledMapTests
{
    const string Tsx = """
        <tileset><tile id="0" type="hero_start"/><tile id="1"><properties><property name="height" type="float" value="2.5"/></properties></tile>
        <tile id="2" type="torch"><properties><property name="facing" value="W"/></properties></tile></tileset>
        """;

    static string Tmj(string orientation = "isometric", string walls = "[0,2,0,0]", string objects = "[]", bool withWalls = true, string tileset = "{\"firstgid\":1,\"source\":\"t.tsx\"}")
    {
        string wl = withWalls ? "{\"name\":\"walls\",\"type\":\"tilelayer\",\"data\":" + walls + "}," : "";
        return "{\"orientation\":\"" + orientation + "\",\"width\":2,\"height\":2,\"tileheight\":10,\"tilesets\":[" + tileset + "],\"layers\":[" + wl +
               "{\"name\":\"objects\",\"type\":\"objectgroup\",\"objects\":" + objects + "}]}";
    }

    static LoadedMap Load(string tmj) => TiledMap.Parse(tmj, _ => Tsx);

    [Fact]
    public void Walls_UseTileHeightProperty()
    {
        var m = Load(Tmj()).Map;
        Assert.Equal(2.5f, m.HeightAt(1, 0));
        Assert.Equal(0f, m.HeightAt(0, 0));
    }

    [Fact]
    public void FlipFlagsAreIgnored()
    {
        var m = Load(Tmj(walls: "[0,2147483650,0,0]")).Map;
        Assert.Equal(2.5f, m.HeightAt(1, 0));
    }

    [Fact]
    public void Object_TypeFromTileAndFacingFromTileDefault()
    {
        var s = Load(Tmj(objects: """[{"gid":3,"x":15,"y":25}]""")).Objects.Single();
        Assert.Equal("torch", s.Type);
        Assert.Equal(Facing.West, s.Facing);
        Assert.Equal(1.5f, s.Pos.X, 3);
        Assert.Equal(2.5f, s.Pos.Z, 3);
    }

    [Fact]
    public void Object_PropertyOverridesFacingAndTypeFieldWins()
    {
        var s = Load(Tmj(objects: """[{"gid":3,"type":"chest","x":5,"y":5,"properties":[{"name":"facing","value":"N"}]}]""")).Objects.Single();
        Assert.Equal("chest", s.Type);
        Assert.Equal(Facing.North, s.Facing);
    }

    [Fact]
    public void Object_WithoutGidHasEmptyType()
    {
        var s = Load(Tmj(objects: """[{"x":5,"y":5}]""")).Objects.Single();
        Assert.Equal("", s.Type);
        Assert.Equal(Facing.South, s.Facing);
    }

    [Fact]
    public void Rejects_NonIsometric() => Assert.Throws<FormatException>(() => Load(Tmj(orientation: "orthogonal")));

    [Fact]
    public void Rejects_MissingWallsLayer() => Assert.Throws<FormatException>(() => Load(Tmj(withWalls: false)));

    [Fact]
    public void Rejects_WrongWallsLength() => Assert.Throws<FormatException>(() => Load(Tmj(walls: "[0,0,0]")));

    [Fact]
    public void Rejects_UnknownWallTile() => Assert.Throws<FormatException>(() => Load(Tmj(walls: "[0,99,0,0]")));

    [Fact]
    public void Rejects_EmbeddedTileset() =>
        Assert.Throws<FormatException>(() => Load(Tmj(tileset: "{\"firstgid\":1}")));

    [Fact]
    public void ToSetup_NeedsAHero()
    {
        var loaded = Load(Tmj(objects: """[{"gid":3,"x":5,"y":5}]"""));
        Assert.Throws<FormatException>(() => loaded.ToSetup(1));
    }

    [Fact]
    public void ToSetup_TakesTheFirstHeroAndChest()
    {
        var loaded = new LoadedMap(TileMap.FromRows("..", ".."), new[]
        {
            new MapObject("hero_start", new Vec3(0.5f, 0, 0.5f), Facing.South), new MapObject("hero_start", new Vec3(1.5f, 0, 1.5f), Facing.South),
            new MapObject("chest", new Vec3(1.5f, 0, 0.5f), Facing.South), new MapObject("chest", new Vec3(0.5f, 0, 1.5f), Facing.South),
        });
        var w = new World(loaded.ToSetup(1));
        Assert.Equal(0.5f, w.Hero.Pos.X);
        Assert.Equal(1.5f, w.Entities[1].Pos.X);
    }

    [Fact]
    public void Rejects_UnknownFacing() =>
        Assert.Throws<FormatException>(() => Load(Tmj(objects: """[{"gid":3,"x":5,"y":5,"properties":[{"name":"facing","value":"Q"}]}]""")));

    [Fact]
    public void Rejects_ObjectWithoutPosition() =>
        Assert.Throws<FormatException>(() => Load(Tmj(objects: """[{"gid":3,"y":5}]""")));

    [Fact]
    public void Rejects_OverlappingTilesets() =>
        Assert.Throws<FormatException>(() => Load(Tmj(tileset: "{\"firstgid\":1,\"source\":\"t.tsx\"},{\"firstgid\":2,\"source\":\"t.tsx\"}")));

    [Fact]
    public void Rejects_MissingWallsLayer_BeforeReadingObjects()
    {
        // a bad object would throw a different error if objects were read first; the missing walls layer is reported
        var ex = Assert.Throws<FormatException>(() => Load(Tmj(withWalls: false, objects: """[{"gid":3}]""")));
        Assert.Contains("walls", ex.Message);
    }

    [Theory]
    [InlineData("N", Facing.North, 0f, -1f)]
    [InlineData("E", Facing.East, 1f, 0f)]
    [InlineData("S", Facing.South, 0f, 1f)]
    [InlineData("W", Facing.West, -1f, 0f)]
    [InlineData("", Facing.South, 0f, 1f)]
    public void Facing_letters_parse_once_and_have_directions(string letter, Facing f, float dx, float dz)
    {
        Assert.Equal(f, FacingExtensions.Parse(letter));
        Assert.Equal((dx, dz), f.Direction());
    }
}
