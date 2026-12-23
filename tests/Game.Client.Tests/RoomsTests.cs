using System.Linq;
using Game.Client;
using Game.Core;
using Xunit;

namespace Game.Client.Tests;

public class RoomsTests
{
    [Fact]
    public void A_built_in_name_loads()
    {
        Assert.Single(Rooms.Load(Rooms.ScreenshotMap).Objects, o => o.Type == "hero_start");
    }

    [Fact]
    public void An_unknown_name_throws() =>
        Assert.Throws<System.IO.FileNotFoundException>(() => Rooms.Load("nope.tmj"));

    [Fact]
    public void Screenshot_map_is_the_reference_layout()
    {
        var m = Rooms.Load(Rooms.ScreenshotMap);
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
