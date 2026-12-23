using System.Linq;
using Game.Client;
using Game.Core;
using Xunit;

namespace Game.Client.Tests;

public class RoomsTests
{
    [Fact]
    public void Sample_loads_from_the_built_in_resources()
    {
        var m = Rooms.Sample;
        Assert.Equal(14, m.Map.Width);
        Assert.Equal(11, m.Map.Depth);
        Assert.Throws<System.IO.FileNotFoundException>(() => Rooms.Load("nope.tmj"));
    }

    [Fact]
    public void Torch_facing_letters_map_to_directions()
    {
        var map = new LoadedMap(TileMap.FromRows("..", ".."), new[]
        {
            new MapSpawn("torch", new Vec3(1.5f, 0, 0.5f), "N"), new MapSpawn("torch", new Vec3(0.5f, 0, 0.5f), "E"),
            new MapSpawn("torch", new Vec3(0.5f, 0, 1.5f), "W"), new MapSpawn("torch", new Vec3(1.5f, 0, 1.5f), null),
            new MapSpawn("chest", new Vec3(0.5f, 0, 0.5f), null),
        });
        var t = Rooms.Torches(map);
        Assert.Equal(4, t.Count);
        Assert.Equal(new TorchSpec(1, 0, 0, -1), t[0]);
        Assert.Equal(new TorchSpec(0, 0, 1, 0), t[1]);
        Assert.Equal(new TorchSpec(0, 1, -1, 0), t[2]);
        Assert.Equal(new TorchSpec(1, 1, 0, 1), t[3]);
    }

    [Fact]
    public void Fixed_setup_keeps_the_reference_fight_to_one_banshee_and_the_old_positions()
    {
        var fixedWorld = new World(Rooms.FixedSetup(Rooms.Sample, 7));
        Assert.Equal(1, fixedWorld.Entities.Count(e => e.Kind == EntityKind.Banshee));
        Assert.Equal(5.5f, fixedWorld.Hero.Pos.X);
        Assert.Equal(4.5f, fixedWorld.Hero.Pos.Z);
        Assert.Equal(1.8f, fixedWorld.Entities[1].Pos.X);
        Assert.Equal(7.0f, fixedWorld.Entities[1].Pos.Z);
        Assert.Equal(7.4f, fixedWorld.Entities[2].Pos.X);
        Assert.Equal(2.9f, fixedWorld.Entities[2].Pos.Z);
        Assert.Equal(2, new World(Rooms.Sample.ToSetup(7)).Entities.Count(e => e.Kind == EntityKind.Banshee));
    }

    [Fact]
    public void Sample_torches_are_the_old_two_then_one_more()
    {
        var t = Rooms.Torches(Rooms.Sample);
        Assert.Equal(3, t.Count);
        Assert.Equal(new TorchSpec(4, 0, 0, 1), t[0]);
        Assert.Equal(new TorchSpec(0, 4, 1, 0), t[1]);
    }
}
