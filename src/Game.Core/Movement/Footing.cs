using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.State;

namespace Game.Core.Movement;

/// <summary>What the terrain underfoot means to each creature: the floor it can use and how fast it goes on it.</summary>
internal sealed class Footing
{
    readonly TileMap _map;
    readonly Balance _balance;

    public Footing(TileMap map, Balance balance)
    {
        _map = map;
        _balance = balance;
        HeroGround = GroundOf(EntityKind.Hero);
    }

    /// <summary>The map as the hero finds it: what he cannot enter is a wall to his feet, though not to his eyes or his shots.</summary>
    public TileMap HeroGround { get; }

    /// <summary>The map as this kind of entity finds it underfoot.</summary>
    public TileMap GroundOf(EntityKind kind) => _map.For(_balance.HindrancesOf(kind));

    /// <summary>How far it gets in one tick at this speed from where it stands, slowed by the tile it is on.</summary>
    public float StepOf(Entity e, float speed) => speed * GameConfig.TickSeconds * (1f - GroundOf(e.Kind).HindranceAt(e.Pos.TileX, e.Pos.TileZ));

    public bool IsOnHome(Entity e, HomeGround home) => _map.TerrainAt(e.Pos.TileX, e.Pos.TileZ) == home.Terrain;

    /// <summary>An enemy's speed where it stands: a home dweller is faster at home.</summary>
    public float SpeedOf(Entity e)
    {
        var type = WorldState.StatBlockOf(e);
        return type.Home != null && IsOnHome(e, type.Home) ? type.Home.Speed : type.Speed;
    }
}
