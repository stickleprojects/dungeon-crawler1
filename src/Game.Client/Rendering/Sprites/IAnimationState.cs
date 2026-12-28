using Game.Core;

namespace Game.Client.Rendering.Sprites;

/// <summary>What the animation remembers from the world's events, fed and cleared by whatever drives the world.</summary>
public interface IAnimationState
{
    void OnEvent(WorldEvent worldEvent);

    /// <summary>Forget every event: the world has been replaced.</summary>
    void Reset();
}
