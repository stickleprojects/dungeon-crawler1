using System.Linq;
using Game.Client;
using Game.Core;
using Xunit;

namespace Game.Client.Tests;

public class RoomsTests
{
    [Fact]
    public void Maps_load_by_name_from_the_built_in_resources()
    {
        var m = Rooms.Load(Rooms.PlayMapDefault);
        Assert.Equal(14, m.Map.Width);
        Assert.Equal(11, m.Map.Depth);
        Assert.Throws<System.IO.FileNotFoundException>(() => Rooms.Load("nope.tmj"));
    }

    [Fact]
    public void Play_map_has_two_banshees_and_three_torches()
    {
        var m = Rooms.Load(Rooms.PlayMapDefault);
        Assert.Equal(2, new World(m.ToSetup(Rooms.Seed)).Entities.Count(e => e.Kind == EntityKind.Banshee));
        Assert.Equal(3, m.Objects.Count(o => o.Type == "torch"));
    }

    [Fact]
    public void Reference_map_is_the_screenshot_layout()
    {
        var m = Rooms.Load(Rooms.ReferenceMapDefault);
        var w = new World(m.ToSetup(Rooms.Seed));
        Assert.Equal(1, w.Entities.Count(e => e.Kind == EntityKind.Banshee));
        Assert.Equal(5.5f, w.Hero.Pos.X);
        Assert.Equal(4.5f, w.Hero.Pos.Z);
        Assert.Equal(1.8f, w.Entities[1].Pos.X);
        Assert.Equal(7.0f, w.Entities[1].Pos.Z);
        Assert.Equal(7.4f, w.Entities[2].Pos.X);
        Assert.Equal(2.9f, w.Entities[2].Pos.Z);
        var torches = m.Objects.Where(o => o.Type == "torch").ToList();
        Assert.Equal(2, torches.Count);
        Assert.Equal(new[] { Facing.South, Facing.East }, torches.Select(t => t.Facing).ToArray());
        Assert.Equal(4, (int)torches[0].Pos.X);
        Assert.Equal(4, (int)torches[1].Pos.Z);
    }

    [Fact]
    public void Reference_map_has_the_same_walls_as_the_play_map()
    {
        var a = Rooms.Load(Rooms.ReferenceMapDefault).Map; var b = Rooms.Load(Rooms.PlayMapDefault).Map;
        Assert.Equal(a.Width, b.Width);
        for (int z = 0; z < a.Depth; z++)
            for (int x = 0; x < a.Width; x++) Assert.Equal(a.HeightAt(x, z), b.HeightAt(x, z));
    }

    [Fact]
    public void A_path_loads_from_disk_with_its_tilesets_beside_it()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dc-rooms-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        try
        {
            string tsx = "<tileset><tile id=\"0\" type=\"hero_start\"/></tileset>";
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "t.tsx"), tsx);
            string tmj = "{\"orientation\":\"isometric\",\"width\":1,\"height\":1,\"tileheight\":10,\"tilesets\":[{\"firstgid\":1,\"source\":\"t.tsx\"}],\"layers\":[{\"name\":\"walls\",\"type\":\"tilelayer\",\"data\":[0]},{\"name\":\"objects\",\"type\":\"objectgroup\",\"objects\":[{\"gid\":1,\"x\":5,\"y\":5}]}]}";
            string path = System.IO.Path.Combine(dir, "m.tmj");
            System.IO.File.WriteAllText(path, tmj);
            var m = Rooms.Load(path);
            Assert.Equal("hero_start", m.Objects.Single().Type);
        }
        finally { System.IO.Directory.Delete(dir, true); }
    }
}
