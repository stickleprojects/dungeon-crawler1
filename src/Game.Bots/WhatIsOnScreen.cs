using Game.Screenplay;

namespace Game.Bots;

/// <summary>What is on screen now.</summary>
public sealed class WhatIsOnScreen : IQuestion<Sighting>
{
    public Sighting RequestAs(Actor actor) => actor.Using<IGameView>().VisibleObjects();
}
