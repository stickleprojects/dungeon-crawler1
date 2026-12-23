using System;
using System.IO;
using System.Linq;
using Game.Core;
using Xunit;

namespace Game.Core.Tests;

public class TiledMapTests
{
    static string TiledDir()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets", "tiled"))) d = d.Parent;
        return Path.Combine(d!.FullName, "assets", "tiled");
    }

    static LoadedMap LoadSample()
    {
        string dir = TiledDir();
        return TiledMap.Parse(File.ReadAllText(Path.Combine(dir, "sample-room.tmj")), src => File.ReadAllText(Path.Combine(dir, src)));
    }

    [Fact]
    public void SampleRoom_WallHeightsAndFloor()
    {
        var m = LoadSample().Map;
        Assert.Equal(14, m.Width);
        Assert.Equal(11, m.Depth);
        Assert.Equal(3f, m.HeightAt(0, 0));   // gid 8 = the 3.0 wall
        Assert.True(m.IsFloor(1, 1));
        Assert.Equal(99f, m.HeightAt(-1, 0));
    }

    [Fact]
    public void SampleRoom_SpawnsAreInWorldUnits()
    {
        var spawns = LoadSample().Spawns;
        var hero = spawns.Single(s => s.Type == "hero_start");
        Assert.Equal(5.5f, hero.Pos.X, 3);
        Assert.Equal(4.5f, hero.Pos.Z, 3);
        Assert.Equal(2, spawns.Count(s => s.Type == "banshee"));
        Assert.Equal(3, spawns.Count(s => s.Type == "torch"));
        Assert.Equal(new[] { "S", "E", "S" }, spawns.Where(s => s.Type == "torch").Select(s => s.Facing).ToArray());
    }

    [Fact]
    public void SampleRoom_BuildsAWorldThatRuns()
    {
        var w = new World(LoadSample().ToSetup(7));
        Assert.Equal(4, w.Entities.Count);
        Assert.True(w.Map.IsFloor(w.Hero.Pos.TileX, w.Hero.Pos.TileZ));
        for (int i = 0; i < 30; i++) w.Tick();
        Assert.Equal(30, w.TickCount);
    }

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
        var s = Load(Tmj(objects: """[{"gid":3,"x":15,"y":25}]""")).Spawns.Single();
        Assert.Equal("torch", s.Type);
        Assert.Equal("W", s.Facing);
        Assert.Equal(1.5f, s.Pos.X, 3);
        Assert.Equal(2.5f, s.Pos.Z, 3);
    }

    [Fact]
    public void Object_PropertyOverridesFacingAndTypeFieldWins()
    {
        var s = Load(Tmj(objects: """[{"gid":3,"type":"chest","x":5,"y":5,"properties":[{"name":"facing","value":"N"}]}]""")).Spawns.Single();
        Assert.Equal("chest", s.Type);
        Assert.Equal("N", s.Facing);
    }

    [Fact]
    public void Object_WithoutGidHasEmptyType()
    {
        var s = Load(Tmj(objects: """[{"x":5,"y":5}]""")).Spawns.Single();
        Assert.Equal("", s.Type);
        Assert.Null(s.Facing);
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
            new MapSpawn("hero_start", new Vec3(0.5f, 0, 0.5f), null), new MapSpawn("hero_start", new Vec3(1.5f, 0, 1.5f), null),
            new MapSpawn("chest", new Vec3(1.5f, 0, 0.5f), null), new MapSpawn("chest", new Vec3(0.5f, 0, 1.5f), null),
        });
        var w = new World(loaded.ToSetup(1));
        Assert.Equal(0.5f, w.Hero.Pos.X);
        Assert.Equal(1.5f, w.Entities[1].Pos.X);
    }
}
