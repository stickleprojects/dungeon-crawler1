using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;

namespace Game.Core.Maps;

/// <summary>The object types the game knows (the Tiled object type, or the tile's type in the object tileset).</summary>
public static class MapObjectTypes
{
    public const string HeroStart = "hero_start", Banshee = "banshee", HollowWarden = "hollow_warden", CinderShade = "cinder_shade", GnashingCoffer = "gnashing_coffer", EmberWisp = "ember_wisp", SlagCrawler = "slag_crawler", Chest = "chest", Torch = "torch", PatrolPoint = "patrol_point";

    /// <summary>Every type a map may place. The loader rejects any other, so a typo in Tiled fails loudly instead of the object being dropped.</summary>
    public static readonly IReadOnlyList<string> All =
        new[] { HeroStart }.Concat(TypeTables.AllEnemies.Select(enemy => enemy.Name)).Concat(new[] { Chest, Torch, PatrolPoint }).ToArray();
}
