using Game.Core.Maps;

namespace Game.Client.Tests.Support;

/// <summary>Made-up maps for tests that need a level but not a real one.</summary>
static class TestMaps
{
    /// <summary>A map of one row of floor with a chest in it, loading with no tileset.</summary>
    /// <param name="hasHeroStart">Whether the hero has somewhere to start.</param>
    /// <param name="hasGoalChest">Whether opening the chest wins the level.</param>
    public static string FileText(bool hasHeroStart = true, bool hasGoalChest = true)
    {
        string heroStart = hasHeroStart ? $$"""{ "type": "{{MapObjectTypes.HeroStart}}", "x": 5, "y": 5 },""" : "";
        string goal = hasGoalChest ? $$""", "properties": [ { "name": "{{TiledMap.GoalProperty}}", "type": "bool", "value": true } ]""" : "";
        return $$"""
            {
              "orientation": "isometric", "width": 3, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  {{heroStart}}
                  { "type": "{{MapObjectTypes.Chest}}", "x": 25, "y": 5{{goal}} }
                ] }
              ]
            }
            """;
    }
}
