using System.Collections.Immutable;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>What happened in one room, or in the doorways: to where the hero stood, not the monster.</summary>
public sealed record RoomTally
{
    public long TicksSpent { get; init; }
    public ImmutableSortedDictionary<EntityKind, long> HitPointsLostByMonster { get; init; } = ImmutableSortedDictionary<EntityKind, long>.Empty;
    public ImmutableSortedDictionary<EntityKind, int> HeroDeathsByMonster { get; init; } = ImmutableSortedDictionary<EntityKind, int>.Empty;
    public int TimeoutsWithHero { get; init; }
    public long HitPointsTakenBySword { get; init; }
    public long HitPointsTakenByFireballs { get; init; }
    /// <summary>Fireballs started at a point on the floor that a wall hides from him: the throwing spots.</summary>
    public int FireballsLobbedOverWall { get; init; }
}
