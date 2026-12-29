using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Maps;

namespace Game.Core;

/// <summary>Everything needed to build a world. Entity ids: hero 0, then the chests in order (from 1), then the enemies in order.</summary>
public sealed record WorldSetup(TileMap Map, ulong Seed, Vec3 HeroStart, IEnumerable<EnemyPlacement> Enemies, IEnumerable<Vec3> Chests, Balance Balance)
{
    /// <summary>The place in <see cref="Chests"/> of the one that wins the level when opened; null for a world that cannot be won.</summary>
    public int? GoalChest { get; init; }

    /// <summary>What the chests give, by their place in <see cref="Chests"/>; one not named gives a healing potion.</summary>
    public IReadOnlyDictionary<int, ChestContents> ChestGifts { get; init; } = new Dictionary<int, ChestContents>();

    /// <summary>The map's hero start gives no fire staff. It counts only when <see cref="Hero"/> is null.</summary>
    public bool SwordOnly { get; init; }

    /// <summary>
    /// The state the hero starts with; it replaces what the map gives him, <see cref="SwordOnly"/> included. A game from the start
    /// screen always sets it, to the state loaded or else <see cref="HeroState.NewHero(Balance)"/>. Null for a run of the map by
    /// itself: a new hero with the weapons the map gives.
    /// </summary>
    public HeroState? Hero { get; init; }
}
