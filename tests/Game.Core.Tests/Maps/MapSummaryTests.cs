using System.Linq;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

public class MapSummaryTests
{
    static LoadedMap Map(params string[] rows) => new(TileMap.FromRows(rows), new[]
    {
        new MapObject(MapObjectTypes.HeroStart, new Vec3(0.5f, 0, 0.5f), Facing.South),
        new MapObject(MapObjectTypes.Torch, new Vec3(1.5f, 0, 0.5f), Facing.West),
        new MapObject(MapObjectTypes.Torch, new Vec3(2.5f, 0, 0.5f), Facing.East),
    });

    [Fact]
    public void Wall_tiles_are_counted() => Assert.Equal(3, Map("..#", "#.#").WallTileCount);

    [Fact]
    public void Objects_are_counted_by_type_in_name_order()
    {
        Assert.Equal(new[] { (MapObjectTypes.HeroStart, 1), (MapObjectTypes.Torch, 2) },
            Map("...").ObjectCounts().Select(kv => (kv.Key, kv.Value)).ToArray());
    }

    [Fact]
    public void The_hash_is_the_same_for_the_same_content() => Assert.Equal(Map("..#").ContentHash(), Map("..#").ContentHash());

    [Fact]
    public void The_hash_changes_with_a_wall() => Assert.NotEqual(Map("..#").ContentHash(), Map(".##").ContentHash());

    [Fact]
    public void The_hash_changes_with_the_size() => Assert.NotEqual(Map("....").ContentHash(), Map("..", "..").ContentHash());

    [Fact]
    public void The_hash_changes_with_an_object_position_type_or_facing()
    {
        var map = Map("...");
        ulong Hash(MapObject changed) => (map with { Objects = new[] { changed } }).ContentHash();
        var o = new MapObject(MapObjectTypes.Torch, new Vec3(1.5f, 0, 0.5f), Facing.West);
        var hashes = new[]
        {
            Hash(o), Hash(o with { Pos = new Vec3(2.5f, 0, 0.5f) }), Hash(o with { Type = MapObjectTypes.Chest }), Hash(o with { Facing = Facing.East }),
        };
        Assert.Equal(4, hashes.Distinct().Count());
    }
}
