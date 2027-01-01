using Game.Screenplay;

namespace Game.Bots;

/// <summary>What the player knows of his own hero now.</summary>
public sealed class HeroSnapshot : IQuestion<Self>
{
    public Self RequestAs(Actor actor) => actor.Using<IGameView>().OwnHero();
}
