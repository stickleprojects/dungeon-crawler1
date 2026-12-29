using System.IO;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Tests.Support;
using Game.Core.Maps;
using Game.Core.Movement;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Maps;

/// <summary>The shipped level list is the designer's to edit, so nothing is asserted about its order or its length: only that each of its levels can be played and won.</summary>
public sealed class ShippedLevelListTests
{
    public static TheoryData<string> MapFileNames => [.. LevelListLoader.Read(new EmbeddedLevelFiles()).MapFileNames];

    // Breaks if the shipped list is missing, or names a map that does not load or has no goal chest.
    [Fact]
    public void Every_listed_level_loads()
    {
        var levels = new EmbeddedLevelFiles();
        LevelListLoader.LoadInOrder(LevelListLoader.Read(levels), levels, new MapCheck(TextWriter.Null, strict: true), TestBalance.Shipped, seed: 1);
    }

    // Breaks if a wall shuts in the goal chest of a listed level, so that it cannot be won.
    [Theory]
    [MemberData(nameof(MapFileNames))]
    public void The_goal_chest_can_be_walked_to_from_the_start(string mapFileName)
    {
        var map = Rooms.Load(mapFileName, new EmbeddedLevelFiles());
        var start = map.Objects.First(placed => placed.Type == MapObjectTypes.HeroStart).Pos;
        var goal = map.Objects.First(placed => placed.Goal).Pos;

        Assert.True(Pathfinder.FindPath(map.Map, (start.TileX, start.TileZ), (goal.TileX, goal.TileZ)).Found);
    }
}
