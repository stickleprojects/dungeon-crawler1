using System.Linq;
using Game.Client.Maps;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Movement;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Maps;

/// <summary>
/// What level 1 needs to be winnable, whatever its layout. The loader ignores an object property it does not know, so a mark misspelled
/// in Tiled would otherwise go unnoticed.
/// </summary>
public sealed class LevelOneTests
{
    const string LevelOne = "level-1.tmj";

    readonly LoadedMap _map = Rooms.Load(LevelOne, new EmbeddedLevelFiles());

    MapObject HeroStart => _map.Objects.Single(placed => placed.Type == MapObjectTypes.HeroStart);

    // Breaks if the hero starts with the fire staff, so that finding it means nothing.
    [Fact]
    public void The_hero_starts_with_the_sword_only() => Assert.True(HeroStart.SwordOnly);

    // Breaks if no chest gives the fire staff: he would never get it.
    [Fact]
    public void A_chest_gives_the_fire_staff() =>
        Assert.Contains(_map.Objects, placed => placed.Type == MapObjectTypes.Chest && placed.Gives == ChestContents.FireStaff);

    // Breaks if no chest gives the instant cast: he would never get it.
    [Fact]
    public void A_chest_gives_the_instant_cast() =>
        Assert.Contains(_map.Objects, placed => placed.Type == MapObjectTypes.Chest && placed.Gives == ChestContents.InstantCast);

    // Breaks if the level cannot be won.
    [Fact]
    public void A_chest_is_the_goal() => Assert.Contains(_map.Objects, placed => placed.Type == MapObjectTypes.Chest && placed.Goal);

    // Breaks if a wall shuts in a chest or a monster, such as the goal, so that he cannot walk to it.
    [Fact]
    public void Every_chest_and_monster_can_be_walked_to_from_the_start()
    {
        var start = HeroStart.Pos;

        var shutIn = _map.Enemies.Concat(_map.Objects.Where(placed => placed.Type == MapObjectTypes.Chest))
            .Where(placed => !Pathfinder.FindPath(_map.Map, (start.TileX, start.TileZ), (placed.Pos.TileX, placed.Pos.TileZ)).Found);

        Assert.Empty(shutIn);
    }
}
