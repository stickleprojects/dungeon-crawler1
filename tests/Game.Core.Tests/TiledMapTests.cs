using System;
using System.IO;
using Game.Core;
using Xunit;

namespace Game.Core.Tests;

public class TiledMapTests
{
    static string RepoFile(string rel)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, rel))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new FileNotFoundException(rel), rel);
    }

    static readonly string[] SampleRows =
    {
        "HHHHHHHHHHHHHH", "H............m", "H............m", "H............m", "H............m", "H............m",
        "H............m", "H...lllll....m", "H............m", "H............m", "mmmmmmmmmmmmmm",
    };

    static void AssertMatches(TileMap expect, TileMap got)
    {
        Assert.Equal(expect.Width, got.Width); Assert.Equal(expect.Depth, got.Depth);
        for (int z = 0; z < expect.Depth; z++)
            for (int x = 0; x < expect.Width; x++) Assert.Equal(expect.HeightAt(x, z), got.HeightAt(x, z));
    }

    [Fact]
    public void SampleRoom_LoadsFromFileWithTilesetFile()
    {
        var m = TiledMapLoader.Load(RepoFile("assets/tiled/sample-room.tmj"));
        AssertMatches(TileMap.FromRows(SampleRows), m.Map);
        Assert.Equal(new Vec3(5.5f, 0, 4.5f), m.HeroStart);
        Assert.Equal(2, m.Banshees.Count);
        Assert.Equal(new Vec3(7.4f, 0, 2.9f), m.Banshees[0]);
        Assert.Equal(new Vec3(1.8f, 0, 7.0f), m.Chest);
        Assert.Equal(3, m.Torches.Count);
        Assert.Equal(new TorchSpawn(4, 0, 'S'), m.Torches[0]);
        Assert.Equal(new TorchSpawn(0, 4, 'E'), m.Torches[1]);
    }

    [Fact]
    public void SampleRoom_MapFileIsTheOnlySource()
    {
        var m = TiledMapLoader.Parse(File.ReadAllText(RepoFile("assets/tiled/sample-room.tmj")));
        AssertMatches(TileMap.FromRows(SampleRows), m.Map);
    }

    [Fact]
    public void ToSetup_BuildsAWorld_AndCapsBanshees()
    {
        var m = TiledMapLoader.Parse(File.ReadAllText(RepoFile("assets/tiled/sample-room.tmj")));
        var w = new World(m.ToSetup(7, 1));
        Assert.Equal(3, w.Entities.Count); // hero, chest, one banshee
        Assert.Equal(4, new World(m.ToSetup(7)).Entities.Count);
    }

    const string Mini = """
    {"width":2,"height":2,"tilesets":[{"firstgid":1,"source":"t.tsx"}],
     "layers":[
      {"name":"floor","type":"tilelayer","data":[1,1,1,1]},
      {"name":"walls","type":"tilelayer","data":[0,2,2147483650,0]},
      {"name":"objects","type":"objectgroup","objects":[
        {"class":"hero_start","x":5,"y":15},
        {"name":"chest","x":0,"y":0},
        {"type":"torch","x":15,"y":5,"properties":[{"name":"facing","value":"W"}]},
        {"type":"torch","x":5,"y":5},
        {"type":"torch","x":5,"y":5,"properties":[{"name":"facing","value":"X"}]},
        {"type":"torch","x":5,"y":5,"properties":[{"name":"facing","value":""}]},
        {"type":"other","x":5,"y":5}]}]}
    """;

    const string MiniTsx = """
    <tileset><tile id="0"><properties><property name="height" type="float" value="0.0"/></properties></tile>
    <tile id="1"><properties><property name="height" type="float" value="1.5"/><property name="kind" value="wall"/></properties></tile></tileset>
    """;

    [Fact]
    public void Parse_ReadsHeightsFromTilesetText_FlipFlagsAndObjectKinds()
    {
        var m = TiledMapLoader.Parse(Mini, s => s == "t.tsx" ? MiniTsx : null);
        Assert.Equal(0f, m.Map.HeightAt(0, 0));
        Assert.Equal(1.5f, m.Map.HeightAt(1, 0));
        Assert.Equal(1.5f, m.Map.HeightAt(0, 1)); // gid 2^31 + 2: flip flag ignored
        Assert.Equal(new Vec3(0.5f, 0, 1.5f), m.HeroStart);
        Assert.Equal(new Vec3(0, 0, 0), m.Chest);
        Assert.Equal(new TorchSpawn(1, 0, 'W'), m.Torches[0]);
        Assert.Equal('S', m.Torches[1].Facing);
        Assert.Equal('S', m.Torches[2].Facing);
        Assert.Equal('S', m.Torches[3].Facing);
        Assert.Equal(4, m.Torches.Count);
        Assert.Empty(m.Banshees);
    }

    [Theory]
    [InlineData('N', 0f, -1f)] [InlineData('E', 1f, 0f)] [InlineData('S', 0f, 1f)] [InlineData('W', -1f, 0f)]
    public void TorchDir(char f, float x, float z) => Assert.Equal((x, z), new TorchSpawn(0, 0, f).Dir);

    [Fact]
    public void Parse_UnknownTilesetHeight_Throws()
    {
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse(Mini));
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse(Mini.Replace("\"tilesets\":[{\"firstgid\":1,\"source\":\"t.tsx\"}],", "")));
    }

    [Fact]
    public void Parse_UnknownDungeonTileIdAbovedTable_Throws()
    {
        var json = Mini.Replace("t.tsx", "dungeon-tiles.tsx").Replace("2147483650", "99");
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse(json));
    }

    [Fact]
    public void Parse_EmbeddedTileset_UsesItsProperties()
    {
        var json = """
        {"width":1,"height":1,"tilesets":[{"firstgid":1,"tiles":[{"id":0,"properties":[{"name":"height","type":"float","value":2.5}]}]}],
         "layers":[{"name":"walls","type":"tilelayer","data":[1]},{"name":"objects","type":"objectgroup","objects":[{"type":"hero_start","x":0,"y":0}]}]}
        """;
        Assert.Equal(2.5f, TiledMapLoader.Parse(json).Map.HeightAt(0, 0));
    }

    [Fact]
    public void Parse_BadMaps_Throw()
    {
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse("""{"width":0,"height":1,"layers":[]}"""));
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse("""{"width":1,"height":1,"layers":[]}"""));   // no hero
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse("""{"width":1,"height":1,"layers":[{"name":"walls","type":"tilelayer","data":"AAAA","encoding":"base64"}]}"""));
        Assert.Throws<FormatException>(() => TiledMapLoader.Parse("""{"width":1,"height":1,"layers":[{"name":"walls","type":"tilelayer","data":[5]}]}"""));
    }
}

public class TypeTableTests
{
    [Fact]
    public void EntityTypes_HaveLookAndStats()
    {
        Assert.Equal(GameConfig.HeroHp, TypeTables.Entity(EntityKind.Hero).MaxHp);
        Assert.Equal("banshee", TypeTables.Entity(EntityKind.Banshee).Look);
        Assert.Equal(1, TypeTables.Entity(EntityKind.Chest).MaxHp);
        Assert.Equal(EquipSlot.Weapon, TypeTables.Item(1)!.Slot);
        Assert.Null(TypeTables.Item(0));
        Assert.NotEmpty(TypeTables.AllItems);
    }

    [Fact]
    public void Equipment_ChangesTheStateHash_AndRejectsBadItems()
    {
        World Make() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(4, 4)), new Vec3(1.5f, 0, 1.5f));
        var a = Make(); var b = Make();
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.True(b.Equip(0, EquipSlot.Weapon, 1));
        Assert.NotEqual(a.StateHash(), b.StateHash());
        Assert.True(b.Equip(0, EquipSlot.Weapon, TypeTables.NoItem));
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.False(b.Equip(0, EquipSlot.Body, 1));    // a weapon does not fit the body slot
        Assert.False(b.Equip(0, EquipSlot.Weapon, 99)); // unknown item
        Assert.False(b.Equip(42, EquipSlot.Weapon, 1)); // unknown entity
    }
}
