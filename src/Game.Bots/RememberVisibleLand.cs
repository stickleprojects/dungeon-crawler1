using Game.Screenplay;

namespace Game.Bots;

/// <summary>Adds the land now on screen to a player's memory of it.</summary>
public sealed class RememberVisibleLand(KnownMap land) : ITask
{
    readonly KnownMap _known = land;

    public void PerformAs(Actor actor) => actor.Using<IGameView>().RememberVisibleLand(_known);
}
