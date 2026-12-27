using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;
using Game.Client.Maps;

namespace Game.Client.Tests.Maps;

public sealed class LevelTests
{
    const string FileName = "some-room.tmj";
    const int TorchTileX = 1, TorchTileZ = 0;
    static readonly Vec3 HeroStart = new(1.5f, 0f, 1.5f);
    static readonly Vec3 FirstPatrolPoint = new(2.5f, 0f, 1.5f);
    static readonly Vec3 SecondPatrolPoint = new(3.5f, 0f, 1.5f);

    static Level Make() => new(FileName, new LoadedMap(TileMap.FromRows("#####", "#...#"), new[]
    {
        new MapObject(MapObjectTypes.HeroStart, HeroStart, Facing.South),
        new MapObject(MapObjectTypes.PatrolPoint, FirstPatrolPoint, Facing.South),
        new MapObject(MapObjectTypes.Torch, new Vec3(TorchTileX + 0.9f, 0f, TorchTileZ + 0.1f), Facing.East),
        new MapObject(MapObjectTypes.PatrolPoint, SecondPatrolPoint, Facing.South),
    }));

    // Breaks if a level loads by what it places instead of what it allows: a monster a Caller raises would have no sprites.
    [Fact]
    public void A_level_shows_the_kinds_its_map_allows()
    {
        var map = new LoadedMap(TileMap.FromRows("#...#"), []) { AllowedMonsters = [EntityKind.CinderShade] };

        var looks = new Level(FileName, map).Looks;

        Assert.Equal(new[] { EntityKind.Hero, EntityKind.CinderShade }.Select(kind => TypeTables.Entity(kind).Look), looks.All.ToArray().Select(slotted => slotted.Look.Id));
    }

    [Fact]
    public void A_torch_object_becomes_a_torch_on_its_tile_facing_the_way_it_was_placed()
    {
        var direction = Facing.East.Direction();
        Assert.Equal(new Torch(TorchTileX, TorchTileZ, direction.X, direction.Z), Assert.Single(Make().Torches));
    }

    [Fact]
    public void Objects_of_a_type_come_in_file_order() =>
        Assert.Equal(new[] { FirstPatrolPoint, SecondPatrolPoint }, Make().ObjectsOfType(MapObjectTypes.PatrolPoint).Select(mapObject => mapObject.Pos));

    [Fact]
    public void Asking_where_a_missing_object_is_throws_naming_the_objects()
    {
        var thrown = Assert.Throws<MapFormatException>(() => Make().PositionOf(MapObjectTypes.Chest));
        Assert.Equal("objects", thrown.Property);
    }
}
