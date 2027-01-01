using Game.Screenplay;

namespace Game.Bots;

/// <summary>Seeing the game as a player does, and no more.</summary>
public interface IGameView : IAbility
{
    /// <summary>What the player knows of his own hero.</summary>
    Self OwnHero();

    /// <summary>What is on screen.</summary>
    Sighting VisibleObjects();

    /// <summary>Adds the land now on screen to <paramref name="land"/>.</summary>
    void RememberVisibleLand(KnownMap land);
}
