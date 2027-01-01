using Game.Core;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>Sees a simulated world, with no screen in between.</summary>
public sealed class SimulatedWorldView(World world) : IGameView
{
    readonly World _world = world;

    public Self OwnHero() => Eyes.SelfOf(_world);

    public Sighting VisibleObjects() => Eyes.Look(_world);

    public void RememberVisibleLand(KnownMap land) =>
        land.Look(_world.Map, _world.Map.For(_world.Balance.HindrancesOf(EntityKind.Hero)), _world.Hero.Pos);
}
